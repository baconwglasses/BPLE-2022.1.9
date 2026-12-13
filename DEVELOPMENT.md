# Development Guide

## Requirements

- Unity **2021.3.45f2** with the build support modules needed by your target platform.
- Git and Git LFS support for large binary assets.
- HybridCLR setup is only needed for IL2CPP builds. Run `BPLE > HybridCLR > Setup` once.

## Project layout

- `Assets/Assembly-CSharp` is intentionally absent; Unity compiles runtime scripts from `Assets/Scripts/Assembly-CSharp`.
- `Assets/Scripts/Assembly-CSharp/Innovation` contains project-specific runtime and modding APIs.
- `Assets/Scripts/Assembly-CSharp/{Audio,CakeRace,Challenges,Core,Gameplay,Levels,Parts,Progression,Rendering,Services,UI,Utilities}` groups the decompiled game scripts by subsystem. All remain in Unity's default `Assembly-CSharp` assembly; folders are organizational only.
- `Assets/Scripts/Assembly-CSharp/PlayFab`, `Spine`, `TMPro`, `Ionic`, and `SharpJson` are vendor or third-party code. Keep upstream changes isolated where possible.
- `Assets/assetbundles` contains source data for generated asset bundles.
- `Assets/StreamingAssets` is generated and must not be committed.
- `Assets/Editor` contains project maintenance and build automation.
- `BuildTools` contains release publishing helpers.
- `ProjectSettings` is Unity-owned configuration; review `.asset` changes carefully.

## Working with Unity

Open the repository root in the supported Unity version. Do not copy projects or assets between Unity versions during normal development.

Before a pull request:

1. Use `BPLE > Project Health > Validate Project`.
2. Open the affected scenes and run the relevant gameplay flow.
3. Build asset bundles and the target player with the existing `BPLE > Bundle` and `BPLE > Build` menu items.
4. Use `BPLE > Find GUID Mismatch` after moving, deleting, or renaming assets.

The validator can also run from the Unity command line:

```text
Unity -batchmode -quit -projectPath /path/to/BPLE-2022.1.9 -executeMethod ProjectValidation.ValidateFromCommandLine
```

## Asset conventions

- Preserve Unity `.meta` files for every committed asset.
- Keep each `.meta` file beside its asset when moving it; its GUID is the stable identity used by scenes and prefabs.
- Never rename or move assets with an external file manager. Use Unity's Asset Browser or update GUID references deliberately.
- Keep generated output under Unity-generated directories and leave it out of commits.
- Review binary and prefab changes in Unity when text diffs are not sufficient.

## Build conventions

- Run `BPLE > Bundle > Clear` before a clean bundle build.
- Use `BPLE > Build > Clear` before replacing a platform's complete output.
- HybridCLR staging is cleaned automatically after builds, but `BPLE > HybridCLR > Clear` can be used for a stale staging directory.

## Future code organization

This repository currently has many decompiled classes in the default Assembly-CSharp assembly. Prefer new project code in a dedicated namespace and consider assembly definitions only after defining stable runtime boundaries for vendor code, editor code, and game-specific code.
