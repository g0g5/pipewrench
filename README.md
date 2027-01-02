[English](https://github.com/g0g5/pipewrench/blob/main/README.md) · [简体中文](https://github.com/g0g5/pipewrench/blob/main/README_zhcn.md)

# Pipewrench

Two command-line tools for **Source and GoldSrc games on Windows x64**. Install either one or both.

| Command | Use it to |
| --- | --- |
| `pipewrench` | Manage game profiles, launch development tools, unpack archives and decompile MDL models. |
| `pwmv` | Inspect a model, adjust its pose and camera, and save PNG previews. |

## Install

[Get the source](https://github.com/g0g5/pipewrench/blob/main/docs/en/installation.md) and open PowerShell in the repository root. Choose one method for each command.

### .NET global tools

On a PC with the **.NET 11 SDK**, pack both tools once, then run the install line for each tool you need.

```powershell
dotnet pack -c Release
dotnet tool install --global pipewrench --source .\artifacts\tools
dotnet tool install --global pwmv --source .\artifacts\tools
```

### Native AOT executables

To run without .NET on the target PC, build on a PC with the **.NET 11 SDK, MSVC and Windows SDK**. Each command builds one executable.

```powershell
dotnet publish src/Pipewrench.Cli -c Release -r win-x64 -p:PublishAot=true
dotnet publish src/Pwmv.Cli -c Release -r win-x64 -p:PublishAot=true
```

Copy `dist\pipewrench.exe` or `dist\pwmv.exe` to a directory on the target PC's `PATH`.

Open a new PowerShell window and check that each installed command lists its subcommands.

```powershell
pipewrench --help
pwmv --help
```

## Quick start

Replace the example paths under `D:\Assets` with your own files and output directories.

### Launch Hammer

Run the scan in an interactive terminal. Use ↑/↓ and Space to select games, then Enter to save. Replace `tf2` (Team Fortress 2) with the ID from `profile list`. Check that `hammer` is `Ready` before running the last command to open the editor.

```powershell
pipewrench profile scan
pipewrench profile list
pipewrench tool list -p tf2
pipewrench run hammer -p tf2
```

### Unpack a VPK

Unpacking and decompilation work without a game profile. Both **overwrite files at matching paths**. Use separate output directories and preview writes with `--dry-run`.

```powershell
pipewrench upack -i 'D:\Assets\pak01_dir.vpk' --list
pipewrench upack -i 'D:\Assets\pak01_dir.vpk' -o 'D:\Assets\unpacked' --dry-run
pipewrench upack -i 'D:\Assets\pak01_dir.vpk' -o 'D:\Assets\unpacked'
```

The first command lists the index. Keep numbered volumes beside it. The last command extracts the full tree under `unpacked`.

### Decompile MDL models

If the archive contains `models\`, keep companion files such as `.vvd` and `.vtx` beside each `.mdl`. This command scans the directory recursively and writes QC scripts, SMD files and other available sources under `source`.

```powershell
pipewrench decompile -i 'D:\Assets\unpacked\models' -o 'D:\Assets\source'
```

### Save a PNG preview

Use a local **GoldSrc v10** model with its companion files. `open` writes or replaces `guard.png` and returns a session ID. Pass that ID to `close` to free resources and keep the PNG.

```powershell
$model = pwmv open -i 'D:\Assets\models\guard.mdl' -o 'D:\Assets\guard.png' --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw $model.error }
$model.session
$model.image.path
pwmv close -s $model.session
```

Source models require a game profile. See the [complete viewer session](https://github.com/g0g5/pipewrench/blob/main/docs/en/pwmv.md) for setup, animation and screenshots.

## Help and guides

Ask for help on a command or action. Run `install-skill` in your project to install or replace the bundled agent instructions.

```powershell
pipewrench upack --help
pipewrench tool add --help
pwmv set --help
pipewrench install-skill
```

| Task | Guide |
| --- | --- |
| Build one tool, set `PATH`, update or uninstall | [Installation](https://github.com/g0g5/pipewrench/blob/main/docs/en/installation.md) |
| Configure games and mods, launch Hammer or StudioMDL | [Game tools](https://github.com/g0g5/pipewrench/blob/main/docs/en/game-tools.md) |
| Check archive formats and extract selected files | [Unpacking](https://github.com/g0g5/pipewrench/blob/main/docs/en/unpacking.md) |
| Check MDL versions and recover model sources | [Decompilation](https://github.com/g0g5/pipewrench/blob/main/docs/en/decompilation.md) |
| Inspect models, adjust the camera and render contact sheets | [Model viewer](https://github.com/g0g5/pipewrench/blob/main/docs/en/pwmv.md) |
| Script batches, exchange JSON and handle errors | [Automation](https://github.com/g0g5/pipewrench/blob/main/docs/en/automation.md) |
| Use either Core library from C# | [.NET API](https://github.com/g0g5/pipewrench/blob/main/docs/en/dotnet-api.md) |

## License

Pipewrench is based on [Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d) by ZeqMacaw. Both tools use [CC BY-SA 3.0 Unported](https://github.com/g0g5/pipewrench/blob/main/LICENSE.txt).

See the notices for [Tomlyn and ValveKeyValue](https://github.com/g0g5/pipewrench/blob/main/LICENSE.txt), [LZHAM Alpha8](https://github.com/g0g5/pipewrench/blob/main/Native/LZHAM-LICENSE.txt) and [Vortice and SharpGen](https://github.com/g0g5/pipewrench/blob/main/src/Pwmv.Core/Rendering/THIRD-PARTY-NOTICES.txt). Native AOT executables embed the applicable licenses and notices, including those for .NET.
