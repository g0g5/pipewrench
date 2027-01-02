# pwmv

Inspect a GoldSrc or Source model and render PNG files from PowerShell on Windows x64. `pwmv` keeps the model, camera and animation in a background session between commands. It uses Direct3D 11 with a WARP software fallback. Shaders are embedded. Rendering requires no Source SDK, game DLLs or running game.

## Run the viewer

With the .NET 11 SDK, put `pwmv.1.0.0.nupkg` in a local `feed` directory and install into a new directory. Keep the `.store` subdirectory alongside the launcher.

```powershell
dotnet tool install pwmv --version 1.0.0 --source .\feed --tool-path .\viewer
$viewer = (Resolve-Path .\viewer\pwmv.exe).Path
```

Alternatively, extract all of `pwmv-win-x64.zip` into `viewer` and set `$viewer` as above. This distribution includes the .NET runtime. Keep the directory together when moving it.

## Preview a model

Use a local GoldSrc MDL v10 with its companion files. `open` returns the first image and a session ID. `shot` writes the current view at the requested size. Close the session to release the model and renderer. The saved images remain available.

```powershell
$m = & $viewer open -i '.\models\guard.mdl' --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw $m.error }
try {
    $m.image.path
    & $viewer state -s $m.session --json
    & $viewer inspect sequences -s $m.session --json
    & $viewer set -s $m.session --view front
    & $viewer shot -s $m.session --size 800x600 -o '.\front.png'
    & $viewer reset -s $m.session
} finally {
    & $viewer close -s $m.session
}
```

For Source MDL v44–49, supply a Source profile from `pipewrench profile list` and a content directory containing `gameinfo.txt`. Profiles are shared via `~/.config/pipewrench/profiles.toml`. Replace the `open` line above with one of these examples, substituting your own profile ID and paths. Keep local models under a single `models` directory with the corresponding VVD and VTX files and keep `materials` next to `models`.

```powershell
$m = & $viewer open -p demo --game-dir 'D:\Mod' -i 'game:models/props/chair.mdl' --json | ConvertFrom-Json
$m = & $viewer open -p demo --game-dir 'D:\Mod' -i 'D:\Work\models\props\chair.mdl' --json | ConvertFrom-Json
```

`game:` paths require a profile for either engine. Use `& $viewer list --json` to recover session IDs and `& $viewer help set` for display controls.

**v49 is preview only.** Check `warnings` in `state` and image results for `unverified_format`, incomplete materials or poses, and fallback rendering. Other versions outside v10 and v44–49 return `unsupported_mdl_version` for a complete IDST header. `pipewrench decompile` retains its wider version support.

## Embed the viewer

From a .NET 11 application on Windows x64, reference `src/Pwmv.Core/Pwmv.Core.csproj` in the Pipewrench source tree. `ModelViewer` owns the scene and renderer in your process. It needs no CLI worker or session ID. For Source models, pass the profile ID and content directory as `profile` and `gameDir` to `Open`.

```csharp
using Pwmv.Core;

var opened = ModelViewer.Open(@"models\guard.mdl");
if (!opened.Succeeded) throw new InvalidOperationException(opened.Error.Message);
using var viewer = opened.Value;
var camera = viewer.State.Camera with { Yaw = 45 };
var shot = viewer.RenderPng("guard.png", 800, 600, camera: camera);
if (!shot.Succeeded) throw new InvalidOperationException(shot.Error.Message);
```

Use `viewer.State` to inspect the revision, pose, camera and warnings. `viewer.Set(pose: new ViewerPose(Frame: 0))` updates an animated model without saving an image. Pass changes directly to `RenderPng` to commit them only after a successful write. Check `Succeeded` and `Error` on each result.

## Licenses

Pipewrench and pwmv use CC BY-SA 3.0 Unported. See `LICENSE.txt` for attribution to ZeqMacaw's Crowbar 0.74, modifications, and the Tomlyn and ValveKeyValue notices. `LZHAM-LICENSE.txt` covers LZHAM Alpha8. `THIRD-PARTY-NOTICES.txt` covers Vortice and SharpGen. The self-contained distribution also includes `DOTNET-LICENSE.txt` and `DOTNET-THIRD-PARTY-NOTICES.txt`. Supply your own models and content.
