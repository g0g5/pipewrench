[首页](../../README_zhcn.md) · [English](../en/decompilation.md)

# 反编译 MDL 模型

在 Windows x64 的 PowerShell 中使用 [pipewrench](installation.md)，无需游戏配置。准备好主 `.mdl` 及其关联文件。根据模型包含的数据，可以生成 QC 编译脚本、SMD 网格、动画和纹理等文件。

## 确认 MDL 版本

| MDL 版本 | 反编译验证范围 |
| --- | --- |
| 10（GoldSrc） | 已验证内嵌纹理和外置纹理样例，包括使用独立序列组的模型 |
| 48 | 已验证纯动画样例 |
| 49 | 已验证包含多级细节（LOD）的网格样例 |
| 6、27–32、35–37、44–47、52–56、58–59、2531 | 读取器可识别，尚未验证完整反编译效果。 |

使用下文的 `--dry-run --json` 查看 `items[].version` 和诊断信息。版本可识别并不保证产物完整。IDST 文件头错误或过短时会报告 `invalid_mdl_header`，版本不受支持（如 57）时会报告 `unsupported_mdl_version`。

[模型查看器](pwmv.md)可打开具有可渲染网格的 GoldSrc v10 和 Source v44–49 模型，其中 v49 仅供预览。纯动画文件可以成功反编译，但无法作为主模型在查看器中打开。

## 准备关联文件

- **GoldSrc v10** 的主模型 `guard.mdl` 如果引用了外置纹理 `guardT.mdl` 或序列组 `guard01.mdl`、`guard02.mdl` 等文件，请将它们放在同一目录。缺少必需文件会导致该模型反编译失败。批量处理时会根据文件头将关联文件归入主模型。
- **Source** 模型根据实际需要，在 MDL 同目录保留相同构建版本的顶点数据（`.vvd`）、网格索引和 LOD 数据（各种 `.vtx`）、物理数据（`.phy`）及外部动画（`.ani`）。对于 v49 网格，反编译器依次尝试 `.dx11.vtx`、`.dx90.vtx`、`.dx80.vtx`、`.sw.vtx`、`.vtx`，选用首个校验值匹配的文件。外部 `.vmt` 和 `.vtf` 文件请用 `upack` 另行提取。

## 从资源包到单个模型

已有模型文件时可跳过解包。请替换 `D:\Assets` 和包内路径。示例假设 `models/props/` 包含主模型及其全部关联文件。选择单独的文件和材质请参阅[解包指南](unpacking.md)。

**两个命令都会覆盖目标路径上的同名文件。** 请将资源包、解包内容和反编译产物分别放在独立目录中。每次先运行预演命令，检查结果后再继续。

```powershell
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' --list
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' -o 'D:\Assets\content' --include 'models/props/' --dry-run
pipewrench upack -i 'D:\Assets\packages\pak01_dir.vpk' -o 'D:\Assets\content' --include 'models/props/'
```

用 `-i` 指定主文件。逐项检查 `dependencies`、`plannedOutputs` 和 `plannedOverwrites`，确认所需文件、输出路径和将覆盖的路径。预演不创建文件。目标文件被占用等情况仍可能导致正式写入失败。

```powershell
pipewrench decompile -i 'D:\Assets\content\models\props\mug.mdl' -o 'D:\Assets\single' --dry-run --json
pipewrench decompile -i 'D:\Assets\content\models\props\mug.mdl' -o 'D:\Assets\single'
```

打开 `D:\Assets\single\mug.qc` 查看实际的网格和动画名称。网格名可能与模型名不同。例如，包含 `cup` 网格和 `idle` 动画的模型可能生成以下文件。

```text
D:\Assets\single\
  mug.qc
  cup.smd
  cup_lod1.smd
  mug_anims\idle.smd
```

其他可能的产物包括物理网格 SMD、顶点动画（`.vta`）、程序化骨骼数据（`.vrd`）和从 MDL 纹理数据提取的 BMP 文件。

## 批量处理目录和解决冲突

```powershell
pipewrench decompile -i 'D:\Assets\content\models' -o 'D:\Assets\source' --dry-run
pipewrench decompile -i 'D:\Assets\content\models' -o 'D:\Assets\source' --json
```

指定目录时会递归扫描，并保留相对于 `-i` 的子目录结构。此例中 QC 位于 `D:\Assets\source\props\mug.qc`，动画位于 `props\mug_anims\` 下。同一目录内的多个模型共用输出目录。

- `model_output_conflict` 表示同批模型的产物重名。例如，两个模型都生成 `props\body.smd`，即使只有大小写不同也会冲突。按输入相对路径排序后，先处理的模型保留文件，后一个模型整体跳过并标为 `failed`。查看 `previousInput`，为跳过的模型另选 `-o` 单独处理。
- `invalid_vtx` 或 `invalid_mdl_dependency` 表示需要检查并补齐相应的关联文件。Source 模型缺少网格或动画数据时仍可能生成 QC，状态为 `partial`。编译前请核对 QC 引用的 SMD 是否齐全。
- 出现 `output_error` 时请检查权限、文件占用和目标路径。已写入的文件可能保留，后续模型会继续处理。

用 `pipewrench decompile --help` 查看选项，参阅[自动化指南](automation.md)检查批处理结果，或按[游戏工具指南](game-tools.md)调用 StudioMDL。
