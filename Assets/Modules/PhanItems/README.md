# Phan Items

Abstract resource and item handling with inventories. Crafting and trading build on it as separate modules.

Module id: `PhanItems` - root namespace: `Phan.PhanItems`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanItems.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanItems.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanItems.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanItems-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanItems.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanItems.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanItems.Editor.Tests`)

Inside `namespace Phan.PhanItems.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
