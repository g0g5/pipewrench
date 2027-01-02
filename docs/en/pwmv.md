[Home](../../README.md) · [简体中文](../zh-CN/pwmv.md)

# Inspect models and save PNGs with pwmv

[Install pwmv](installation.md) on Windows x64 and use PowerShell. The viewer renders with Direct3D 11 and can fall back to WARP software rendering. You supply the models and content. No running game, Source SDK or game DLLs are required.

| Input | Requirements |
| --- | --- |
| Local GoldSrc MDL v10 | Open directly. Keep any external texture and sequence files such as `guardT.mdl` and `guard01.mdl` beside `guard.mdl`. |
| Source MDL v44–48 | Supply a Source profile and a content directory containing `gameinfo.txt`. Keep the matching `.vvd` and `.dx90.vtx` with the model. |
| Source MDL v49 | **Preview only.** Same profile and content requirements. The viewer prefers `.dx90.vtx` and can also try `.dx11.vtx`, `.dx80.vtx`, `.sw.vtx` and `.vtx`. Expect `unverified_format` in warnings. |

The main model must have a renderable mesh. [Decompilation](decompilation.md) recognizes more versions and handles some animation-only files. Decompilation has been verified on a v49 mesh with multiple levels of detail.

## Run a complete session

Replace `D:\Assets\models\guard.mdl` with your own local GoldSrc model. **An explicit `-o` replaces an existing PNG at that path.** Without `-o`, each image gets a unique temporary path. `open` writes the first preview and returns a session ID. Keep the ID for subsequent commands.

```powershell
$m = pwmv open -i 'D:\Assets\models\guard.mdl' -o 'D:\Assets\preview\guard.png' --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw $m.error }
try {
    $m.image.path
    $m.session
    pwmv state -s $m.session
    pwmv inspect model -s $m.session
    pwmv set -s $m.session --view front
    pwmv shot -s $m.session --size 800x600 -o 'D:\Assets\preview\front.png'
    pwmv sheet -s $m.session --views 'front,left,back,right' --columns 2 -o 'D:\Assets\preview\views.png'
    pwmv reset -s $m.session
} finally {
    pwmv close -s $m.session
}
```

Check `D:\Assets\preview` for the opening image, the front view and a four-view sheet. Closing releases the model and renderer and leaves published images in place. See [automation](automation.md) for scripting and exit codes.

## Open Source content

Use `pipewrench profile list` to find a [game profile](game-tools.md). Replace `tf2` with the ID for your game. A template such as Team Fortress 2 can locate its content directory (`tf`) automatically. For a manual profile or to override the directory, use `--game-dir` with the folder containing `gameinfo.txt`.

Choose **one** of the following commands to replace the `open` line above. Each successful `open` starts a separate session.

**Load from the game search paths**

```powershell
$m = pwmv open -p tf2 -i 'game:models/player/scout.mdl' --json | ConvertFrom-Json
```

**Load from a local extraction**

```powershell
$m = pwmv open -p tf2 --game-dir 'D:\Assets\Team Fortress 2\tf' -i 'D:\Assets\content\models\props\mug.mdl' --json | ConvertFrom-Json
```

- `game:` uses a virtual path in the game's mounted content. For Source, the viewer reads the GAME search paths in `gameinfo.txt`, including directories and archives. Both engines require a matching profile for `game:` inputs.
- For a local Source file, the full path must contain exactly one `models` directory. Keep `materials` next to `models` as in the [unpacking example](unpacking.md). The local content root is searched before game mounts. Keep referenced animation files and included models available too.

## Explore an open session

Run the following examples **inside the `try` block before `close`**, or replace `$m.session` with an active ID from `pwmv list`. The default idle timeout is 900 seconds. `list` does not extend it. Use `--idle-timeout 0` on `open` to disable it and close the session explicitly.

```powershell
pwmv list
pwmv state -s $m.session --json
pwmv capabilities -s $m.session
pwmv inspect sequences -s $m.session --filter idle
pwmv inspect bones -s $m.session
pwmv inspect materials -s $m.session
pwmv inspect skins -s $m.session
pwmv inspect bodygroups -s $m.session
```

`state` shows the revision, model origin, dependencies, current settings and warnings. In `capabilities`, check `inspect.sections` and the `available` flag, values and ranges under `features`. Where supported, `--filter` matches part of a name, ignoring case. Select by zero-based index or exact name. Use an index for duplicate names.

### Camera and rendering

```powershell
pwmv set -s $m.session --view left --background '#30343B'
pwmv set -s $m.session --yaw 45 --pitch 15 --roll 0 --fov 60
pwmv set -s $m.session --mode wireframe --overlay bones
pwmv set -s $m.session --overlay none
pwmv reset -s $m.session
```

`--view` accepts `iso`, `front`, `left`, `back`, `right`, `top` and `bottom`. It resets all three angles and cannot be combined with explicit angles in one command. Use `--target '0,0,36'` and `--distance 128` to aim and zoom in model units. Horizontal FOV is in degrees, strictly between 0 and 180.

Check `features.mode.values` for `textured`, `wireframe` and, on GoldSrc, `untextured`. Available overlays can include `wireframe`, `bones`, `attachments` and `hitboxes`. Use a quoted list such as `--overlay 'bones,attachments'`. `reset` restores the opening settings.

### Animation, skins and body groups

Substitute available indices and frames from `inspect` and `capabilities`. Use `inspect lods` and `--lod` only when supported.

```powershell
pwmv set -s $m.session --sequence 0 --frame 0
pwmv step -s $m.session --frames 2
pwmv step -s $m.session --frames -1
pwmv set -s $m.session --skin 0 --bodygroup '0=0'
pwmv inspect lods -s $m.session
pwmv set -s $m.session --lod 0
```

Changing sequences starts at frame 0 unless you specify a frame. `--frame` accepts fractional values. `step` moves by whole frames and stops at either end. `--bodygroup '0=0'` chooses option 0 in group 0. Repeat for other groups. `set`, `step` and `reset` publish a preview and commit changes only on success.

### Screenshots and contact sheets

```powershell
pwmv shot -s $m.session -o 'D:\Assets\preview\current.png'
pwmv sheet -s $m.session --frames '0,1,2' --columns 3 --size 320x240 -o 'D:\Assets\preview\frames.png'
pwmv sheet -s $m.session --skins '0,1' --columns 2 -o 'D:\Assets\preview\skins.png'
```

Use exactly one of `--views`, `--frames` or `--skins` per sheet. The examples require at least three frames and two skins respectively. `--size` sets the whole `shot` (default 1024×1024) or each sheet cell (default 512×512). Cells fill rows left to right. Check `capabilities` for limits. Neither command changes the session view.

## Troubleshooting

| Symptom | Next step |
| --- | --- |
| `profile_required`, `profile_mismatch` or `game_dir_required` | Check the profile ID, engine and content directory. For Source, locate `gameinfo.txt`. |
| `model_not_found` or `invalid_model_path` | Check the virtual path and mounts or the local `models` directory layout. |
| `missing_dependency` or a blank image | Check the reported path, model companions, materials and animation files. Try `--view back` or `--mode wireframe`. Inspect `warnings` even after a successful render. |
| `unsupported_feature` or `frame_out_of_range` | Recheck `capabilities` for the current model and sequence. |
| `session_not_found` | Use `pwmv list` to find a live ID or open a new session. |

See `pwmv help set` and `pwmv sheet --help` for options. To run the viewer inside your application, see the [.NET API](dotnet-api.md).
