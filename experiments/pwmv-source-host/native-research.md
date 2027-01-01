# PWMV 原生宿主调研存档

以下为早期 C++ 宿主路线的调研和实验记录，保留原章节编号以便查阅。文中的技术取舍、后续建议和兼容性判断只适用于该实验。当前 [C# 实现计划](../../docs/design/pwmv-implementation-research.md#3-source-自研渲染后端)仅沿用测试场景和观测结果。宿主的构建和运行条件见[实验说明](README.md)。

## 3. Source 游戏原生管线实验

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

**结论**　独立 x86 宿主可以在已登录的 Windows 桌面会话中，用隐藏 HWND 加载下列两套运行时，从游戏 VPK 绘制静态道具和骨骼角色，并连续读回 RGB 数据，经 PNG 编码和解码核对。本机未安装 AppID `243750`。

| 运行时 | 本机安装 | 实测结果 |
|---|---|---|
| `sdk2013sp` | Source SDK Base 2013 Singleplayer，AppID `243730`，`upcoming`，BuildID `397216` | 独立渲染目标与后缓冲两次运行均正常退出，10 对 RGB 文件逐字节一致 |
| `hl2` | Half-Life 2，AppID `220`，BuildID `19307283` | 独立渲染目标两次冷启动均正常退出。长椅首帧与第二帧有差异，后续恢复帧与第二帧一致 |

**复现环境**　Windows 11 x64（Build 26300），RTX 4090，驱动 `32.0.16.1088`，适配器 0，DX support level 95。使用 MSVC 工具集 `14.52.37025`、Windows SDK `10.0.26100.0` 和本机 `revision-sdk` 的 `sp/src`（`35e45b6`）构建 Win32 控制台程序。[临时参考实现及复现命令](README.md)记录了本地预编译库的识别信息。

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
