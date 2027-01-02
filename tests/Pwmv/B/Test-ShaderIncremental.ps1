#Requires -Version 7.3
# Opt-in build regression. Run with pwsh -NoProfile -File tests/Pwmv/B/Test-ShaderIncremental.ps1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
# Missing-header builds must fail. Inspect their diagnostics and exit codes explicitly.
$PSNativeCommandUseErrorActionPreference = $false
$root = [IO.Path]::GetFullPath("$PSScriptRoot/../../..")
$temp = [IO.Directory]::CreateTempSubdirectory('pwmv-shader-')
$project = Join-Path $temp.FullName 'src/Pwmv.Core'
$warm = Join-Path $temp.FullName 'warm'

function Invoke-ShaderBuild([string]$phase, [string]$artifacts) {
    $log = & dotnet build $project -c Release --artifacts-path $artifacts -v:normal 2>&1
    $code = $LASTEXITCODE
    Write-Host "$phase exit $code"
    $log | Select-String 'CompilePwmvShaders|X1507' | ForEach-Object { Write-Verbose $_.Line }
    if ($code -ne 0 -and -not ($log -match 'X1507:.*bt_probe\.hlsli')) {
        throw "$phase failed for an unrelated reason.`n$($log | Select-Object -Last 25 | Out-String)"
    }
    return $code
}

function Get-ProbeDigest {
    # Load from bytes so the next build can replace the assembly.
    $path = Join-Path $warm 'bin/Pwmv.Core/release/Pwmv.Core.dll'
    $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($path))
    $stream = $assembly.GetManifestResourceStream('pwmv.bt_probe.ps.cso')
    if (!$stream) { throw 'The test pixel shader was not embedded.' }
    try {
        $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))
        Write-Host "Embedded bt_probe pixel shader SHA256 $hash"
        return $hash
    }
    finally { $stream.Dispose() }
}

try {
    # Copy current sources, including pending fixes, without reusing bin or obj.
    Copy-Item -LiteralPath "$root/Directory.Build.props" -Destination $temp.FullName
    foreach ($dir in 'src/Pwmv.Core', 'src/Pipewrench.Core', 'Native') {
        foreach ($file in Get-ChildItem -LiteralPath "$root/$dir" -File -Recurse) {
            $relative = [IO.Path]::GetRelativePath($root, $file.FullName)
            if ($relative -match '(^|[\\/])(bin|obj)[\\/]') { continue }
            $copy = Join-Path $temp.FullName $relative
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($copy))
            [IO.File]::Copy($file.FullName, $copy)
        }
    }

    $fixture = [IO.Directory]::CreateDirectory("$project/Source/BT")
    $header = Join-Path $fixture.FullName 'bt_probe.hlsli'
    Set-Content -LiteralPath $header -Value '#define PROBE_COLOR float4(1, 0, 0, 1)'
    Set-Content -LiteralPath "$fixture/bt_probe.hlsl" -Value @'
#include "Scene.hlsli"
#include "bt_probe.hlsli"
PixelInput VSMain(VertexInput v) { return Project(v); }
float4 PSMain(PixelInput p) : SV_Target { return PROBE_COLOR; }
'@
    if ((Invoke-ShaderBuild 'Initial' $warm) -ne 0) { throw 'The valid fixture failed to build.' }
    $before = Get-ProbeDigest

    Remove-Item -LiteralPath $header
    $incremental = Invoke-ShaderBuild 'Missing header, incremental' $warm
    if ($incremental -eq 0) { $stale = (Get-ProbeDigest) -eq $before }
    $clean = Invoke-ShaderBuild 'Missing header, clean' (Join-Path $temp.FullName 'clean')
    if ($clean -eq 0) { throw 'Clean build failed to detect the missing include.' }

    Set-Content -LiteralPath $header -Value '#define PROBE_COLOR float4(0, 1, 0, 1)'
    if ((Invoke-ShaderBuild 'Restored header' $warm) -ne 0 -or (Get-ProbeDigest) -eq $before) {
        throw 'Restoring the header with a new color did not update the embedded shader.'
    }
    if ($incremental -eq 0) {
        throw "Incremental build accepted a missing bt_probe.hlsli. Clean build reported X1507. Reused old bytecode = $stale."
    }
    Write-Host 'PASS. Both builds rejected the missing header and restoring it updated the embedded shader.'
}
finally { $temp.Delete($true) }
