# Phan Achievements

In-game achievements.

Module id: `PhanAchievements` - root namespace: `Phan.PhanAchievements`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanAchievements.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanAchievements.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanAchievements.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanAchievements-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanAchievements.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanAchievements.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanAchievements.Editor.Tests`)

Inside `namespace Phan.PhanAchievements.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
