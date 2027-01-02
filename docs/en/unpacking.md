[Home](../../README.md) · [简体中文](../zh-CN/unpacking.md)

# Unpack game archives

Use [pipewrench](installation.md) in PowerShell on Windows x64. No game profile is required. Start with the index, then check exactly what will be written. Replace `D:\Assets` and the sample names with your own paths.

## Find the index

| Archive | What to open |
| --- | --- |
| Valve VPK v1/v2 | A standalone `.vpk` or the `*_dir.vpk` index of a multi-part archive |
| Other VPKs | *Vampire: The Masquerade – Bloodlines* and *Titanfall* version 196610. Extraction from compressed volumes shipped with *Titanfall* remains unverified. |
| FPX | *Tactical Intervention* archives, with `*_fdr.fpx` for a split archive |
| GMA | *Garry's Mod* add-ons, including metadata reconstructed as `addon.json` |
| APK | *Fairy Tale Busters* game archives only. Android packages are unsupported. |

Keep `pak01_dir.vpk` beside `pak01_000.vpk`, `pak01_001.vpk` and the other numbered data volumes. A directory scan groups them as one archive. A numbered file with its own valid index can be a separate archive.

## Browse the paths

```powershell
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' --list
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' --list --json
```

The tree shows paths you can copy. JSON keeps index order and duplicates in `items[].entries[]`. Each entry has a `path` and a `kind` of `stored` or `generated`. Listing the index works even if a data volume is missing. Use `--list` on its own or with `--json`. It cannot take `-o`, `--include` or `--dry-run`.

## Extract a model and its companions

Suppose the index contains a Source model named `mug.mdl`, its vertex and mesh data, the material `materials/props/ceramic.vmt` and its textures under `materials/props/ceramic/`. Copy the paths from your index. Include any matching `.phy` and `.ani` files and other texture directories the model uses. If they live in another archive, repeat the selection there with the same output root.

**Existing files at matching output paths will be overwritten.** Choose a separate output directory. Preview the selection first.

```powershell
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' -o 'D:\Assets\content' `
    --include 'models/props/mug.mdl' `
    --include 'models/props/mug.vvd' `
    --include 'models/props/mug.dx90.vtx' `
    --include 'materials/props/ceramic.vmt' `
    --include 'materials/props/ceramic/' --dry-run --json
```

Check `dependencies` for required volumes, `plannedOutputs` for paths relative to `-o` and `plannedOverwrites` for replacements. A dry run checks selected data ranges and destinations without creating files. Decompression and actual writes can still fail. If the plan looks right, run the same selection without `--dry-run`.

```powershell
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' -o 'D:\Assets\content' `
    --include 'models/props/mug.mdl' `
    --include 'models/props/mug.vvd' `
    --include 'models/props/mug.dx90.vtx' `
    --include 'materials/props/ceramic.vmt' `
    --include 'materials/props/ceramic/'
```

Look for `D:\Assets\content\models\props\mug.mdl`, its companions, `D:\Assets\content\materials\props\ceramic.vmt` and the `ceramic` texture directory. Keep this layout for [decompilation](decompilation.md) or [previewing the model](pwmv.md).

### How selection works

- Repeat `--include` for exact files or whole subtrees. End directories with `/` or `\`. Matching ignores case and accepts either separator. Overlapping selections process each entry once.
- Use paths relative to the archive root. Wildcards, absolute paths and `..` are invalid. For a file named like an option, use `--include=--json` to select the literal name `--json`.
- Omit `--include` for full extraction. GMA generates `addon.json` on a full extraction or when that path is selected. A stored entry with the same path can overwrite it.

## Merge multiple archives

```powershell
pipewrench upack -i 'D:\Assets\packages' -o 'D:\Assets\merged' --dry-run
pipewrench upack -i 'D:\Assets\packages' -o 'D:\Assets\merged'
```

A directory input scans recursively. Review the first command before running the second. Archives are processed by relative input path, ignoring case, then entries in index order. All archives share one output tree. For example, `01-base\base.vpk` and `02-update\patch.vpk` can both supply `models/props/mug.mdl`. The last successful write wins. `package_overwrite` identifies a conflict between archives. To preserve both copies, extract each archive to a different directory.

| Diagnostic | What to do |
| --- | --- |
| `unmatched_include` | Some selections matched. Check the remaining paths against all readable indexes, including trailing slashes. |
| `no_matches` | No selection matched anywhere in the readable indexes. Nothing was extracted and the command exits with code 1. Correct the paths and retry. |
| `missing_volume` or `unreadable_volume` | Restore or unlock the named volume. Only volumes needed for selected entries are required. `affectedEntries` counts selected entries affected by this volume. |
| `partial` status | Some entries succeeded and others failed. Check the item diagnostics and keep already extracted files in mind before retrying. |

Use `pipewrench upack --help` for options and [automation](automation.md) for batch reports and exit codes.
