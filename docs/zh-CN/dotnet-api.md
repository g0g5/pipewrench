[首页](../../README_zhcn.md) · [English](../en/dotnet-api.md)

# 使用 .NET 库

在 Windows x64 上安装 .NET 11 SDK，获取[项目源码](installation.md)。应用程序直接引用 Core 项目即可使用相应功能，无需安装 CLI 工具。

| 项目 | 用途 |
| --- | --- |
| [Pipewrench.Core](../../src/Pipewrench.Core/Pipewrench.Core.csproj) | 浏览和解包资源、反编译模型、读取游戏配置 |
| [Pwmv.Core](../../src/Pwmv.Core/Pwmv.Core.csproj) | 在进程内加载模型、调整姿势和相机、渲染 PNG |

## 创建控制台项目

在仓库根目录打开 PowerShell，创建示例应用并按需添加引用。下列命令同时引用两个项目，便于运行全部示例。

```powershell
dotnet new console -f net11.0 -o .\artifacts\AssetDemo
dotnet add .\artifacts\AssetDemo reference .\src\Pipewrench.Core\Pipewrench.Core.csproj
dotnet add .\artifacts\AssetDemo reference .\src\Pwmv.Core\Pwmv.Core.csproj
```

每个 C# 代码块都是独立完整的 `Program.cs`。每次用其中一段替换 `artifacts\AssetDemo\Program.cs`，按实际情况修改路径和配置 ID，再从仓库根目录运行以下命令。

```powershell
dotnet build .\artifacts\AssetDemo -c Release
dotnet run --project .\artifacts\AssetDemo -c Release --no-build
```

## 浏览索引并预演解包

`AssetOperations.List` 读取包内条目。使用 `DryRun: true` 调用 `Extract` 可列出所选条目的输出计划，不创建文件。[选择规则](unpacking.md)与 `upack` 相同。省略 `Includes` 可选择整包，显式传入空列表会报错。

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

检查计划后，将 `DryRun` 改为 `false` 即可解包。**解包和反编译都会覆盖目标路径上的同名文件。** 正式执行后查看各项的 `FilesWritten` 和 `Overwritten`。计划路径列表仅在预演时提供。

## 反编译模型

将[所需关联文件](decompilation.md)放在主 MDL 同一目录。此例将可生成的源文件写入 `D:\Assets\single`。如需先预演，请在请求中添加 `DryRun: true`。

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

三个操作均同步执行，第二个参数可传入 `CancellationToken`。输入根路径或选择条件无效时，可能在批处理开始前抛出 `ArgumentException`。请在调用处处理路径和访问异常。批处理开始后，检查整批和各项的诊断。若出现 `partial` 或操作被取消，已写入的文件可能保留。即使 `HasErrors` 为假，也可能出现 `unmatched_include` 等警告。

## 读取 CLI 游戏配置

```csharp
using Pipewrench.Tools;

var store = ProfileStore.Load();
if (store.Profiles.TryGetValue("tf2", out var profile))
    Console.WriteLine($"{profile.Name()} {profile.Engine()} {profile.Directory()}");
else
    Console.WriteLine("No tf2 profile found.");
```

`Load()` 读取 `%USERPROFILE%\.config\pipewrench\profiles.toml`。可按[游戏工具指南](game-tools.md)创建配置或确认 ID。需要隔离应用配置时，可改用 `ProfileStore.Load(@"D:\Assets\profiles.toml")`。文件不存在时会得到空配置集。读取其他配置文件不会改变查看器使用的默认配置路径。

## 在进程内渲染 PNG

准备本地 GoldSrc v10 模型及关联文件。`ModelViewer.Open` 加载场景，不写入图片，也不启动 CLI 后台进程。下例使用 `RenderPng` 写入 800×600 的图片，成功保存后才应用新相机设置。目标路径已有的 PNG 会被替换。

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

- 对于 Source，请先满足[查看器的使用条件](pwmv.md)，再将调用替换为 `ModelViewer.Open(@"D:\Assets\content\models\props\mug.mdl", profile: "tf2", gameDir: @"D:\Assets\Team Fortress 2\tf")`。使用 `"game:models/player/scout.mdl"` 等虚拟路径也需要配置。
- `viewer.State` 是最近一次成功应用的状态快照。对于有动画的模型，`viewer.Set(pose: new ViewerPose(Frame: 0))` 可以调整姿势而无需写入图片。将姿势或相机参数传给 `RenderPng`，可在保存图片的同时应用更改。仅渲染当前状态会保留修订号。
- 每次调用（包括 `Set`）都应先检查 `Succeeded`，再读取 `Value`。失败或取消时，`Error` 包含 `Code`、`Message`，还可能包含 `Stage`、`Path` 等上下文。即使示例因异常中断，`using var` 也会释放查看器及其持有的场景和渲染器。
