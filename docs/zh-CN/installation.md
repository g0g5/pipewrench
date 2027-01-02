[中文首页](../../README_zhcn.md) · [English](../en/installation.md)

# 在 Windows x64 上安装 Pipewrench 和 pwmv

需要启动游戏工具、解包或反编译时，安装 `pipewrench`。需要检查模型和生成 PNG 时，安装 `pwmv`。两个包独立编号，各自安装同名命令。预览本地 GoldSrc v10 模型只需 `pwmv`。预览 Source 模型时，可用 `pipewrench` 建立[游戏配置](game-tools.md)。

| 安装方式 | 构建机 | 目标机 |
| --- | --- | --- |
| .NET 全局工具 | .NET 11 SDK | 安装需要 .NET 11 SDK，运行需要其附带的 .NET 11 运行时。 |
| Native AOT 单文件 | .NET 11 SDK、MSVC x64 工具和 Windows SDK | 每个工具复制一个 EXE，无需安装 .NET。 |

构建机和目标机均使用 Windows x64。构建 Native AOT 时，在 Visual Studio Installer 中选择**使用 C++ 的桌面开发**工作负载，确保包含 MSVC 和 Windows SDK。查看器需要 Windows 提供 Direct3D 11，支持回退到 WARP 软件渲染。

## 获取源码

在构建机安装 [x64 版 .NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)。用 Git 克隆仓库，在包含 `Pipewrench.slnx` 的根目录用 PowerShell 执行后续构建命令。首次构建会从 NuGet 还原依赖。

```powershell
git clone https://github.com/g0g5/pipewrench.git
Set-Location .\pipewrench
dotnet --version
```

确认 SDK 版本为 11.x。已有源码时，直接进入仓库根目录即可。

## 为当前用户安装全局工具

统一打包到 `artifacts\tools`，然后在目标机按需执行安装命令。若两台电脑不同，请复制工具包，并将 `--source` 指向存放 `.nupkg` 文件的目录。

```powershell
dotnet pack -c Release
dotnet tool install --global pipewrench --source .\artifacts\tools
dotnet tool install --global pwmv --source .\artifacts\tools
dotnet tool list --global
```

只需单个包时，可从下面选择一行替代上面的打包命令。单独打包 `pipewrench` 会跳过查看器及其着色器编译。

```powershell
dotnet pack src/Pipewrench.Cli -c Release
dotnet pack src/Pwmv.Cli -c Release
```

## 发布 Native AOT 单文件

两个项目独立发布。在构建机按需执行其中一条或两条命令。

```powershell
dotnet publish src/Pipewrench.Cli -c Release -r win-x64 -p:PublishAot=true
dotnet publish src/Pwmv.Cli -c Release -r win-x64 -p:PublishAot=true
```

将 `dist\pipewrench.exe` 或 `dist\pwmv.exe` 复制到目标机上的固定目录，例如 `D:\Assets\bin`。请将游戏资源和输出文件另存到其他目录。

## 配置 PATH 并验证

打开新的 PowerShell 窗口。若系统找不到命令，在 Windows 的**环境变量**中将启动程序所在的**目录**加入用户 `Path`，然后重新打开 PowerShell。全局工具使用 `%USERPROFILE%\.dotnet\tools`，单文件使用复制 EXE 时选择的目录。若只想在当前窗口试用，按安装方式选择一行执行。

```powershell
$env:Path = "$HOME\.dotnet\tools;$env:Path"
$env:Path = "D:\Assets\bin;$env:Path"
```

对已安装的工具逐一检查首个匹配路径，并确认能看到子命令列表。`-All` 可按搜索顺序列出同名程序。

```powershell
Get-Command pipewrench -All
pipewrench --help
Get-Command pwmv -All
pwmv --help
```

接下来可以尝试[启动 Hammer](game-tools.md)、[解包 VPK](unpacking.md)、[反编译模型](decompilation.md)或[保存预览图](pwmv.md)。

## 更新、重装或卸载

先用 `pwmv list` 列出会话，将自己的会话 ID 逐一代入 `pwmv close -s <id>` 关闭。迁移到其他电脑前请备份[游戏配置](game-tools.md)。

**全局工具**可先更新源码（在工作区干净的 main 分支上运行 `git pull --ff-only`），重新打包后按需更新有新版本的已安装包。

```powershell
dotnet pack -c Release
dotnet tool update --global pipewrench --source .\artifacts\tools
dotnet tool update --global pwmv --source .\artifacts\tools
```

卸载时只执行相应的一行。若重装版本号未变的构建，先卸载，再执行上文对应的 `dotnet tool install` 命令。使用 [Agent 技能](automation.md)时，更新后请在原项目中重新运行 `pipewrench install-skill`。

```powershell
dotnet tool uninstall --global pipewrench
dotnet tool uninstall --global pwmv
```

**Native AOT 单文件**可从所需版本的源码重新发布，替换原 EXE 即可更新或重装。卸载时删除对应 EXE，确认没有其他命令使用该目录后再移除其 `Path` 条目。两种卸载方式都会保留 `~\.config\pipewrench\profiles.toml`。

## 常见故障

| 现象 | 排查方式 |
| --- | --- |
| SDK 不支持 `net11.0` 或缺少运行时 | 用 `dotnet --list-sdks` 和 `dotnet --list-runtimes` 确认已安装 x64 版 .NET 11，安装后重开终端。 |
| 找不到包或版本不符 | 用 `Get-ChildItem .\artifacts\tools` 检查产物。指定目标包所在目录，若有多个版本，追加 `--version` 和确切版本号。 |
| 缺少查看器着色器编译器 | 执行 `dotnet restore src/Pwmv.Cli`，确认 NuGet 可还原 `Microsoft.Windows.SDK.CPP`。着色器在构建时编译并嵌入。 |
| 缺少本机链接器或 Windows 库 | 检查 Visual Studio 的 C++ 工作负载、x64 构建工具和 Windows SDK，再执行发布命令。 |
