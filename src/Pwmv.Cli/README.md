[English home](https://github.com/g0g5/pipewrench/blob/main/README.md) · [简体中文查看器指南](https://github.com/g0g5/pipewrench/blob/main/docs/zh-CN/pwmv.md)

# pwmv

Inspect Source and GoldSrc models and render PNGs from PowerShell on **Windows x64**. A background session keeps the model, camera and animation between commands. Rendering uses Direct3D 11 with a WARP software fallback. You can preview your own files without a running game or Source SDK.

## Install

[Get the source](https://github.com/g0g5/pipewrench/blob/main/docs/en/installation.md) and open PowerShell in the repository root. Choose one method.

With the **.NET 11 SDK** on this PC, pack both tools and install just `pwmv` as a global tool.

```powershell
dotnet pack -c Release
dotnet tool install --global pwmv --source .\artifacts\tools
```

To run on a PC without .NET, publish with the **.NET 11 SDK, MSVC and Windows SDK** on the build PC. Copy `dist\pwmv.exe` to a directory on the target PC's `PATH`.

```powershell
dotnet publish src/Pwmv.Cli -c Release -r win-x64 -p:PublishAot=true
```

## Preview a local GoldSrc v10 model

Run `pwmv --help` in a new terminal. Substitute your own MDL and keep its companion files beside it. `open` returns the first PNG path and a session ID. `shot` writes or replaces `guard.png`. Closing the session releases the model and keeps the images.

```powershell
$model = pwmv open -i 'D:\Assets\models\guard.mdl' --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw $model.error }
try {
    $model.image.path
    pwmv shot -s $model.session --size 800x600 -o 'D:\Assets\guard.png'
    if ($LASTEXITCODE -ne 0) { throw 'Screenshot failed' }
} finally {
    pwmv close -s $model.session
}
```

Use `pwmv list` to recover an ID. See the [viewer guide](https://github.com/g0g5/pipewrench/blob/main/docs/en/pwmv.md) for camera controls, animation, materials and contact sheets, or the [.NET API guide](https://github.com/g0g5/pipewrench/blob/main/docs/en/dotnet-api.md) for in-process rendering.

## Source models and game paths

Source MDL v44–49 and all `game:` paths require a [game profile](https://github.com/g0g5/pipewrench/blob/main/docs/en/game-tools.md). For Source, use a content directory containing `gameinfo.txt`. Keep local models under `models\` with their VVD and VTX files, and `materials\` next to `models\`. **v49 is preview only** and reports `unverified_format`. Check `pwmv state -s <id>` for warnings. [Decompilation](https://github.com/g0g5/pipewrench/blob/main/docs/en/decompilation.md) has its own version support.

## Licenses

Pipewrench and pwmv use [CC BY-SA 3.0 Unported](https://github.com/g0g5/pipewrench/blob/main/LICENSE.txt). Pipewrench is based on ZeqMacaw's [Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d). See [Tomlyn and ValveKeyValue](https://github.com/g0g5/pipewrench/blob/main/LICENSE.txt), [LZHAM Alpha8](https://github.com/g0g5/pipewrench/blob/main/Native/LZHAM-LICENSE.txt) and [Vortice and SharpGen](https://github.com/g0g5/pipewrench/blob/main/src/Pwmv.Core/Rendering/THIRD-PARTY-NOTICES.txt) notices. The Native AOT executable embeds the applicable licenses and notices, including those for .NET.
