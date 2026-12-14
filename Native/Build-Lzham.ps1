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
    $files = Get-ChildItem lzhamdecomp\*.cpp,lzhamcomp\*.cpp -Exclude '*pthreads*'
    $objects = $files | ForEach-Object { $_.BaseName + '.obj' }
    $flags = '/nologo /O2 /MT /EHsc /MP /DWIN32 /D_CRT_SECURE_NO_WARNINGS /Iinclude /Ilzhamdecomp /Ilzhamcomp'.Split(' ')
    cl @flags /c $files.FullName
    if ($LASTEXITCODE) { throw 'LZHAM compilation failed.' }
    cl @flags /LD /DLZHAM_EXPORTS lzhamdll\lzham_api.cpp $objects /link /out:lzham_alpha8.dll
    if ($LASTEXITCODE) { throw 'LZHAM DLL link failed.' }

    # Native AOT needs the implementation, not the DLL import library.
    cl @flags /c lzhamdll\lzham_api.cpp
    if ($LASTEXITCODE) { throw 'LZHAM static API compilation failed.' }
    lib /nologo /out:lzham_alpha8_static.lib lzham_api.obj $objects
    if ($LASTEXITCODE) { throw 'LZHAM static library build failed.' }
    Copy-Item lzham_alpha8.dll $PSScriptRoot
    Copy-Item lzham_alpha8_static.lib $PSScriptRoot
}
finally { Pop-Location }
