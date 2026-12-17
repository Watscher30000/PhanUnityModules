# Phan Tile Maps

Tile-based 2D maps with square and hexagon tiles, for large chunked maps (world maps) and smaller multi-level maps (buildings with floors).

Module id: `PhanTileMaps` - root namespace: `Phan.PhanTileMaps`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanTileMaps.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanTileMaps.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanTileMaps.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanTileMaps-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanTileMaps.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanTileMaps.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanTileMaps.Editor.Tests`)

Inside `namespace Phan.PhanTileMaps.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
