# Builds and runs the SP x86 reference host. Run in PowerShell 7 from an interactive Windows session.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SdkSrc,
    [Parameter(Mandatory)][string]$GameRoot,
    [string]$Output = (Join-Path ([IO.Path]::GetTempPath()) "pwmv-$([guid]::NewGuid())"),
    [switch]$BackBuffer,
    [switch]$NoAllocation
)
$ErrorActionPreference = 'Stop'
$sdk = (Resolve-Path -LiteralPath $SdkSrc).Path
$game = (Resolve-Path -LiteralPath $GameRoot).Path
$python = (Get-Command python.exe).Source
$vswhere = "${env:ProgramFiles(x86)}/Microsoft Visual Studio/Installer/vswhere.exe"
$vs = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$vs) { throw 'MSVC x86 tools not found' }
$vcVersion = (Get-Content "$vs/VC/Auxiliary/Build/Microsoft.VCToolsVersion.default.txt" -Raw).Trim()
$vc = "$vs/VC/Tools/MSVC/$vcVersion"
$kit = Get-ItemPropertyValue 'HKLM:/SOFTWARE/Microsoft/Windows Kits/Installed Roots' KitsRoot10
$ver = Get-ChildItem "$kit/Include" -Directory | Where-Object {
    (Test-Path "$($_.FullName)/um/Windows.h") -and (Test-Path "$kit/Lib/$($_.Name)/um/x86/d3d9.lib")
} | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1 -ExpandProperty Name
if (!$ver) { throw 'Windows SDK x86 libraries not found' }

foreach ($path in @("$sdk/public/studio.cpp", "$sdk/lib/public/tier3.lib", "$game/hl2/gameinfo.txt",
                     "$game/bin/tier0.dll", "$game/bin/shaderapidx9.dll", "$game/bin/stdshader_dx9.dll")) {
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing $path" }
}
# A fresh directory keeps DLL search and pixel checks free of leftovers from previous runs.
$dir = (New-Item -ItemType Directory -Path $Output).FullName
Write-Host "MSVC $vcVersion / Windows SDK $ver / x86"
Write-Host "Output $dir"
$oldInclude, $oldLib = $env:INCLUDE, $env:LIB
Push-Location -LiteralPath $dir
try {
    $env:INCLUDE = "$vc/include;$kit/Include/$ver/ucrt;$kit/Include/$ver/um;$kit/Include/$ver/shared;$sdk/public;$sdk/public/tier0;$sdk/public/tier1;$sdk/common"
    $env:LIB = "$vc/lib/x86;$kit/Lib/$ver/ucrt/x86;$kit/Lib/$ver/um/x86;$sdk/lib/public"
    $sources = @("$PSScriptRoot/host.cpp", "$sdk/public/tier0/memoverride.cpp", "$sdk/public/filesystem_init.cpp",
                 "$sdk/public/studio.cpp", "$sdk/public/bone_setup.cpp", "$sdk/public/collisionutils.cpp")
    $libs = 'tier0 vstdlib tier1 tier2 tier3 mathlib appframework bitmap vtf steam_api user32 advapi32 shell32 winmm gdi32 ole32 ws2_32 legacy_stdio_definitions'.Split(' ') |
        ForEach-Object { "$_.lib" }
    & "$vc/bin/Hostx64/x86/cl.exe" /nologo /EHsc /std:c++14 /MT /O2 /W1 /DWIN32 /D_WINDOWS /DNDEBUG `
        /DRAD_TELEMETRY_DISABLED /DCOMPILER_MSVC /DCOMPILER_MSVC32 /D_CRT_SECURE_NO_WARNINGS '/D_DLL_EXT=.dll' `
        @sources /link /OPT:REF /MACHINE:X86 /SAFESEH:NO @libs
    if ($LASTEXITCODE) { throw "Build failed ($LASTEXITCODE)" }

    $start = [Diagnostics.ProcessStartInfo]::new("$dir/host.exe")
    $start.UseShellExecute = $false
    $start.WorkingDirectory = $dir
    $start.Environment['PATH'] = "$game\bin;$env:WINDIR\System32;$env:WINDIR"
    $start.Environment['VProject'] = "$game\hl2"
    $start.Environment['GAMEBIN'] = "$game\bin"
    foreach ($arg in @('-game', "$game\hl2", '-NoVConfig')) { $start.ArgumentList.Add($arg) }
    if ($BackBuffer) { $start.ArgumentList.Add('-back') }
    if ($NoAllocation) { $start.ArgumentList.Add('-noalloc') }
    $start.RedirectStandardOutput = $true
    $process = [Diagnostics.Process]::Start($start)
    try {
        $log = $process.StandardOutput.ReadToEndAsync()
        if (!$process.WaitForExit(60000)) {
            $process.Kill()
            $process.WaitForExit()
        }
        $log.Result | Tee-Object -FilePath "$dir/host.log"
        if ($process.ExitCode -eq 9) { throw 'No display adapter. Use an interactive desktop session.' }
        if ($process.ExitCode) { throw "Host failed ($($process.ExitCode))" }
    } finally {
        $process.Dispose()
    }
    & $python "$PSScriptRoot/verify.py" $dir
    if ($LASTEXITCODE) { throw 'Pixel verification failed' }
} finally {
    Pop-Location
    $env:INCLUDE, $env:LIB = $oldInclude, $oldLib
}
