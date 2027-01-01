# pwmv 实现调研

**采用独立的 .NET 11 命令行程序，每个会话启动一个常驻控制进程。** GoldSrc 和 Source 1 分别用 C# 读取资源、求取姿态和解释材质，共用 Direct3D 11 离屏绘制、自写 HLSL、调试层和 PNG 输出。正式实现不编译、链接或分发 Valve SDK 代码和库，不加载游戏 DLL 或执行游戏着色器。

**Source 首版以看清模型、检查动作和比较状态为目标。** 支持常用材质，遇到自定义效果时保留基础贴图，贴图也不可用时绘制中性灰。按材质回退，避免为不同模组维护专用渲染路径。详见[自研后端及样本调查](#3-source-自研渲染后端)。

本文结合 Pipewrench `15cfd0d`、公开资料和本机文件检查。自研后端尚待实现及图像验收。用户可见行为见[命令行交互设计](pwmv-cli-design.md)。

## 1. 如何交付独立的 pwmv

### 1.1 拆分入口和共享代码

现有 [pipewrench.csproj](../../pipewrench.csproj) 是单个 `net11.0` 可执行项目，使用 `PackAsTool=true`、`ToolCommandName=pipewrench`，默认收集项目目录下的 C# 源码，仅排除了 `artifacts`、`dist`、`tests` 等目录。[Program.cs](../../Program.cs) 也只有一个 CLI 入口。

增加一个命令分支不能交付独立的 `pwmv`。直接在仓库子目录放第二份 `Program.cs`，还会被根项目的默认源码收集规则纳入。

建议采用以下项目边界，目录为拟议结构：

```text
pipewrench.csproj             原有 CLI
Shared/
  Pipewrench.Core.csproj      Profile、模板及共享的模型和 VPK 读取
pwmv/
  pwmv.csproj                 独立 CLI、会话控制、PNG 和拼图
  Rendering/                  D3D11 离屏绘制、相机、HLSL 和调试层
  GoldSrc/                    MDL v10、姿态与调色板材质
  Source/                     资源搜索、模型与动画、VMT 和 VTF
tests/
  Pwmv/                       CLI、会话、模型和图像测试
```

1. 根项目的 `DefaultItemExcludes` 加入 `Shared/**` 和 `pwmv/**`，由两个 CLI 分别引用共享项目。移动到共享项目的源文件只编译一次，保持现有命名空间和反编译行为。
2. 共享项目先提取只读 Profile 解析、游戏模板及 v10 读取所需的数据类型和辅助代码。现有 [Profiles.cs](../../Tools/Profiles.cs) 的 `Input.Json` 引用 [ToolCommand.cs](../../Tools/ToolCommand.cs#L1-L21) 定义的 `ToolJson`，拆分时应把命令专用序列化上下文留在原 CLI，避免共享层反向依赖可执行项目。
3. `pwmv.csproj` 单独设置 `OutputType=Exe`、`PackAsTool=true`、`ToolCommandName=pwmv` 和独立的包 ID。沿用 `artifacts/tools`，另设 `dist/pwmv/` 存放目录发布物。参见 [.NET 工具打包说明](https://learn.microsoft.com/en-us/dotnet/core/tools/global-tools-how-to-create)。
4. 将会话入口放在同一托管程序的内部启动路径，按安装位置启动自身。打包自有着色器和必要的图形依赖。工具包与目录发布均要从安装位置验收，构建机无需安装 Source SDK 或游戏。

拟采用的独立构建入口：

```powershell
dotnet pack .\pwmv\pwmv.csproj -c Release
dotnet tool install --global pwmv --source .\artifacts\tools
dotnet publish .\pwmv\pwmv.csproj -c Release -r win-x64 -o .\dist\pwmv
```

首版优先保证可安装的工具包和完整目录发布。根项目已有的 NativeAOT 发布配置包含 LZHAM 静态链接和专用资源，不能直接复制为查看器的发布方案。查看器的 AOT、裁剪、图形绑定及原生依赖另行验证。

### 1.2 会话与图片的职责

```text
pwmv CLI ── 本机命名管道 ── 常驻会话控制进程
                              ├─ GoldSrc 或 Source 资源读取、姿态与材质
                              └─ 公共 D3D11 绘制 → 读回 → PNG / 拼图
```

**控制进程是会话状态的唯一所有者。** 它解析 Profile、维护版本和超时、串行处理请求、校验状态、持有模型与 GPU 资源并发布文件。一个会话只选择一个引擎后端。CLI 在请求结束后退出。

建议采用以下通信协议：

- 当前用户私有的会话登记目录保存 ID、管道名、进程身份、协议版本及摘要。`list` 核实端点存活再返回，不能只凭 PID 判断会话存在。命名管道限制为本机当前用户访问。
- 控制消息使用长度前缀的 UTF-8 JSON，包含协议版本、请求 ID、命令、预期版本及参数。客户端在发送前解析本地输入和输出绝对路径。取消通知携带原请求 ID，控制进程须能在渲染期间接收通知，不能让取消通知排在待取消的操作之后。
- 会话控制进程不得继承调用者的 stdin、stdout、stderr 管道，也不依赖调用者的控制台生命周期。启动握手使用独立 IPC，后台诊断单独处理。`open` 只写一次最终结果，CLI 退出后调用者即可读到流结束信号。否则，即使 CLI 已退出，后台进程持有的管道写入句柄仍可能使 PowerShell 或 Agent 一直等待。参见 Microsoft 的 [Pipe Handle Inheritance](https://learn.microsoft.com/en-us/windows/win32/ipc/pipe-handle-inheritance)。
- 两个后端都在会话进程内按完整有效状态求取姿态，输出网格、变换、材质和诊断。公共绘制层在设备线程上处理 D3D11 上下文和资源，统一相机、叠加、颜色及像素行方向。首版采用不透明背景。
- 控制层统一完成拼图和 PNG 编码，管道仅返回结果和图片路径。

一次修改先构造候选状态，由后端渲染并将图片编码到临时文件。控制进程在进入最终提交阶段前检查取消请求；决定提交后不再接受取消，先发布 PNG，成功后再替换已提交状态和版本号。排队中的请求可以撤销；执行中确认取消时，清理临时文件和候选状态，返回 `cancelled`。取消未就绪的 `open` 还须销毁会话。客户端断连不等于取消成功，未收到最终响应时须重新查询状态。

拼图一次占用会话队列，逐格采样，不逐格修改版本。拼图结束、操作失败或取消后，后端必须在处理下一条查询或渲染请求前恢复已提交快照，包括骨骼矩阵及其他派生数据。无法恢复的设备或进程故障结束会话并报告 `session_lost`。

`close` 或超时后释放模型、归档文件流及 GPU 资源，关闭管道并注销登记。图片文件独立于会话生命周期。

## 2. GoldSrc：已有读取器与自有渲染

### 2.1 参考项目和取舍

| 项目 | 可核实的实现与许可 | 对 pwmv 的作用 |
|---|---|---|
| [原版 HLMV 1.25](https://www.chumba.ch/chumbalum-soft/hlmv/index.html) | [源码镜像](https://github.com/nekonomicon/HLMV/tree/276a33251a8b161de98301b83f56478545766161)包含传统查看器；[文件声明](https://github.com/nekonomicon/HLMV/blob/276a33251a8b161de98301b83f56478545766161/src/mdlviewer.cpp#L1-L17)允许免费分发，[模型代码](https://github.com/nekonomicon/HLMV/blob/276a33251a8b161de98301b83f56478545766161/src/studio_utils.cpp#L1-L10)另有 Valve、Id 声明 | 核对传统行为，不据此推定完整修改及再许可权 |
| [Jed’s HLMV](https://www.moddb.com/games/half-life/downloads/jeds-half-life-model-viewer-136) | [发布说明](https://gamebanana.com/tools/4779)列出透明、加法、UV、武器原点、准星和事件等功能 | 预览能力基准，完整源码及再利用许可未核实 |
| [Half-Life Asset Manager](https://github.com/SamVanheer/HalfLifeAssetManager/tree/4df74a58a50438b8f4b974e04ab9f24fdfcbb811) | Qt/OpenGL；[自定义许可](https://github.com/SamVanheer/HalfLifeAssetManager/blob/4df74a58a50438b8f4b974e04ab9f24fdfcbb811/LICENSE.md#L7-L17)禁止再许可和出售副本，[第三方清单](https://github.com/SamVanheer/HalfLifeAssetManager/blob/4df74a58a50438b8f4b974e04ab9f24fdfcbb811/docs/third-party-dependencies.md)列明 SDK 来源 | 交叉核对格式、动画和预览语义 |
| [hlmvqt](https://github.com/iOrange/hlmvqt/tree/df605ab3152ca5abe6cfea74bfee124e5ca9b337) | Qt 6/OpenGL，[MIT](https://github.com/iOrange/hlmvqt/blob/df605ab3152ca5abe6cfea74bfee124e5ca9b337/LICENSE)；[动画代码](https://github.com/iOrange/hlmvqt/blob/df605ab3152ca5abe6cfea74bfee124e5ca9b337/halflifemodel.cpp#L49-L85)注明参考原版 HLMV | 简洁的解码参考，复用前逐文件确认来源 |
| [HalfLifeModelViewer-Next](https://github.com/G4YdON/HalfLifeModelViewer-Next/tree/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77) | C#、WinUI 3、D3D11，[MIT](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/LICENSE)；[作者说明](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/README.md#L92-L99)介绍参考来源 | 技术栈最接近，优先审查其运行时和绘制实现 |
| [Xash3D FWGS](https://github.com/FWGS/xash3d-fwgs/blob/563c445fe5862524f71f11ad2f66f8563700ded1/ref/gl/gl_studio.c#L1-L20) | 兼容引擎，相关渲染代码为 GPL-3.0-or-later | 独立交叉核对动画和绘制语义 |

首选参考 Next 固定提交 `7c2db4a`，配合 HLAM、原版 HLMV 和 Xash3D 验证差异。Next 的[渲染项目](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/HalfLifeModelViewer.Rendering.csproj)面向 `net10.0`，使用 Vortice.Direct3D11、DXGI、D3DCompiler 和嵌入式 HLSL。建议沿用这类技术组合，以 `System.Numerics` 实现姿态计算，不引入 WinUI、编辑器和交换链。

### 2.2 提取读取能力，不经过反编译输出

Pipewrench 已有可用的 v10 读取基础：

- [SourceModel.GoldCompanions](../../Models/SourceModel.cs#L14-L100)按序列组数量枚举 `名称01.mdl` 等文件，主文件没有内嵌纹理时查找 `名称T.mdl`，并校验 `IDSQ`、`IDST` 和版本。
- [SourceMdlFile10.ReadAnimations](../../Models/Studio/SourceMdlFile10.cs#L353-L407)按混合、骨骼、六轴读取动画记录；[ReadFaces 和 ReadTextureData](../../Models/Studio/SourceMdlFile10.cs#L798-L859)保留绘制命令、纹素和调色板。
- [SourceModel10](../../Models/Studio/SourceModel10.cs#L126-L205)已读取骨骼、控制器、挂点、命中框、序列和身体组，但外部纹理及皮肤直到 `WriteQcFile()` 才合入主数据。[BuildBoneTransforms](../../Models/Studio/SourceMdlFile10.cs#L521-L563)只根据骨骼初始位置和旋转建立静态变换。

应提取一个纯读取入口，返回模型数据、伴随文件状态和逐项诊断，在加载阶段合并外部纹理和皮肤。反编译入口继续遵循其原有依赖错误及输出规则；查看器根据依赖状态决定哪些预览仍可用。不要先导出 QC/SMD 再读回，导出过程会带入文件命名和坐标转换语义。

原版 [PostLoadModel](https://github.com/nekonomicon/HLMV/blob/276a33251a8b161de98301b83f56478545766161/src/studio_utils.cpp#L234-L288) 在伴随文件失败时释放模型，Next 的[序列组加载](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Core/Mdl/StudioModelLoader.cs#L316-L435)和[外部纹理加载](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Core/Mdl/StudioModelLoader.cs#L609-L721)允许部分预览。`pwmv` 选择后者的交互策略，同时保留现有签名校验。缺失文件与损坏数据应分别诊断，不能将损坏的主模型当作白模成功打开。

### 2.3 从压缩动画得到模型空间姿态

Next 的 [BoneAnimator.Evaluate](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Core/Animation/BoneAnimator.cs#L29-L141)、[压缩数据采样](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Core/Animation/BoneAnimator.cs#L636-L819)和[姿态合成](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Core/Animation/BoneAnimator.cs#L327-L618)给出了完整的运行时参考。

1. 由序列、序列组和混合索引定位动画表。每根骨骼的六轴记录包含六个 16 位相对偏移；偏移为零的轴采用默认值。
2. 按 `valid/total` 遍历压缩段。段内显式样本用完后重复最后一个有效值，跨段插值时读取下一段的首个样本。现有 [ReadAnimationValues](../../Models/Studio/SourceMdlFile10.cs#L613-L640) 遇到 `total == 0` 时直接退出循环。查看器须增加完整性校验，拒绝越界、无效计数及尚未覆盖声明帧数就提前结束的数据。
3. 各轴按 `默认值 + 样本 × 比例` 恢复，再应用控制器修正。位置采用线性插值，旋转转换为四元数后进行球面插值。
4. 按序列的 `motiontype` 和 `motionbone` 处理运动提取。对标有 `STUDIO_X`、`STUDIO_Y`、`STUDIO_Z` 的轴，将指定运动骨骼的对应局部平移分量归零，保留其他分量。参见[原版 HLMV](https://github.com/nekonomicon/HLMV/blob/276a33251a8b161de98301b83f56478545766161/src/studio_render.cpp#L274-L282)和 [Next 的运动轴处理](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Core/Animation/BoneAnimator.cs#L352-L375)。
5. 对多路动画按混合轴合成局部姿态，再按父子层级建立模型空间矩阵。使用 `System.Numerics` 行向量时为 `local × parent`。普通双向、四向和特殊九向混合须分别验证，不能将所有多路序列都按双向处理。

可用 [Xash3D 的 R_StudioCalcBones](https://github.com/FWGS/xash3d-fwgs/blob/563c445fe5862524f71f11ad2f66f8563700ded1/public/xash3d_mathlib.c#L412-L485) 交叉核对。HLAM 的 [AdvanceFrame](https://github.com/SamVanheer/HalfLifeAssetManager/blob/4df74a58a50438b8f4b974e04ab9f24fdfcbb811/src/hlam/entity/StudioModelEntity.cpp#L240-L278) 以 `帧数−1` 作为循环周期；CLI 绝对定位和相对步进则按明确端点处理，不隐式回绕。

**已有可计算的验收样本。** 使用 [StudioFile.Gold 和 SequenceGroup](../../tests/Models/StudioFile.cs#L45-L106)，调用 `StudioFile.Gold("guard", "skin.bmp", separateSequence: true)` 构造主模型，配合 `StudioFile.SequenceGroup("guard")` 构造 `guard01.mdl`。这样得到的是带外部序列组的两帧单三角形模型；`Gold` 的默认参数只生成单帧序列。根骨骼 X 初值为 `1.25`，比例为 `0.5`，样本为 `0、4`，因此：

| 采样帧 | 插值后的样本 | 模型空间根骨骼 X |
|---|---:|---:|
| 0 | 0 | 1.25 |
| 0.5 | 2 | 2.25 |
| 1 | 4 | 3.25 |

这些是由夹具推导的预期值，可先验收姿态，再比较截图。样本的 FPS 为 24，两端帧之间相隔 `1/24` 秒。

另有一处格式差异需要真实样本裁定：第 0 序列组的动画起点，[原版 HLMV](https://github.com/nekonomicon/HLMV/blob/276a33251a8b161de98301b83f56478545766161/src/studio_render.cpp#L286-L296)和 Pipewrench 直接采用 `animOffset`，[HLAM](https://github.com/SamVanheer/HalfLifeAssetManager/blob/4df74a58a50438b8f4b974e04ab9f24fdfcbb811/src/hlam/formats/studiomodel/StudioModel.hpp#L99-L112)与 [Next](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Core/Animation/BoneAnimator.cs#L156-L191)还增加组内基址。应补充非零基址样本，确认适用格式后再调整共享读取器。

### 2.4 网格、材质与调试绘制

**网格和皮肤。** 原版 [SetupModel](https://github.com/nekonomicon/HLMV/blob/276a33251a8b161de98301b83f56478545766161/src/studio_render.cpp#L574-L590) 按 `(body / base) % nummodels` 选择子模型。Next 的 [TriangleDecoder](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/Scene/TriangleDecoder.cs#L49-L130) 将负数命令展开为三角扇、正数展开为三角带，零结束；每角读取位置索引、法线索引和纹素坐标，条带逐三角形交替绕序。[SceneRenderer](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/Scene/SceneRenderer.cs#L147-L246) 按皮肤族与 `mesh.SkinRef` 解析纹理，使用实际纹理尺寸归一化 UV。

Next 的 [Skinner](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/Scene/Skinner.cs#L31-L55) 对位置和法线共用骨骼矩阵；Pipewrench 已[分别读取两套骨骼索引](../../Models/Studio/SourceMdlFile10.cs#L678-L718)。应保留这个区别，位置应用完整骨骼变换，法线使用对应骨骼的旋转并归一化。模型坐标到绘制坐标的转换集中处理，同时核对绕序和背面剔除。

**材质。** 参考 [TextureConverter](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Core/Textures/TextureConverter.cs#L11-L94) 将 256 色调色板转为 BGRA，仅对 masked 纹理把索引 255 解释为透明。[Model.hlsl](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/Shaders/Model.hlsl#L45-L100) 展示了 Chrome、透明裁剪、FlatShade 和 FullBright 的处理；[绘制顺序](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/Scene/SceneRenderer.cs#L320-L348)为不透明、遮罩、加法，加法阶段只读深度。Chrome 的视觉一致性需用参考图验证。玩家上下衣换色可参考 HLAM 的 [PaletteHueReplace](https://github.com/SamVanheer/HalfLifeAssetManager/blob/4df74a58a50438b8f4b974e04ab9f24fdfcbb811/src/hlam/formats/studiomodel/EditableStudioModel.cpp#L113-L145)。

**叠加层。** 参照 [SceneHelperRenderer](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/Scene/Helpers/SceneHelperRenderer.cs#L286-L345) 独立绘制骨骼、挂点、命中框、控制器、眼位和法线。所有辅助图元复用本帧最终骨骼矩阵及同一视图投影，避免模型移动后调试层仍停在静止姿态。

### 2.5 离屏输出

原版 Windows [dumpViewport](https://github.com/nekonomicon/HLMV/blob/276a33251a8b161de98301b83f56478545766161/src/GlWindow.cpp#L613-L648) 使用 GDI `GetPixel` 输出 TGA。Next 的 [SaveBackBuffer](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/Device/SwapChainTarget.cs#L260-L310) 使用 staging texture、`CopyResource`、`Map` 和 `RowPitch` 读回 BMP；HLAM 的 [TakeScreenshot](https://github.com/SamVanheer/HalfLifeAssetManager/blob/4df74a58a50438b8f4b974e04ab9f24fdfcbb811/src/hlam/plugins/halflife/studiomodel/StudioModelAsset.cpp#L291-L355) 为透明截图重新绘制到帧缓冲。

建议直接创建指定尺寸的 D3D11 颜色和深度目标，完成绘制后复制到可读 staging texture，逐行处理 `RowPitch`，交给公共 PNG 输出层。两个后端共用该路径，无需桌面截图或 `Present`。硬件 D3D11 和 [WARP](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/Device/GraphicsDevice.cs#L50-L60) 分别验证，记录实际设备类型；无显示器环境及透明输出作为独立测试条件。

## 3. Source 自研渲染后端

### 3.1 可行性和首批样本

Source 1 的模型、动作和材质都可以从资源文件取得。已有 [C# 项目 uSource 的功能表](https://github.com/DeadZoneLuna/uSource#studio-models-mdl--vvd--vtx--phy--ani--vhv)列出 MDL v44–49、蒙皮网格、VMT、VTF 及部分动画支持，亦列明皮肤族和程序骨骼等缺口。它是独立加载的可行性参考。PWMV 自行实现运行时和着色逻辑，不引入 Unity 或移植该项目。

首个验收环境选 **`sdk2013sp` 的 `hl2` 内容**。本机 AppID 243730，`upcoming`，BuildID 397216。以下结果来自对 `hl2_textures_dir.vpk` 和 `hl2_misc_dir.vpk` 及分卷的只读检查。按此顺序合并同名虚拟路径，忽略大小写。模型版本取磁盘原始文件头。[早期原生宿主记录](../../experiments/pwmv-source-host/native-research.md#37-source-宿主实测)中的 v48 是缓存转换后的版本。

| 模型路径（相对 `models/`） | 文件与结构 | 自研后端的验收重点 |
|---|---|---|
| `props_c17/bench01a.mdl` | MDL v44，VVD v4，DX90 VTX v7，5 个 LOD | 切换 LOD，检查基础贴图，省略独立反射遮罩后仍可辨认 |
| `props_junk/trafficcone001a.mdl` | MDL v44，VVD v4，DX90 VTX v7，1 个 LOD | 核对色带、UV 和磨损位置，基础纹理的 Alpha 用作反射遮罩 |
| `combine_soldier.mdl` | MDL v46，VVD v4，DX90 VTX v7，6 个 LOD，1 个本地序列 | 两套皮肤、条件块中的基础贴图、骨骼蒙皮及省略高级效果后的预览 |
| `combine_soldier_anims.mdl` | 被士兵包含的 v48 动画模型，159 个本地序列，另有同名 ANI | 允许动画依赖没有独立网格。核对合并后 160 个序列，包含模型内索引 6 的 `cower` 对应根模型索引 7 |

两个包的 `models/**/*.mdl` 共 2,201 项，其中 v44 有 2,116 项。首批验证样本用到的 v44、v46、v48 布局，按文件能力判断能否预览。反编译器的[版本分派](../../Models/ModelHandler.cs#L66-L84)仅用于定位候选读取器。

### 3.2 按内容目录解析资源

1. 用有效 Profile 和 `--game-dir` 确定安装根和内容目录。按 `gameinfo.txt` 的 `FileSystem/SearchPaths` 顺序构建会话只读索引。以 [Source 搜索路径的公开语义](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/filesystem_init.cpp#L653-L895)和本机文件交叉核对。验证现有 ValveKeyValue 库能否保留重复键、顺序及条件，不能先转成唯一键字典。
2. 首批覆盖含 `game` 的组合路径 ID、相对安装根的路径、`|gameinfo_path|`、`|all_source_engine_paths|`、`custom/*` 的有序展开、松散目录和 Valve VPK v1/v2。区分独立包、逻辑名 `hl2_misc.vpk` 对应的 `hl2_misc_dir.vpk` 和分卷。SP 的配置也列出本机不存在的 `hl2_pak.vpk`，记录未命中并继续查找。跨 AppID、语言及特定分支条件按实际支持情况报告，不能静默宣称搜索顺序完整。
3. 从 [Vpk.Read](../../Packages/Vpk.cs#L47-L145) 和 [PackageArchive](../../Packages/PackageArchive.cs) 提取按条目读取的能力，拼接预载数据和目录内或分卷数据，支持有界随机访问。避免解包整个游戏或引入 Titanfall 的解压依赖。保留现有 `upack` 行为。
4. 本地输入优先挂载从 `models/` 推导出的内容根，核对根模型的实际物理路径。所有依赖复用同一搜索顺序，记录命中目录或包、条目和覆盖关系。规范化分隔符和大小写，拒绝越出允许内容根的资源引用。模型包含和材质引用分别检测循环，限制深度、条目大小及解码内存。

### 3.3 从磁盘数据到姿态和网格

[SourceModel49](../../Models/Studio/SourceModel49.cs#L94-L218) 已串联 MDL、VVD、VTX 和 ANI 读取。提取经来源核查的只读部分，输入可寻址流和资源解析器，输出模型数据与依赖诊断。避免由渲染器调用 `Decompile`、依赖 QC/SMD 输出或共享可变的反编译设置。

- **网格。** 核对签名、版本、MDL/VVD/VTX 的校验值、偏移、计数和索引。先覆盖 `.dx90.vtx`。按 LOD 应用 [VVD fixup](../../Models/Studio/SourceVvdFile04.cs#L117-L139)，解析 [VTX](../../Models/Studio/SourceVtxFile07.cs) 的条带组、索引和网格内原始顶点编号，保留法线、切线、UV、骨骼权重。核对身体组、空子模型、皮肤族和 LOD 材质替换。缺少必需几何或混用不匹配的伴随文件时，打开失败。
- **动画。** 读取 [MDL 动画分段](../../Models/Studio/SourceMdlFile49.cs#L784-L871)和[外部 ANI 块](../../Models/Studio/SourceAniFile49.cs)。首批用一个包含模型验证骨骼、动画和序列映射，保留来源及稳定索引。对未支持的包含结构、混合和缺失动画，保留可独立采样的动作，禁用受影响的序列。无可用动作时回到绑定姿态并提示。
- **采样。** 用 C# 计算默认姿态、位置插值、四元数插值、局部到模型空间的骨骼变换和蒙皮矩阵。以[公开的时间和混合行为](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/bone_setup.cpp#L5493-L5580)为对照，分别测试单帧、末帧、小数帧和混合变化。核对绑定姿态下逆绑定矩阵的作用。挂点、命中框、骨骼查询和调试层复用同一采样结果。
- **限制。** 对尚未实现的自动叠层、IK、程序骨骼和 Flex 标明影响。能可靠采样基础动作时保留预览；无法解释的动作标记不可用。所有可重放的结果只用显式状态和采样时间。

### 3.4 材质和纹理

对同一批包中 `materials/models/` 下的文件按虚拟路径去重。去除行注释后统计 VMT 首个名称，读取 VTF 头的版本和高分辨率图像格式。1,377 份 VMT 中有 1,192 份 `VertexLitGeneric` 和 58 份 `UnlitGeneric`。1,499 份 VTF 中有 1,442 份 DXT1 或 DXT5。这些统计只用于确定开发优先级，不能据此推算模型还原率。

**首版只维护一套通用材质逻辑。** C# 读取参数并选择绘制状态，自写 HLSL 实现基础贴图、简单光照或无光照、常用透明和加色模式。按可用数据逐级回退，单个材质的异常只影响使用它的网格。所有模型共享以下规则。

| 可用数据 | 默认绘制行为 |
|---|---|
| 识别 `VertexLitGeneric` 或 `UnlitGeneric` 且基础贴图可读 | 使用对应的通用光照或无光照模式。忽略未实现的效果，保留已支持的参数 |
| 未知 Shader 或无法解释其光照逻辑，但能取得基础贴图 | 使用基础贴图和默认光照，按不透明材质绘制 |
| VMT 缺失、损坏或无法取得可用基础贴图 | 使用有光照的不透明中性灰，保留几何轮廓、动画和调试层 |

- **VMT。** 按 MDL 材质目录、皮肤映射和 LOD 替换查找。读取常规 `$basetexture` 和明确的遮罩、透明、加色标志。士兵的两套 VMT 都只在条件块中指定基础贴图，首批支持选取 `>=dx90_20b` 块。复杂条件、`Patch` 或代理无法解释时按上表处理。避免为个别文件增加特判。
- **VTF。** 先覆盖样本中的 7.1 和 7.3，验证旧式缩略图布局与资源目录，优先支持 DXT1/5（BC1/3）。首版取基础帧的二维图像，校验偏移与大小，正确处理颜色空间。其他格式或布局无法读取时回退。参考 [Valve Texture Format](https://developer.valvesoftware.com/wiki/Valve_Texture_Format)。
- **效果边界。** [VertexLitGeneric](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/materialsystem/stdshaders/vertexlitgeneric_dx9.cpp) 涉及法线、自发光、反射和 Phong 等组合。首版允许省略这些效果。例如长椅和路锥都可省略环境反射，路锥的 Alpha 用作反射遮罩，不能据此把整个模型画成半透明。
- **模组边界。** [LUX](https://github.com/LUX-Shaders-Team/LUX-Shaders/blob/c71803c9ff132003da991a6e3b12b6c8c5adafdc/README.md) 可替换 `materialsystem` 下的实现。同名 Shader 的行为也可能改变，仅凭 VMT 无法识别所有差异。始终标明自研预览，按可读数据执行统一回退，不按游戏、模组或文件名分派专用渲染逻辑。后续只评估能普遍改善预览的功能。

回退自动生效，不增加兼容开关和逐参数警告。返回约定见 [CLI 设计](pwmv-cli-design.md#source)。

## 4. 许可与发布边界

Pipewrench 的 [LICENSE.txt](../../LICENSE.txt) 标明 CC BY-SA 3.0，并保留 Crowbar 0.74 的来源和修改说明。提取共享代码时应保留这些声明。选择性复用 Next 等 MIT 代码时，逐文件核实来源并保留版权和许可文本；HLAM、旧 HLMV 和 GPL 兼容引擎优先用于行为对照。

[Valve Source 1 SDK 许可](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/LICENSE)对 SDK 用途和分发有专门条款。PWMV 只参考公开的格式、参数含义、行为和设计思路。依据独立记录的输入、输出与测试用例编写 C# 和 HLSL，避免复制、逐句翻译或通过生成工具转换 Valve 源码、头文件及着色器。提取已有读取器时核对来源与许可，保留必要声明。

构建及发布检查覆盖项目引用、着色器来源和包内文件。正式工程独立于[历史原生宿主实验](../../experiments/pwmv-source-host/README.md)，不提供调用该宿主的回退路径。安装包只包含自写着色器，不附带 Source SDK、游戏二进制或游戏资产。真实样本从用户已有的本地内容读取，仓库测试使用自制夹具。独立实现消除了正式构建对 SDK 的依赖，第三方组件和素材仍按各自条款处理。

## 5. 建议里程碑与验收

| 阶段 | 交付与通过条件 |
|---|---|
| 1. 独立入口与会话 | 两个 CLI 能分别打包、安装和运行。用测试后端验证 PowerShell 管道结束、关闭原终端后跨进程操作、两会话隔离、版本冲突、取消、超时及异常退出 |
| 2. 公共绘制与 GoldSrc | 在硬件 D3D11 和 WARP 上校验离屏读回、相机、调试层及 PNG。根骨骼 X 满足 `1.25、2.25、3.25`。覆盖运动轴、压缩段提前结束、条带和扇形、不同位置与法线骨骼、皮肤族、遮罩与加法重叠、缺失伴随文件及部分预览重放 |
| 3. Source 静态模型 | 从 [StudioFile](../../tests/Models/StudioFile.cs#L111-L238) 的 Source、VVD、VTX 夹具开始，补充 VPK、VMT 和 VTF。验证路径优先级、伴随文件校验、LOD 和默认回退。再用 SP 长椅和路锥核对方向、贴图和轮廓 |
| 4. Source 骨骼模型 | 用士兵验证包含模型、外部 ANI、`cower` 帧定位、两套皮肤、挂点和命中框。模拟缺少动画或材质，验证其余功能可用。材质验收只覆盖通用行为和默认回退 |
| 5. 跨命令与发布 | 两个后端均完成下列工作流。在无 Source SDK 的环境中用自制资源运行安装包和目录发布物，核查产物及已加载模块，确认不依赖游戏运行时 |

### 回归用例

1. **会话和图片。** `pwmv open ... --json | ConvertFrom-Json` 返回首图和会话 ID，管道立即结束。关闭原终端后，从另一进程依次执行 `state`、`set`、`step`、`shot`、`sheet`、`reset` 和 `close`。拼图后核对骨骼变换、图片和版本号。
2. **资源和回退。** 同一模型同时使用常规材质、自定义 Shader 和缺失贴图。验证正常区域保持原效果，另两处分别保留基础贴图和显示中性灰。全部材质缺失仍可预览。回放 `settings` 后结果一致。另测本地同名覆盖、缺少必需几何、错误校验值和越界索引，避免用材质回退掩盖模型错误。
3. **提交与取消。** 分别覆盖排队取消、渲染期间取消、进入最终提交后收到取消以及目标文件替换失败。核对退出码、最终图片和版本号。取消未就绪的 `open` 后不得遗留可操作会话。
4. **图像。** 以方向、轮廓、UV、姿态、材质分区、遮罩和颜色空间为基准，在固定环境下做容差比较。记录实际使用的设备和回退结果。历史原生截图仅供目视对照，跨 GPU 逐像素一致和游戏专属光照均不作为验收条件。
