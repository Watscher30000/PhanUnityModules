# Phan Quests

Quests and missions.

Module id: `PhanQuests` - root namespace: `Phan.PhanQuests`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanQuests.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanQuests.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanQuests.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanQuests-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanQuests.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanQuests.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanQuests.Editor.Tests`)

Inside `namespace Phan.PhanQuests.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
