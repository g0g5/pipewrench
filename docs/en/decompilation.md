[Home](../../README.md) · [简体中文](../zh-CN/decompilation.md)

# Decompile MDL models

Use [pipewrench](installation.md) in PowerShell on Windows x64. No game profile is required. Start with the main `.mdl` and its companion files. The output can include a QC compile script, SMD meshes, animations and textures, depending on the data in the model.

## Check the MDL version

| MDL version | Decompilation coverage |
| --- | --- |
| 10 (GoldSrc) | Verified examples with embedded and external textures, including a separate sequence group |
| 48 | Verified example with animation only |
| 49 | Verified mesh example with multiple levels of detail (LODs) |
| 6, 27–32, 35–37, 44–47, 52–56, 58–59, 2531 | Recognized by the reader. Complete decompilation remains unverified. |

Use `--dry-run --json` below to check `items[].version` and diagnostics for your file. Recognizing the version does not guarantee complete output. A bad or short IDST header gives `invalid_mdl_header`. An unsupported version such as 57 gives `unsupported_mdl_version`.

[The viewer](pwmv.md) accepts GoldSrc v10 and Source v44–49 with a renderable mesh. Its v49 support is preview only. An animation-only file can decompile successfully even though it cannot open as the main model in the viewer.

## Keep the right files together

- **GoldSrc v10** — Keep external textures such as `guardT.mdl` and sequence groups such as `guard01.mdl` and `guard02.mdl` beside `guard.mdl` if referenced. Missing required companions fail that model. A batch groups companions with their main model by inspecting headers.
- **Source** — Keep matching vertex data (`.vvd`), mesh indices and LODs (`.vtx` variants), physics (`.phy`) and external animation (`.ani`) alongside the MDL as applicable. Use files from the same build. For v49 meshes, the decompiler tries `.dx11.vtx`, `.dx90.vtx`, `.dx80.vtx`, `.sw.vtx` and `.vtx` in order and selects the first matching checksum. Extract external `.vmt` and `.vtf` files separately with `upack`.

## From archive to a single model

Skip extraction if you already have the files. Replace `D:\Assets` and the archive paths. This example assumes `models/props/` contains the model and all its companions. See [unpacking](unpacking.md) to select individual files and materials.

**Both commands overwrite existing files at matching output paths.** Use separate directories for the archive, extracted content and source files. Run each preview and review it before proceeding.

```powershell
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' --list
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' -o 'D:\Assets\content' --include 'models/props/' --dry-run
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' -o 'D:\Assets\content' --include 'models/props/'
```

Pass the main file to `-i`. Check `dependencies`, `plannedOutputs` and `plannedOverwrites` in each item. A dry run creates no files. The final write can still fail, for example if a destination is locked.

```powershell
pipewrench decompile -i 'D:\Assets\content\models\props\mug.mdl' -o 'D:\Assets\single' --dry-run --json
pipewrench decompile -i 'D:\Assets\content\models\props\mug.mdl' -o 'D:\Assets\single'
```

Open `D:\Assets\single\mug.qc` to find the actual mesh and animation names. A mesh can have a different name from the model. For example, a model with a `cup` mesh and an `idle` animation might produce the following files.

```text
D:\Assets\single\
  mug.qc
  cup.smd
  cup_lod1.smd
  mug_anims\idle.smd
```

Other possible products include physics SMDs, vertex animation (`.vta`), procedural bones (`.vrd`) and BMP textures from texture data in MDL files.

## Process a directory and resolve conflicts

```powershell
pipewrench decompile -i 'D:\Assets\content\models' -o 'D:\Assets\source' --dry-run
pipewrench decompile -i 'D:\Assets\content\models' -o 'D:\Assets\source' --json
```

A directory scan is recursive and preserves subdirectories relative to `-i`. Here the QC goes to `D:\Assets\source\props\mug.qc` and animations go under `props\mug_anims\`. Models in the same folder share an output folder.

- `model_output_conflict` — The first model in relative path order keeps the file. If two models both produce `props\body.smd`, even with different capitalization, the later model is skipped in full and marked `failed`. Check `previousInput` and rerun the skipped model alone with a different `-o`.
- `invalid_vtx` or `invalid_mdl_dependency` — Restore the named companion. A Source model may still produce a QC with `partial` status when mesh or animation data is unavailable. Check the SMD files referenced by the QC before compiling.
- `output_error` — Check permissions, file locks and destination paths. Files already written can remain. Processing continues with later models.

Use `pipewrench decompile --help` for options, [automation](automation.md) to check batch results and [game tools](game-tools.md) to run StudioMDL.
