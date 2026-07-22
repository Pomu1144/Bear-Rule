# Oriental Chinese Buildings

Three small oriental Chinese buildings were generated with Higgsfield
(hyper-realistic reference image → textured PBR 3D mesh) and added to the game:

| Model | File | Description |
|-------|------|-------------|
| Pagoda | `StreamingAssets/ChineseBuildings/pagoda.glb` | Three-tier pagoda tower, red columns, curved tiled roofs |
| Courtyard house | `StreamingAssets/ChineseBuildings/house.glb` | Single-story house, upturned eaves, lattice windows |
| Paifang gate | `StreamingAssets/ChineseBuildings/gate.glb` | Ornate three-portal archway on carved stone bases |

Each `.glb` is a single-mesh model with base color, metallic/roughness, normal
and ambient-occlusion maps.

## How it works
* The GLBs live in `Assets/StreamingAssets` and are loaded at run time by the
  [glTFast](https://github.com/atteneder/glTFast) package
  (`com.unity.cloud.gltfast`, added to `Packages/manifest.json`).
* `ChineseBuildingsSpawner.cs` (on the **ChineseBuildings** GameObject in
  `OutdoorsScene`) loads each model, normalises it to a sensible height, rests it
  on the ground and lays out a simple ground plane.

## To see it in the Editor
1. Open the project in Unity **6000.5.3f1** (Package Manager restores glTFast on
   first open — accept if prompted).
2. Open `Assets/OutdoorsScene.unity`.
3. Press **Play** — the pagoda, house and gate load in front of the camera.

Positions, rotations and target heights are editable on the
`ChineseBuildings` GameObject's **Chinese Buildings Spawner** component.
