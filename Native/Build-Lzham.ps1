# From an x64 Visual Studio Developer PowerShell, pass a checkout of
# https://github.com/richgel999/lzham_alpha at the revision below.
param([Parameter(Mandatory)][string]$Source)
$ErrorActionPreference = 'Stop'
if ($env:VSCMD_ARG_TGT_ARCH -ne 'x64') { throw 'Use an x64 Visual Studio Developer PowerShell.' }
$revision = '4f4544d9a490e088ae6fd63692c46d51bec0a392'
$work = New-Item -ItemType Directory -Force "$PSScriptRoot\..\artifacts\alpha8-build"
git -C $Source archive --format zip -o "$work\source.zip" $revision include lzhamcomp lzhamdecomp lzhamdll
if ($LASTEXITCODE) { throw 'Cannot export LZHAM Alpha8 sources.' }
Expand-Archive "$work\source.zip" -DestinationPath $work -Force
Push-Location $work
try {
    # Current MSVC defines the same integer limits as macros.
    $header = 'lzhamdecomp\lzham_types.h'
    $text = Get-Content $header -Raw
    $limits = [regex]::Matches($text, 'const \w+\s+([A-Z0-9]+_(?:MIN|MAX))\s*=')
    $undef = ($limits | ForEach-Object { '#undef ' + $_.Groups[1].Value }) -join [Environment]::NewLine
    $text.Replace('#pragma once', "#pragma once" + [Environment]::NewLine + $undef) | Set-Content $header
    $files = (Get-ChildItem lzhamdecomp\*.cpp,lzhamcomp\*.cpp -Exclude '*pthreads*').FullName
    cl /nologo /O2 /MT /LD /EHsc /MP /DWIN32 /DLZHAM_EXPORTS /D_CRT_SECURE_NO_WARNINGS /Iinclude /Ilzhamdecomp /Ilzhamcomp $files lzhamdll\lzham_api.cpp /link /out:lzham_alpha8.dll
    if ($LASTEXITCODE) { throw 'LZHAM build failed.' }
    Copy-Item lzham_alpha8.dll $PSScriptRoot
}
finally { Pop-Location }
