# Phan Prompts

Events that can fire at any point during gameplay and offer options.

Module id: `PhanPrompts` - root namespace: `Phan.PhanPrompts`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanPrompts.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanPrompts.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanPrompts.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanPrompts-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanPrompts.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanPrompts.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanPrompts.Editor.Tests`)

Inside `namespace Phan.PhanPrompts.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
