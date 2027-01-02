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

## Licenses

Pipewrench and pwmv use CC BY-SA 3.0 Unported. See `LICENSE.txt` for attribution to ZeqMacaw's Crowbar 0.74, modifications, and the Tomlyn and ValveKeyValue notices. `LZHAM-LICENSE.txt` covers LZHAM Alpha8. `THIRD-PARTY-NOTICES.txt` covers Vortice and SharpGen. The self-contained distribution also includes `DOTNET-LICENSE.txt` and `DOTNET-THIRD-PARTY-NOTICES.txt`. Supply your own models and content.
