# Pipewrench

在 Windows x64 上为 Source 与 GoldSrc 游戏管理开发工具、解包资源和反编译模型。要在任意目录使用 `pipewrench`，见[发布与安装](#发布与安装)。使用 .NET 11 SDK 在仓库根目录运行：

```powershell
dotnet build
dotnet test tests
dotnet run -- profile scan --dry-run --json
```

## 配置工具

```powershell
dotnet run -- profile scan
dotnet run -- tool list -p tf2
dotnet run -- run hammer -p tf2 --dry-run
dotnet run -- run studiomdl -p tf2 -- 'D:\Models\example.qc'
```

扫描时用方向键查看游戏，空格切换，Enter 应用，Esc 取消。手动安装的游戏可用 `profile create` 创建环境。配置保存在 `~/.config/pipewrench/profiles.toml`。要查看更新会如何影响当前快照，运行 `profile refresh <id> --dry-run`。脚本调用和配置导入导出见[工具管理](docs/design/game-tool-management.md)。

## 解包与反编译

```powershell
dotnet run -- upack -i '.\packages\pak01_dir.vpk' -o '.\assets' --dry-run --json
dotnet run -- upack -i '.\packages\pak01_dir.vpk' -o '.\assets'
dotnet run -- decompile -i '.\assets\models' -o '.\source'
```

两条命令均可独立运行。输出目录中已有的同名文件会被替换。多个包写到同一路径时，后一次成功写入的内容生效；两个模型要写同一文件时，后一个模型整组跳过。退出码 `1` 表示存在未完成项或没有输入，`2` 表示调用错误，`130` 表示已取消。详见[格式、输出与结果报告](docs/design/asset-unpacking-and-model-decompilation.md)。

## 兼容性验证范围

基准为 [Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d) 的全新设置。测试输入由仓库内的 C# 夹具构造。

- 94 个游戏模板的名称与工具路径已对照上游预设，并使用隔离的 Steam 清单验证了首次扫描与重复扫描。
- VPK v1/v2、VTMB、FPX、GMA、APK 与 Titanfall 196610 的 7 组样本共 8 个文件，与上游全选解包的相对路径及字节一致。Titanfall 压缩块由上游 x86 Alpha8 编码器生成。
- MDL 10 的内嵌纹理及外置纹理与序列组、MDL 48 纯动画、MDL 49 多 LOD 网格共 4 组样本。14 个对照产物保存在 `tests/Models/Golden`，文本比较仅忽略首行工具来源注释。

### 尚未验证

- 94 款游戏的实际安装和工具启动，以及真实 Titanfall 游戏压缩分卷。
- MDL 6、2531、27–32、35–37、44–47、52–56、58–59 的完整产物。现有用例验证了这些版本的分派与截断输入处理。
- 含 PHY、有效外置 ANI、VTA 或 VRD 的模型与上游的完整产物对照。

## 发布与安装

以下命令均在仓库根目录执行。安装后，可将上面示例中的 `dotnet run --` 替换为 `pipewrench`。

### Native AOT 单文件

构建机需要 Visual Studio 的“使用 C++ 的桌面开发”工作负载和 Windows SDK。

```powershell
dotnet publish -c Release -r win-x64 -p:PublishAot=true
```

将 `dist\pipewrench.exe` 复制到 `PATH` 中的任意目录即可。EXE 已静态链接 LZHAM Alpha8，并嵌入许可文件，目标机器无需安装 .NET。

### .NET 全局工具

```powershell
dotnet pack -c Release
dotnet tool install --global pipewrench --source .\artifacts\tools
```

安装后直接运行 `pipewrench`。若要替换已安装的同版本工具，先运行 `dotnet tool uninstall --global pipewrench`，再执行上述命令。

### 依赖 .NET 运行时的目录发布

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o .\artifacts\publish
```

将整个 `artifacts\publish\` 目录部署到已安装 .NET 11 运行时的机器，运行其中的 `pipewrench.exe`。

## 原生库与许可

仓库已包含 x64 LZHAM Alpha8 的静态库和 DLL。要重建两者，在 x64 Visual Studio 开发者 PowerShell 中运行 `.\Native\Build-Lzham.ps1 -Source <lzham_alpha 源码仓库路径>`。

基于 ZeqMacaw 的 Crowbar 移植，采用 [CC BY-SA 3.0 Unported](LICENSE.txt)。第三方组件许可见 [LICENSE.txt](LICENSE.txt) 和 [LZHAM-LICENSE.txt](Native/LZHAM-LICENSE.txt)。
