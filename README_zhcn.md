[English](README.md) · [简体中文](README_zhcn.md)

# Pipewrench

这两个命令行工具适用于 **Windows x64 上的 Source 和 GoldSrc 游戏**，可以按需分别安装。

| 命令 | 用途 |
| --- | --- |
| `pipewrench` | 管理游戏配置、启动开发工具、解包资源和反编译 MDL 模型。 |
| `pwmv` | 检查模型、调整姿势和相机、保存 PNG 预览图。 |

## 安装

[获取源码](docs/zh-CN/installation.md)，在仓库根目录打开 PowerShell。为每个命令选择一种安装方式。

### .NET 全局工具

在装有 **.NET 11 SDK** 的电脑上统一打包，然后按需执行对应的安装命令。

```powershell
dotnet pack -c Release
dotnet tool install --global pipewrench --source .\artifacts\tools
dotnet tool install --global pwmv --source .\artifacts\tools
```

### Native AOT 单文件

若希望在未安装 .NET 的目标机上运行，可在装有 **.NET 11 SDK、MSVC 和 Windows SDK** 的构建机上分别发布所需的程序。

```powershell
dotnet publish src/Pipewrench.Cli -c Release -r win-x64 -p:PublishAot=true
dotnet publish src/Pwmv.Cli -c Release -r win-x64 -p:PublishAot=true
```

将 `dist\pipewrench.exe` 或 `dist\pwmv.exe` 复制到目标机上已加入 `PATH` 的目录。

重新打开 PowerShell，确认已安装的命令能列出子命令。

```powershell
pipewrench --help
pwmv --help
```

## 快速开始

请将 `D:\Assets` 下的示例路径换成自己的文件和输出目录。

### 启动 Hammer

在交互式终端中扫描，用 ↑/↓ 和空格选择游戏，按 Enter 保存。将 `tf2`（Team Fortress 2）换成 `profile list` 列出的配置 ID。确认 `hammer` 状态为 `Ready` 后，再执行最后一条命令打开编辑器。

```powershell
pipewrench profile scan
pipewrench profile list
pipewrench tool list -p tf2
pipewrench run hammer -p tf2
```

### 解包 VPK

解包和反编译都无需游戏配置，且都会**覆盖同路径文件**。请分别指定独立的输出目录，用 `--dry-run` 预演写入。

```powershell
pipewrench upack -i 'D:\Assets\pak01_dir.vpk' --list
pipewrench upack -i 'D:\Assets\pak01_dir.vpk' -o 'D:\Assets\unpacked' --dry-run
pipewrench upack -i 'D:\Assets\pak01_dir.vpk' -o 'D:\Assets\unpacked'
```

第一条命令列出索引。请把编号分卷放在索引旁，最后一条命令会将完整目录树解包到 `unpacked`。

### 反编译 MDL 模型

若包内有 `models\` 目录，请将 `.vvd`、`.vtx` 等关联文件保留在对应的 `.mdl` 旁。以下命令递归扫描模型目录，将 QC 脚本、SMD 等源文件写入 `source`。

```powershell
pipewrench decompile -i 'D:\Assets\unpacked\models' -o 'D:\Assets\source'
```

### 生成 PNG 预览图

准备一个本地 **GoldSrc v10** 模型及其关联文件。`open` 写入或替换 `guard.png` 并返回会话 ID。将该 ID 传给 `close` 即可释放资源，保留图片。

```powershell
$model = pwmv open -i 'D:\Assets\models\guard.mdl' -o 'D:\Assets\guard.png' --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw $model.error }
$model.session
$model.image.path
pwmv close -s $model.session
```

Source 模型需要游戏配置。配置方法、动画和截图操作见[完整查看器会话示例](docs/zh-CN/pwmv.md)。

## 帮助与指南

可查询具体命令或操作的帮助。在项目目录中运行 `install-skill` 可安装或替换随附的 Agent 技能。

```powershell
pipewrench upack --help
pipewrench tool add --help
pwmv set --help
pipewrench install-skill
```

| 任务 | 指南 |
| --- | --- |
| 单独构建、配置 `PATH`、更新或卸载 | [安装与部署](docs/zh-CN/installation.md) |
| 配置游戏和模组、启动 Hammer 或 StudioMDL | [游戏工具](docs/zh-CN/game-tools.md) |
| 查看资源包格式、选择性提取文件 | [解包](docs/zh-CN/unpacking.md) |
| 核对 MDL 版本、还原模型源文件 | [反编译](docs/zh-CN/decompilation.md) |
| 检查模型、调整相机、生成拼图 | [模型查看器](docs/zh-CN/pwmv.md) |
| 编写批处理脚本、交换 JSON、处理错误 | [自动化](docs/zh-CN/automation.md) |
| 从 C# 调用两个 Core 库 | [.NET API](docs/zh-CN/dotnet-api.md) |

## 许可

Pipewrench 基于 ZeqMacaw 的 [Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d)。两个工具均采用 [CC BY-SA 3.0 未本地化版](LICENSE.txt) 许可。

第三方许可详见 [Tomlyn 和 ValveKeyValue](LICENSE.txt)、[LZHAM Alpha8](Native/LZHAM-LICENSE.txt)、[Vortice 和 SharpGen](src/Pwmv.Core/Rendering/THIRD-PARTY-NOTICES.txt) 的声明。Native AOT 可执行文件内嵌适用的许可和声明，包括 .NET 的相关文件。
