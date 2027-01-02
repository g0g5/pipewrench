[English home](../../README.md) · [简体中文](../zh-CN/game-tools.md)

# Set up a game and launch its tools

[Install `pipewrench`](installation.md) and open PowerShell. A profile stores one game's installation directory, engine and tools. Use the profile ID wherever you see `tf2` (Team Fortress 2). Replace paths under `D:\Assets` with your own. [Unpacking](unpacking.md) and [decompilation](decompilation.md) can run without a profile.

## Scan Steam libraries

Run the scan in an interactive terminal. Pipewrench reads Steam's library list and app manifests, then matches installed games to its templates.

```powershell
pipewrench profile scan
pipewrench profile list
pipewrench profile show tf2
```

The scan preselects all eligible changes. Move with ↑/↓, use Page Up/Down to review details, Space to toggle a row and A to select all eligible rows. Enter applies the selection. Esc cancels. `profile list` shows saved IDs, engines and installation directories. `profile show` separates the detected snapshot, user overrides and custom tools.

To review without saving and then apply only one game, run the following commands. You can also pass several IDs separated by spaces or use `--all` to apply all eligible games.

```powershell
pipewrench profile scan --dry-run
pipewrench profile scan tf2
```

| Status | Next step |
| --- | --- |
| `NEW` / `CHANGED` | Review the detected paths and apply to create or refresh the profile. |
| `EXISTING` | The snapshot already matches. No update needed. |
| `CONFLICT` | Check the reported profile ID or custom tool ID collision. Back up your settings before changing IDs. |
| `NOT_FOUND` | Verify the requested ID, Steam library and installed game. Use a manual profile for an unlisted game. |

If nothing appears, check `steamapps\libraryfolders.vdf` and the game's `steamapps\appmanifest_*.acf`. For a nonstandard Steam location, set `$env:SteamPath` to the Steam root in the current PowerShell window and scan again. This variable takes precedence over the registry.

## Add a manual installation or mod

Use an unused ID such as `my-mod` for a separate installation. The same form works for a game outside Steam or a mod using another game's tools.

```powershell
pipewrench profile create my-mod
pipewrench profile show my-mod
pipewrench tool list -p my-mod
```

1. Enter a display name, such as `My Mod`. IDs accept ASCII letters, digits, `.`, `_` and `-`, and cannot start with `-`.
2. Choose `source` or `goldsrc`. Set `installDir` to an absolute installation root such as `D:\Assets\MyMod`. The form looks for known tools under `bin\`.
3. Use Tab or ↑/↓ to move between fields, ←/→ to switch choices, Enter to save or Esc to cancel. To change the directory later, run `pipewrench profile edit my-mod`.

For a mod whose tools live elsewhere, add the executable by absolute path below. When a Source tool needs the mod's content directory, set its `args` to `["-game","D:\\Assets\\MyMod\\content"]` and `env` to `{"VPROJECT":"D:\\Assets\\MyMod\\content"}`. Point both at the directory containing `gameinfo.txt`. For the [viewer](pwmv.md), use `--game-dir` to specify that directory.

## Check the tool and open Hammer

```powershell
pipewrench tool list -p tf2
pipewrench tool show hammer -p tf2
pipewrench run hammer -p tf2 --dry-run
```

`Ready` means the resolved executable exists. For `Missing`, check `path` against the actual installation. Install the missing game tools or correct the path with `pipewrench tool edit hammer -p tf2`. If the ID is absent, refresh the profile or add a custom tool.

A dry run prints the planned `path`, `workingDir`, `args`, `env` and `mode` without starting a process. Check the working directory too. The TF2 template supplies `-game` and `VPROJECT` for Hammer and StudioMDL. Once ready, open Hammer alone or with a map.

```powershell
pipewrench run hammer -p tf2
pipewrench run hammer -p tf2 --detach -- 'D:\Assets\maps\example.vmf'
```

## Compile with StudioMDL

Check that `studiomdl` is `Ready`. Use a QC script whose referenced files exist. Inspect the preview to verify the game directory before compiling, since the compiler can write into the game's content tree.

```powershell
pipewrench run studiomdl -p tf2 --wait --dry-run -- 'D:\Assets\source\guard.qc'
pipewrench run studiomdl -p tf2 --wait -- 'D:\Assets\source\guard.qc'
$LASTEXITCODE
```

- Put Pipewrench options before `--`. Everything after it goes to the tool, including `--help`. Quote paths containing spaces.
- Extra arguments follow the configured defaults. `--no-default-args` skips just the default arguments for this launch. Environment settings still apply.
- `--wait` returns the tool's exit code. `--detach` returns 0 after a successful launch. Choose one or use the saved mode. Hammer normally detaches and StudioMDL waits.

## Add or change a tool

Choose a unique tool ID within the profile. Replace the sample path with an installed executable.

```powershell
pipewrench tool add crowbar -p tf2 --path 'D:\Assets\tools\Crowbar.exe'
pipewrench tool edit crowbar -p tf2
pipewrench tool show crowbar -p tf2
pipewrench run crowbar -p tf2 --dry-run
```

The editor accepts a JSON string array for `args` and an object for `env`. Editing replaces the argument array and merges environment variables by name. Choose `wait` or `detach`. Relative executable and working paths start at the installation root. The default working directory is the executable's directory.

Use `${installDir}` and `${profileId}` in configured paths, arguments and environment values. `${toolDir}` is available in `workingDir`, `args` and `env` after the executable path is resolved. See [automation](automation.md) to submit these settings as JSON.

## Back up and refresh profiles

Pipewrench and pwmv share `~\.config\pipewrench\profiles.toml`. After saving a profile, copy the file to a new backup path. To restore all profiles, close any configuration editors and copy the backup back over the original. For a single profile, use [JSON export and import](automation.md).

```powershell
Copy-Item "$HOME\.config\pipewrench\profiles.toml" 'D:\Assets\profiles-backup.toml'
pipewrench profile refresh tf2 --dry-run
pipewrench profile refresh tf2
pipewrench tool list -p tf2
```

Refresh after moving a Steam game or installing new tools. It rereads the Steam template or probes a manual profile's `bin\` again, preserving overrides and custom tools. If an old path still wins, inspect `profile show` and `tool show` for overrides.

The following operations take effect immediately. Run only the one you need.

| Command | Effect |
| --- | --- |
| `pipewrench tool reset hammer -p tf2` | Clear all overrides for a built-in tool. |
| `pipewrench tool remove crowbar -p tf2` | Remove a custom tool's configuration and leave its EXE in place. |
| `pipewrench profile delete my-mod` | Delete that profile and its tool settings. Game files stay on disk. |
