# pwmv 实现设计

`pwmv` 是 Pipewrench 的模型查看模块，以独立命令行程序交付。它用 C# 读取模型和材质，用自研 Direct3D 11 后端离屏绘制，渲染结果以官方标准引擎为准。用户可见的命令、状态和错误见[命令行交互设计](pwmv-cli-design.md)。

后端尚未实现。文中标为“待核实”的内容须先用官方运行时或真实样本确认，再写入代码。

## 1. 目标与边界

### 1.1 渲染基准

| 基准 | 官方运行时 | 适用范围 |
|---|---|---|
| `hl25` | Half-Life 25 周年版，AppID 70 的默认分支 | 全部 GoldSrc 模型 |
| `sdk2013sp` | Source SDK Base 2013 Singleplayer，AppID 243730，x86。现有实测使用 `upcoming` 分支，截图对比前与默认分支核对 | 使用 `sdk2013sp` 模板的 Profile |
| `sdk2013mp` | Source SDK Base 2013 Multiplayer，AppID 243750 的默认分支，x64 | 其余 Source Profile |

**对齐**指在相同的模型、姿态、相机和光照下，轮廓、贴图、材质效果、透明排序和颜色与基准一致，按第 6.2 节验收。自定义引擎分支和模组 Shader 的专有效果不在对齐范围内，按第 5.4 节回退。

### 1.2 支持范围

资源包格式与 `upack` 一致，模型版本与 `decompile` 一致。以[资源包分派](../../Packages/PackageHandler.cs)和[模型版本分派](../../Models/ModelHandler.cs#L66-L81)为准，两处扩展时，`pwmv` 随之扩展。

| MDL 版本 | 后端 | 渲染承诺 |
|---|---|---|
| 10 | GoldSrc | 对齐 `hl25` |
| 44–48 | Source | 对齐 `sdk2013sp` 或 `sdk2013mp` |
| 49 | Source | 可预览。基准运行时能否加载待核实，确认后再决定是否纳入对齐范围 |
| 6 | GoldSrc | 可预览，套用 `hl25` 规则 |
| 27–32、35–37、2531、52–56、58、59 | Source | 可预览，套用当前 Profile 的 Source 基准规则 |

“可预览”指几何、骨骼和可解析的动画能够显示，结果附带 `unverified_format` 警告。上游解析器对 27–37、52 和 53 的实现尚不完整，实际可用的数据按样本记录。

### 1.3 实现约束

- 渲染后端用自写的 C# 和 HLSL 实现，构建和运行均不依赖 Source SDK 或游戏 DLL。
- 公开的 SDK 源码和其他查看器用于核对格式、参数含义和行为。
- 仓库测试使用自制夹具。游戏模型、材质和由其生成的图片只保存在本机。

## 2. 模块结构

### 2.1 项目划分

```text
pipewrench.csproj             现有 CLI
Shared/
  Pipewrench.Core.csproj      Profile、游戏模板、资源包和模型读取
pwmv/
  Pwmv.Core/                  会话、资源查找、姿态、渲染和图片输出
    GoldSrc/                  MDL 10 和 6 的姿态与材质
    Source/                   Source 模型、动画、VMT 和 VTF
    Rendering/                D3D11 设备、离屏目标、HLSL、叠加层和 PNG
  Pwmv.Cli/                   参数解析、结果输出和进程入口，命令名 pwmv
tests/
  Pwmv/                       CLI、会话、姿态、材质和图像测试
```

- `Pwmv.Cli` 只负责参数和输出，其余功能都在 `Pwmv.Core` 中，可由其他入口引用。
- 根项目默认收集子目录中的源码，须在 [pipewrench.csproj](../../pipewrench.csproj) 的 `DefaultItemExcludes` 中加入 `Shared/**` 和 `pwmv/**`。
- 移入共享项目的读取代码只编译一次，保持 `upack` 和 `decompile` 的现有行为与测试结果。
- [Profiles.cs](../../Tools/Profiles.cs) 依赖 [ToolCommand.cs](../../Tools/ToolCommand.cs) 中的 `ToolJson`。拆分时把命令专用的序列化代码留在原 CLI，避免共享项目反向依赖可执行项目。
- `SourceModel.Decompile` 和 `PackageArchive.Extract` 直接使用 `AssetTask`。共享项目只接收读取代码，`AssetTask`、文件写出和报告留在原 CLI。现有类型多为 `internal`，用 `InternalsVisibleTo` 向两个 CLI 和测试开放。
- D3D11 绑定库待定，优先评估 Vortice.Direct3D11。HLSL 在构建时编译并嵌入程序集。
- `pwmv` 以 .NET 工具包和 win-x64 目录两种形式发布。`lzham_alpha8.dll` 及其许可文件由共享项目带入两个 CLI 的输出。

### 2.2 会话进程

```text
pwmv CLI ── 命名管道 ── 会话进程
                          ├─ 资源读取与姿态计算
                          └─ D3D11 绘制 → 读回 → PNG 或拼图
```

每个会话对应一个后台进程，由它独占模型、GPU 资源和会话状态。CLI 取得结果后立即退出。

- **登记。** 当前用户的私有目录保存会话 ID、管道名、进程身份和协议版本。`list` 连接端点确认存活，不能只检查 PID。管道仅允许当前用户访问。
- **协议。** 使用带长度前缀的 UTF-8 JSON，包含协议版本、请求 ID、命令、预期版本和参数。客户端先把本地路径转换为绝对路径。取消通知使用独立的接收路径，不在待取消的请求之后排队。
- **句柄。** 会话进程不得继承 CLI 的 stdin、stdout 和 stderr。否则 CLI 退出后，PowerShell 或 Agent 仍会一直等待管道关闭。参见 [Pipe Handle Inheritance](https://learn.microsoft.com/en-us/windows/win32/ipc/pipe-handle-inheritance)。
- **提交。** 先用候选状态渲染并写入临时 PNG，再检查取消请求。进入提交阶段后，依次替换目标图片、更新状态和版本号。任一步失败都保留原状态。
- **拼图。** 整张拼图作为一个请求执行。结束、失败或取消后，恢复已提交的状态及其骨骼矩阵。

## 3. 资源与模型读取

### 3.1 资源查找

1. **Source。** 按 `gameinfo.txt` 中 `SearchPaths` 的顺序建立只读索引，支持组合路径 ID、`|gameinfo_path|`、`|all_source_engine_paths|`、通配目录、松散目录和资源包。解析时须保留重复键及其顺序。
2. **跨 AppID 挂载。** `|appid_N|` 通过 Steam 安装信息定位。未安装的内容和无法解析的条目写入警告。
3. **GoldSrc。** 从内容目录查找松散文件，再按 `liblist.gam` 的 `fallback_dir` 和 `valve` 继续。`_addon`、`_hd`、`_downloads` 及语言目录的启用条件和顺序，以 `hl25` 实测为准。
4. **其他资源包。** FPX、GMA 和 APK 的挂载目录由对应游戏决定，实现前用真实安装确认规则。
5. **本地文件。** Source 模型所在的内容根优先于游戏内容。所有依赖沿用同一查找顺序，并记录实际命中的文件或资源包条目。

[PackageArchive](../../Packages/PackageArchive.cs) 已能描述条目的预加载数据、分卷和压缩块，但读取逻辑写在 `Extract` 中。将单个条目的读取提取为公共方法，由 `upack` 和 `pwmv` 共用，并限制单个条目的解码大小。

### 3.2 模型读取

[SourceModel.Decompile](../../Models/SourceModel.cs) 把读取、依赖检查和文件生成串在一起，各版本的数据保存在私有字段中。需要提取只读入口，返回模型数据、依赖状态和诊断，供两项功能共用。`pwmv` 直接使用这份数据，不经过 QC 或 SMD。

- **统一模型。** 各版本的读取结果转换为同一组运行时结构，包括骨骼、网格、皮肤、身体组、序列、挂点和命中框。渲染代码不直接判断 MDL 版本。
- **伴随文件。** 校验签名、版本、校验值、数量和索引范围。`decompile` 按 `.dx11.vtx`、`.dx90.vtx` 等顺序选择 VTX。基准运行时使用哪种 VTX 待核实，`pwmv` 对 v44–48 采用与基准相同的选择。
- **部分可用。** 缺少动画或纹理时保留其余功能，受影响的条目标为不可用。缺少必需几何或主模型损坏时，打开失败。

## 4. GoldSrc 渲染

`hl25` 的引擎没有公开源码，以其实际画面为最终依据。[Xash3D FWGS](https://github.com/FWGS/xash3d-fwgs/blob/563c445fe5862524f71f11ad2f66f8563700ded1/ref/gl/gl_studio.c)、[Half-Life Asset Manager](https://github.com/SamVanheer/HalfLifeAssetManager/tree/4df74a58a50438b8f4b974e04ab9f24fdfcbb811) 和 [HLMV 1.25 源码镜像](https://github.com/nekonomicon/HLMV/tree/276a33251a8b161de98301b83f56478545766161)用于提出待验证的规则。三者与实测冲突时，以实测为准。

### 4.1 姿态

1. 按序列、序列组和混合索引定位动画。每根骨骼有六个轴的偏移，偏移为零时使用默认值。
2. 按 `valid/total` 展开压缩段。有效样本用完后重复最后一个值，跨段插值时读取下一段的首个样本。拒绝越界、`total` 为零，以及未覆盖全部帧就结束的数据。
3. 各轴的值为 `默认值 + 样本 × 比例`，再叠加控制器。位置线性插值，旋转用四元数球面插值。
4. 按 `motiontype` 将运动骨骼对应的平移轴归零。
5. 先合成多路混合，再沿父子层级计算模型空间矩阵。双向、四向和九向混合分别验证。

第 0 序列组的动画起点存在两种解释：现有读取器和 HLMV 直接使用 `animOffset`，HLAM 还会加上组内基址。需要用基址非零的样本确认。

### 4.2 网格与材质

- **网格。** 负数绘制命令为三角扇，正数为三角带，零表示结束。位置和法线使用各自的骨骼索引。UV 按纹理实际尺寸归一化。
- **子模型与皮肤。** 子模型为 `(body / base) % nummodels`，纹理由皮肤族和网格的 `skinref` 确定。
- **光照。** 按顶点计算环境光和方向光，`FlatShade`、`FullBright` 分别处理。兰伯特系数、亮度上限和 gamma 表由官方截图确定。
- **Chrome。** 根据骨骼、视线和法线逐顶点生成纹理坐标。
- **透明。** `masked` 纹理以调色板索引 255 为透明色。加色网格混合时不写入深度。绘制顺序和透明阈值由重叠网格样本确定。
- **玩家颜色。** 上下身换色按纹理名中的调色板范围处理，归入 CLI 设计中的扩展功能。

## 5. Source 渲染

SP 和 MP 共用一个后端。只有官方源码或截图证明两者不同时，才为该处增加独立规则，并记录依据和对应测试。对照源码固定为 `master` 分支的 [`93cc9fd`](https://github.com/ValveSoftware/source-sdk-2013/tree/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/materialsystem/stdshaders)（MP）和 `singleplayer` 分支的 [`77567eb`](https://github.com/ValveSoftware/source-sdk-2013/tree/77567eb4bce8d7b6b7f73e929fcde3a331c0216e/src/materialsystem/stdshaders)（SP）。源码与基准运行时的画面不一致时，以画面为准。

两份源码中已确认的材质差异：

- `VertexLitGeneric` 的 `$phongexponentfactor`、`$treesway` 系列和 `$lightmap` 参数只存在于 MP。使用 `$phongexponentfactor` 时，Phong 指数的计算方式也不同。
- `UnlitGeneric`、`EyeRefract`、`Eyes`、`Teeth` 和 `Refract` 的绘制代码或着色器也有改动，`bone_setup.cpp` 同样如此。这些改动对无雾预览的画面和姿态有无影响，待核实。

### 5.1 网格与姿态

- 按 LOD 应用 VVD 修正表，再按 VTX 的条带组和索引组装网格，保留法线、切线、UV 和最多三根骨骼的权重。处理身体组、皮肤族和 LOD 材质替换。
- 读取 MDL 内的动画分段和外部 ANI，合并包含模型的骨骼、序列和姿态参数，保留稳定的序列索引。
- 依次计算基础动画、混合、自动叠层、程序骨骼和 IK，最终骨骼矩阵供蒙皮、挂点、命中框和叠加层共用。帧数、周期和时长按混合权重计算，可对照 [bone_setup.cpp](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/bone_setup.cpp#L5493-L5580)。
- 首版用默认的姿态参数和控制器值完成上述计算。由用户调节这些参数属于扩展功能。
- 尚未实现的姿态功能写入 `capabilities`，受影响的序列返回 `pose_incomplete` 警告。

### 5.2 材质和纹理

- **VMT。** 支持 `Patch`、`include`、条件块和材质变量默认值，条件按基准运行时的 DirectX 级别取值。材质查找遵循 MDL 的材质目录、皮肤族和 LOD 替换。
- **VTF。** 支持 7.0–7.4 的二维、立方体和多帧纹理，以及基准运行时可用于模型的图像格式。按标志设置寻址、过滤和 mipmap。两份 SDK 的头文件均以 7.4 为当前版本，7.5 能否由基准运行时加载待核实。
- **颜色空间。** 基础贴图按 sRGB 采样，法线和遮罩按线性数据采样，光照在线性空间计算，输出时转换为 sRGB。混合发生在哪个空间由半透明样本的官方截图确认。
- **材质代理。** 可由显式状态确定的代理按固定时间计算。依赖游戏实体的代理保留初始值，并返回 `material_incomplete` 警告。

### 5.3 标准 Shader

| Shader | 需要对齐的内容 | 顺序 |
|---|---|---|
| `VertexLitGeneric` | 基础贴图与调色、透明测试、半透明、加色、双面、半兰伯特 | 1 |
| `VertexLitGeneric` | `$bumpmap`、`$envmap` 及各类遮罩、菲涅耳、`$selfillum`、`$detail` | 2 |
| `VertexLitGeneric` | `$phong`、指数贴图、`$lightwarptexture`、`$rimlight` | 3 |
| `UnlitGeneric` | 基础贴图、透明、加色、`$detail`、`$envmap` | 1 |
| `EyeRefract`、`Eyes`、`Teeth` | 眼球投影、虹膜、角膜反射和口腔明暗 | 4 |
| `Refract` 等其他标准 Shader | 按模型中的实际使用情况逐个确定 | 首版之后 |

顺序 1–4 属于首版。实现每一行前，先从对应源码列出参数、默认值、互斥关系和遮罩所在通道，再为每个组合准备样本。同一 Alpha 通道可能用作透明、反射遮罩或自发光遮罩，只能由材质参数决定其含义。

模型光照由六方向环境光和局部光源组成。默认光照固定为均匀环境光加一盏方向光，以官方 HLMV 的默认光照为准，具体数值待核实。没有地图时，`env_cubemap` 使用固定的预览立方体贴图。图像测试通过 `Pwmv.Core` 直接设置光照和贴图，CLI 首版不提供光照参数。

### 5.4 未完成效果与回退

| 情况 | 绘制方式 | 警告 |
|---|---|---|
| 标准 Shader 含尚未实现的参数 | 绘制已支持的部分 | `material_incomplete` |
| 自定义 Shader，基础贴图可读 | 基础贴图加默认光照，不透明 | `material_fallback` |
| 材质缺失、损坏或没有可用的基础贴图 | 有光照的中性灰，不透明 | `material_fallback` |

处理以材质为单位，不影响其他网格。未实现的参数和缺失路径由 `inspect materials` 逐项列出。`material_incomplete` 表示尚未达到对齐目标，出现该警告的样本不能通过验收。模组可能用同名 Shader 替换标准实现，仅凭 VMT 无法识别，此时仍按标准 Shader 绘制。

## 6. 里程碑与验收

### 6.1 官方画面

先对照官方源码或已有资料实现，再与官方画面对比。

| 基准 | 官方画面来源 | 现状 |
|---|---|---|
| `sdk2013sp` | 运行时自带的 `bin/hlmv.exe` | 已安装。曾用 `-screenshot` 为解包后的样本出图 |
| `sdk2013mp` | 安装 AppID 243750 后，确认是否自带可用的 HLMV | 运行时尚未安装，先按源码中与 SP 的差异实现 |
| `hl25` | 游戏内截图 | 已安装，姿态和相机的固定方法待验证 |

截图对比无法判断 SP 差异的原因时，可使用 [Source 参考图宿主](../../experiments/pwmv-source-host/README.md)，在相同的相机、姿态和光照下比较像素。该工具为可选项，不影响里程碑的完成。

### 6.2 验收方法

**自动测试防止退化。** 自制模型在 WARP 上渲染，与仓库中的基准图做容差比较。基准图变化时，由人工确认后更新。姿态、材质参数等可计算的结果直接比较数值。

**官方对比由人工确认。** 每个样本尽量使用与官方画面相近的视角、动画帧和光照，逐项检查：

- 轮廓、姿态、身体组和 LOD。
- 贴图的位置、方向和皮肤。
- 透明、加色和前后遮挡。
- 法线、高光、反射和自发光的位置与强弱。
- 整体明暗和颜色。

每次对比记录模型、材质、官方运行时的 BuildID、视图设置、结论和已知差异。目视可能漏掉细微的颜色偏差，发现可疑之处时再核对源码公式或使用参考图宿主。

尚无官方画面的效果标为“按源码实现，画面未确认”，并在公布支持范围时注明。

### 6.3 里程碑

| 阶段 | 完成条件 |
|---|---|
| 1. 会话与离屏绘制 | 用程序内置的测试网格完成 CLI 的全部会话命令，验证跨进程调用、管道及时关闭、版本冲突、取消、超时和异常退出 |
| 2. 资源与读取 | `upack` 的各类资源包和 `decompile` 的各版本模型均有读取测试。搜索顺序、本地覆盖、缺失挂载和缺失伴随文件的结果符合 CLI 设计。原有测试保持通过 |
| 3. GoldSrc | v10 的姿态、光照、Chrome 和透明样本通过自动测试，并与 `hl25` 截图逐项确认 |
| 4. Source 基础 | v44–48 的静态和骨骼模型、皮肤、LOD 及顺序 1 的材质通过自动测试，并与 SP 的 HLMV 截图逐项确认。同一模型混用标准材质、自定义 Shader 和缺失材质时，各网格按第 5.4 节绘制并返回对应警告 |
| 5. Source 材质与姿态 | 顺序 2–4 的效果，以及自动叠层、程序骨骼和 IK 样本按阶段 4 的方法逐项确认。MP 与 SP 的差异逐项按源码实现，并有自动测试 |
| 6. 预览版本 | 第 1.2 节中仅承诺预览的版本，各有一个样本能够出图并返回 `unverified_format` |
| 7. 发布 | 在没有 Source SDK 的环境中，工具包和目录发布均能完成整个工作流，核对程序只加载自身依赖 |

阶段 1、2 可并行，阶段 3、4 依赖前两个阶段，阶段 5 依赖阶段 4。找不到真实样本的版本改用自制夹具，并在支持范围中注明。

GoldSrc 姿态可先用现有夹具验证。`StudioFile.Gold("guard", "skin.bmp", separateSequence: true)` 与 `StudioFile.SequenceGroup("guard")` 构成一个两帧模型，根骨骼 X 在第 0、0.5、1 帧应为 1.25、2.25、3.25。

### 6.4 许可

- 项目沿用 [CC BY-SA 3.0](../../LICENSE.txt)，移动 Crowbar 移植代码时保留来源和修改说明。
- 复用第三方代码前逐文件确认来源和许可。禁止再许可或采用 GPL 的项目只用于核对行为。
- [Source SDK 许可](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/LICENSE)对代码用途和分发另有限制。不复制或逐句翻译其源码和着色器。参考图宿主只在本机构建，不随程序分发。
