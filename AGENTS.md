## Overview

Pipewrench and pwmv are Windows x64 tools written in C# on .NET 11 for managing Source and GoldSrc development tools, unpacking archives, decompiling models and rendering model previews.

## Tech Stack

- Language: C#
- Runtime / Framework: .NET 11 (`net11.0`)
- Key Dependencies: Tomlyn, ValveKeyValue, native LZHAM Alpha8, Vortice (Direct3D 11 and DXGI), xUnit
- Package Manager: NuGet

## Structural Map

```text
pipewrench/
|- Pipewrench.slnx               # Both products and their tests
|- Directory.Build.props         # Repository root and shared .NET defaults
|- src/
|  |- Pipewrench.Cli/            # Arguments, prompts, reports, exit codes and bundled skill
|  |- Pipewrench.Core/           # Profiles, tool launches, asset batches and archive operations
|  |  \- Models/                 # Shared Studio readers and data, writers under Decompilation/
|  |- Pwmv.Cli/                  # Viewer commands, terminal output and worker startup
|  \- Pwmv.Core/                 # In-process viewer, sessions, resources and animation
|     \- Rendering/              # D3D11 renderer and HLSL build rules
|- Native/                       # LZHAM DLL, static library, license and rebuild script
|- scripts/                      # Shader incremental build checks
|- docs/en/, docs/zh-CN/         # Paired user guides linked from each README
|- docs/design/                  # CLI contracts and implementation notes
\- tests/
   |- Pipewrench.Tests/          # Tools, archives and golden decompilation tests
   |- Pwmv.Tests/                # Viewing, compatibility, architecture and documentation tests
   |- Shared/                    # Authored fixtures and process helpers
   \- Consumers/                 # Test hosts compiled against each Core library
```

## Commands

```powershell
# Build and test both products from the repository root.
dotnet build -c Release
dotnet test -c Release

# Run one product's suite.
dotnet test tests/Pipewrench.Tests -c Release
dotnet test tests/Pwmv.Tests -c Release

# Check shader dependency tracking after changes to the rendering build (PowerShell 7.3+).
pwsh -NoProfile -File ./scripts/Test-ShaderIncremental.ps1

# Run the CLI for the product you are changing.
dotnet run --project src/Pipewrench.Cli -- --help
dotnet run --project src/Pwmv.Cli -- --help

# Pack both tools into artifacts/tools.
dotnet pack -c Release

# Publish either standalone EXE to dist/ with MSVC and the Windows SDK installed.
dotnet publish src/Pipewrench.Cli -c Release -r win-x64 -p:PublishAot=true
dotnet publish src/Pwmv.Cli -c Release -r win-x64 -p:PublishAot=true
```

## Workflows

[No content yet.]

## Notes

[No content yet.]
