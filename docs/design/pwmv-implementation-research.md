# pwmv 实现调研

**建议采用独立的 .NET 11 命令行程序、每会话一个常驻控制进程，以及两个职责明确的渲染后端。** GoldSrc 复用 Pipewrench 的 MDL v10 读取能力，以 C# 和 Direct3D 11 自建渲染器；Source 由匹配游戏分支和位数的 C++ 宿主加载游戏自身的渲染 DLL 和着色器。

**Source 原生绘制路线已在本机两套 x86 运行时上跑通。** `sdk2013sp` 和 `hl2` 均能从游戏挂载中加载模型、执行原生着色、在隐藏窗口连续出图并恢复姿态。Half-Life 2 的冷启动首帧存在可重复的差异。详见[宿主实测](#37-source-宿主实测)。

本文结合 Pipewrench `f3d1f7d`、所引公开源码和本机实验。多人版 x64、完整查看器会话和发布条件仍待验证。用户可见行为见[命令行交互设计](pwmv-cli-design.md)。

## 1. 如何交付独立的 pwmv

### 1.1 拆分入口和共享代码

现有 [pipewrench.csproj](../../pipewrench.csproj) 是单个 `net11.0` 可执行项目，使用 `PackAsTool=true`、`ToolCommandName=pipewrench`，默认收集项目目录下的 C# 源码，仅排除了 `artifacts`、`dist`、`tests` 等目录。[Program.cs](../../Program.cs) 也只有一个 CLI 入口。

增加一个命令分支不能交付独立的 `pwmv`。直接在仓库子目录放第二份 `Program.cs`，还会被根项目的默认源码收集规则纳入。

建议采用以下项目边界，目录为拟议结构：

```text
pipewrench.csproj             原有 CLI
Shared/
  Pipewrench.Core.csproj      Profile 读取、模板和共享模型读取
pwmv/
  pwmv.csproj                 独立 CLI、会话控制、PNG 和拼图
  GoldSrc/                    姿态计算、D3D11 和调试绘制
  SourceHost/                 分支专用 C++ 原生宿主
tests/
  Pwmv/                       CLI、会话、模型和图像测试
```

1. 根项目的 `DefaultItemExcludes` 加入 `Shared/**` 和 `pwmv/**`，由两个 CLI 分别引用共享项目。移动到共享项目的源文件只编译一次，保持现有命名空间和反编译行为。
2. 共享项目先提取只读 Profile 解析、游戏模板及 v10 读取所需的数据类型和辅助代码。现有 [Profiles.cs](../../Tools/Profiles.cs) 的 `Input.Json` 引用 [ToolCommand.cs](../../Tools/ToolCommand.cs#L1-L21) 定义的 `ToolJson`，拆分时应把命令专用序列化上下文留在原 CLI，避免共享层反向依赖可执行项目。
3. `pwmv.csproj` 单独设置 `OutputType=Exe`、`PackAsTool=true`、`ToolCommandName=pwmv` 和独立的包 ID。沿用 `artifacts/tools`，另设 `dist/pwmv/` 存放目录发布物。参见 [.NET 工具打包说明](https://learn.microsoft.com/en-us/dotnet/core/tools/global-tools-how-to-create)。
4. 将会话入口放在同一托管程序的内部启动路径，按安装位置启动自身；原生宿主按分支和架构作为配套文件部署。构建清单须显式纳入宿主、必要运行库和自有着色器资源。工具包与目录发布均要从安装后的实际位置做启动验收。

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
                              ├─ GoldSrc：进程内 C# / D3D11
                              └─ Source：私有 IPC → C++ 原生宿主
```

**控制进程是会话状态的唯一所有者。** 它解析 Profile、维护版本和超时、串行处理请求、校验状态、组织拼图、编码 PNG、发布文件。GoldSrc 直接持有模型与 GPU 资源；Source 每个会话单独启动一个原生子进程，避免不同游戏的 DLL、全局单例和环境变量共存于同一进程。CLI 本身在请求结束后退出。

建议采用以下通信协议：

- 当前用户私有的会话登记目录保存 ID、管道名、进程身份、协议版本及摘要。`list` 核实端点存活再返回，不能只凭 PID 判断会话存在。命名管道限制为本机当前用户访问。
- 控制消息使用长度前缀的 UTF-8 JSON，包含协议版本、请求 ID、命令、预期版本及参数。客户端在发送前解析本地输入和输出绝对路径。取消通知携带原请求 ID，控制进程须能在渲染期间接收通知，不能让取消通知排在待取消的操作之后。
- 会话控制进程与原生宿主不得继承调用者的 stdin、stdout、stderr 管道，也不依赖调用者的控制台生命周期。启动握手使用独立 IPC，后台诊断单独处理。`open` 只写一次最终结果，CLI 退出后调用者即可读到流结束信号。否则，即使 CLI 已退出，后台进程持有的管道写入句柄仍可能使 PowerShell 或 Agent 一直等待。参见 Microsoft 的 [Pipe Handle Inheritance](https://learn.microsoft.com/en-us/windows/win32/ipc/pipe-handle-inheritance)。
- Source 宿主提供加载、查询、采样渲染和释放操作。游戏调用集中在拥有设备和窗口的线程。每次渲染传入完整有效状态，返回实际应用的参数、诊断和带尺寸、行距、像素格式的二进制像素数据，不经 stdout 传图。
- 两个后端都向控制层交付行方向和颜色约定一致的像素缓冲。控制层统一完成拼图及 PNG 编码，确保两个后端使用相同的输出格式。首版采用不透明背景；透明通道另行验证。

一次修改先构造候选状态，由后端渲染并将图片编码到临时文件。控制进程在进入最终提交阶段前检查取消请求；决定提交后不再接受取消，先发布 PNG，成功后再替换已提交状态和版本号。排队中的请求可以撤销；执行中确认取消时，清理临时文件和候选状态，返回 `cancelled`。取消未就绪的 `open` 还须销毁会话。客户端断连不等于取消成功，未收到最终响应时须重新查询状态。

拼图一次占用会话队列，逐格采样，不逐格修改版本。拼图结束、操作失败或取消后，后端必须在处理下一条查询或渲染请求前恢复已提交快照，包括骨骼矩阵及其他派生数据。无法恢复的原生故障结束会话并报告 `session_lost`。

`close` 或超时后释放后端、关闭私有通道、注销登记。控制进程异常退出时应确保其专属 Source 子进程随之退出。图片文件独立于宿主生命周期。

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

建议直接创建指定尺寸的 D3D11 颜色和深度目标，完成绘制后复制到可读 staging texture，逐行处理 `RowPitch`，交给公共 PNG 输出层。GoldSrc 不需要桌面截图或 `Present`。硬件 D3D11 和 [WARP](https://github.com/G4YdON/HalfLifeModelViewer-Next/blob/7c2db4aeb44d0a308dfbe2f7f556da697bb01f77/src/HalfLifeModelViewer.Rendering/Device/GraphicsDevice.cs#L50-L60) 分别验证，记录实际设备类型；无显示器环境及透明输出作为独立测试条件。

## 3. Source：必须经过游戏原生管线

### 3.1 哪些项目能作为实现依据

| 项目 | 可核实的内容 | 取舍 |
|---|---|---|
| [Source SDK 2006 EP1 HLMV](https://github.com/Source-SDK-Archives/source-sdk-2006-ep1/tree/e0b3d19b206ccf3764d851d63963471b30bb5451/utils/hlmv)，`e0b3d19` | 完整 Win32 应用，含启动、加载、动画、绘制、截图 | 原生查看器历史基准 |
| [source-sdk-hlmv](https://github.com/Source-SDK-Resources/source-sdk-hlmv/tree/303fe4c0e0b67040c80d29c9ed80289344bc844d)，`303fe4c` | [作者说明](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/README.md)明确源自 EP1，适配 SDK 2013 和 VS 2022 | 对照启动及绘制差异，不能直接视为现代 x64 实现 |
| [Valve Source SDK 2013](https://github.com/ValveSoftware/source-sdk-2013/tree/93cc9fd08e7fcf31c91429bedf205f4d369eadea)，`93cc9fd` | 现代接口、动画实现、模型预览控件及客户端截图代码 | 首个适配器的优先依据；该提交没有完整 `utils/hlmv` 应用 |
| [HLMV++](https://ficool2.github.io/HammerPlusPlus-Website/updates.html) | 更新记录涉及分支、TF2 64 位着色器和 AppID 挂载问题 | 现实兼容性参考，未取得可审查的实现源码 |
| [TFMV](https://github.com/neodoso/TFMV) | GPL-3.0，依赖 HLMV.exe 自动化 | 工作流参考，无法代替自有宿主 |
| [source-model-viewer](https://github.com/EditaNEmilis/source-model-viewer)、[source-engine-model-loader](https://github.com/gkjohnson/source-engine-model-loader)、[WebGL Source](https://github.com/toji/webgl-source/blob/master/model.html) | 分别使用[自有 OpenGL 渲染器](https://github.com/EditaNEmilis/source-model-viewer/blob/main/viewer/renderer.py)、[Three.js 材质](https://github.com/gkjohnson/source-engine-model-loader/blob/master/src/VMTLoader.js)或 [WebGL](https://github.com/toji/webgl-source/blob/master/js/source-mdl.js) | 能读模型或 VMT，不满足执行游戏着色器的要求 |

因此不建议移植完整旧 HLMV 界面，也不采用窗口自动化、独立 GLSL 近似材质或导出中间模型的路线。原生宿主只保留游戏资源管理、姿态、绘制、查询和像素读回。

### 3.2 分支与 ABI 是第一道门槛

EP1 和现代 SDK 的公开头文件存在明确差异：

| 接口或布局 | EP1 | SDK `93cc9fd` |
|---|---|---|
| `STUDIO_VERSION` | 44 | 48 |
| 文件系统 | `VFileSystem017` | `VFileSystem022` |
| 材质系统 | `VMaterialSystem076` | `VMaterialSystem082`，另定义旧版 080 |
| StudioRender | `VStudioRender023` | `VStudioRender025` |
| Cvar | `VEngineCvar003` | `VEngineCvar004` |
| MDLCache | `MDLCache004` | 同名，但方法布局不同 |

**相同接口名也不能证明 ABI 兼容。** [EP1 IMDLCache](https://github.com/Source-SDK-Archives/source-sdk-2006-ep1/blob/e0b3d19b206ccf3764d851d63963471b30bb5451/public/datacache/imdlcache.h#L168-L195) 和[现代 IMDLCache](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/datacache/imdlcache.h#L177-L206) 都叫 `MDLCache004`，现代版本却在 `Release` 后插入 `GetRef`，改变了后续虚函数的位置。[EP1 StudioRender](https://github.com/Source-SDK-Archives/source-sdk-2006-ep1/blob/e0b3d19b206ccf3764d851d63963471b30bb5451/public/istudiorender.h#L303-L334) 使用 `GetBoneToWorld` 和返回整数的 `DrawModel`；[现代版本](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/istudiorender.h#L276-L337)要求锁定骨骼和 Flex 数组，显式传入矩阵、权重及结果结构。

社区移植还有两处直接的 x64 障碍：[studio_utils.cpp](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/studio_utils.cpp#L1156-L1254) 直接访问 `pVertexBase`、`virtualModel`，而[现代 studio.h](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/studio.h#L2330-L2431) 在 64 位下已将相关指针迁入 `studiohdr2_t`；[mxwindow.cpp](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/mxtk/src/win32/mxwindow.cpp#L66) 用 `(LONG)this` 保存指针，存在截断问题。

应按**游戏分支、运行时架构、匹配的 SDK 和接口布局**构建适配器，接口字符串只用于初步检查。x64 首选试验对象为 Source SDK 2013 Multiplayer，对应仓库的 [`sdk2013mp` 模板](../../Tools/Games.cs#L87-L90)，AppID 为 `243750`，`Mod` 为 `hl2`。优先验证 x64 运行时及无需跨 AppID 挂载的内容配置。现代 SDK 提供 [x64 库目录](https://github.com/ValveSoftware/source-sdk-2013/tree/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/lib/public/x64)，但实际安装布局、运行时位数及这些库与安装版本的兼容性仍须实机核实。

Windows [不允许 64 位进程直接加载 32 位 DLL](https://learn.microsoft.com/en-us/windows/win32/winprog64/process-interoperability)。旧分支若纳入支持，另建匹配的 x86 原生宿主并复用进程间协议。不能仅修改编译目标，或将[现有反编译版本分派](../../Models/ModelHandler.cs#L66-L84)作为渲染支持列表。

### 3.3 选择运行时并初始化系统

[Games.cs](../../Tools/Games.cs) 已记录 AppID、Mod、Exe、Bin；[Discovery.FromGame](../../Tools/Discovery.cs#L48-L81) 还允许部分游戏借用其他 Steam 安装的工具。外部 `hlmv.exe` 所在目录因此不能直接作为对应游戏的渲染运行时。

适配器应分别记录安装根、内容目录、平台 DLL 目录、Mod 的 `GAMEBIN`、架构及实际加载路径。[FileSystem_GetExecutableDir](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/filesystem_init.cpp#L293-L397) 展示了 `SDK_EXEC_DIR`、VProject 及 `bin\x64` 等处理；仓库模板中还存在 `bin\win64`、`game\bin` 等布局。仅在原生子进程内设置环境，依照 [Windows DLL 加载指南](https://learn.microsoft.com/en-us/windows/win32/dlls/dynamic-link-library-security) 限制查找目录，避免用户模型目录或另一款游戏的 DLL 混入。

[EP1 CHLModelViewerApp::Create](https://github.com/Source-SDK-Archives/source-sdk-2006-ep1/blob/e0b3d19b206ccf3764d851d63963471b30bb5451/utils/hlmv/mdlviewer.cpp#L879-L935) 和[社区移植对应实现](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/mdlviewer.cpp#L899-L965) 使用 `CSteamApplication`、`CSteamAppSystemGroup` 与 `AddSystems` 组织下列系统：

| 模块 | 历史查看器使用的系统 |
|---|---|
| `materialsystem.dll` | 材质系统及硬件配置 |
| `studiorender.dll` | StudioRender |
| `datacache.dll` | DataCache、MDLCache、StudioDataCache |
| `vphysics.dll` | 物理、碰撞和表面属性 |
| `soundemittersystem.dll`、`soundsystem.dll` | 声音相关系统 |

文件系统由应用框架环境提供，Cvar 通过 `VStdLib_GetICVarFactory` 注册。社区移植还显式连接 Tier1、Tier2 和材质系统。现代 [IAppSystemGroup](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/appframework/IAppSystemGroup.h#L93-L166) 定义创建、连接、预初始化、初始化、关闭、断开和销毁阶段；[interface.cpp](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/tier1/interface.cpp) 提供 `Sys_LoadModule`、`Sys_GetFactory` 和 `CreateInterface`。

建议从匹配分支的框架生命周期出发，逐项核实连接顺序、必需工厂和依赖。旧查看器的模块清单没有要求显式启动游戏或加载 `client.dll`、`server.dll`，但这不能证明现代分支所需模块完全相同，也不能据此删除声音系统。

### 3.4 挂载资源与选择着色器

[社区移植的 SetupSearchPaths、PreInit 和 Main](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/mdlviewer.cpp#L986-L1115) 展示了 Steam 环境建立、内容挂载、搜索路径载入、`PLATFORM` 添加、适配器设置和材质系统 `ModInit`。[现代 filesystem_init.cpp](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/filesystem_init.cpp#L653-L895) 进一步处理 `gameinfo.txt` 的路径标记、平台后缀、通配目录和 VPK。

一个具体障碍是 `|appid_N|`。现代源码把该逻辑置于 `#ifdef ENGINE_DLL` 内，非引擎项目明确报错；Valve 的 [mod_tf/gameinfo.txt](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/game/mod_tf/gameinfo.txt) 又实际使用 `|appid_440|` 和 `|appid_243750|` 挂载多个 VPK 和内容目录。独立工具直接编入这份源码不足以复现完整挂载。须确认匹配分支支持的 Steam 挂载方式，保持原搜索顺序和订阅条件；无法完成时报告缺失挂载。

外部 MDL 使用[文件系统的 AddSearchPath 和 RelativePathToFullPath](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/filesystem.h#L558-L591)：将调用者指定的模型内容根以 `GAME`、`PATH_ADD_TO_HEAD` 加入本会话，在交给模型缓存前核对实际命中的根模型。此挂载不改变原生模块来源。

着色器需要分别核实两层：

- **Shader API 后端。** 历史 HLMV 默认 `shaderapidx9.dll`；[现代接口](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/materialsystem/imaterialsystem.h#L581-L679)还定义 `shaderapivk`，并要求 `SetShaderAPI`、`SetAdapter` 在初始化前调用。由分支适配器选择实际支持的后端。
- **材质 Shader 和变体。** SDK 有 [VertexLitGeneric](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/materialsystem/stdshaders/vertexlitgeneric_dx9.cpp)、[stdshader_dx9](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/materialsystem/stdshaders/stdshader_dx9.vpc)及输出到游戏目录的 [game_shader_generic_std](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/materialsystem/stdshaders/game_shader_generic_std_tf.vpc) 等工程。原型应记录实际模块、材质名、Shader 名及错误材质状态，确认使用对应安装的着色器和资源。

[Valve utilmatlib.cpp](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/utils/common/utilmatlib.cpp#L23-L70) 虽然加载材质系统，却初始化 `shaderapiempty.dll`，适合材质查询，不能作为实际出图的证据。

### 3.5 模型缓存、姿态和绘制

[社区移植 StudioModel::LoadModel](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/studio_utils.cpp#L138-L253) 在缓存临界区中调用 `FindMDL`、`GetStudioHdr`，构造 `CStudioHdr`，再读取物理数据、命中框、`GetHardwareData` 和各级 LOD 材质。[现代 IMDLCache](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/datacache/imdlcache.h#L177-L269) 明确 `FindMDL` 默认走 `GAME` 并增加引用。

宿主应等待必需数据可用，检查 `IsErrorModel`、硬件数据、材质错误及依赖状态。一个用户可操作的根模型仍可能需要 `$includemodel`、外部动画块、VVD、VTX 等资源。根模型不存在、命中引擎错误模型或缺少必需的几何数据时，加载失败并报告原因。错误材质须指出受影响的材质及资源路径，即使允许保留诊断性预览，也不能将其视为完整着色成功。

**动画。** [SetUpBones](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/studio_render.cpp#L396-L620) 使用 `IBoneSetup` 初始化姿态、累积动画与叠层、处理 autoplay、控制器和 IK，之后沿父骨骼生成世界矩阵。现代 SDK 的 [bone_setup.cpp](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/bone_setup.cpp#L2292-L2338) 提供相应实现。其 [Studio_MaxFrame、Studio_FPS、Studio_CPS 和 Studio_Duration](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/bone_setup.cpp#L5493-L5580) 根据姿态参数和混合权重计算有效范围与周期。

`Studio_MaxFrame` 只有在加权帧数大于 1 时才减 1，因此单帧动画可能返回 1；`Studio_CPS` 对单帧动画不累加周期，`Studio_Duration` 则可能返回 0。适配器应根据实际参与混合的动画识别单帧静态序列，统一向 CLI 报告 `frameCount=1`、`maxFrame=0`，避免直接透传 SDK 的帧上限。

历史 [GetMaxFrame 和 SetFrame](https://github.com/Source-SDK-Archives/source-sdk-2006-ep1/blob/e0b3d19b206ccf3764d851d63963471b30bb5451/utils/hlmv/studio_render.cpp#L176-L206) 将帧号转换为 cycle，末帧使用接近 1 的值避免回到起点。应由适配器处理分支的周期和端点语义，保留 CLI 请求的帧位置。还要隔离[自动播放及实时钟](https://github.com/Source-SDK-Archives/source-sdk-2006-ep1/blob/e0b3d19b206ccf3764d851d63963471b30bb5451/utils/hlmv/studio_render.cpp#L85-L121)，避免相同状态因命令间隔而产生不同姿态。

**原生绘制。** [社区移植 DrawModel](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/studio_render.cpp#L1752-L1878) 区分静态道具和动画模型，设置骨骼、视线、Flex、光照、skin、body、命中框组和 LOD，最终调用 `DrawModelStaticProp` 或 `DrawModel`。

现代 Valve 实现提供了更直接的参考：[CPotteryWheelPanel::SetupRenderState](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/vgui2/matsys_controls/potterywheelpanel.cpp) 设置视图、投影、局部灯光及环境光立方体；[CMDLPanel::OnPaint3D](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/vgui2/matsys_controls/mdlpanel.cpp) 绑定环境贴图、设置 Flex、锁定骨骼矩阵，调用 `CMDL::SetUpBones` 和 `Draw`。只需抽取其单根模型路径，不移植 VGUI 和合并模型逻辑。

以下两项需按分支处理。

1. [CMDL](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/tier3/mdlutils.h#L35-L80) 有声明和调用者，但在该 SDK 源码树中未找到完整 `mdlutils.cpp`。本机 SP x86 库已成功链接并执行 `CMDL::Draw`。多人版 x64 仍需验证对应 Tier3 库，不能使用时可按匹配的公开 `IBoneSetup` 与 `IStudioRender` 接口实现。
2. 社区移植的 [DummyMaterialProxyFactory](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/matsyswin.cpp#L96-L104) 返回空代理。TF2 的[隐身、无敌、燃烧等代理](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/game/client/tf/c_tf_player.cpp#L1788-L1919)依赖客户端实体状态。即使执行了原生 Shader，也未必还原这些动态效果。应将缺失代理和依赖实体的效果单独列为能力限制。

### 3.6 窗口、读回和释放

[MatSysWindow](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/matsyswin.cpp#L179-L215) 为真实 HWND 配置窗口模式，调用 `SetMode`、`OverrideConfig`，注册资源释放和恢复回调。[绘制循环](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/matsyswin.cpp#L810-L897) 展示了材质系统与 StudioRender 的帧开始、渲染上下文、相机矩阵和帧结束。

[EP1](https://github.com/Source-SDK-Archives/source-sdk-2006-ep1/blob/e0b3d19b206ccf3764d851d63963471b30bb5451/utils/hlmv/matsyswin.cpp#L981-L1013) 和[社区移植](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/matsyswin.cpp#L970-L1002) 的 `dumpViewport` 实际使用 Windows `GetDC/GetPixel` 保存 TGA，不适合作为可靠的后台出图方案。现代 SDK 提供两条更合适的证据：

- [CViewRender::WriteSaveGameScreenshotOfSize](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/game/client/view.cpp#L811-L846) 从后缓冲调用 `ReadPixels(..., IMAGE_FORMAT_RGB888)`。
- [CReplayScreenshotTaker](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/game/client/replay/replay_screenshot.cpp#L102-L242) 创建独立渲染目标，执行 Push、渲染、读取和 Pop。[材质系统接口](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/public/materialsystem/imaterialsystem.h#L964-L1006)规定 `CreateNamedRenderTargetTextureEx2` 的分配时机，结束分配可能触发资源重建。

本机两个 x86 环境均已用隐藏 HWND 加固定尺寸渲染目标读回 RGB。接入公共 PNG 层时仍须核对方向、颜色空间和行布局。无 HWND、无交互桌面、最小化后连续输出和透明背景均须分开验证。

结束会话时按持有关系释放模型引用、渲染目标和材质资源，调用 `ModShutdown`，再按框架逆序关闭、断开和卸载。参考[模型释放](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/studio_utils.cpp#L50-L112)和[应用退出](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/hlmv/mdlviewer.cpp#L1067-L1134)，避免照抄历史版本重复初始化或关闭的逻辑。

### 3.7 Source 宿主实测

**结论**　独立 x86 宿主可以在已登录的 Windows 桌面会话中，用隐藏 HWND 加载下列两套运行时，从游戏 VPK 绘制静态道具和骨骼角色，并连续读回 RGB 数据，经 PNG 编码和解码核对。建议先用这两个样本环境开发控制进程与宿主间的协议，保留 `sdk2013mp` x64 为独立验证项。本机未安装 AppID `243750`。

| 运行时 | 本机安装 | 实测结果 |
|---|---|---|
| `sdk2013sp` | Source SDK Base 2013 Singleplayer，AppID `243730`，`upcoming`，BuildID `397216` | 独立渲染目标与后缓冲两次运行均正常退出，10 对 RGB 文件逐字节一致 |
| `hl2` | Half-Life 2，AppID `220`，BuildID `19307283` | 独立渲染目标两次冷启动均正常退出。长椅首帧与第二帧有差异，后续恢复帧与第二帧一致 |

**复现环境**　Windows 11 x64（Build 26300），RTX 4090，驱动 `32.0.16.1088`，适配器 0，DX support level 95。使用 MSVC 工具集 `14.52.37025`、Windows SDK `10.0.26100.0` 和本机 `revision-sdk` 的 `sp/src`（`35e45b6`）构建 Win32 控制台程序。[临时参考实现及复现命令](../../experiments/pwmv-source-host/README.md)记录了本地预编译库的识别信息。正式实现接管用例后删除该实验目录并移除此链接。

#### 启动与资源来源

1. **构建。** 本地 x86 `tier3.lib` 提供 `CMDL::Draw`、`SetUpBones` 等符号。宿主编入 `studio.cpp`、`bone_setup.cpp`、`collisionutils.cpp`、`filesystem_init.cpp`，用 `IMDLCache` 实现虚拟模型、动画块等回调。最初的 `/MT` 构建在 `PostShutdown` 后以 `0xC0000374` 退出，补入 `tier0/memoverride.cpp` 后正常退出。只检查出图会漏掉这个错误。
2. **模块。** 每次从新的临时目录启动。子进程将选定安装的 `bin` 用于 DLL 查找，`VProject` 和 `-game` 指向同一安装的 `hl2`。通过 `CAppSystemGroup` 注册 `VEngineCvar004`、`VFileSystem022`、`VMaterialSystem080`、`VStudioRender025`、`VPhysics031`、`VDataCache003`、`MDLCache004` 和 `VStudioDataCache005`。按已加载模块路径核对，`tier0`、`vstdlib`、`filesystem_stdio`、`materialsystem`、`studiorender`、`vphysics`、`datacache`、`shaderapidx9`、`stdshader_dx9` 和 `stdshader_dbg` 均来自各自安装的 `bin`。这些用例无需启动游戏或显式注册声音系统。
3. **挂载。** 连接 Tier1–3 后调用 `FileSystem_UseVProjectBinDir(true)`、`FileSystem_SetBasePaths` 和 `FileSystem_LoadSearchPaths`。两套 `hl2/gameinfo.txt` 的 `SteamAppId` 均为 `220`，须与安装 AppID 分开记录。实测 `GAME` 依次包含 `hl2_sound_vo_english.vpk`、`hl2_textures.vpk`、`hl2_sound_misc.vpk`、`hl2_misc.vpk` 和松散目录 `hl2`。Half-Life 2 还在语音包后挂载了 `hl2_pak.vpk`。`GAMEBIN` 指向 `hl2/bin`，`PLATFORM` 包含 `platform_misc.vpk` 和 `platform`。宿主直接使用这些本地搜索路径，未调用跨 AppID 挂载。
4. **设备。** 在初始化前选择 `shaderapidx9.dll` 并调用 `SetAdapter(0, MATERIAL_INIT_ALLOCATE_FULLSCREEN_TEXTURE)`。进入 `Main` 后先检查适配器数量，再执行 `ModInit`、窗口模式 `SetMode`、`OverrideConfig` 和单线程绘制。隐藏窗口每帧处理消息并调用 `SetView`。使用 `CreateNamedRenderTargetTextureEx2` 创建 512 × 512、独立深度缓冲的目标，分配完成后再加载模型。在 Push 与 Pop 之间执行 `CMDL::Draw`、`Flush(true)` 和 `ReadPixels`。释放模型和渲染目标后调用 `ModShutdown`，由框架逆序关闭系统。

#### 样本与像素核对

两套运行时均从 `GAME` 读取下列模型。表中版本为缓存返回的头版本，SP 的 VPK 原文件头分别为 v44、v44、v46。检查根 LOD 的材质和 `$basetexture`，四项材质均报告 `VertexLitGeneric`，材质和基础纹理均未标为错误。

| 虚拟路径 | 缓存及材质 | 确认的画面变化 |
|---|---|---|
| `models/props_c17/bench01a.mdl` | v48，静态，1 骨骼、5 LOD，`models/props_c17/bench01a` | 模型偏航角从 +30° 改为 −30°，64,976 个像素改变。转回后与第二帧相差 0 像素 |
| `models/props_junk/trafficcone001a.mdl` | v48，静态，1 骨骼、1 LOD，`models/props_junk/trafficcone001a` | 45,054 个非背景像素，橙白色带与磨损纹理可辨 |
| `models/combine_soldier.mdl` | v48，44 骨骼、6 LOD、1 个包含模型、160 个序列、2 套皮肤。材质为 `models/combine_soldier/` 下的 `combinesoldiersheet` 和 `combinesoldiersheet_shotgun` | 序列 7 `cower` 的时间从 0 改为 0.35 秒，38,204 个像素改变。回到 0 秒改用皮肤 1，35,383 个像素改变。恢复皮肤 0 后与原图相差 0 像素 |

统计以 512 × 512 的 RGB888 为准，每行 1,536 字节，背景为 `(28, 44, 68)`。任一通道不同计为一个变化像素。每张 PNG 均经 Pillow 解码并与原始 RGB 逐字节核对。上述数量仅供本机复测参考。原型将播放速率设为 30，时间采样只用于确认姿态变化，帧号转换和端点仍需按分支验证。

另用 SP 安装的 HLMV v1.22 `-screenshot` 对从同一 VPK 取出的样本生成 TGA。角色序列 0 `ragdoll` 的正面轮廓、面罩、护甲与袖口可对应，路锥的色带和磨损位置可对应。HLMV 路锥底部有裁切，长椅取景只覆盖局部。两边相机与光照未标定，未做等视角逐像素或颜色空间验收。

#### 失败对照与后续验收

- **无设备。** Windows 会话 0 中，直接枚举 D3D9 和材质系统均得到 0 个适配器。继续执行 `ModInit` 时在 `shaderapidx9.dll` 触发 `0xC0000005`。加检查后宿主返回 9 并正常关闭框架。同一账户的交互会话 1 枚举到 1 个适配器，绘制时 `IsWindowVisible` 始终为 0。隐藏窗口的结果不能外推到无交互桌面或无 HWND。
- **静默读回失败。** SP 将 `SetAdapter` 的标志单独改为 0，`ReadPixels` 和 `ReadPixelsAndStretch` 分别保留了缓冲区预填值 17 和 23。早期探针仍以 0 退出。归档版检查角点清屏色，反例首帧即返回 3。正式验收应同时检查已知像素、内容变化和退出状态。
- **冷启动差异。** Half-Life 2 两次运行中，固定参数的长椅首帧与第二帧均有 12,798 个像素不同，非背景像素数均为 43,161。SP 同项为 0。差异成因尚未确定。建议将首帧单列，在提交首图前验证稳定性。
- **缺失模型。** 两套运行时请求不存在的 `models/pwmv_missing_6971.mdl` 均得到句柄 0，读取模型头后 `IsErrorModel` 为真。正常样本也曾取得句柄 0，故必须检查错误模型状态。
- **范围。** 此处验证了原生绘制和读回。外部内容覆盖、缺失伴随文件和错误材质反例、动态材质代理、设备恢复、多会话、跨进程 CLI 与打包发布仍待验收。实验中使用空代理工厂。SDK 许可适用性和发布条件仍需单独确认。

## 4. 许可与发布边界

Pipewrench 的 [LICENSE.txt](../../LICENSE.txt) 标明 CC BY-SA 3.0，并保留 Crowbar 0.74 的来源和修改说明。提取共享代码时应保留这些声明。选择性复用 Next 等 MIT 代码时，逐文件核实来源并保留版权和许可文本；HLAM、旧 HLMV 和 GPL 兼容引擎优先用于行为对照。

Source 社区移植的根 [LICENSE](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/LICENSE) 为宽松的 0BSD 文本，但仓库同时包含 [SOURCE_SDK_2013_LICENSE](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/SOURCE_SDK_2013_LICENSE)，源码还保留 Valve 与 [Mete Ciragan/mxToolKit](https://github.com/Source-SDK-Resources/source-sdk-hlmv/blob/303fe4c0e0b67040c80d29c9ed80289344bc844d/mxtk/include/mx/mx.h#L1-L13) 声明。不能将整个历史源码库统一视为可按 0BSD 再许可的代码。

[Valve Source 1 SDK 许可](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/LICENSE)对 SDK 用途和分发条件有明确规定，涉及修改版 Valve 游戏、免费分发、许可文本、第三方声明和版权保留。**在使用 SDK 代码或库开发独立查看器原型前，须确认该用途的许可适用性；发布前再确认原生宿主、依赖和声明文件的分发条件。** 进程隔离解决位数和稳定性问题，不能代替许可确认。游戏 DLL、专属着色器和游戏资产由用户本机安装提供，不纳入查看器安装包。

## 5. 建议里程碑与验收

| 阶段 | 交付与通过条件 |
|---|---|
| 1. 独立入口与会话 | 两个 CLI 能分别打包、安装和运行；`open --json` 经 PowerShell 管道立即返回；关闭原终端后仍能操作会话；验证两个会话隔离、版本冲突、取消确认、超时及异常退出 |
| 2. Source 可行性原型 | [SP 与 HL2 x86 实测](#37-source-宿主实测)已覆盖加载、挂载、原生着色、静态和骨骼模型出图及部分 HLMV 目视核对。待确认 SDK 用途许可，在 `sdk2013mp` x64 独立复验并补齐同条件参考图比较 |
| 3. GoldSrc 数值与纹理 | 根骨骼 X 满足 `1.25、2.25、3.25`；覆盖运动轴提取、压缩段提前结束、条带和扇形、不同位置与法线骨骼、皮肤族、遮罩和加法重叠、缺失伴随文件及部分预览状态重放 |
| 4. 跨命令图片工作流 | 固定相机和帧后重复出图；切换皮肤、身体组、动画、视角和调试层；拼图后恢复原姿态；取消和存盘失败时核对图片、状态及版本号 |
| 5. Source 分支验收与扩展 | 验证游戏及外部内容路径、后台连续出图、错误资源识别、游戏专属 Shader、设备恢复、连续关开及同游戏多会话；按分支记录跨 AppID 挂载和动态代理的支持范围 |

图像验收优先核对模型方向、轮廓、骨骼位置、材质、遮罩、反射及颜色空间，在固定环境下做容差比较。不要用跨 GPU 逐像素一致作为唯一标准。

**第二阶段只判断原生绘制路线是否可行。** 若候选分支无法完成应用框架初始化、合法资源挂载、原生着色或像素读回，应明确记录失败阶段和限定条件。能够解析 MDL、取得接口工厂或生成一张非空图片，都不足以证明该游戏已兼容。

Source 分支进入首版支持列表前，还须在声明支持的运行环境中通过以下验收：

1. **跨进程连续操作。** 用 `pwmv open ... --json | ConvertFrom-Json` 取得会话 ID 和首图路径，确认管道正常结束。关闭原终端后，从另一进程依次执行 `state`、`set`、`shot` 和 `close`。
2. **资源来源与错误识别。** 分别打开游戏虚拟路径和外部本地模型。外部目录与游戏目录存在同名 MDL 和材质时，核对根模型实际来源、伴随文件及材质覆盖顺序。缺少必需伴随文件、命中错误模型或错误材质时，检查诊断，不能只凭 PNG 非空判为成功。
3. **后台绘制与状态恢复。** 在隐藏窗口或实际支持的后台模式中连续修改帧、视角和皮肤，确认图片随请求改变。固定状态重复采样，比较姿态和画面；拼图后再次读取当前骨骼变换，结果应与拼图前的已提交快照一致。
4. **提交与取消。** 分别覆盖排队取消、渲染期间取消、进入最终提交后收到取消以及目标文件替换失败。核对退出码、最终图片和版本号；取消未就绪的 `open` 后不得遗留可操作会话。

未验证的挂载形式、后台运行条件和动态材质效果应明确列为限制。每个分支按实际通过的资源路径和功能公布支持范围。
