#requires -Version 7.0
# Build both pwmv distributions in a fresh directory. For offline builds, pass a
# local feed or a populated NuGet package cache to -RestoreSource.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$RestoreSource
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($OutputDirectory, $PWD.Path)
$project = "$PSScriptRoot/../src/Pwmv.Cli/Pwmv.Cli.csproj"
$publish = "$root/pwmv-win-x64"
$build = @($project, '-c', 'Release', '--artifacts-path', "$root/build")
if ($RestoreSource) {
    $source = (Resolve-Path -LiteralPath $RestoreSource).Path
    $build += @("-p:RestoreSources=$source", '-p:NuGetAudit=false')
}

# Reject existing directories so a previous publish cannot leak into the ZIP.
New-Item -ItemType Directory -Path $root | Out-Null
& dotnet pack @build -o $root
if ($LASTEXITCODE) { throw "dotnet pack failed ($LASTEXITCODE)" }
& dotnet publish @build -r win-x64 --self-contained true -o $publish
if ($LASTEXITCODE) { throw "dotnet publish failed ($LASTEXITCODE)" }
[IO.Compression.ZipFile]::CreateFromDirectory($publish, "$publish.zip")
