# Pipewrench

[English](README.md) · 简体中文

Pipewrench 是 [Crowbar](https://github.com/ZeqMacaw/Crowbar) 的命令行替代工具，适用于 **Windows x64**。你可以为不同的 Source 和 GoldSrc 游戏分别配置和启动开发工具，也可以解包游戏资源、反编译模型。

## 构建与安装

安装 **.NET 11 SDK**，在仓库根目录打开 PowerShell，选择以下一种方式安装。

### 安装为 .NET 全局工具

在本机开发时，推荐使用这种方式：

```powershell
dotnet pack -c Release
dotnet tool install --global pipewrench --source .\artifacts\tools
```

安装后，在任意目录运行 `pipewrench` 即可查看可用命令。如需重新安装同一版本，先运行 `dotnet tool uninstall --global pipewrench`。

### 构建独立可执行文件

目标机器无需安装 .NET。构建时需要安装 Visual Studio 的“使用 C++ 的桌面开发”工作负载和 Windows SDK。

```powershell
dotnet publish -c Release -r win-x64 -p:PublishAot=true
```

将 `dist\pipewrench.exe` 复制到 `PATH` 中的任意目录即可。

### 部署到已安装 .NET 11 运行时的机器

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o .\artifacts\publish
```

将整个 `artifacts\publish\` 目录复制到目标机器，并将该目录加入 `PATH`。

## 查看命令帮助

用 `-h` 或 `--help` 查看命令总览。将任一选项放在命令或具体操作之后，即可查看相应的参数和选项。

```powershell
pipewrench --help
pipewrench upack -h
pipewrench help upack          # 等同于 pipewrench upack -h
pipewrench tool add --help
```

查看帮助时，Pipewrench 输出纯文本并以退出码 0 结束，不执行命令。即使同时指定 `--json`，帮助仍以纯文本显示。在 `pipewrench run hammer -- --help` 中，`--help` 会传给 Hammer。

## 安装 Agent 技能

在项目目录运行 `pipewrench install-skill`，即可为 Agent 安装游戏配置管理、工具调用、资源解包和模型反编译的操作指南。加上 `--global` 可安装到用户目录，供所有项目使用。用 `--agent` 指定名称时，省略开头的点。

```powershell
pipewrench install-skill                         # .\.agents\skills\pipewrench\SKILL.md
pipewrench install-skill --agent codex           # .\.codex\skills\pipewrench\SKILL.md
pipewrench install-skill --global                # ~\.agents\skills\pipewrench\SKILL.md
pipewrench install-skill --global --agent codex  # ~\.codex\skills\pipewrench\SKILL.md
```

升级 Pipewrench 后，重新运行同一命令即可用内嵌版本覆盖 `SKILL.md`。

## 当前支持范围

| 功能 | 支持范围 |
| --- | --- |
| 工具管理 | 内置 94 个 Steam 游戏配置模板，也可为手动安装的游戏和模组创建自定义配置。可用工具取决于本机安装情况。 |
| VPK 解包 | Valve VPK v1/v2（单包和分卷）、Vampire: The Masquerade – Bloodlines 的 VPK 变体和 Titanfall 的 VPK 196610。尚未验证 Titanfall 游戏自带的压缩分卷。 |
| 其他资源包解包 | FPX（Tactical Intervention）、GMA（Garry's Mod）、APK（仅限 Fairy Tale Busters）。 |
| 模型反编译 | 已验证的样例包括带内嵌或外置纹理的 GoldSrc MDL 10、仅含动画的 MDL 48，以及带多级细节网格的 MDL 49。 |

Pipewrench 还可识别 MDL 6、27–32、35–37、44–47、52–56、58–59 和 2531，但尚未验证这些版本的完整反编译结果。

## 按游戏启动开发工具

扫描 Steam 游戏库，创建并查看游戏配置：

```powershell
pipewrench profile scan
pipewrench profile list
```

扫描时用 ↑/↓ 移动，按空格键切换选中状态，按 Enter 应用，按 Esc 取消。手动安装的游戏或模组可用 `pipewrench profile create` 创建配置。

下面以 Team Fortress 2（`tf2`）为例。使用其他游戏时，请将 `tf2` 换成列表中对应的配置 ID。如果工具列表中 Hammer 的状态为 `Ready`，可先用 `--dry-run` 预览启动参数，再去掉该选项启动 Hammer：

```powershell
pipewrench tool list -p tf2
pipewrench run hammer -p tf2 --dry-run
pipewrench run hammer -p tf2
```

`--` 后的参数会直接传给工具。例如，用 StudioMDL 编译模型：

```powershell
pipewrench run studiomdl -p tf2 -- 'D:\Models\example.qc'
```

配置保存在 `~/.config/pipewrench/profiles.toml`。添加自定义工具、刷新配置和导入导出 JSON 的方法见[游戏开发工具管理](docs/design/game-tool-management.md)。

## 解包资源与反编译模型

两条命令均可独立运行，无需创建游戏配置。用 `-i` 指定文件或目录，目录会递归扫描。要提取一个模型及其材质，可以先浏览资源包，再复制包内路径进行预览。

```powershell
pipewrench upack -i '.\packages\pak01_dir.vpk' --list
pipewrench upack -i '.\packages\pak01_dir.vpk' --list --json
pipewrench upack -i '.\packages\pak01_dir.vpk' -o '.\assets' --include 'models/props/chair.mdl' --include 'materials/props/chair/' --dry-run --json
```

`--list` 显示目录树，加上 `--json` 后可从各包的 `items[].entries` 读取路径 `path` 和类型 `kind`。直接浏览 `pak01_dir.vpk` 无需输出目录，也不会打开数据卷，因此缺卷时仍能列出包内路径。`--dry-run` 会检查输出位置和选中条目所需的分卷。核对 `plannedOutputs` 和 `plannedOverwrites` 后，去掉 `--dry-run` 即可解包。

可重复使用 `--include` 精确选择文件，或用末尾带 `/` 的路径选择整个目录。匹配时忽略大小写，`/` 和 `\` 通用。选择范围重叠时，每个条目只处理一次。GMA 仅在全量解包或选中 `addon.json` 时生成该文件。仅部分路径匹配时，`unmatched_include` 会指出其余路径。整个批次均未匹配时，程序报告 `no_matches`，不写入文件，退出码为 1。

省略 `--include` 即可全量解包。解包和反编译时，请用 `-o` 指定单独的输出目录。Pipewrench 会**覆盖输出目录中同一路径下的已有文件**。

```powershell
pipewrench upack -i '.\packages\pak01_dir.vpk' -o '.\assets'
pipewrench decompile -i '.\assets\models' -o '.\source'
```

请将 `.vvd`、`.vtx` 等关联文件与 `.mdl` 放在同一目录。反编译后，可在 `.\source` 中找到 QC 脚本、SMD 网格和动画等源文件，具体内容取决于模型。

多个资源包写入同一路径时，以最后一次成功写入的内容为准。两个模型要生成同一文件时，Pipewrench 会跳过后一个模型。若要保留两份结果，可将跳过的模型单独反编译到另一目录。

输出路径、JSON 报告和退出码详见[资源解包与模型反编译](docs/design/asset-unpacking-and-model-decompilation.md)。

## 许可

Pipewrench 基于 ZeqMacaw 的 [Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d) 移植，采用 [CC BY-SA 3.0 Unported](LICENSE.txt) 许可。第三方组件许可见 [LICENSE.txt](LICENSE.txt) 和 [LZHAM-LICENSE.txt](Native/LZHAM-LICENSE.txt)。
