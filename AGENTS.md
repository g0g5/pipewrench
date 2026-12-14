## Overview

Pipewrench is a modern command-line alternative to Crowbar for Source and GoldSrc games. Written in C# on .NET 11, it lets people, AI agents, and automation scripts manage development tools per game, unpack game assets, and decompile models.

Pipewrench currently supports only Windows. Support for macOS and Linux may be added in the future.

## Tech Stack

- Language: C#
- Runtime / Framework: .NET 11 (`net11.0`)
- Key Dependencies: .NET standard libraries
- Package Manager: NuGet

## Structural Map

```text
pipewrench/
|- pipewrench.csproj  # Defines the executable, target framework, and compiler settings.
\- Program.cs         # CLI entry point.
```

## Commands

```powershell
# Build the project and check for type errors.
dotnet build

# Run the CLI from the project root.
dotnet run
```

## Workflows

[No content yet.]

## Notes

[No content yet.]
