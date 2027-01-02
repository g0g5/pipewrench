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
# Stable entry order and timestamps let Compare-Releases verify the ZIP itself.
$files = [IO.Directory]::GetFiles($publish, '*', [IO.SearchOption]::AllDirectories)
[Array]::Sort($files, [StringComparer]::Ordinal)
$zip = [IO.Compression.ZipFile]::Open("$publish.zip", 'Create')
try {
    foreach ($file in $files) {
        $entry = $zip.CreateEntry([IO.Path]::GetRelativePath($publish, $file).Replace('\', '/'))
        $entry.LastWriteTime = [DateTimeOffset]::new(1980, 1, 1, 0, 0, 0, [TimeSpan]::Zero)
        $inputFile = [IO.File]::OpenRead($file)
        try {
            $outputFile = $entry.Open()
            try { $inputFile.CopyTo($outputFile) }
            finally { $outputFile.Dispose() }
        } finally { $inputFile.Dispose() }
    }
} finally { $zip.Dispose() }
