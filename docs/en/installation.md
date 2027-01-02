[English home](../../README.md) · [简体中文](../zh-CN/installation.md)

# Install Pipewrench and pwmv on Windows x64

Install `pipewrench` to launch game tools, unpack archives or decompile models. Install `pwmv` for model inspection and PNGs. Each package has its own version and installs the command of the same name. A local GoldSrc v10 preview only needs `pwmv`. Use `pipewrench` to set up a [game profile](game-tools.md) for Source previews.

| Method | Build PC | Target PC |
| --- | --- | --- |
| .NET global tool | .NET 11 SDK | .NET 11 SDK to install and the .NET 11 runtime to run it. The SDK includes the runtime. |
| Native AOT executable | .NET 11 SDK, MSVC x64 tools and Windows SDK | Copy one EXE per tool. No .NET installation needed. |

Use Windows x64 on both machines. For Native AOT, select **Desktop development with C++** in Visual Studio Installer and include the MSVC and Windows SDK components. For the viewer, Windows must provide Direct3D 11. It can fall back to WARP software rendering.

## Get the source

Install the [x64 .NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) on the build PC. Clone with Git and run the remaining build commands in PowerShell from the directory containing `Pipewrench.slnx`. The first build restores dependencies from NuGet.

```powershell
git clone https://github.com/g0g5/pipewrench.git
Set-Location .\pipewrench
dotnet --version
```

Check for an 11.x SDK. If you already have the source, start in its root directory.

## Install global tools for the current user

Pack both commands into `artifacts\tools`. On the target PC run just the install lines you need. If the PCs differ, copy the packages and point `--source` at the directory containing the `.nupkg` files.

```powershell
dotnet pack -c Release
dotnet tool install --global pipewrench --source .\artifacts\tools
dotnet tool install --global pwmv --source .\artifacts\tools
dotnet tool list --global
```

To build just one package, replace the first command with the corresponding line below. Packing `pipewrench` alone skips the viewer and its shader build.

```powershell
dotnet pack src/Pipewrench.Cli -c Release
dotnet pack src/Pwmv.Cli -c Release
```

## Publish a Native AOT executable

Each project publishes independently. Run either or both commands on the build PC.

```powershell
dotnet publish src/Pipewrench.Cli -c Release -r win-x64 -p:PublishAot=true
dotnet publish src/Pwmv.Cli -c Release -r win-x64 -p:PublishAot=true
```

Copy `dist\pipewrench.exe` or `dist\pwmv.exe` to a stable directory on the target PC, such as `D:\Assets\bin`. Keep game content and output directories separate from these executables.

## Set PATH and verify

Open a new PowerShell window. If Windows cannot find a command, add the **directory** containing the launcher to your user `Path` in **Environment Variables**, then reopen PowerShell. Use `%USERPROFILE%\.dotnet\tools` for global tools or the directory you chose for the EXE. To try either location in the current window only, run the matching line.

```powershell
$env:Path = "$HOME\.dotnet\tools;$env:Path"
$env:Path = "D:\Assets\bin;$env:Path"
```

For each installed tool, verify the first resolved path and look for the command list. `-All` reveals duplicate installations in search order.

```powershell
Get-Command pipewrench -All
pipewrench --help
Get-Command pwmv -All
pwmv --help
```

Try [launching Hammer](game-tools.md), [unpacking a VPK](unpacking.md), [decompiling a model](decompilation.md) or [saving a preview](pwmv.md).

## Update, reinstall or remove

Close your active viewer sessions first. Use `pwmv list` and run `pwmv close -s <id>` for each of your session IDs. Back up [game profiles](game-tools.md) before moving to another PC.

**Global tools.** Update your checkout (for a clean clone on the main branch, `git pull --ff-only`), repack, then update each installed package that has a newer version.

```powershell
dotnet pack -c Release
dotnet tool update --global pipewrench --source .\artifacts\tools
dotnet tool update --global pwmv --source .\artifacts\tools
```

To remove a command, run its uninstall line. To reinstall a build with the same version, uninstall it first and repeat the corresponding `dotnet tool install` command above. If you use the [agent skill](automation.md), rerun `pipewrench install-skill` in the original project after updating.

```powershell
dotnet tool uninstall --global pipewrench
dotnet tool uninstall --global pwmv
```

**Native AOT.** Republish from the desired source and replace the old EXE to update or reinstall. To remove it, delete that EXE. Remove the directory from `Path` only if no other command needs it. Both methods leave `~\.config\pipewrench\profiles.toml` in place.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| SDK cannot target `net11.0` or the runtime is missing | Check `dotnet --list-sdks` and `dotnet --list-runtimes` for x64 .NET 11. Reopen the terminal after installation. |
| Package missing or wrong version | Check `Get-ChildItem .\artifacts\tools`. Use the directory containing the intended package and add `--version` with its exact version if several builds are present. |
| Viewer shader compiler missing | Run `dotnet restore src/Pwmv.Cli` and check NuGet access to `Microsoft.Windows.SDK.CPP`. Shaders are compiled during the build and embedded. |
| Native linker or Windows libraries missing | Check the Visual Studio C++ workload, x64 build tools and Windows SDK, then retry the publish command. |
