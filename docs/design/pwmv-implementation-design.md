# pwmv 实现设计

`pwmv` 是 Pipewrench 的模型查看模块，以独立命令行程序交付。它用 C# 读取模型和材质，用自研 Direct3D 11 后端离屏绘制，渲染结果以官方标准引擎为准。用户可见的命令、状态和错误见[命令行交互设计](pwmv-cli-design.md)。

本文规定首版的实现和验收目标。官方画面对比只适用于注明的运行时、输入和视图条件。

## 1. 目标与边界

### 1.1 渲染基准

| 基准 | 官方运行时与参考构建 | 选用条件 |
|---|---|---|
| `hl25` | Half-Life 25 周年版，AppID 70，默认分支，BuildID 15961492 | GoldSrc v10 |
| `sdk2013sp` | Source SDK Base 2013 Singleplayer，AppID 243730，x86，`upcoming`，BuildID 397216 | Source Profile 的模板为 `sdk2013sp` |
| `sdk2013mp` | Source SDK Base 2013 Multiplayer，AppID 243750，x64，`public`，BuildID 27428190 | 其余 Source Profile，包括无模板的手动 Profile |

按打开时的 Profile 模板选择 Source 基准，适用于本地和 `game:` 输入。`hl2`、`gmod` 和 `ez2` 模板均选 `sdk2013mp`。SP 的 `public` 与 `upcoming` 构建不同，现有 SP 画面对照限于 `upcoming`。

**对齐**指在相同的模型、姿态、相机和光照下，轮廓、贴图、材质效果、透明排序和颜色与基准一致，按第 6.2 节验收。自定义引擎分支和模组 Shader 的专有效果不在对齐范围内，按第 5.4 节回退。

### 1.2 支持范围

`pwmv` 与 `upack` 共用[资源包读取器](../../src/Pipewrench.Core/Packages/PackageReader.cs)。首版的 MDL 版本限制由 [ModelReader](../../src/Pwmv.Core/Models/ModelReader.cs) 在查看器入口执行。`decompile` 和[共享读取器](../../src/Pipewrench.Core/Models/StudioReader.Main.cs)保留既有版本范围。

| MDL 版本 | 后端 | 验收目标 |
|---|---|---|
| v10 | `goldsrc-managed` | 对齐 `hl25` |
| v44–48 | `source-managed` | 对齐选定的 `sdk2013sp` 或 `sdk2013mp` |
| v49 | `source-managed` | 按所选 Source 基准预览几何、骨骼和可解析的动画，返回 `unverified_format` |

根模型签名错误或版本字段不完整时返回 `invalid_model`。读到完整的 `IDST` 版本号后，范围外版本统一返回 `unsupported_mdl_version`，退出码为 1，不发布会话或图片。此判断先于模型与 Profile 的引擎匹配、正文和伴随文件校验。`game:` 路径需先由 Profile 定位根文件。

### 1.3 实现约束

- 渲染后端用自写的 C# 和 HLSL 实现，构建和运行均不依赖 Source SDK 或游戏 DLL。
- 公开的 SDK 源码和其他查看器用于核对格式、参数含义和行为。
- 仓库测试使用自制夹具。游戏模型、材质和由其生成的图片只保存在本机。

## 2. 模块结构

### 2.1 项目划分

```text
Pipewrench.slnx               两个工具和两套测试项目
Directory.Build.props         仓库根路径与公共构建设置
src/
  Pipewrench.Cli/             参数、交互、报告和命令入口，命令名 pipewrench
  Pipewrench.Core/            配置与工具管理、归档读取与提取、模型读取与反编译
  Pwmv.Core/                  进程内查看、会话、资源查找、姿态、渲染和图片输出
    GoldSrc/                  MDL v10 的姿态与材质
    Source/                   MDL v44–49 的网格、姿态、VMT 和 VTF
    Rendering/                D3D11 设备、离屏目标、HLSL、叠加层和 PNG
  Pwmv.Cli/                   参数解析、终端输出和工作进程启动，命令名 pwmv
tests/
  Pipewrench.Tests/           工具管理、解包和反编译测试
  Pwmv.Tests/                 查看器功能测试、跨产品架构检查及双语文档链接检查
  Shared/                     两套测试共用的模型、资源包夹具及进程辅助代码
  Consumers/                  分别只引用对应 Core 项目的外部调用示例
scripts/                      着色器增量编译检查
```

- [Pipewrench.Cli](../../src/Pipewrench.Cli/Pipewrench.Cli.csproj) 和 `Pwmv.Core` 分别引用 [Pipewrench.Core](../../src/Pipewrench.Core/Pipewrench.Core.csproj)。`Pwmv.Cli` 只直接引用 `Pwmv.Core`。Pipewrench 的独立构建无需查看器、Vortice 或着色器工具链。
- 两端共用 [Profile](../../src/Pipewrench.Core/Tools/Profiles.cs)、游戏模板、归档和模型读取器。四项目方案让其他 .NET 宿主能直接调用完整操作，代价是查看器分发包也会携带写入器。将 [Studio 数据与读取器](../../src/Pipewrench.Core/Models/README.md) 和 [反编译写入器](../../src/Pipewrench.Core/Models/Decompilation/README.md) 分目录维护，后续可根据同一 SDK 和配置下的包体积实测结果评估是否拆分程序集。
- [AssetOperations](../../src/Pipewrench.Core/Assets/AssetOperations.cs) 提供 `Decompile`、`List` 和 `Extract`，接收类型化请求和取消令牌。每次调用独立管理输入、伴随文件和输出路径。模型按组检查冲突，归档按条目发布。取消时返回已完成的工作和诊断，清理尚未发布的临时文件。
- [ProfileStore](../../src/Pipewrench.Core/Tools/ProfileWriter.cs) 加载、规划、应用和保存配置，保存前在互斥锁内核对磁盘版本。[Launch](../../src/Pipewrench.Core/Tools/Launch.cs) 分开解析启动参数和执行进程。CLI 负责参数验证、交互、标准输入、Ctrl+C、退出码、技能安装和文本及 JSON 报告。[独立消费者](../../tests/Consumers/Pipewrench.Consumer/Operations.cs) 仅引用 Core，无需访问 Studio 或 CLI 内部实现。
- D3D11 和 DXGI 使用 Vortice 绑定。[构建规则](../../src/Pwmv.Core/Rendering/Rendering.props)调用 Windows SDK 的 `fxc` 编译 HLSL，将字节码嵌入程序集。
- `pipewrench` 和 `pwmv` 均可安装为 .NET 全局工具，也可分别发布为 Windows x64 Native AOT 单文件。常规构建和工具包由共享项目带入 `lzham_alpha8.dll` 及其许可。AOT 静态链接 LZHAM，许可声明和查看器所需的着色器随程序内嵌。构建与安装步骤见[安装指南](../zh-CN/installation.md)。

在 Windows x64 上使用 .NET SDK 11.0.100，在同一路径分别干净检出 `e483050` 和 `1181bec`，运行 `dotnet pack -c Release`。迁入反编译写入器、批处理和工具管理后，pwmv 工具包从 1,392,160 字节增至 1,569,399 字节（+12.7%），全部条目解压后从 3,461,351 字节增至 4,118,243 字节。两次构建的 `Pipewrench.Core.dll` 分别为 475,648 和 910,848 字节。该差值覆盖整个操作层迁移。保留四项目布局，若发布体积成为限制，可据此评估单独拆出写入器的收益。

### 2.2 进程内调用

.NET 11 应用可以直接引用 [Pwmv.Core](../../src/Pwmv.Core/Pwmv.Core.csproj)。[ModelViewer.Open](../../src/Pwmv.Core/ModelViewer.cs) 在调用进程加载模型并创建渲染器。成功后，调用方通过 `State` 读取快照，使用 `Set` 更新姿态或相机，使用 `RenderPng` 写出图片，最后通过 `Dispose` 释放资源。操作结果包含成功值或结构化错误，快照保留版本号和警告。见[独立调用示例](../../tests/Consumers/Pwmv.Consumer/Preview.cs)。

进程内查看器和会话共用 [ViewEngine](../../src/Pwmv.Core/ViewEngine.cs) 的场景加载、姿态计算、渲染和提交逻辑。只渲染当前状态时版本号保持不变。将相机或姿态调整与图片路径一同传给 `RenderPng` 时，图片写入失败或提交前取消都会保留上一次成功的状态。

### 2.3 会话进程

```text
pwmv CLI ── 命名管道 ── 会话进程
                          ├─ 资源读取与姿态计算
                          └─ D3D11 绘制 → 读回 → PNG 或拼图
```

每个 CLI 会话对应一个后台进程，由它独占模型、GPU 资源和会话状态。[Pwmv.Cli](../../src/Pwmv.Cli/WorkerProcess.cs) 提供启动函数并分派私有工作进程参数。[SessionClient](../../src/Pwmv.Core/Session/SessionClient.cs) 只在 `open` 时调用启动函数。帮助和其它客户端命令无需创建渲染器。CLI 取得结果后立即退出。

- **登记。** 当前用户的私有目录保存会话 ID、管道名、进程身份和协议版本。`list` 连接端点确认存活，不能只检查 PID。管道仅允许当前用户访问。
- **协议。** 使用带长度前缀的 UTF-8 JSON，包含协议版本、请求 ID、命令、预期版本和参数。客户端先把本地路径转换为绝对路径。取消通知使用独立的接收路径，不在待取消的请求之后排队。
- **句柄。** 会话进程不得继承 CLI 的 stdin、stdout 和 stderr。否则 CLI 退出后，PowerShell 或 Agent 仍会一直等待管道关闭。参见 [Pipe Handle Inheritance](https://learn.microsoft.com/en-us/windows/win32/ipc/pipe-handle-inheritance)。
- **提交。** 先用候选状态渲染并写入临时 PNG，再检查取消请求。进入提交阶段后，依次替换目标图片、更新状态和版本号。任一步失败都保留原状态。
- **拼图。** 整张拼图作为一个请求执行。结束、失败或取消后，恢复已提交的状态及其骨骼矩阵。

## 3. 资源与模型读取

### 3.1 资源查找

1. **Source。** 按 `gameinfo.txt` 的 `SearchPaths` 顺序处理含 `GAME` 的路径 ID，保留重复键。支持组合 ID、`|gameinfo_path|`、`|all_source_engine_paths|`、通配目录、松散目录和资源包。
2. **跨 AppID 挂载。** `|appid_N|` 通过 Steam 安装信息定位。未安装的内容和无法解析的条目写入警告。
3. **GoldSrc。** 依次搜索主内容目录、`liblist.gam` 的 `fallback_dir` 继承链和 `valve`。每层按 `_addon`、语言后缀、`_hd`、目录本身的顺序查找，跳过未启用的变体。仅主目录在本层末尾查找 `_downloads`。[挂载选项](../../src/Pwmv.Core/Resources/GoldSrcOptions.cs)按 Profile 的游戏参数、本机设置和语言确定。
4. **Source 资源包。** [挂载逻辑](../../src/Pwmv.Core/Resources/SourceMounts.cs)按显式路径或通配项解析 VPK、FPX、GMA 和 APK。分卷包按目录文件去重。
5. **本地文件。** Source 模型所在的内容根优先于游戏内容。所有依赖沿用同一查找顺序，并记录实际命中的文件或资源包条目。

`upack` 和 `pwmv` 通过 [PackageArchive.CopyEntry](../../src/Pipewrench.Core/Packages/PackageArchive.cs) 读取预加载数据、分卷和压缩块。查看器限制单条目的解码大小。

### 3.2 模型读取

[StudioReader.Read](../../src/Pipewrench.Core/Models/StudioReader.cs) 接收主模型数据流和依赖查找回调，返回模型、伴随数据和逐项诊断。`pwmv` 直接使用读取结果，由 [SceneLoader](../../src/Pwmv.Core/Models/SceneLoader.cs) 选择引擎适配器。

- **统一模型。** 适配器将读取结果转换为骨骼、网格、皮肤、身体组、序列、挂点和命中框等运行时结构，渲染代码使用统一接口。
- **几何依赖。** Source 网格需要匹配的 VVD 和 VTX。v44–48 只选 `.dx90.vtx`。v49 预览按 `.dx90.vtx`、`.dx11.vtx`、`.dx80.vtx`、`.sw.vtx`、`.vtx` 顺序选取首个校验值匹配的文件。选定后正文损坏即报错。`decompile` 保留其独立的候选顺序。
- **校验和降级。** 校验签名、版本、校验值、表范围和索引。缺少必需几何文件返回 `missing_dependency`，根模型损坏、几何不匹配或越界返回 `invalid_model`。可选依赖缺失或损坏时分别报告 `missing_dependency` 或 `invalid_dependency`，保留其余功能及原始索引。

## 4. GoldSrc 渲染

`hl25` 的引擎没有公开源码，以其实际画面为最终依据。[Xash3D FWGS](https://github.com/FWGS/xash3d-fwgs/blob/563c445fe5862524f71f11ad2f66f8563700ded1/ref/gl/gl_studio.c)、[Half-Life Asset Manager](https://github.com/SamVanheer/HalfLifeAssetManager/tree/4df74a58a50438b8f4b974e04ab9f24fdfcbb811) 和 [HLMV 1.25 源码镜像](https://github.com/nekonomicon/HLMV/tree/276a33251a8b161de98301b83f56478545766161)用于提出待验证的规则。三者与实测冲突时，以实测为准。

### 4.1 姿态

1. 按序列、序列组和混合索引定位动画。组 0 的 `animOffset` 从主文件起点计算，外部组从各自的组文件起点计算。每根骨骼有六个轴的偏移，偏移为零时使用默认值。
2. 按 `valid/total` 展开压缩段。有效样本用完后重复最后一个值，跨段插值时读取下一段的首个样本。拒绝越界、`total` 为零，以及未覆盖全部帧就结束的数据。
3. 各轴的值为 `默认值 + 样本 × 比例`，再叠加控制器。位置线性插值，旋转用四元数球面插值。
4. 按 `motiontype` 将运动骨骼对应的平移轴归零。
5. 先合成多路混合，再沿父子层级计算模型空间矩阵。按 `hl25` 普通 `cycler` 的行为，双向混合使用第一混合字节，四向混合沿两轴插值，九路数据仅取前两路并使用第一混合字节。模组专用的玩家混合逻辑另行验证。

### 4.2 网格与材质

- **网格。** 负数绘制命令为三角扇，正数为三角带，零表示结束。位置和法线使用各自的骨骼索引。UV 按纹理实际尺寸归一化。
- **子模型与皮肤。** 子模型为 `(body / base) % nummodels`，纹理由皮肤族和网格的 `skinref` 确定。
- **光照。** 按顶点计算环境光和方向光。`FlatShade` 采用模型统一亮度。按 `hl25` 六向法线样本，单独设置 `FullBright` 时仍采用普通光照。亮度和 gamma 按样本校准。
- **Chrome。** 根据骨骼、视线和法线逐顶点生成纹理坐标，比较不同朝向的反光位置。
- **透明。** 按原网格顺序绘制。`masked` 以调色板索引 255 为透明色。加色在编码颜色空间混合，保留深度测试，关闭深度写入。两个标志同时存在时先做遮罩测试，再加色。
- **玩家颜色。** 上下身换色按纹理名中的调色板范围处理，归入 CLI 设计中的扩展功能。

## 5. Source 渲染

SP 和 MP 共用一个后端。只有官方源码或截图证明两者不同时，才为该处增加独立规则，并记录依据和对应测试。对照源码固定为 `master` 分支的 [`93cc9fd`](https://github.com/ValveSoftware/source-sdk-2013/tree/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/materialsystem/stdshaders)（MP）和 `singleplayer` 分支的 [`77567eb`](https://github.com/ValveSoftware/source-sdk-2013/tree/77567eb4bce8d7b6b7f73e929fcde3a331c0216e/src/materialsystem/stdshaders)（SP）。源码与基准运行时的画面不一致时，以画面为准。

- `VertexLitGeneric` 的 `$phongexponentfactor`、`$treesway` 系列和 `$lightmap` 参数只存在于 MP。`$phongexponentfactor` 改变 Phong 指数的计算，MP 的 Alyx 同视图对照可见该参数的影响。
- `UnlitGeneric`、`EyeRefract`、`Eyes`、`Teeth` 和 `Refract` 的绘制代码或着色器也有改动，`bone_setup.cpp` 同样如此。这些改动对无雾预览的画面和姿态有无影响，待核实。

### 5.1 网格与姿态

- 按 LOD 应用 VVD 修正表，再按 VTX 的条带组和索引组装网格，保留法线、切线、UV 和最多三根骨骼的权重。处理身体组、皮肤族和 LOD 材质替换。Source 网格与调试叠加层统一采用整数像素中心，按视口尺寸在投影阶段补偿 D3D11 的半像素偏移。
- 读取 MDL 内的动画分段和外部 ANI，合并包含模型的骨骼、序列和姿态参数，保留稳定的序列索引。
- 依次计算基础动画、混合、自动叠层、程序骨骼和 IK，最终骨骼矩阵供蒙皮、挂点、命中框和叠加层共用。帧数、周期和时长按混合权重计算，可对照 [bone_setup.cpp](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/bone_setup.cpp#L5493-L5580)。
- 首版用默认的姿态参数和控制器值完成上述计算。由用户调节这些参数属于扩展功能。
- 尚未实现的姿态功能写入 `capabilities`，受影响的序列返回 `pose_incomplete` 警告。

### 5.2 材质和纹理

- **VMT。** 支持 `Patch`、`include`、条件块和材质变量默认值，条件按基准运行时的 DirectX 级别取值。材质查找遵循 MDL 的材质目录、皮肤族和 LOD 替换。
- **VTF。** 支持 7.0–7.4 的二维、立方体和多帧纹理，以及基准运行时可用于模型的图像格式。按标志设置寻址、过滤和 mipmap。SP 和 MP 的 DXT1、DXT5 对照均能显示 7.4 图案，7.5 显示错误纹理。首版将 7.5 视为不可用，按第 5.4 节处理。
- **颜色空间。** 基础贴图按 sRGB 采样，法线和遮罩按线性数据采样。光照和透明混合在线性空间计算，输出时转换为 sRGB。MP 的 `UnlitGeneric` 半透明与加色对照支持这一混合规则，多层遮挡和排序需单独验证。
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

模型光照由六方向环境光和局部光源组成。默认六面线性 RGB 均为 `(0.30, 0.30, 0.30)`，白色方向光强度为 1，模型空间中由表面指向光源的方向为 `+X`。该组合按两套 HLMV 正面木箱的普通漫反射、半兰伯特和无光照对照校准。没有地图时，`env_cubemap` 使用固定的预览立方体贴图。图像测试通过 `Pwmv.Core` 设置光照和贴图，CLI 首版不提供光照参数。

### 5.4 未完成效果与回退

| 情况 | 绘制方式 | 警告 |
|---|---|---|
| 标准 Shader 含尚未实现的参数 | 绘制已支持的部分 | `material_incomplete` |
| 自定义 Shader，基础贴图可读 | 基础贴图加默认光照，不透明 | `material_fallback` |
| 材质缺失、损坏或没有可用的基础贴图 | 有光照的中性灰，不透明 | `material_fallback` |

处理以材质为单位，不影响其他网格。未实现的参数和缺失路径由 `inspect materials` 逐项列出。`material_incomplete` 表示尚未达到对齐目标，出现该警告的样本不能通过验收。模组可能用同名 Shader 替换标准实现，仅凭 VMT 无法识别，此时仍按标准 Shader 绘制。

## 6. 里程碑与验收

### 6.1 官方画面

使用第 1.1 节的参考构建，在隔离的内容目录中固定输入，保存原始截图。核对模型、伴随文件和材质的实际来源，区分原始资源和为隔离单项效果修改的副本。

| 基准 | 官方画面来源 | 重放条件 |
|---|---|---|
| `hl25` | 官方 OpenGL 运行时的游戏内 `snapshot` | 固定测试地图、眼位和 `cycler` 实体，1024×768，水平 FOV 90°。用重复截图和空场对照排除事件特效及背景干扰 |
| `sdk2013sp` | `bin/hlmv.exe -screenshot` | 624×401，正面自动居中，背景 `#75C4DB` |
| `sdk2013mp` | `bin/x64/hlmv.exe -screenshot` | 同 SP，跨分支比较使用相同输入 |

Source 静态样本可按水平 FOV 65° 重放。用 LOD 0 引用的顶点和原点求包围盒，目标点为 `(0, 0, Z 中点)`，距离为最大跨度的 1.34 倍。该取景用于复现参考图，CLI 默认取景见[相机约定](pwmv-cli-design.md#61-可复现的相机)。动画姿态另需核对采样时刻。

两套 HLMV 均用 v48 Advisor 逐一测试了单个 VTX 候选文件，只有 `.dx90.vtx` 能生成截图。两者也能显示换用标准材质的 EZ2 v49 静态样本 `potato_trophy` 和 `van_cab_controls`。这只确认了对应几何可加载，v49 按预览验收。

截图对比无法判断 SP 差异的原因时，可使用 [Source 参考图宿主](../../experiments/pwmv-source-host/README.md)，在相同的相机、姿态和光照下比较像素。该工具为可选项，不影响里程碑的完成。

### 6.2 验收方法

**自动测试防止退化。** 自制模型在 WARP 上渲染，检查预期投影和采样点，按容差比较基准图。基准图变化须经人工确认。姿态、材质参数等可计算的结果直接比较数值。真实游戏资产及其参考图仅用于本机对照。

**官方对比由人工确认。** 每个样本尽量使用与官方画面相近的视角、动画帧和光照，逐项检查：

- 轮廓、姿态、身体组和 LOD。
- 贴图的位置、方向和皮肤。
- 透明、加色和前后遮挡。
- 法线、高光、反射和自发光的位置与强弱。
- 整体明暗和颜色。

每次对比记录模型、材质、运行时分支及 BuildID、设备、视图设置、结论和已知差异。相机和输入可复现时，分别统计轮廓掩码差异及共同前景的 RGB 误差。裁切图只评估可见区域。轮廓吻合后仍须逐项验证姿态和材质效果。

**Source 姿态和材质分项验证。** 固定序列、帧和姿态参数，按骨骼索引核对有效骨骼的模型空间矩阵。分别检查基础序列、叠层合成和 IK 求解结果，另用受控目标位移验证 IK 响应。材质对照固定网格和视图，逐项改变参数或遮罩，检查效果实际影响的区域。眼睛和牙齿需单独核对可见部分。

已按源码实现但尚无官方画面的效果标为“画面未确认”，并在公布支持范围时注明。

**既有样本实测。** 在 Windows x64 的隔离内容目录中，来自 Half-Life、Half-Life 2 及其章节、Garry’s Mod 和 Entropy : Zero 2 的 55 个本地模型覆盖 v10、v44–49，均完成打开、查询、出图、重置和关闭。53 个模型首帧可见。单面彩窗切换到背面（`--view back`）后可见，使用加色材质的 `blackout` 切换到线框（`--mode wireframe`）后可见。3 个 GoldSrc 样本重置后，少量像素与首帧的单通道差值为 1。部分材质回退或报告效果不完整，另有一个模型报告姿态不完整。与官方查看器的画面一致性仍待确认。

### 6.3 里程碑

| 阶段 | 完成条件 |
|---|---|
| 1. 会话与离屏绘制 | 用测试宿主提供的网格完成 CLI 的全部会话命令，验证跨进程调用、管道及时关闭、版本冲突、取消、超时和异常退出 |
| 2. 资源与读取 | 覆盖 `upack` 的包格式、v10 和 v44–49 的读取、范围外版本拒绝、错误签名及损坏正文。核对搜索顺序、本地覆盖、缺失挂载和伴随文件诊断，保持共享读取器与 `decompile` 的既有测试通过 |
| 3. GoldSrc | v10 的姿态、光照、Chrome 和透明样本通过自动测试，并与 `hl25` 截图逐项确认 |
| 4. Source 基础 | v44–48 的静态和骨骼模型、皮肤、身体组、LOD 及顺序 1 的材质通过自动测试，分别与所选 SP 或 MP 的 HLMV 对照。混用标准材质、自定义 Shader 和缺失材质时，各网格按第 5.4 节绘制并报告警告 |
| 5. Source 材质与姿态 | 顺序 2–4 的材质效果以及混合、自动叠层、程序骨骼和 IK 逐项通过自动测试和官方对照。分支差异分别验证，受 `material_incomplete` 或 `pose_incomplete` 影响的效果仍待验收 |
| 6. v49 预览 | 覆盖 VTX v7 的两种布局（条带组和条带步长分别为 25/27、33/35 字节），检查几何、骨骼、可解析动画和出图。`state` 和每次出图的结果各含一条 `unverified_format`，可同时报告其他警告 |
| 7. 发布 | 在没有 Source SDK 的环境中，用全局工具和单独复制的 Native AOT EXE 分别打开 GoldSrc 和 Source 模型，检查模型、截图、生成拼图并关闭会话，确认后台进程退出。另用 AOT 验证含 LZHAM 压缩块的 VPK 资源读取 |

阶段 1、2 可并行，阶段 3、4 依赖前两个阶段，阶段 5 依赖阶段 4。用[跨版本 CLI 测试](../../tests/Pwmv.Tests/Compatibility/VersionCliTests.cs)核对版本分派、逐帧画面和失败时的会话清理。在本机用 Half-Life、Half-Life 2 及其章节、Garry’s Mod 和 Entropy : Zero 2 等真实样本复测本地与 `game:` 输入，覆盖打开、检查、调整、出图及关闭。仅有自制夹具的项目单独注明。

GoldSrc 姿态可先用现有夹具验证。`StudioFile.Gold("guard", "skin.bmp", separateSequence: true)` 与 `StudioFile.SequenceGroup("guard")` 构成一个两帧模型，根骨骼 X 在第 0、0.5、1 帧应为 1.25、2.25、3.25。

### 6.4 许可

- 项目沿用 [CC BY-SA 3.0](../../LICENSE.txt)，移动 Crowbar 移植代码时保留来源和修改说明。
- 复用第三方代码前逐文件确认来源和许可。禁止再许可或采用 GPL 的项目只用于核对行为。
- [Source SDK 许可](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/LICENSE)对代码用途和分发另有限制。不复制或逐句翻译其源码和着色器。参考图宿主只在本机构建，不随程序分发。
