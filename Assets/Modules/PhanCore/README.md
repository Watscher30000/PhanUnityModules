# Phan Core

Shared foundation for all modules: config, logging, events, services, deterministic random and versions.

Module id: `PhanCore` - root namespace: `Phan.PhanCore`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanCore.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanCore.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanCore.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanCore-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanCore.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanCore.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanCore.Editor.Tests`)

Inside `namespace Phan.PhanCore.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
