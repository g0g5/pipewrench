# Compare two fresh Test-Release.ps1 runs from the same commit, SDK and dependencies.
# Only supply official ZIPs when testing archive reproducibility. The test harness's
# ZipFile.CreateFromDirectory snapshots preserve the local build timestamps.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$First,
    [Parameter(Mandatory)][string]$Second,
    [string]$FirstZip,
    [string]$SecondZip
)

$ErrorActionPreference = 'Stop'
if ([bool]$FirstZip -ne [bool]$SecondZip) { throw 'Supply both official ZIP paths or neither.' }

function Get-ReleaseHashes([string]$Root, [string]$Archive) {
    $base = (Resolve-Path -LiteralPath $Root).Path
    $tool = @(Get-ChildItem -LiteralPath "$base/feed" -Filter 'pwmv.*.nupkg' -File)
    if ($tool.Count -ne 1) { throw "Expected one pwmv package in $base/feed" }
    $folder = (Resolve-Path -LiteralPath "$base/独立 目录").Path
    $files = @(Get-ChildItem -LiteralPath $folder -Recurse -File)
    if (!$files.Count) { throw "Empty publish directory in $base" }
    foreach ($item in $tool + $files) {
        $name = [IO.Path]::GetRelativePath($base, $item.FullName)
        "$name $((Get-FileHash -LiteralPath $item.FullName).Hash)"
    }
    if ($Archive) { "official.zip $((Get-FileHash -LiteralPath $Archive).Hash)" }
}

$before = Get-ReleaseHashes $First $FirstZip
$after = Get-ReleaseHashes $Second $SecondZip
$diff = Compare-Object $before $after
if ($diff) {
    $diff | ForEach-Object { Write-Output "$($_.SideIndicator) $($_.InputObject)" }
    throw 'pwmv release contents differ between builds.'
}
Write-Output "Verified $($before.Count) identical SHA-256 hashes."
