# 资源解包与模型反编译：命令行交互设计

用 `upack` 将资源包解到工作目录，再把其中的模型目录交给 `decompile`，即可得到 QC、网格、动画等源文件。两条命令可以独立使用，无需安装 Crowbar、启动游戏或选择 Profile。

```powershell
# 解包一个分卷资源包，再批量反编译其中的模型
pipewrench upack -i '.\packages\pak01_dir.vpk' -o '.\assets'
pipewrench decompile -i '.\assets\models' -o '.\source'

# 单独处理一个模型
pipewrench decompile --input '.\assets\models\props\chair.mdl' --output '.\chair-src'
```

以 [Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/releases/tag/v0.74)（[源码版本 0d46f3b](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d)）为兼容基准。文件格式、关联文件查找、转换选项、产物内容和文件命名以该版本的源码及全新配置为准。Pipewrench 负责输入发现、输出位置、批量任务顺序和结果报告。

## 1. 指定输入与输出

```text
pipewrench upack     -i <file|directory> --list [--json]
pipewrench upack     -i <file|directory> -o <directory> [--include <path>]... [--dry-run] [--json]
pipewrench decompile -i <file|directory> -o <directory> [--dry-run] [--json]
```

| 参数 | 行为 |
| --- | --- |
| `-i`、`--input` | 必填，指定一个文件或目录。文件直接处理，目录递归扫描 |
| `-o`、`--output` | 解包、反编译及其预览必填，指定产物根目录。实际写入时按需创建 |
| `--list` | 仅限 `upack`，浏览包内目录。可加 `--json`，与 `-o`、`--dry-run`、`--include` 互斥 |
| `--include <path>` | 仅限 `upack`，可重复指定包内文件或目录，省略时提取全部条目 |
| `--dry-run` | 只读预览输入、依赖、目标位置及可判定的冲突 |
| `--json` | 将列表、预览或执行结果作为一个 JSON 对象输出 |

`-i` 和 `-o` 的相对路径以当前工作目录为基准，`--include` 的路径以各包根目录为基准。参数不足时直接报告缺失项。两个命令都同步执行，不需要用户确认覆盖。预览和结构化输出沿用[游戏开发工具管理](game-tool-management.md)的交互约定。

显式指定文件时，扩展名不受支持或文件头无效均报错。目录扫描按扩展名筛选，忽略大小写和无关文件；候选文件解析失败时单独报告。先确定本批输入，再开始写入。扫描范围仅包含磁盘上已有的文件，不递归解开包内的其他资源包。

### 1.1 输出边界

禁止原地输出。目录输入时，`-o` 不能等于输入目录；文件输入时，`-o` 不能等于该文件所在目录。允许显式指定独立子目录，例如：

```powershell
pipewrench decompile -i '.\models' -o '.\models\source'
```

扫描时排除整个输出子树，重复执行也不会把已有产物当作输入。

输入文件及关联文件只读。包内路径、模型内嵌名称和生成的相对路径都要经过同一套目标路径检查。拒绝绝对路径、越出输出根目录的路径、借助目录联接或符号链接越界的写入，以及对原始输入或关联文件的覆盖。目录扫描不沿链接进入其他目录。

默认逐文件覆盖同名结果，保留其余文件，包括上次生成而本次没有生成的文件。文件与目录同名时报告冲突，不删除目录。所有写入限定在 `-o` 下，包括必要的暂存文件：新文件写完并关闭后再替换目标，失败时保留该目标原有内容。成功、失败或正常取消时清理本次暂存文件。已完成的文件保留，不回滚整个批次。

除显式指定的输出目录外，不在输入位置、系统临时目录或用户配置目录写入中间文件或结果。日志、进度及汇总直接输出到终端；不自动生成备份、日志文件、调试文件或清单。

### 1.2 批量顺序与计数

按逻辑输入相对于输入根目录的路径排序，统一分隔符后按忽略大小写的序数升序比较，同序时按区分大小写的序数比较。资源包用目录文件或独立包的路径，模型用主 MDL 的路径。按此顺序逐项处理，单项失败继续下一项。

任务数按逻辑资源包或主模型计算。写入数按成功写入的文件次数计算，其中替换已有目标的次数计入覆盖数。重复写入同一路径可计多次，写入数不代表磁盘上最终的不同文件数。

## 2. `upack` 浏览与解包

```powershell
pipewrench upack -i '.\packages\pak01_dir.vpk' --list
pipewrench upack -i '.\packages\pak01_dir.vpk' --list --json
pipewrench upack -i '.\packages\pak01_dir.vpk' -o '.\assets' --include 'models/props/chair.mdl' --include 'materials/props/chair/' --dry-run --json
pipewrench upack -i '.\packages\pak01_dir.vpk' -o '.\assets' --include 'models/props/chair.mdl' --include 'materials/props/chair/'
```

### 2.1 资源包格式

以 [SourcePackage 的格式分派与扫描列表](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/GamePackage/-%20Base/SourcePackage.vb#L8-L41) 为准。

| 输入 | 对应格式与处理要点 |
| --- | --- |
| `.vpk` | Valve VPK v1/v2，支持独立包、分卷、预加载和目录文件内嵌数据；包括上游已实现的 Vampire: The Masquerade – Bloodlines 变体和 Titanfall 系列版本 `196610` |
| `.fpx` | Tactical Intervention 资源包，复用 VPK 解析逻辑，使用 FPX 标识与 `_fdr.fpx` 目录命名 |
| `.gma` | Garry's Mod 插件，提取包内资源，并按 [GmaFile](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/GamePackage/GmaFile/GmaFile.vb) 从元数据重建根目录的 `addon.json` |
| `.apk` | Fairy Tale Busters 游戏资源包，按游戏专用文件头识别，与 Android 安装包区分 |

### 2.2 分卷只处理一次

直接指定 `pak01_dir.vpk` 浏览时，只读索引，不打开引用的数据卷，也不校验数据块。扫描目录或指定编号文件时，先检查文件头，能独立提供索引的编号包单独处理，即使存在同前缀的目录文件。数据分卷按格式定位对应的目录文件，以规范化后的目录文件路径去重。浏览或按路径选择时，若编号文件被锁定，仅当对应的目录索引实际引用该文件时才回退到该索引。

例如，下列三个文件属于一个包。指定其中任何一个文件，或扫描包含它们的目录，均只计一个逻辑包。

```text
packages/
├── pak01_dir.vpk
├── pak01_000.vpk
└── pak01_001.vpk
```

找不到目录文件时，该包失败。若索引可读但缺少 `pak01_001.vpk`，列表仍包含两个卷的条目。只选 `000` 中的文件时，预览和解包只需 `000`。只选 `001` 中的文件时，报告 `missing_volume`，状态为 `failed`。同时选择两卷且 `000` 有可用结果时，状态为 `partial`。`affectedEntries` 只统计该缺失卷中选中的条目。

预加载数据与分卷数据按 [VpkFile](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/GamePackage/VpkFile/VpkFile.vb) 的顺序拼接，读取不足或解压失败的条目不替换目标文件。

### 2.3 浏览与选择条目

`--list` 按包显示目录树，同级目录排在文件前，分别按名称排序。每行显示完整包内相对路径，目录以 `/` 结尾，控制字符转义显示。JSON 列表保留包内顺序和重复条目，详见第 4.2 节。

- `--include` 精确匹配文件，末尾带分隔符时匹配整个子树。`materials/props/chair/` 不会选中 `materials/props/chair_old/`。`/` 和 `\` 等价，按 `OrdinalIgnoreCase` 比较，输出保留原路径和大小写。
- 可重复指定路径。多个选择器命中同一条目时只处理一次，包内同名的不同条目仍按原顺序处理。普通文件名可直接传入，如 `--include '-chair.mdl'`。文件名与选项相同时使用 `--include=<path>`，例如用 `--include=--json` 选择名为 `--json` 的文件。空路径、绝对路径、空分量、`.` 和 `..` 等无效选择器属于参数错误。
- 所有可读包共用一组选择器。单个包没有匹配项时仍算成功。至少一个索引可读且整批均未匹配时，报告 `no_matches`，不创建输出目录。部分选择器未命中时，顶层 `diagnostics` 逐项报告 `unmatched_include` 警告。匹配以索引为准，缺卷不影响命中计数，索引损坏单独报错。
- GMA 的 `addon.json` 在全量解包或选中该路径时生成。包内另有同名文件时，先写生成项，再按原顺序写存储项。

### 2.4 输出布局与重名资源

单包从包内根目录提取选中的条目，保留包内相对路径。例如，`pak01_dir.vpk` 中的 `models\props\chair.mdl` 直接写入 `assets\models\props\chair.mdl`。

批量解包将所有包合并到同一棵资源树。包所在的外部目录仅决定处理顺序，不写入输出路径。包内按目录项顺序处理，同一目标由后一次成功写入的内容覆盖。

| 输入包 | 包内路径 | 最终目标 |
| --- | --- | --- |
| `01-base\base.vpk` | `materials\props\chair.vmt` | `assets\materials\props\chair.vmt` |
| `02-update\patch.vpk` | `materials\props\chair.vmt` | 同一路径，由 `patch.vpk` 覆盖 |
| `02-update\patch.vpk` | `models\props\chair.mdl` | `assets\models\props\chair.mdl` |

逐包报告覆盖数，汇总报告总覆盖数。同批不同包写入同一路径时，报告目标路径、原包和覆盖包。覆盖本身不算失败。多个 GMA 的 `addon.json` 也遵循此规则；需要分别保留时，逐包指定不同的 `-o`。

## 3. `decompile`：反编译 Source 与 GoldSrc 模型

### 3.1 输入与版本分派

以 `.mdl` 为入口，读取文件标识和版本号，按 [SourceModel.Create](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/GameModel/-%20Base/SourceModel.vb#L8-L148) 自动选择解析器。未列入下表的版本（例如 `57`）报告实际版本号和不支持错误。无效文件头与不支持的版本分别报告。

| MDL 版本 | Crowbar 解析器 | 兼容目标 |
| --- | --- | --- |
| `6`、`10`、`2531` | 分别为 `SourceModel06`、`SourceModel10`、`SourceModel2531` | 对齐各自实现 |
| `27–31`、`32` | 分别为 `SourceModel31`、`SourceModel32` | 上游标记为未完全实现，按样本对照 |
| `35–36`、`37` | 分别为 `SourceModel36`、`SourceModel37` | 上游标记为未完全实现，按样本对照 |
| `44–49`、`54–56`、`58–59` | `SourceModel49` | 复用解析器，保留各版本分支 |
| `52`、`53` | 分别为 `SourceModel52`、`SourceModel53` | 上游标记为待完善，按样本对照 |

### 3.2 关联文件跟随主模型

**GoldSrc。** 以 [MDL 10](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/GameModel/SourceModel10/SourceModel10.vb#L69-L120) 为例，`scientist.mdl` 的纹理数为零时，从同目录读取 `scientistT.mdl`。序列组 0 在主模型内，其余组按主文件名依次查找 `scientist01.mdl`、`scientist02.mdl` 等。缺失必需的外置纹理或序列组时，该模型失败并指出缺失文件。

批量扫描先读取候选文件头，建立主模型与关联文件的关系，再确定任务。已归属主模型的 MDL 不单独处理。不能只凭文件名末尾的 `T` 或数字排除正常模型。

**Source。** 由各版本解析器决定是否读取同目录的 VVD（顶点）、VTX（网格索引及 LOD）、PHY（物理）和 ANI（外部动画）。例如 [SourceModel49](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/GameModel/SourceModel49/SourceModel49.vb#L128-L166) 依次尝试下列后缀，采用第一个存在且与 MDL 校验值匹配的 VTX：

```text
.dx11.vtx → .dx90.vtx → .dx80.vtx → .sw.vtx → .vtx
```

所需的 VVD、VTX 或 ANI 不可用时，指出原因并继续生成可用产物。因缺失数据无法生成部分预期产物时记为部分完成。模型本身没有物理数据、LOD 或网格时，省略相应产物；纯动画模型按其动画数据判断是否完整。

### 3.3 默认产物与转换选项

按 [AppSettings 初始值](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/-%20Application/AppSettings.vb#L38-L65)、[重建选项](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/-%20Application/AppSettings.vb#L1704-L1725) 和 [Decompiler 写出流程](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/Decompiler/Decompiler.vb#L602-L669) 生成有数据支持的文件。每次调用使用相同设置。

| 产物 | 默认行为 |
| --- | --- |
| QC 编译脚本 | 写入 `<模型名>.qc`；包含适用的 `$definebone`；每个皮肤族占一行，纹理组仅列出发生变化的材质 |
| 参考、LOD 和物理网格 SMD | 分别生成，材质名去掉路径，使用 Valve UV 转换；不强制添加模型名前缀 |
| 骨骼动画 SMD | 放在 `<模型名>_anims\` 子目录 |
| 顶点动画 VTA、程序化骨骼 VRD | 按对应版本和实际数据生成 |
| 纹理 BMP | 提取模型或外置纹理 MDL 中的纹理；Source 外部 VMT、VTF 由 `upack` 提取 |

默认关闭 QCI 拆分、单独生成 DeclareSequence QCI、QC 关键字混合大小写和严格格式选项。保留文件头中的版本，不强制覆盖。网格、动画等文件的命名、同一模型内部的重名处理及 QC 引用统一按 [SourceFileNamesModule](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/GameModel/-%20Base/SourceFileNamesModule.vb) 和对应版本的写出逻辑处理。

### 3.4 输出布局与跨模型冲突

单文件直接写入输出根目录。批量处理保留主模型相对于输入根目录的目录结构，不为每个模型单独建目录。例如，同一个 `chair.mdl` 在两种调用下的目标如下：

| 输入 | 输出根目录 | QC | 动画目录（有动画时） |
| --- | --- | --- | --- |
| `assets\models\props\chair.mdl` | `source` | `source\chair.qc` | `source\chair_anims\` |
| `assets\models` | `source` | `source\props\chair.qc` | `source\props\chair_anims\` |

**区分已有文件和本批其他模型的产物。** 已有文件默认覆盖。同一批中，若两个模型要写入同一目标文件，保留先处理模型的结果，后一个模型整体跳过并计为失败，然后继续其余模型。

例如，`props\a.mdl` 和 `props\b.mdl` 都准备生成 `props\body.smd`。先写入 `a.mdl` 的产物。处理 `b.mdl` 时，报告冲突路径和两个主模型名，跳过 `b.mdl` 的全部产物。此时 `body.smd` 仍属于 `a.mdl`，已有的 `b.qc` 也保持原样。可将 `b.mdl` 单独输出到另一目录。

实现时，先确定当前模型全部产物的最终名称和 QC 引用，再与本批已写入路径比较。按 Windows 目标路径规则判断重名，包含仅大小写不同的路径。可先在输出目录内暂存整组文件，检查通过后才逐文件替换正式目标。普通写入错误按第 1.1 节处理，已写入路径仍归该模型所有。

## 4. 预览、结果与退出码

### 4.1 处理预览

`upack --dry-run` 需要 `-o`。只为选中条目打开所需分卷、检查数据范围和目标路径。`dependencies` 列出所需分卷，`plannedOutputs` 和 `plannedOverwrites` 列出可写入的目标及其中会被覆盖的路径。输出目录是输入目录的祖先时，仍保护全部关联卷路径，包括未选条目引用的卷。

```powershell
pipewrench decompile -i '.\assets\models' -o '.\source' --dry-run
pipewrench upack -i '.\packages' -o '.\assets' --dry-run --json
```

预览执行与正式处理相同的输入发现、分卷去重、主模型归组和关联文件检查，列出格式或版本、目标位置、缺失依赖及已知覆盖与冲突。预览不创建目录、暂存文件或正式产物。需要完整解析模型才能确定的文件名标为未确定；正式执行时仍须检查整组目标。

### 4.2 终端与 JSON

`upack --list --json` 输出一个对象。顶层 `input` 是绝对路径，`items[].input` 是逻辑包相对路径。`entries[].path` 使用 `/` 分隔，`kind` 区分存储项 `stored` 和生成项 `generated`。列表只有 `succeeded` 和 `failed` 两种任务状态，不包含 `output` 或 `plannedOutputs`。以下示例列出一个 GMA 的两项内容。

```json
{
  "command": "upack",
  "list": true,
  "input": "D:\\Work\\mod.gma",
  "summary": { "total": 1, "succeeded": 1, "failed": 0, "entries": 2 },
  "items": [{
    "input": "mod.gma",
    "format": "gma",
    "status": "succeeded",
    "entries": [
      { "path": "addon.json", "kind": "generated" },
      { "path": "lua/init.lua", "kind": "stored" }
    ],
    "diagnostics": []
  }],
  "diagnostics": []
}
```

解包、反编译及其预览按包或模型报告结果。解包报告包名、写入数、字节数和覆盖数；反编译报告相对路径、版本与状态。末尾汇总并显示输出根目录。示例：

```text
[1/3] OK       props\a.mdl       MDL 48
[2/3] FAILED   props\b.mdl       MDL 48
      props\body.smd already written by props\a.mdl
[3/3] PARTIAL  props\chair.mdl   MDL 49
      Missing props\chair.vvd

1 succeeded · 1 partial · 1 failed
Output: D:\Work\source
```

正常结果写入 stdout，进度和诊断写入 stderr。非交互终端不动态刷新。指定 `--json` 时，stdout 仅输出一个 JSON 对象，脚本无需解析终端文字。以下是一次双模型调用的结果示例：

```json
{
  "command": "decompile",
  "dryRun": false,
  "input": "D:\\Work\\assets\\models",
  "output": "D:\\Work\\source",
  "summary": {
    "total": 2,
    "succeeded": 1,
    "partial": 0,
    "failed": 1,
    "filesWritten": 2,
    "overwritten": 0
  },
  "items": [
    {
      "input": "props\\a.mdl",
      "version": 48,
      "status": "succeeded",
      "filesWritten": 2,
      "overwritten": 0,
      "diagnostics": []
    },
    {
      "input": "props\\b.mdl",
      "version": 48,
      "status": "failed",
      "filesWritten": 0,
      "overwritten": 0,
      "diagnostics": [
        {
          "code": "model_output_conflict",
          "path": "props\\body.smd",
          "previousInput": "props\\a.mdl"
        }
      ]
    }
  ]
}
```

预览和执行报告中的顶层输入和输出使用绝对路径。任务输入及关联文件路径相对于输入根目录，冲突目标相对于输出根目录；单文件以其父目录作为输入根目录。每个逻辑输入对应一项。解包项用 `format` 表示包格式，并提供 `bytesWritten`；跨包覆盖记录目标路径和前一输入。诊断使用稳定的 `code`，并附上定位问题所需的文件名或路径。

预览结果用 `dryRun: true` 区分，任务状态为 `planned`（可执行）、`partial`（已知只能部分执行）或 `failed`（已知无法执行）；汇总用 `planned` 代替 `succeeded`。预计目标和覆盖单独列出，实际写入数与覆盖数均为零。

### 4.3 任务状态与退出码

- `succeeded`：完成该输入适用的全部产物。普通警告和按规则覆盖不改变成功状态。
- `partial`：已有可用产物，仍有应生成的文件因缺失数据或处理错误未能生成。
- `failed`：输入不受支持、必要依赖缺失导致无法处理、跨模型冲突，或处理失败且未生成可用产物。

| 退出码 | 条件 |
| --- | --- |
| `0` | 浏览或处理成功，或预览均可执行。单独的 `unmatched_include` 警告不影响成功 |
| `1` | 存在部分完成或失败、扫描出错、未找到可处理的输入，或整批无匹配项（`no_matches`） |
| `2` | 参数缺失或互斥、选择器或路径无效、直接原地输出等调用错误 |
| `130` | 用户按 Ctrl+C 取消；停止后续任务，清理本次暂存文件 |

## 5. 源码移植与发布

将 Crowbar 的格式处理核心直接移植到 C#，在 .NET 11 进程内调用。各版本处理器负责二进制读取、数据转换和文件生成；命令层共享批量扫描、目标路径校验、文件替换和结果报告。转换设置与命名状态以单次任务为单位管理，保留上游的数值精度、坐标与 UV 转换、文本编码及文件间引用规则。

Titanfall 系列 VPK 的压缩块按 [Crowbar 的 LZHAM 调用](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/Crowbar/Core/-%20General/LzhamApi.vb) 处理。上游使用 x86 原生库，Windows x64 发布方案采用兼容的 [LZHAM Alpha8](https://github.com/richgel999/lzham_alpha) 解码器。全局工具从安装目录加载 DLL，Native AOT 单文件静态链接解码器。先用真实压缩分块样本对照解压结果，再确认该变体的兼容性。

整个 Pipewrench 项目统一采用 [CC BY-SA 3.0 Unported](https://creativecommons.org/licenses/by-sa/3.0/)。发布时按 [Crowbar 许可说明](https://github.com/ZeqMacaw/Crowbar/blob/v0.74/LICENSE.txt) 标明原作 Crowbar、作者 ZeqMacaw、来源版本与链接，说明 C# 移植及后续修改，附许可链接。随程序分发的第三方组件保留各自的许可和署名。

## 6. 首版验收场景

使用同一批样本，与 Crowbar 0.74 全新配置、全包选择或对应的模型反编译结果对照。解包比较相对路径和文件内容；模型比较产物清单、QC 引用、骨骼、网格、材质、动画及数值精度。文本只忽略工具名和版本来源注释的差异。上游未完整实现的版本按样本记录可生成的产物和已知限制。

| 场景 | 预期结果 |
| --- | --- |
| VPK v1/v2、VTMB、Titanfall 压缩与非压缩块、FPX、GMA、APK | 按格式对照提取结果，覆盖预加载、内嵌数据和合成的 `addon.json` |
| 分别指定目录文件、数据卷和整个目录 | 三次得到同一资源树，每次该包只计一次 |
| `000` 可读，`001` 缺失 | 浏览列出两个卷的路径。只选 `000` 时成功，只选 `001` 时失败，两卷都选时部分完成 |
| 精确文件与目录选择重叠 | 预览与实际解包使用相同条目，保留原始重复项及覆盖顺序 |
| 分卷缺失，另一包正常 | 报告缺失卷及受影响数量，可读条目和另一包正常输出，返回 `1` |
| 两个包包含相同资源，多个 GMA 各有元数据 | 合并资源树，稳定保留后写内容，报告覆盖路径、来源及数量 |
| GoldSrc 内嵌及外置纹理、多序列组、名称以数字结尾的独立模型 | 主模型与关联文件正确归组，独立模型不漏扫，外置文件不重复处理 |
| Source 多个 VTX 候选、多 LOD、物理、表情、程序化骨骼及纯动画模型 | 选择匹配的关联文件，各类产物和 QC 引用与上游一致 |
| 缺失必需的 GoldSrc 序列组、Source 缺少所需 VVD、MDL 57 | 分别报告失败、有可用产物时部分完成、版本不支持；继续处理其他模型 |
| 同批模型生成同一路径的 SMD 或 BMP | 后一个模型计为失败，整组不写入，保留先前模型的文件和引用，返回 `1` |
| 重复执行，输出目录已有无关文件 | 同名结果直接覆盖，无关文件保留，不把上次产物认作本批冲突 |
| 输出为输入子目录、原地输出或包内路径越界 | 排除输出子树；拒绝原地输出和越界写入 |
| 预览、写入失败、正常取消 | 预览无写入；失败或取消后无本次暂存文件，未成功替换的目标保持原样 |
| `--json` 与混合成功、部分完成、失败的批次 | stdout 可直接解析，任务数、写入数、诊断和退出码与实际结果一致 |
