# Phan Template

Empty module template. Copy and rename to start a new module.

## Creating a new module from this template

1. Copy this folder **without its `.meta` files** (or duplicate it inside the Unity Editor with Ctrl+D)
   so Unity assigns new GUIDs.
2. Rename the folder to the new module name: `Phan` prefix, PascalCase, no hyphens (e.g. `PhanQuests`).
3. Replace `PhanTemplate` with the new module name in every asmdef file name and in each asmdef's
   `name`, `rootNamespace` and `references`.
4. In `module.json`, set `id`, `displayName`, `description` and `version`, and remove `isTemplate`.
5. Reset `CHANGELOG.md` and this README.

## module.json

- `optional` - named optional parts of the module and the files that belong to them:
  `"LogUnityBridge": ["DotUnity/Scripts/Logging/PhanLogUnityBridge.cs"]`
- `config` - the config sections and keys the module needs, with a default value and an optional comment
  that is written above the key in the config file:
  `"Logging": { "Level": { "value": "1", "comment": "0 = DEBUG, 1 = INFO" } }`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanTemplate.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanTemplate.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanTemplate.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanTemplate-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanTemplate.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanTemplate.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanTemplate.Editor.Tests`)

Inside `namespace Phan.PhanTemplate.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
