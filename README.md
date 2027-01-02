# Pipewrench

English · [简体中文](README_zhcn.md)

Pipewrench is a command-line alternative to [Crowbar](https://github.com/ZeqMacaw/Crowbar) for Source and GoldSrc games on **Windows x64**. Use it to launch development tools with per-game settings, unpack game archives, and decompile models.

## Build and install

Install the **.NET 11 SDK** and open PowerShell in the repository root. Choose one of the following options.

### Build and test both tools

Run these commands from the repository root. The solution builds both tools and the test suite. Packing writes both tool packages to `artifacts\tools`. To build Pipewrench alone, run `dotnet build src/Pipewrench.Cli -c Release`.

```powershell
dotnet build -c Release
dotnet test -c Release
dotnet pack -c Release
dotnet run --project src/Pipewrench.Cli -- --help
dotnet run --project src/Pwmv.Cli -- --help
```

Run either suite independently or check incremental shader compilation with PowerShell 7.3 or later.

```powershell
dotnet test tests/Pipewrench.Tests -c Release
dotnet test tests/Pwmv.Tests -c Release
pwsh -NoProfile -File ./scripts/Test-ShaderIncremental.ps1
```

The distribution tests require MSVC and the Windows SDK. Run `pwsh -NoProfile -File ./scripts/Test-Release.ps1 -OutputDirectory <new-directory>` with a fresh path outside the checkout. To compare two runs from the same commit and SDK, use `./scripts/Compare-Releases.ps1 -First <first-directory> -Second <second-directory>` in PowerShell.

### Install as a .NET global tool

For use on your development machine, run:

```powershell
dotnet pack src/Pipewrench.Cli -c Release
dotnet tool install --global pipewrench --source .\artifacts\tools
```

Run `pipewrench` from any directory to see the available commands. To reinstall the same version, first run `dotnet tool uninstall --global pipewrench`.

### Build a standalone executable

Choose this option to run Pipewrench on a PC without .NET. The build requires the **Desktop development with C++** workload in Visual Studio and the Windows SDK.

```powershell
dotnet publish src/Pipewrench.Cli -c Release -r win-x64 -p:PublishAot=true
```

Copy `dist\pipewrench.exe` to a directory on your `PATH`.

### Deploy to a PC with the .NET 11 runtime

```powershell
dotnet publish src/Pipewrench.Cli -c Release -r win-x64 --self-contained false -o .\artifacts\publish
```

Copy the entire `artifacts\publish\` directory to the target PC and add that directory to its `PATH`.

## Preview models with pwmv

[pwmv](src/Pwmv.Cli/README.md) is a separate command-line viewer for Windows x64. It renders PNGs with Direct3D 11 and keeps a model open between commands. Shaders are embedded. Rendering needs no Source SDK or game DLLs.

Build both distributions with PowerShell 7 and the .NET 11 SDK. Use a new output directory each time. For an offline build with a populated local NuGet cache, append `-RestoreSource "$HOME\.nuget\packages"` to the publish command.

```powershell
pwsh -NoProfile -File .\scripts\Publish.ps1 -OutputDirectory .\artifacts\viewer
dotnet tool install pwmv --tool-path .\artifacts\tools-local --source .\artifacts\viewer --version 1.0.0
.\artifacts\tools-local\pwmv.exe --help
```

The tool installs from `pwmv.1.0.0.nupkg`. To run without .NET installed, copy the entire `pwmv-win-x64` directory or extract `pwmv-win-x64.zip` and run `pwmv.exe`. The `build` directory contains intermediate files.

Use a local GoldSrc v10 model directly. For Source v44–49, supply a Pipewrench profile and keep models under `models/` with their companions. See the [PowerShell walkthrough](src/Pwmv.Cli/README.md) for a complete session and the [CLI reference](docs/design/pwmv-cli-design.md) (Chinese) for camera, animation and contact sheet commands.

**v49 is preview only.** `state` and image results include `unverified_format`. Other versions outside v10 and v44–49 return `unsupported_mdl_version` for a complete IDST header. This limit applies only to `pwmv`.

### Viewer compatibility checks

On Windows x64, the viewer opened 55 local models spanning all seven supported MDL versions, including samples from Half-Life, Half-Life 2 and its episodes, Garry's Mod and Entropy : Zero 2. Each session returned model details, wrote PNGs, reset and closed. For 53 models the first image showed foreground pixels. The single-sided stained glass window was visible from the back (`--view back`), and the additive `blackout` mesh was visible in wireframe (`--mode wireframe`). Three GoldSrc samples showed a one-level difference in some color channels after reset.

These checks used isolated content directories. Some materials fell back or reported incomplete shading, and one model reported an incomplete pose. Check the warnings before comparing images. Visual parity with official viewers is unconfirmed for these samples. See the [rendering targets and comparison method](docs/design/pwmv-implementation-design.md) (Chinese).

## Command help

Use `-h` or `--help` to see the available commands, or add either flag after a command or action to see its arguments and options.

```powershell
pipewrench --help
pipewrench upack -h
pipewrench help upack          # Same as pipewrench upack -h
pipewrench tool add --help
```

Help prints plain text and exits with code 0 without running the command, even with `--json`. In `pipewrench run hammer -- --help`, the `--help` flag goes to Hammer.

## Install the agent skill

Run `pipewrench install-skill` in your project to give an agent instructions for managing profiles, running tools, unpacking assets and decompiling models. To use the skill across projects, add `--global`. Pass the agent name without the leading dot.

```powershell
pipewrench install-skill                         # .\.agents\skills\pipewrench\SKILL.md
pipewrench install-skill --agent codex           # .\.codex\skills\pipewrench\SKILL.md
pipewrench install-skill --global                # ~\.agents\skills\pipewrench\SKILL.md
pipewrench install-skill --global --agent codex  # ~\.codex\skills\pipewrench\SKILL.md
```

Rerun the same command after upgrading Pipewrench to replace `SKILL.md` with the bundled version.

## Current support

| Feature | Scope |
| --- | --- |
| Game profiles | 94 built-in templates for Steam games, plus custom profiles for manually installed games and mods. Available tools depend on your local installation. |
| VPK archives | Valve VPK v1/v2 (single or multi-part), *Vampire: The Masquerade – Bloodlines*, and *Titanfall* VPK 196610. Extraction from compressed volumes shipped with Titanfall is unverified. |
| Other archives | FPX (Tactical Intervention), GMA (Garry's Mod), and APK (Fairy Tale Busters only). |
| Model decompilation | Verified examples include GoldSrc MDL 10 with embedded or external textures, animation-only MDL 48, and MDL 49 meshes with multiple levels of detail. |

`pipewrench decompile` also recognizes MDL versions 6, 27–32, 35–37, 44–47, 52–56, 58–59, and 2531, but complete decompilation is unverified for these versions.

## Launch tools for a game

Scan your Steam libraries to create game profiles:

```powershell
pipewrench profile scan
pipewrench profile list
```

Use ↑/↓ to move, Space to toggle a game, Enter to apply, or Esc to cancel. For a manually installed game or mod, run `pipewrench profile create`.

This example uses Team Fortress 2 (`tf2`). For another game, substitute its profile ID from the list. If Hammer is marked `Ready`, use `--dry-run` to preview its launch settings, then omit the flag to start it:

```powershell
pipewrench tool list -p tf2
pipewrench run hammer -p tf2 --dry-run
pipewrench run hammer -p tf2
```

Arguments after `--` go directly to the tool. For example, to compile a model with StudioMDL:

```powershell
pipewrench run studiomdl -p tf2 -- 'D:\Models\example.qc'
```

Pipewrench saves profiles in `~/.config/pipewrench/profiles.toml`. See [Managing game tools](docs/design/game-tool-management.md) (Chinese) for custom tools, profile updates, and JSON import and export.

## Unpack assets and decompile models

Both commands work without a game profile. Pass a file or a directory to `-i`. Pipewrench scans directories recursively. To find a model and its materials, browse the archive and copy the paths into a preview.

```powershell
pipewrench upack -i '.\packages\pak01_dir.vpk' --list
pipewrench upack -i '.\packages\pak01_dir.vpk' --list --json
pipewrench upack -i '.\packages\pak01_dir.vpk' -o '.\assets' --include 'models/props/chair.mdl' --include 'materials/props/chair/' --dry-run --json
```

`--list` shows a tree. Add `--json` to read `path` and `kind` from each archive's `items[].entries`. Listing `pak01_dir.vpk` reads only the index and needs no output directory. You can see paths even when a data volume is missing. `--dry-run` checks the destination and the volumes needed for the selection. Inspect `plannedOutputs` and `plannedOverwrites`, then omit `--dry-run` to extract.

Repeat `--include` for exact files or whole directories ending in `/`. Matching ignores case and accepts both `/` and `\`. Overlapping selections process each entry once. GMA's generated `addon.json` is included only for full extraction or when selected. If only some paths match, `unmatched_include` flags the rest. If none match across the batch, Pipewrench writes nothing and exits with code 1 (`no_matches`).

Omit `--include` to unpack everything. For extraction and decompilation, choose a separate `-o` directory. Pipewrench **overwrites existing files with the same paths**.

```powershell
pipewrench upack -i '.\packages\pak01_dir.vpk' -o '.\assets'
pipewrench decompile -i '.\assets\models' -o '.\source'
```

Keep companion files such as `.vvd` and `.vtx` alongside the `.mdl`. Depending on the model, `.\source` will contain QC scripts, SMD meshes and animations, and other source files.

If multiple archives contain the same path, the last successful write wins. If two models would produce the same file, Pipewrench skips the second model. Decompile it into a separate directory to keep both results.

See [Unpacking and decompilation](docs/design/asset-unpacking-and-model-decompilation.md) (Chinese) for output paths, JSON reports, and exit codes.

## Use the libraries from .NET

In a .NET 11 project on Windows x64, add a project reference to [Pipewrench.Core](src/Pipewrench.Core/Pipewrench.Core.csproj) for asset or profile operations, or [Pwmv.Core](src/Pwmv.Core/Pwmv.Core.csproj) for viewing. Both are built from source. The tool packages install the commands separately.

Preview the paths that would be written without creating any files. Check `plan.Diagnostics` and each item's `Diagnostics` for problems.

```csharp
using Pipewrench.Assets;

var plan = AssetOperations.Extract(new("pak01_dir.vpk", "assets", DryRun: true, Includes: ["models/"]));
foreach (var item in plan.Items)
    foreach (var path in item.PlannedOutputs ?? [])
        Console.WriteLine(path);
```

`AssetOperations.List` reads an archive index and `AssetOperations.Decompile` converts a model. Use `Pipewrench.Tools.ProfileStore.Load()` to access the same profiles as the CLI. Pass a TOML path to isolate a host's settings.

Open a local GoldSrc v10 model and write a PNG in the caller's process. The viewer commits the camera change when the image is saved. Dispose it to release the scene and renderer.

```csharp
using Pwmv.Core;

var opened = ModelViewer.Open(@"models\guard.mdl");
if (!opened.Succeeded) throw new InvalidOperationException(opened.Error.Message);
using var viewer = opened.Value;
var camera = viewer.State.Camera with { Yaw = 45 };
var shot = viewer.RenderPng("guard.png", 800, 600, camera: camera);
if (!shot.Succeeded) throw new InvalidOperationException(shot.Error.Message);
```

## License

Pipewrench is based on [Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d) by ZeqMacaw and is licensed under [CC BY-SA 3.0 Unported](LICENSE.txt). Third-party licenses are in [LICENSE.txt](LICENSE.txt) and [LZHAM-LICENSE.txt](Native/LZHAM-LICENSE.txt). See [rendering notices](src/Pwmv.Core/Rendering/THIRD-PARTY-NOTICES.txt) for Vortice and SharpGen. The self-contained viewer includes the .NET runtime license and third-party notices.
