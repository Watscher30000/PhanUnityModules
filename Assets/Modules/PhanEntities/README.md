# Phan Entities

Entity and data handling: entity classes, a runtime database and read/write operations for entities and data.

Module id: `PhanEntities` - root namespace: `Phan.PhanEntities`

Needs Unity 6000.4 or newer, `PhanCore` 0.1.0 and `PhanLocalization` 0.1.0.

| Topic | Types |
|---|---|
| [Overview](#overview) | all |
| [Templates and entities](#templates-and-entities) | `PhanTemplate`, `PhanEntity<T>` |
| [Databases](#databases) | `PhanTemplateDatabase<T>`, `PhanEntityDatabase<T, U>` |
| [IDs](#ids) | `PhanDatabase<T>` |
| [Duplicates and presets](#duplicates-and-presets) | `PhanData` |
| [References](#references) | `PhanValueReference<T>`, `PhanObjectReference<T>` |
| [Saving and loading](#saving-and-loading) | `PhanDatabase<T>` |
| [Texts](#texts) | `PhanData` |
| [Events](#events) | `PhanEntityCreated<T>`, `PhanEntityDeleted<T>` |
| [Functions](#functions) | all |
| [Errors](#errors) | all |

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanEntities.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/`, `Editor/` - reserved for Unity and editor-only code, empty for now.
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanEntities-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanEntities.Net.Tests`)

## Overview

| Word | Meaning | Example |
|---|---|---|
| Template | The first entry of a template database, with the default values | `city.template.1` |
| Variant | Every other entry of a template database, with its own full values | `city.template.2` |
| Entity | An object of the running game, linked to the Template or a variant | `city.4` |
| Preset | A stored entity that is duplicated into the game | `map.5.city.4` |

Each kind of entity has a template class, an entity class, one template database and any number of entity
databases.

The module only provides these abilities. What belongs to an entity, when it is removed and when events are sent is up
to the project. The module is not thread-safe: call it from the main thread only.

## Templates and entities

```csharp
public class CityTemplate : PhanTemplate
{
    public int Population;

    public override void Read(BinaryReader reader)
    {
        base.Read(reader);

        Population = reader.ReadInt32();
    }

    public override void Write(BinaryWriter writer)
    {
        base.Write(writer);

        writer.Write(Population);
    }

    protected override void Copy<T>(T data)
    {
        base.Copy(data);

        if (data is CityTemplate template) template.Population = Population;
    }
}

public class City : PhanEntity<CityTemplate>
{
    public int Population;

    public City() { }
    public City(CityTemplate template) : base(template)
    {
        Population = template.Population;
    }

    // Read, Write and Copy as above
}
```

- `Read` and `Write` have to use the same order. Call the `base` function first.
- `Copy` writes the values of this object into `data`. It is used by `PhanData.Duplicate`.
- The constructor without parameters is needed for loading.

An entity has its own values and points straight to its template (`Template`, `TemplateID`). `SetTemplate` changes only
this entity, also if it was duplicated.

## Databases

```csharp
PhanTemplateDatabase<CityTemplate> templates = new("city");
PhanEntityDatabase<City, CityTemplate> cities = new(templates, "city");

templates.Set(new CityTemplate { Population = 100 });
templates.Set(new CityTemplate { Population = 500 });

City city = new(templates.Get(2));
cities.Set(city);
```

The first template that is added is the Template (`templates.Template`), all others are variants.

A database can belong to a content such as a map. Its id becomes part of the text keys:

```csharp
PhanEntityDatabase<City, CityTemplate> presets = new(templates, "city", "map.5");
```

A database is an `IPhanService`, so it can be registered in `PhanServiceHub`.

## IDs

An entry without an ID gets the smallest free one from `Set`, starting at 1. `0` (`PhanData.NULL_ID`) means no ID.

- A deleted ID is free again immediately.
- An entry that already has an ID keeps it. The IDs below it are still used for later entries.
- If the ID is taken, `Set` replaces the old entry and logs a warning.

Set the ID before adding the entry: `SetID` on a stored entry does not move it. To move an entry to another database,
delete it in the old one and use `SetID(PhanData.NULL_ID)` before adding it to the new one.

## Duplicates and presets

```csharp
City copy = PhanData.Duplicate(presets.Get(1));

cities.Set(copy);
```

A duplicate has the values and the template of the original, but no ID and no database until it is added. Duplicating
the Template is also the way to create a variant that starts with its values.

## References

`PhanValueReference<T>` links to another entry. Only its ID is saved, the object is looked up when it is needed first:

```csharp
public PhanValueReference<City> Neighbour;

city.Neighbour.Set(other_city);

if (cities.TryGetReference(ref city.Neighbour, out City neighbour)) { }
```

- The reference has to be a field, because a property can not be passed with `ref`.
- Save it with `Neighbour.Write(writer)` and load it with `Neighbour.Read(reader)`.
- A reference to a deleted entry keeps its object until `Reset`. With `force_lookup`, `TryGetReference` always searches
  the database again and returns `false` if the entry is gone.
- Add an entry to its database before linking to it, otherwise it has no ID yet.

### Shared references

`PhanObjectReference<T>` does the same as a class. Several objects can hold the same reference, and changing it changes
the link for all of them:

```csharp
PhanObjectReference<City> capital = new(city);

player.Capital = capital;
screen.Capital = capital;

capital.Set(other_city);

if (cities.TryGetReference(capital, out City current)) { }
```

| | `PhanValueReference<T>` | `PhanObjectReference<T>` |
|---|---|---|
| Type | struct, part of its owner | class, an object of its own |
| Assigning it | copies the link | shares the link |
| `TryGetReference` | with `ref`, only for fields | without `ref`, also for properties |
| Without a value | an empty reference | `null`, create it with `new(PhanData.NULL_ID)` |

The module itself does not use it, it is meant for other modules and projects. Use `PhanValueReference<T>` unless a link
has to be shared. Each owner saves and loads the ID on its own, so share the reference again after loading.

`IPhanReference<T>` is the interface of both.

## Saving and loading

```csharp
using (FileStream stream = File.Create(template_path)) templates.Write(stream);
using (FileStream stream = File.Create(city_path)) cities.Write(stream);

using (FileStream stream = File.OpenRead(template_path)) templates.Read(stream);
using (FileStream stream = File.OpenRead(city_path)) cities.Read(stream);
```

- **Load templates before entities.** Entities are linked to their template while they are read. Without templates,
  their link is lost.
- `Read` replaces the content of the database. If the file belongs to a database with another name, nothing is changed.
- If the variant of an entity no longer exists, the entity uses the default Template and a warning is logged.
- The stream stays open and is read exactly to the end of the database, so several databases fit into one stream.
- The data has no version. Whoever opens the stream writes and checks one if it is needed.

### Skipping entities without a template

A project that does not want the default Template for such entities can skip them in its own database.
`TEMPLATE_ERROR_LOG` is the log text for this, the module itself does not use it:

```csharp
public class CityDatabase : PhanEntityDatabase<City, CityTemplate>
{
    public CityDatabase(PhanTemplateDatabase<CityTemplate> templates) : base(templates, "city") { }

    public override bool Set(City city)
    {
        if (city != null && city.Template == null && !TemplateDatabase.Contains(city.TemplateID))
        {
            PhanLogHub.Error(TEMPLATE_ERROR_LOG, typeof(CityDatabase), LocKey, city.ID, city.TemplateID);

            if (city.ID != PhanData.NULL_ID && !Contains(city.ID)) FreeIDSet.Add(city.ID);

            return false;
        }

        return base.Set(city);
    }
}
```

`FreeIDSet` holds the deleted IDs. Without this line, the ID of a skipped entity would never be used again.

## Texts

Texts come from `PhanLocalization`. The key is made of the database, the ID and a name:

```csharp
city.GetText("name");
```

| Order | Key | Text |
|---|---|---|
| 1 | `map.5.city.4.name` | Own text of the entity |
| 2 | `city.template.2.name` | Text of its variant |
| 3 | `city.template.1.name` | Text of the default Template |

If there is no text, the own key is shown and a warning is logged once. A variant only needs texts for what is
different from the Template.

Placeholders are filled with the values of the entity, even if the text comes from its template. Register the class in
`PhanTextContextHub` for this.

Texts can only be changed at runtime below a mounted content id. A database whose entities get their own names while
playing therefore needs a content id too:

```csharp
PhanLocalizationHub.Set("en", $"{city.LocKey}.name", "Atlantis");
PhanLocalizationHub.RemoveAll(city.LocKey);
PhanLocalizationHub.Save("map.5");
```

## Events

The project sends both events itself, for example after an entity is complete:

```csharp
PhanEventHub.Subscribe<PhanEntityCreated<City>>(item => Show(item.Entity));

PhanEventHub.Broadcast(new PhanEntityCreated<City> { Entity = city });
PhanEventHub.Broadcast(new PhanEntityDeleted<City> { Entity = city });
```

Each class has its own event: subscribers of `PhanEntityCreated<City>` are not called for other classes.

## Functions

### PhanData

Base class of templates and entities.

| Function | Purpose |
|---|---|
| `ID`, `Database` | Set by the database when the entry is added. |
| `LocKey` | Start of the text keys, for example `map.5.city.4`. |
| `SetID(id)` | Sets a fixed ID before the entry is added. |
| `GetText(name)` | The finished text. Returns the own key and logs a warning once if it is missing. |
| `TryGetText(name, out text, [context])` | Returns `false` silently if the text is missing. `context` replaces the entry as source of the placeholders. |
| `Duplicate(data)` | A new object with the same values, without ID and database. |
| `Read(reader)`, `Write(writer)`, `Copy(data)` | Overridden by the project to load, save and duplicate its own values. |

### PhanDatabase

Base class of both databases.

| Function | Purpose |
|---|---|
| `DataDict` | All entries by their ID. |
| `Set(entry)` | Adds an entry, or replaces the one with this ID and logs a warning. Returns `false` for `null`. |
| `Get(id)` | Returns `null` and logs an error if the entry is missing. |
| `TryGet(id, out entry)` | Returns `false` silently if the entry is missing. |
| `TryGetReference(ref reference, out entry, [force_lookup])` | The object of a `PhanValueReference`. Looks it up and stores it in the reference if needed. |
| `TryGetReference(reference, out entry, [force_lookup])` | The same for a `PhanObjectReference`. Returns `false` if the reference is `null`. |
| `Contains(id)` | Whether the ID is used. |
| `Delete(id)` | Removes only the entry and frees its ID. Returns `false` if it is missing. |
| `Clear()` | Removes all entries. |
| `Read(stream)`, `Write(stream)` | Loads or saves the whole database. Returns `false` and logs an error if it fails. |

`PhanTemplateDatabase<T>` adds `Template`, `PhanEntityDatabase<T, U>` adds `TemplateDatabase`.

### PhanValueReference, PhanObjectReference

| Function | Purpose |
|---|---|
| `ID`, `Data` | The linked entry. `Data` is `null` until it was looked up. |
| `IsNull` | Whether `Data` is `null`. The ID can still be set. |
| `Set(id)`, `Set(data)` | Links to another entry. |
| `Reset()` | Forgets the object and keeps the ID. |
| `Read(reader)`, `Write(writer)` | Loads or saves the ID. |
| `Copy()` | A separate link to the same entry. Always a `PhanValueReference`. |

## Errors

Like Core, the module logs bad data and keeps running. If a file is damaged, `Read` returns `false` and the database
holds the entries up to the damaged part, so call `Clear` if they should not be used.
