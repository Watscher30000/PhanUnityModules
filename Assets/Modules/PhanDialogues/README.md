# Phan Dialogues

Larger events and dialogues with option trees, extending PhanPrompts.

Module id: `PhanDialogues` - root namespace: `Phan.PhanDialogues`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanDialogues.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanDialogues.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanDialogues.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanDialogues-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanDialogues.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanDialogues.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanDialogues.Editor.Tests`)

Inside `namespace Phan.PhanDialogues.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
