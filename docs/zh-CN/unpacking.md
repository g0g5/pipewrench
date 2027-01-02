[首页](../../README_zhcn.md) · [English](../en/unpacking.md)

# 解包游戏资源

在 Windows x64 的 PowerShell 中使用 [pipewrench](installation.md)，无需游戏配置。先浏览索引，再确认将要写入的文件。请将 `D:\Assets` 和示例文件名替换为实际路径。

## 找到索引文件

| 资源包 | 入口与适用范围 |
| --- | --- |
| Valve VPK v1/v2 | 独立的 `.vpk` 文件或分卷包的 `*_dir.vpk` 索引 |
| 其他 VPK | 《Vampire: The Masquerade – Bloodlines》的 VPK 变体和《泰坦陨落》的 196610 版本。《泰坦陨落》随游戏分发的压缩卷尚未验证解包效果。 |
| FPX | 《Tactical Intervention》资源包，分卷索引为 `*_fdr.fpx` |
| GMA | 《Garry's Mod》插件，可根据元数据重建 `addon.json` |
| APK | 仅适用于《Fairy Tale Busters》的游戏资源包，不支持 Android 安装包。 |

将 `pak01_dir.vpk` 与 `pak01_000.vpk`、`pak01_001.vpk` 等编号数据卷放在同一目录。扫描目录时，这组文件按一个包处理。自带有效索引的编号文件也可能是独立包。

## 浏览包内路径

```powershell
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' --list
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' --list --json
```

目录树会显示可复制的路径。JSON 中的 `items[].entries[]` 保留索引顺序和重复条目。每项包含路径 `path` 和类型 `kind`，其中 `stored` 表示包内文件，`generated` 表示生成文件。即使缺少数据卷，仍可浏览索引。`--list` 可搭配 `--json`，不能与 `-o`、`--include` 或 `--dry-run` 同用。

## 提取模型和关联资源

假设索引中有 Source 模型 `mug.mdl`、配套的顶点和网格数据、材质文件 `materials/props/ceramic.vmt` 和 `materials/props/ceramic/` 下的纹理。请从实际索引复制路径，同时选中模型用到的 `.phy`、`.ani` 和其他纹理目录。如果这些资源分布在其他包中，对相应的包重复选择操作，沿用同一个输出根目录。

**写入时会覆盖目标路径上的同名文件。** 请选择独立的输出目录，先预演本次提取。

```powershell
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' -o 'D:\Assets\content' `
    --include 'models/props/mug.mdl' `
    --include 'models/props/mug.vvd' `
    --include 'models/props/mug.dx90.vtx' `
    --include 'materials/props/ceramic.vmt' `
    --include 'materials/props/ceramic/' --dry-run --json
```

检查各项的 `dependencies`（所需分卷）、`plannedOutputs`（相对于 `-o` 的输出路径）和 `plannedOverwrites`（将覆盖的路径）。预演会检查所选条目的数据范围和目标路径，不创建文件。正式解压或写入时仍可能失败。确认计划后，移除 `--dry-run` 执行提取。

```powershell
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' -o 'D:\Assets\content' `
    --include 'models/props/mug.mdl' `
    --include 'models/props/mug.vvd' `
    --include 'models/props/mug.dx90.vtx' `
    --include 'materials/props/ceramic.vmt' `
    --include 'materials/props/ceramic/'
```

提取后检查 `D:\Assets\content\models\props\mug.mdl`、同目录的关联文件、`D:\Assets\content\materials\props\ceramic.vmt` 和 `ceramic` 纹理目录。保留此结构，便于[反编译](decompilation.md)或[预览模型](pwmv.md)。

### 选择规则

- 重复使用 `--include` 可选择多个文件或子目录。文件路径精确匹配，目录路径以 `/` 或 `\` 结尾，包含所有下级条目。匹配忽略大小写，两种分隔符通用。多个条件选中同一条目时只处理一次。
- 使用相对于包根目录的路径。通配符、绝对路径和 `..` 均无效。若文件名与选项同名，例如 `--json`，可用 `--include=--json` 选取。
- 省略 `--include` 可解包全部内容。全量解包 GMA 或选中 `addon.json` 时会生成该文件。包内已有的同路径条目可能随后覆盖它。

## 合并多个资源包

```powershell
pipewrench upack -i 'D:\Assets\packages' -o 'D:\Assets\merged' --dry-run
pipewrench upack -i 'D:\Assets\packages' -o 'D:\Assets\merged'
```

指定目录时会递归扫描。先查看第一条命令的预演结果，再执行第二条。处理顺序按输入相对路径排序，忽略大小写，包内按索引顺序处理。所有包合并到同一棵输出目录树中。例如，`01-base\base.vpk` 和 `02-update\patch.vpk` 都包含 `models/props/mug.mdl` 时，最后一次成功写入的内容生效。`package_overwrite` 指出发生覆盖的两个包。要保留两份文件，请逐包解压到不同目录。

| 诊断 | 处理方法 |
| --- | --- |
| `unmatched_include` | 部分选择条件已命中。对照所有可读索引检查其余路径，注意目录末尾的分隔符。 |
| `no_matches` | 所有可读索引均无匹配项。命令未提取文件，退出码为 1。修正路径后重试。 |
| `missing_volume` 或 `unreadable_volume` | 补齐指定分卷或解除文件占用。只需准备选中条目依赖的卷。`affectedEntries` 表示受影响的已选条目数。 |
| 状态为 `partial` | 部分条目成功，部分失败。重试前检查该项的诊断和已提取的文件。 |

用 `pipewrench upack --help` 查看选项，批处理报告和退出码见[自动化指南](automation.md)。
