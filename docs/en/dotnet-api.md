[Home](../../README.md) · [简体中文](../zh-CN/dotnet-api.md)

# Use the .NET libraries

On Windows x64, install the .NET 11 SDK and get the [source tree](installation.md). Applications reference the Core projects directly. You can use them independently of the installed CLI tools.

| Project | Use it for |
| --- | --- |
| [Pipewrench.Core](../../src/Pipewrench.Core/Pipewrench.Core.csproj) | Listing or unpacking archives, decompiling models and reading game profiles |
| [Pwmv.Core](../../src/Pwmv.Core/Pwmv.Core.csproj) | Loading a model, changing its pose and camera, and rendering PNGs in process |

## Create a console project

From the repository root in PowerShell, create a sample app and add the references you need. The commands below include both for the full walkthrough.

```powershell
dotnet new console -f net11.0 -o .\artifacts\AssetDemo
dotnet add .\artifacts\AssetDemo reference .\src\Pipewrench.Core\Pipewrench.Core.csproj
dotnet add .\artifacts\AssetDemo reference .\src\Pwmv.Core\Pwmv.Core.csproj
```

Each C# block is a complete, separate `Program.cs`. Replace `artifacts\AssetDemo\Program.cs` with one block at a time, adapt the input paths and profile ID, then run the following commands from the repository root.

```powershell
dotnet build .\artifacts\AssetDemo -c Release
dotnet run --project .\artifacts\AssetDemo -c Release --no-build
```

## Inspect an index and preview extraction

`AssetOperations.List` reads archive entries. `Extract` with `DryRun: true` plans the selected outputs without creating files. Use the same [selection rules](unpacking.md) as `upack`. Omit `Includes` for the entire archive. An explicit empty list is invalid.

```csharp
using Pipewrench.Assets;

const string archive = @"D:\Assets\packages\pak01_dir.vpk";
var listing = AssetOperations.List(new(archive));
Check(listing);
foreach (var entry in listing.Items.SelectMany(item => item.Entries))
    Console.WriteLine($"{entry.Kind} {entry.Path}");

var plan = AssetOperations.Extract(new(archive, @"D:\Assets\content",
    DryRun: true, Includes: ["models/"]));
Check(plan);
foreach (var item in plan.Items)
{
    foreach (var path in item.PlannedOutputs ?? [])
        Console.WriteLine(path);
    foreach (var path in item.PlannedOverwrites ?? [])
        Console.WriteLine($"Overwrite {path}");
}

static void Check(AssetResult result)
{
    foreach (var d in result.Diagnostics.Concat(result.Items.SelectMany(i => i.Diagnostics)))
        Console.Error.WriteLine($"{d.Code} {d.Path} {d.Message}");
    if (result.Cancelled) throw new OperationCanceledException();
    if (result.HasErrors) throw new InvalidOperationException("Asset operation failed.");
}
```

After reviewing the plan, change `DryRun` to `false` to extract. **Both extraction and decompilation replace existing files at matching output paths.** Inspect `FilesWritten` and `Overwritten` on each item after a real run. The planned path lists are only populated for dry runs.

## Decompile a model

Keep the [required companions](decompilation.md) beside the main MDL. This example writes the available source files into `D:\Assets\single`. To preview first, add `DryRun: true` to the request.

```csharp
using Pipewrench.Assets;

var result = AssetOperations.Decompile(new(
    @"D:\Assets\content\models\props\mug.mdl", @"D:\Assets\single"));
foreach (var item in result.Items)
    Console.WriteLine($"{item.Input} {item.Status} {item.FilesWritten}");
foreach (var d in result.Diagnostics.Concat(result.Items.SelectMany(i => i.Diagnostics)))
    Console.Error.WriteLine($"{d.Code} {d.Path} {d.Message}");
if (result.Cancelled) throw new OperationCanceledException();
if (result.HasErrors) throw new InvalidOperationException("Check the decompilation diagnostics.");
```

All three operations run synchronously and accept an optional `CancellationToken` as the second argument. Invalid input roots or selectors can throw `ArgumentException` before a batch starts. Handle path and access exceptions at the call site. Once a batch starts, check both batch and item diagnostics. A `partial` item or cancellation can leave files already written. Warnings such as `unmatched_include` can appear even when `HasErrors` is false.

## Read the CLI's profiles

```csharp
using Pipewrench.Tools;

var store = ProfileStore.Load();
if (store.Profiles.TryGetValue("tf2", out var profile))
    Console.WriteLine($"{profile.Name()} {profile.Engine()} {profile.Directory()}");
else
    Console.WriteLine("No tf2 profile found.");
```

`Load()` reads `%USERPROFILE%\.config\pipewrench\profiles.toml`. Use [game tools](game-tools.md) to create profiles or check IDs. To isolate your app, use `ProfileStore.Load(@"D:\Assets\profiles.toml")`. A missing file yields an empty store. Loading an alternate store does not change the default profile file used by the viewer.

## Render a PNG in process

Use a local GoldSrc v10 model with its companions. `ModelViewer.Open` loads the scene without writing an image or starting a CLI worker. `RenderPng` below writes an 800×600 image and applies the new camera only after the PNG is saved. An existing output PNG is replaced.

```csharp
using Pwmv.Core;

var opened = ModelViewer.Open(@"D:\Assets\models\guard.mdl");
if (!opened.Succeeded) throw new InvalidOperationException(opened.Error.Message);
using var viewer = opened.Value;
var camera = viewer.State.Camera with { Yaw = 45 };
var shot = viewer.RenderPng(@"D:\Assets\preview\guard.png", 800, 600, camera: camera);
if (!shot.Succeeded) throw new InvalidOperationException(shot.Error.Message);
Console.WriteLine($"Revision {shot.Value.Revision}");
foreach (var warning in shot.Value.Warnings)
    Console.Error.WriteLine($"{warning.Code} {warning.Message}");
```

- For Source, follow the [viewer prerequisites](pwmv.md) and replace the call with `ModelViewer.Open(@"D:\Assets\content\models\props\mug.mdl", profile: "tf2", gameDir: @"D:\Assets\Team Fortress 2\tf")`. A virtual input such as `"game:models/player/scout.mdl"` also requires a profile.
- `viewer.State` is the last committed snapshot. On an animated model, `viewer.Set(pose: new ViewerPose(Frame: 0))` changes the pose without writing an image. Passing a pose or camera to `RenderPng` lets you commit the change together with the image. Rendering unchanged settings preserves the revision.
- Check `Succeeded` before accessing `Value` on every result, including `Set`. Failures, including cancellation, carry an `Error` with `Code`, `Message` and optional context such as `Stage` or `Path`. `using var` disposes the viewer and releases the scene and renderer even if an exception interrupts the example.
