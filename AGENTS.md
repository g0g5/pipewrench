## Overview

Pipewrench is a modern command-line alternative to Crowbar for Source and GoldSrc games. Written in C# on .NET 11, it lets people, AI agents, and automation scripts manage development tools per game, unpack game assets, and decompile models.

Pipewrench currently supports only Windows x64. Support for macOS and Linux may be added in the future.

## Tech Stack

- Language: C#
- Runtime / Framework: .NET 11 (`net11.0`)
- Key Dependencies: Tomlyn (TOML profiles), ValveKeyValue (Steam metadata), native LZHAM Alpha8 (Titanfall archives), xUnit (tests)
- Package Manager: NuGet

## Structural Map

```text
pipewrench/
|- pipewrench.csproj  # Builds the CLI, imports Tools/Tools.props, and copies native dependencies.
|- Program.cs         # Dispatches profile, tool, run, upack, and decompile.
|- Tools/             # Steam discovery, game profiles, tool configuration, and launch.
|- Assets/            # Batch processing, dry runs, output paths, and reports shared by upack and decompile.
|- Packages/          # Archive readers and extraction for upack.
|- Models/            # MDL version dispatch, companion files, and decompilation.
|  \- Studio/         # Version-specific readers and writers ported from Crowbar.
|- Native/            # LZHAM Alpha8 DLL, license, and rebuild script.
|- docs/design/       # CLI behavior and output contracts.
\- tests/             # xUnit tests and isolated CLI runner.
   |- Tools/          # Game discovery, profiles, and tool launch.
   |- Upack/          # Archive fixtures and extraction tests.
   \- Models/         # Model fixtures and reference outputs in Golden/.
```

## Commands

```powershell
# Build the project and check for type errors.
dotnet build

# Run the xUnit suite.
dotnet test tests

# Show CLI usage from the project root.
dotnet run
```

## Workflows

[No content yet.]

## Notes

[No content yet.]
