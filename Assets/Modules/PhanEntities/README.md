# Phan Entities

Entity and data handling: entity classes, a runtime database and read/write operations for entities and data.

Module id: `PhanEntities` - root namespace: `Phan.PhanEntities`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanEntities.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanEntities.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanEntities.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanEntities-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanEntities.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanEntities.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanEntities.Editor.Tests`)

Inside `namespace Phan.PhanEntities.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
