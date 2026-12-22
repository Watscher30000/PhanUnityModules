# Phan Core

Shared foundation for all modules: config, logging, events, services, deterministic random and versions.

Module id: `PhanCore` - root namespace: `Phan.PhanCore`

Needs Unity 6000.4 or newer and no other module or package.

| Topic | Types |
|---|---|
| [Startup and shutdown](#startup-and-shutdown) | `PhanConfigHub`, `PhanLogHub` |
| [Errors and exceptions](#errors-and-exceptions) | all |
| [Config](#config) | `PhanConfigHub`, `PhanINIParser`, `PhanINISection`, `PhanINIEntry` |
| [Logging](#logging) | `PhanLogHub`, `PhanLogLevel` |
| [Events](#events) | `PhanEventHub`, `IPhanEvent` |
| [Services](#services) | `PhanServiceHub`, `IPhanService` |
| [Random](#random) | `PhanRandom`, `PhanRandomHub`, `PhanRandomHash` |
| [Versions](#versions) | `PhanVersion` |
| [Unity integration](#unity-integration) | `PhanCoreStaticReset`, `PhanLogUnityBridge` |
| [module.json](#modulejson) | - |

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanCore.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanCore.Unity`).
- `Editor/` - reserved for editor-only code, empty for now.
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanCore-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanCore.Net.Tests`)

Namespaces are named like their assembly. All Core assemblies are left out of the build when
`PHAN_HUB_BUILD` is defined.

Every log text and fixed name is a public constant of the class that uses it: log texts end with `_LOG`,
for example `PhanConfigHub.TYPE_ERROR_LOG`.

Inside `namespace Phan.PhanCore.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.

## Startup and shutdown

```csharp
PhanConfigHub.Load(static_root_path, dynamic_root_path);
PhanLogHub.BootUp();

// ... game runs ...

PhanConfigHub.Save();
PhanLogHub.ShutDown();
```

Load the config first, because `PhanLogHub.BootUp` reads its settings from it. Everything logged before
`BootUp` is queued and published once the log has booted. Events, services and random need no startup.

After `BootUp`, every log line is in the file at once, so no lines are lost when the app quits or crashes.
Lines that are still queued before `BootUp` are lost.
`PhanLogHub.ShutDown()` only closes the file; without it the file stays open until the app ends.

Core is not thread-safe: call it from the main thread only.

## Errors and exceptions

Core throws only when it can not work at all or when the calling code is wrong. Data, disk and foreign
code never stop the game.

| Case | Reaction |
|---|---|
| Missing or bad data, such as a config value, a service or a version text | Logged, a default is returned |
| An event or log handler throws | Logged, the other event handlers still run |
| `user.ini` can not be read or written, or the log file can not be written | Logged as an error, Core keeps running |
| The shipped config can not be read, or `Save` is called before `Load` | Throws |
| A config section, key or root path is `null` | Throws `ArgumentNullException` |

Other `null` arguments, such as a list for `PhanRandom`, are not checked and fail with the normal C#
exception unless a function says otherwise.

## Config

Static, read-only config files ship with the game, and one user file holds the player's changes.

| Location | Content |
|---|---|
| `<static root>/config/**/*.ini` | Shipped config, loaded in ordinal order of the paths written with `/`, the same on every system. A later file overrides the same key. |
| `<dynamic root>/user.ini` | User values. They override shipped values and are the only values `Save` writes. |

The static root must be a normal folder. On Android and WebGL Unity's `StreamingAssets` is not one, so copy
the shipped config to a normal folder first and use that as the static root.

```ini
[Logging]
# 0 = DEBUG, 1 = INFO, 2 = WARNING, 3 = ERROR, 4 = FATAL
Level=1
Folder=Log
```

Sections and keys are case-insensitive. Lines starting with `#` are comments. A value runs from the
first `=` to the end of the line, and keys and values are trimmed.

A repeated section is merged and the last value of a repeated key wins. Invalid sections and lines are
skipped with an error, entries outside a section and empty values log a warning. Entries below an invalid
section are skipped with it.

### PhanConfigHub

| Function | Purpose |
|---|---|
| `Load(static_root_path, dynamic_root_path)` | Clears and loads all shipped files and the user file. Throws if `<static root>/config` is missing. If `user.ini` can not be read, an error is logged and the shipped values are used; the next `Save` then writes a file without the unread values. |
| `Save()` | Writes the user values to `user.ini`, with comments that show where each value came from. Entries without a value are not written. Rewrites the whole file, so hand-written comments in it are lost. Writes to `user.ini.tmp` first and then replaces `user.ini`, so a failed save keeps the old file. Creates the dynamic root folder if needed. Returns `false` and logs an error if the file can not be written. Throws `InvalidOperationException` if `Load` has not set a dynamic root. |
| `GetString` / `GetInt` / `GetFloat` / `GetBool` `(section, key)` | Returns the value. Logs an error and returns the default if it is missing or can not be converted. |
| `TryGetString` / `TryGetInt` / `TryGetFloat` / `TryGetBool` `(section, key, out value)` | Returns `false` silently if the value is missing. Still logs an error if it can not be converted. |
| `GetStaticPath` / `GetDynamicPath` `(section, key)` and their `TryGet` versions | Combines the value with the static or dynamic root. An empty value gives the root itself. Without that root the result is `null`. A value that is not a valid path logs an error and also gives `null`. |
| `SetString` / `SetInt` / `SetFloat` / `SetBool` `(section, key, value)` | Stores a user value until `Save` writes it. Creates unknown sections and keys. Shipped values are never changed. |
| `Reset(section, key)` | Removes the user value, so the shipped value applies again. |
| `Clear()` / `ClearStatic()` / `ClearDynamic()` | Drops all, the shipped or the user values from memory. Files and the root paths stay as they are, so `Save` after `Clear` writes an empty `user.ini`. |
| `StaticRoot` / `DynamicRoot` | The root paths of the last `Load`, `null` before it. |
| `MaskHomePath(text)` | Replaces the user's home folder in a text with `~`. Log lines are masked automatically; use it for other texts that may contain paths. Works without `Load`. |

Numbers are read and written with the invariant culture. Bools accept `true/yes/on/1` and `false/no/off/0`
in any case (`BoolPositiveStringValueArray`, `BoolNegativeStringValueArray`) and are written as
`true` and `false`.

`Set` does not check its texts. These can not be read back from `user.ini`: empty names, a section name
with `]`, a key with `=` or starting with `#` or `[`, and names or values with line breaks. Spaces at the
start or end of a name or value are lost after saving and loading.

### PhanINIParser, PhanINISection, PhanINIEntry

The INI layer under `PhanConfigHub`. It also works on its own for other INI texts.

| `PhanINIParser` | Purpose |
|---|---|
| `Read(reader, file_name)` | Turns text into sections by upper-case name. `file_name` is only stored as the origin. |
| `Write(sections, builder, with_origin)` | Turns sections into text. Leaves out empty entries and sections without any value. `with_origin` adds the location comments. |
| `ExtractStringBetweenCharacters(input, start, end)` | Text between the first `start` and the next `end`, or an empty text. |
| `FILE_EXTENSION`, `COMMENT_IDENTIFIER`, ... | The file extension and the characters of the format. |

| `PhanINISection` | Purpose |
|---|---|
| `Key` / `SetKey(key)` | Section name, stored in upper case. |
| `EntryDict` / `IsEmpty` | The entries by lower-case key, and whether there are none. |
| `GetEntry(key)` / `ContainsEntry(key)` | Returns the entry or `null`, or whether it exists. |
| `SetEntry(entry)` / `DeleteEntry(key)` | Adds or replaces an entry, or removes it. |
| `OriginFileName`, `OriginLineNumber` | Where the section was first defined. |
| `FileName`, `LineNumber` | Where it was last defined. All four locations have a `Set` method. |

A `PhanINIEntry` is a struct with `Key` (lower case), `Value`, `FileName` and `LineNumber`. The location
is where the value was last defined; for a user value it is the shipped entry it overrides. It is empty
for values that were created at runtime.

## Logging

### PhanLogHub

| Function | Purpose |
|---|---|
| `Debug` / `Info` / `Warning` / `Error` / `Fatal` `(message, [type], params)` | Logs a line. `message` is a `string.Format` text when parameters are given, formatted with the invariant culture. |
| `Error` / `Fatal` `(exception, message, [type], params)` | Logs a line followed by the exception and its stack trace. |
| `DebugAt` / `InfoAt` / `WarningAt` / `ErrorAt` / `FatalAt` `(message, [type], file_name_path, line_number, params)` | Logs a line with its source location. |
| `Log` / `LogAt` `(level, ...)` | The same with the level as a parameter. |
| `BootUp()` | Reads `Logging/Level`, `Logging/Folder` and `Logging/FileCount`, opens the log file, deletes the oldest log files and publishes the queued lines that reach the level. An unknown level keeps the current one and logs a warning. Does nothing if already booted. |
| `ShutDown()` | Closes the log file. New lines are queued again until the next `BootUp`. |
| `Clear()` | Drops queued lines and sets the level back to `INFO`. |
| `LogEvent` | Raised with the level and the finished line for every published line. Takes one handler: adding another one replaces it and logs a warning, and only the current handler can be removed. |
| `LevelFilter`, `ValidateLevel(level)`, `IsBooted` | The minimum level (`INFO` by default), whether a level reaches it, and the boot state. |
| `LevelNameArray` | The level names in order. |

A line has the form `<time> [<LEVEL>] <Type>: <text> (<file>:<line>)`, for example
`2026-12-20 10:04:34.704 [WARNING] PhanServiceHub: Service(ISaveService) is already registered: Replacing it`.
The type and the location are left out when they are not given, and an exception follows on the next line.

The user's home folder is written as `~` in every line, including exception texts and paths. A format
text that does not match its parameters is logged as `<message> [Format error, parameters: <values>]`.
A `LogEvent` handler that throws is reported in the log file. If the log folder can not be opened or the
log file can not be written, an error is logged and Core keeps logging without a file.

| Config key | `module.json` value | Without the key | Meaning |
|---|---|---|---|
| `Logging/Level` | `1` | `INFO` | Minimum level as a number, see `PhanLogLevel` |
| `Logging/Folder` | `Log` | No log file | Log folder relative to the dynamic root. An empty value writes into the dynamic root itself. |
| `Logging/FileCount` | `10` | All files are kept | Number of log files to keep, including the new one. `0` or less keeps all. Only files named by the log timestamp are deleted. A file that can not be deleted logs a warning. |

Each `BootUp` with a folder creates a new file named `yyyy-MM-dd_HH-mm-ss.log`.

### PhanLogLevel

`DEBUG = 0`, `INFO = 1`, `WARNING = 2`, `ERROR = 3`, `FATAL = 4`.

## Events

Type-safe global events. An event is any type that implements the empty `IPhanEvent` interface.

```csharp
public struct PlayerDied : IPhanEvent { public int PlayerId; }

PhanEventHub.Subscribe<PlayerDied>(OnPlayerDied);
PhanEventHub.Broadcast(new PlayerDied { PlayerId = 1 });
PhanEventHub.Unsubscribe<PlayerDied>(OnPlayerDied);
```

### PhanEventHub

| Function | Purpose |
|---|---|
| `Subscribe<T>(handler)` | Adds a handler. Subscribing the same handler again keeps one and moves it to the end. |
| `Unsubscribe<T>(handler)` | Removes a handler. |
| `Broadcast<T>(phan_event)` | Calls every handler of `T` immediately, in the order they subscribed. A handler that throws is logged, the others still run. |
| `Clear<T>()` / `Clear()` | Removes the handlers of one event type or of all types. |

Every event type has its own channel with a cached handler array, so `Broadcast` does not allocate.
A handler removed during a broadcast still runs in that broadcast and is gone from the next one.

## Services

One global place to register and find services, instead of many static or singleton classes.
A service is any class that implements the empty `IPhanService` interface and works on its own.

```csharp
public interface ISaveService : IPhanService { void Save(); }

PhanServiceHub.Register<ISaveService>(new FileSaveService());
PhanServiceHub.Get<ISaveService>().Save();
```

### PhanServiceHub

| Function | Purpose |
|---|---|
| `Register<T>(service)` | Stores the service under `T`. Replacing a registered service logs a warning, `null` is ignored with a warning. |
| `Unregister<T>()` | Removes the service. Use `Unregister` then `Register` for a clean swap. |
| `Get<T>()` | Returns the service. Logs an error and returns `null` if none is registered. |
| `TryGet<T>(out service)` | Returns `false` silently if none is registered. |
| `Clear<T>()` / `Clear()` | Removes one service, like `Unregister<T>()`, or all of them. |

The key is `T`, not the class of the object: a service registered as `ISaveService` is not found
with `Get<FileSaveService>()`.

## Random

Deterministic random numbers based on SplitMix64. The same seed always gives the same sequence on
every platform.

### PhanRandom

An instance with its own state that a module or project can hold and save.

| Function | Purpose |
|---|---|
| `new PhanRandom(ulong seed)` / `new PhanRandom(string seed)` | Creates an instance. A text seed is hashed. |
| `State` | The current state. Store it and set it back to continue the same sequence. |
| `NextULong()` / `NextUInt()` | Raw random numbers. |
| `NextInt(min, max)` | Number between `min` and `max`, both inclusive. Swaps them if `min > max`. |
| `NextFloat()` / `NextFloat(min, max)` | Number between 0 and 1, or between `min` and `max`, both inclusive. |
| `NextBool()` / `Chance(probability)` | Coin flip, or `true` with the given probability from 0 to 1. |
| `PickObject(list)` / `PickValue(list)` | Random item of a list of classes or of values such as `int` and structs. Returns `null` if the list is empty. |
| `Shuffle(list)` | Shuffles the list in place. |
| `Fork()` | New independent instance seeded from this one. |

### PhanRandomHub

The global master instance.

| Function | Purpose |
|---|---|
| `Master` | The master `PhanRandom`. It is always the same instance, re-seeding only changes its state. |
| `Seed` | The last seed that was set. |
| `SetSeed(ulong seed)` / `SetSeed(string seed)` | Re-seeds the master. |
| `Reset()` | Re-seeds the master with the current timestamp. This is also the default seed. |
| `CreateInstance()` | Forks a new instance from the master. |

### PhanRandomHash

Stateless hashes for values that must always be the same for the same input, such as world coordinates.

| Function | Purpose |
|---|---|
| `Hash(text)` | Hash of a text (FNV-1a, then mixed). |
| `Hash(seed, x)` / `Hash(seed, x, y)` / `Hash(seed, x, y, z)` | Hash of a seed and coordinates. The order of the coordinates matters. |
| `HashFloat(seed, x, ...)` | The same as a number between 0 and 1. |
| `Mix(value)` / `ToFloat(value)` | The SplitMix64 mixer and the conversion to a number between 0 and 1. |

## Versions

### PhanVersion

A `Major.Minor.Patch` version as an immutable struct. It can be compared and used as a dictionary key.

| Function | Purpose |
|---|---|
| `new PhanVersion(major, minor, patch)` | Creates a version from three `uint` values. |
| `Parse(text)` | Reads a version. Logs an error and returns `Zero` for invalid text. |
| `TryParse(text, out version)` | Returns `false` silently for invalid text. |
| `CompareTo`, `Equals`, `== != < > <= >=` | Compares `Major`, then `Minor`, then `Patch`. |
| `IsCompatible(required)` | `true` if `Major` is the same and this version is at least `required`. |
| `ToString()` | Always three parts, e.g. `6000.4.0`. |
| `Zero` | `0.0.0` |

Parsing only considers the first three version values; anything after them is ignored. Shorthands are
filled with zeros: `6000` is `6000.0.0`, `6000.4` is `6000.4.0`, and `1.2.3.4.5` and `1.2.3.beta` are
`1.2.3`. Whitespace around the numbers is allowed. Signs, letters and empty parts in the first three
values are not.

## Unity integration

Every Unity script is optional and listed under `optional` in `module.json`. The pure C# part works
without them, so each file can be deleted on its own.

### PhanCoreStaticReset (optional)

Editor only. Runs before every play session and resets the static state of all Core hubs: events,
services, random seed, config and logging. Without it, entering Play Mode without a domain reload keeps
the state of the last session. The `LogEvent` handler is kept; it removes itself. Listed as
`CoreStaticReset`.

Every module with static state should have its own `Phan<Module>StaticReset`.

### PhanLogUnityBridge (optional)

A MonoBehaviour that forwards every log line to the Unity console: warnings as `Debug.LogWarning`,
errors and fatals as `Debug.LogError`, the rest as `Debug.Log`. Add it to a GameObject; it forwards the
lines published while it is enabled. It is the one handler of `LogEvent`, so override `OnLog` to change the
output or to send the lines to more places.
Listed as `LogUnityBridge`.

## module.json

- `optional` - named optional parts of the module and the files that belong to them.
- `config` - the config sections and keys Core needs, each with a default `value` and an optional
  `comment` that is written above the key in the config file. Core needs `Logging/Level`,
  `Logging/Folder` and `Logging/FileCount`.
