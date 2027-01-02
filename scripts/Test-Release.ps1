# Run with PowerShell 7 and the .NET 11 SDK on Windows x64, outside any game installation.
# Use a fresh -OutputDirectory outside the checkout. The AOT build also needs MSVC and the Windows SDK.
# -RestoreSource accepts a local NuGet feed, including a populated global package cache.
# -ArchivePath accepts an existing ZIP with pwmv.exe at its root. Otherwise zip the published folder.
# -Retest reuses a previous installation after test-only changes. Omit it for production changes.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$ArchivePath,
    [string]$RestoreSource,
    [switch]$Retest
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/..").Path
$root = [IO.Path]::GetFullPath($OutputDirectory, $PWD.Path)
if (![IO.Path]::GetRelativePath($repo, $root).StartsWith('..\') -and
    [IO.Path]::GetPathRoot($repo) -eq [IO.Path]::GetPathRoot($root)) {
    throw 'Keep release evidence outside the checkout.'
}
if ($RestoreSource) { $RestoreSource = (Resolve-Path -LiteralPath $RestoreSource).Path }
if ($ArchivePath) { $ArchivePath = (Resolve-Path -LiteralPath $ArchivePath).Path }
if ($Retest) {
    if ($ArchivePath -or !(Test-Path -LiteralPath "$root/feed")) { throw 'Retest requires a previous run without a new archive.' }
} elseif (Test-Path -LiteralPath $root) {
    throw 'Use a new output directory or -Retest to rerun tests against existing binaries.'
}

function Invoke-ReleaseDotnet([string[]]$Arguments) {
    if ($RestoreSource -and $Arguments[0] -ne 'tool') { $Arguments += "-p:RestoreSources=$RestoreSource" }
    Write-Host "dotnet $Arguments"
    & dotnet @Arguments
    if ($LASTEXITCODE) { throw "dotnet exited with $LASTEXITCODE" }
}

function Install-ReleaseTools {
    # Prevent a same-version package from the developer's cache or another run winning over the local feed.
    $settings = @{
        NUGET_PACKAGES = "$root/packages"
        DOTNET_CLI_HOME = "$root/cli-home"
        DOTNET_NOLOGO = '1'
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    }
    $old = @{}
    try {
        foreach ($key in $settings.Keys) {
            $old[$key] = [Environment]::GetEnvironmentVariable($key)
            [Environment]::SetEnvironmentVariable($key, $settings[$key])
        }
        foreach ($tool in 'pwmv', 'pipewrench') {
            Invoke-ReleaseDotnet @('tool', 'install', $tool, '--tool-path', "$root/本地 工具", '--source', "$root/feed", '--no-http-cache', '--prerelease')
        }
    } finally {
        foreach ($key in $old.Keys) {
            if ($null -eq $old[$key]) { Remove-Item "Env:$key" }
            else { [Environment]::SetEnvironmentVariable($key, $old[$key]) }
        }
    }
}

$viewer = 'src/Pwmv.Cli/Pwmv.Cli.csproj'
$original = 'src/Pipewrench.Cli/Pipewrench.Cli.csproj'
Push-Location $repo
try {
    if (!$Retest) {
        $build = @('-c', 'Release', '--artifacts-path', "$root/build", '-p:NuGetAudit=false')
        foreach ($project in $viewer, $original) {
            Invoke-ReleaseDotnet (@('pack', $project, '-o', "$root/feed") + $build)
        }
        Install-ReleaseTools
        Invoke-ReleaseDotnet (@('publish', $viewer, '-r', 'win-x64', '--self-contained', 'true', '-o', "$root/独立 目录") + $build)
        if (!$ArchivePath) {
            $ArchivePath = "$root/pwmv-win-x64.zip"
            [IO.Compression.ZipFile]::CreateFromDirectory("$root/独立 目录", $ArchivePath)
        }
        [IO.Compression.ZipFile]::ExtractToDirectory($ArchivePath, "$root/解包 目录")
        Invoke-ReleaseDotnet (@('publish', $original, '-r', 'win-x64', '--self-contained', 'false', '-o', "$root/框架依赖") + $build)
        Invoke-ReleaseDotnet (@('publish', $original, '-r', 'win-x64', '-p:PublishAot=true', '-o', "$root/原生 工具") + $build)
        Get-FileHash -Algorithm SHA256 -LiteralPath (@((Get-ChildItem "$root/feed/*.nupkg").FullName) + $ArchivePath) |
            Export-Csv "$root/packages.csv"
    }
    Invoke-ReleaseDotnet @('test', 'tests/Pwmv.Tests/Pwmv.Tests.csproj', '-c', 'Release', '--artifacts-path', "$root/tests",
        '-p:NuGetAudit=false', '--filter', 'FullyQualifiedName~Pwmv.Tests.Release.', '--environment', "PWMV_RELEASE_ROOT=$root",
        '--results-directory', "$root/results", '--logger', 'trx', '--logger', 'console;verbosity=normal')
} finally { Pop-Location }
