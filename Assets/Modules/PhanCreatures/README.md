# Phan Creatures

Extensible characters, NPCs and creatures with templates, restrictions and conditions (species, variants).

Module id: `PhanCreatures` - root namespace: `Phan.PhanCreatures`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanCreatures.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanCreatures.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanCreatures.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanCreatures-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanCreatures.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanCreatures.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanCreatures.Editor.Tests`)

Inside `namespace Phan.PhanCreatures.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
