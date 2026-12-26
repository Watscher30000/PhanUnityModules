# Phan Localization

Localization of static text and dynamic text such as player-created content.

Module id: `PhanLocalization` - root namespace: `Phan.PhanLocalization`

Needs Unity 6000.4 or newer and `PhanCore` 0.1.0.

| Topic | Types |
|---|---|
| [Startup](#startup) | `PhanLocalizationHub` |
| [Language files](#language-files) | `PhanYAMLParser` |
| [Texts](#texts) | `PhanLocalizationHub`, `PhanTextFormatter` |
| [Contexts](#contexts) | `PhanTextContextHub`, `PhanTextContext<T>` |
| [Plural forms](#plural-forms) | `PhanPluralRule` |
| [Content](#content) | `PhanLocalizationHub` |
| [Functions](#functions) | `PhanLocalizationHub`, `PhanTextContextHub`, `PhanYAMLParser` |
| [Errors](#errors) | all |
| [Unity integration](#unity-integration) | `PhanLocalizationStaticReset` |
| [module.json](#modulejson) | - |

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanLocalization.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration (assembly `Phan.PhanLocalization.Unity`).
- `Editor/` - reserved for editor-only code, empty for now.
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanLocalization-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanLocalization.Net.Tests`)

Inside `namespace Phan.PhanLocalization.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.

## Startup

```csharp
PhanConfigHub.Load(static_root_path, dynamic_root_path);
PhanLocalizationHub.Load();

PhanLocalizationHub.Get("menu.start");
PhanLocalizationHub.SetLanguage("de");
```

Load the config first, because `PhanLocalizationHub.Load` reads its settings from it. `SetLanguage` stores the
choice in the config; `PhanConfigHub.Save` writes it to disk.

The module is not thread-safe: call it from the main thread only.

| Config key | `module.json` value | Meaning |
|---|---|---|
| `Localization/Folder` | `locale` | Language folder of the game, relative to the static root |
| `Localization/Language` | `en` | Current language |
| `Localization/Fallback` | `true` | `false` uses only the current language and shows the key of every other text |
| `Localization/FallbackLanguage` | `en` | Used when a text is missing in the current language |

A text is searched in this order: current language (`de-AT`), its base language (`de`), the fallback language,
the default language of the content, and at last its key is shown.

To see which key is used where, set `Fallback` to `false` and `Language` to a language that is only an empty
folder, for example `locale/xx/`.

## Language files

Every language is a file, a folder, or both. The file name or folder name is the language code.

| Path in the language folder | Meaning |
|---|---|
| `en.yaml` | Texts of `en` |
| `en/**/*.yaml` | More texts of `en`, read after `en.yaml` in the order of their paths |
| `en.default.yaml` | Like `en.yaml`, and marks `en` as the default language. It may be empty next to a folder. |

```yaml
# A comment
language.name: English

menu:
  start: Start game
  quit: "Quit"

storage:
  full: "{count} {apple:count} {is:count} stored."
  help: |
    First line
    Second line
```

Groups and dots mean the same: `menu.start: Start game` is the same text as above. Keys are case-insensitive.
`language.name` is the name shown for the language.

The files are YAML, but only this part of it:

- Nested keys, indented with spaces, and comments with `#`.
- Texts on one line: plain, in `'single'` or in `"double"` quotes. Double quotes know `\n`, `\t`, `\"`, `\\`,
  `\xE4` and `\u00E4`.
- Text blocks with `|` or `|-`. Line breaks at their end are always dropped.

Put a text in quotes if it starts with a special character such as `{` or contains `: ` or ` #`. Lists,
anchors, `>` blocks and texts that continue on the next line are not supported. A line that can not be read is
skipped with everything below it and logged with file and line.

A key without a text (`quit:`) counts as not translated. `quit: ""` is an empty text. If a key exists more
than once, the last one is used and a warning is logged.

## Texts

| Placeholder | Meaning |
|---|---|
| `{count}` | Value of the context |
| `{city.owner.name}` | Value of another object, reached through the context |
| `{apple:count}` | The word `apple` in the plural form for `count` |
| `{menu.start}` | Another text of the game |
| `{$.name}`, `{$.tower:count}` | Text or word of the same content |

A value of the context wins over a text with the same name. Inserted values and texts are not formatted
again. Numbers and dates are written as usual in the current language, without thousands separators. A
placeholder that is not known stays visible and is logged once per text.

## Contexts

A context is the object a text gets its values from. Each type is registered once, with the names its texts
can use:

```csharp
PhanTextContextHub.Register<Entity>("entity")
    .Add("name", "Name of the entity", item => item.Name);

PhanTextContextHub.Register<City>("city")
    .Add("population", "Number of inhabitants", item => item.Population)
    .Add("owner", "Player who owns the city", item => item.Owner);

PhanLocalizationHub.Get("city.info", city);
```

- **The key group names the context:** texts below `city:` get the context `city`. In content, the entity type
  in the key does it: `$.city.4.info` gets `city` too. This is a rule for the game, it is not checked.
- Values of a base class also work for its subclasses. Interfaces do not count.
- A mod can add or replace values: `Register` returns the existing context if the type is already registered.
- If an object in the middle of a path is `null`, the placeholder stays visible. A `null` at the end is empty.

`PhanTextContextHub.Write` creates a list of all contexts for modders:

```
city : entity
  population (Int32): Number of inhabitants
  owner (player): Player who owns the city
```

`city : entity` means that a city also has all values of an entity.

## Plural forms

A word has one text per form: `zero`, `one`, `two`, `few`, `many` or `other`. Each language uses only some of
them, and `other` is used when a form is missing.

```yaml
apple:
  one: apple
  other: apples
```

`PhanPluralRule` contains the rules of 68 language codes, taken from the Unicode plural data. All other
languages use `one` for 1 and `other` for the rest. Breton, Scottish Gaelic, Sorbian, Cornish and Sami would
need rules of their own. Fractions such as 1.1 can get a wrong form in Bosnian, Croatian, Serbian, Icelandic,
Macedonian, Latvian, Filipino, Cebuano and Sinhala.

A word comes from the language of its text or that language's base language, never from the fallback language.

## Content

Content such as a player-made map brings its own texts in `<content>/locale/`, with the same layout as the
game's language folder. There, `$` stands for the content itself:

```yaml
$:
  name: "Earth"
  city.4.name: "Atlantis"
```

```csharp
PhanLocalizationHub.Mount("map.5", content_path);
PhanLocalizationHub.Get("map.5.city.4.name");
```

- The game chooses the id. It may contain dots; if several mounted ids fit, the longest one is used.
- Content can not change game texts: keys without `$` are skipped, and a game text with the same key wins.
- If a text is missing in the player's language, the default language of the content is used.

In-game editors change content texts and save them directly to its language files:

```csharp
PhanLocalizationHub.Set("en", "map.5.city.4.name", "Atlantis");
PhanLocalizationHub.Save("map.5");
```

A changed text goes back to its file, a new one to `<language>.yaml`. The first text of content without any
language creates `<language>.default.yaml`. `Save` rewrites the changed files with one full key per line, so
comments and skipped lines are lost; the previous version is kept as `.bak`.

`Unmount`, mounting the same id again and `Load` drop unsaved changes.

## Functions

### PhanLocalizationHub

| Function | Purpose |
|---|---|
| `Load()` | Reads the settings and opens the game's language folder. Drops all mounts. |
| `Clear()` | Drops languages, mounts and the current language from memory. |
| `Language`, `LanguageList` | The current language and all languages of the game. |
| `GetLanguageName(language)` | The text `language.name` of a language, or its code. |
| `SetLanguage(language)` | Changes the language, stores it in the config and broadcasts `PhanLanguageChanged`. Returns `false` and logs an error if the game does not have it. |
| `Get(key, [context])` | The finished text. Returns the key and logs a warning once if it is missing. |
| `TryGet(key, out text, [context])` | Returns `false` silently if the text is missing. |
| `Mount(id, content_path)` | Adds the texts of a content. Replaces a content with the same id and logs a warning. |
| `Unmount(id)` | Removes a content. |
| `GetLanguageList(id)` | The languages of a content. |
| `TryGet(language, key, out text)` | The unformatted text of exactly this language, for editors. |
| `Set(language, key, text)` | Changes a content text until `Save` writes it. `null` removes it. |
| `Remove(language, key)` | Removes a content text. If another file has the same key, that one is used after the next mount. |
| `RemoveAll(key)` | Removes a content text and all texts below it in every language, for example everything of `map.5.city.4`. Returns `false` if there was none. |
| `Save(id)` | Writes the changed files of a content. Returns `false` and logs an error if a file can not be written; the next `Save` tries it again. |

A language is read from disk when its first text is needed and then stays in memory.

`PhanLanguageChanged` has `Language` and `PreviousLanguage`. Subscribe to it with `PhanEventHub` to refresh
visible texts.

### PhanTextContextHub

| Function | Purpose |
|---|---|
| `Register<T>(name)` | Registers a type, or returns its existing context. |
| `PhanTextContext<T>.Add(name, description, read)` | Adds a value, or replaces the one with this name. |
| `TryGetValue(source, path, out value)` | Reads a value such as `city.owner.name` from an object. |
| `Write(builder)` | Writes the list of all contexts. |
| `Clear()` | Removes all contexts. |

### PhanTextFormatter, PhanPluralRule, PhanYAMLParser

The layers under the hub. They also work on their own.

| Function | Purpose |
|---|---|
| `PhanTextFormatter.Format(text, context, culture, find_word)` | Fills the placeholders of a text. `find_word` supplies words and other texts. |
| `PhanPluralRule.GetForm(language, value)` | The plural form for a number. `other` if the value is not a number. |
| `PhanYAMLParser.Read(reader, file_name)` | Turns a language file into texts by lower-case key. `file_name` is only used for logs. |
| `PhanYAMLParser.Write(text_list, builder)` | Writes texts, always in double quotes. Leaves out `null` texts and logs keys that can not be written. |

## Errors

Like Core, the module logs bad data and keeps running. `null` keys and ids are not checked and fail with the
normal C# exception. A function given to `Add` that throws is not caught.

## Unity integration

### PhanLocalizationStaticReset (optional)

Editor only. Runs before every play session and clears `PhanLocalizationHub` and `PhanTextContextHub`. Without
it, entering Play Mode without a domain reload keeps the state of the last session. Listed as
`LocalizationStaticReset`.

## module.json

- `optional` - named optional parts of the module and the files that belong to them.
- `config` - the config keys of the section `Localization`, each with a default `value` and a `comment`.
