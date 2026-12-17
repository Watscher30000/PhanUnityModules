# Phan Localization

Localization of static text and dynamic text such as player-created content.

Module id: `PhanLocalization` - root namespace: `Phan.PhanLocalization`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanLocalization.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanLocalization.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanLocalization.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanLocalization-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanLocalization.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanLocalization.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanLocalization.Editor.Tests`)

Inside `namespace Phan.PhanLocalization.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
