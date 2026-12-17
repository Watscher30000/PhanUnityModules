# Phan Campaigns

Game sessions, campaigns and save files.

Module id: `PhanCampaigns` - root namespace: `Phan.PhanCampaigns`

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanCampaigns.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration: MonoBehaviours, ScriptableObjects, prefabs, materials, textures,
  audio and data assets (assembly `Phan.PhanCampaigns.Unity`).
- `Editor/` - editor-only code (assembly `Phan.PhanCampaigns.Editor`).
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanCampaigns-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanCampaigns.Net.Tests`)
  - `Tests/DotUnity` - play mode tests for the Unity part (`Phan.PhanCampaigns.Unity.Tests`)
  - `Tests/Editor` - editor tests (`Phan.PhanCampaigns.Editor.Tests`)

Inside `namespace Phan.PhanCampaigns.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
