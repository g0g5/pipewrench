# Source 参考图宿主

用官方 Source SDK 2013 单人版 x86 运行时绘制固定样本，输出可逐像素比较的参考图。`pwmv` 的 [Source 验收](../../docs/design/pwmv-implementation-design.md#62-验收方法)以官方 HLMV 截图对比为主，截图无法判断差异原因时可使用本工具。它是可选的本机工具，独立于 Pipewrench 和 `pwmv` 的构建、测试与发布。

目前只支持三个固定模型，相机角度、视场角和光照也是固定的。比较其他样本前，须增加模型、姿态、相机、光照和环境立方体贴图参数，并与 `pwmv` 使用相同的设置。

## 运行

在已登录的 Windows 桌面会话中使用 PowerShell 7，并准备：

- Visual Studio Build Tools 的 MSVC x86 工具、Windows SDK 和 `vswhere.exe`。
- `revision-sdk` 的 `sp/src`，由 `-SdkSrc` 指定。它基于 Source SDK 2013 单人版，可用当前 MSVC 构建，实测提交为 `35e45b6`。`lib/public` 下的 `.lib` 不在 Git 中，须单独保留。
- [官方 Source SDK 2013](https://github.com/ValveSoftware/source-sdk-2013) 仓库，用于核对源码。`singleplayer` 分支为单人版，`master` 分支为多人版。
- Source SDK Base 2013 Singleplayer 或 Half-Life 2，根目录下应有 `bin` 和 `hl2/gameinfo.txt`。
- 可从命令行调用的 `python.exe` 和 Pillow。实测为 Python 3.14 和 Pillow 12.3。

从仓库根目录执行。以下为本机路径，在其他环境中按实际布局替换。每次运行使用新的输出目录。

```powershell
$probe = './experiments/pwmv-source-host/run.ps1'
$sdk = 'D:/Projects/Game/Modding/revision-sdk/sp/src'
$common = 'C:/Program Files (x86)/Steam/steamapps/common'
$sp = "$common/Source SDK Base 2013 Singleplayer"

& $probe -SdkSrc $sdk -GameRoot $sp
& $probe -SdkSrc $sdk -GameRoot "$common/Half-Life 2"
& $probe -SdkSrc $sdk -GameRoot $sp -BackBuffer
& $probe -SdkSrc $sdk -GameRoot $sp -NoAllocation
```

前三条应成功。默认绘制到独立渲染目标，`-BackBuffer` 改为读取后缓冲。最后一条用于确认读回检查有效，应以返回值 3 失败。没有显示适配器时返回 9。

### SDK 源码的选择

宿主会编入 `-SdkSrc` 中的 `bone_setup.cpp` 和 `studio.cpp`，所以这两个文件直接影响参考姿态。

- **官方单人版源码不能直接使用。** 当前 MSVC 无法编译其中的 `tier0/memoverride.cpp`，`host.cpp` 也缺少所需的 `<initializer_list>`。
- **`revision-sdk` 的 `bone_setup.cpp` 与官方行为不同。** `CalcVirtualAnimation` 处理局部层级的循环误用了外层变量 `i`，使用包含模型且带局部层级的动画可能因此出错。用于比较姿态前，应换用官方 `singleplayer` 分支的同名文件。换用后已确认可以构建并完成初始化，尚未验证出图。
- **其余差异。** `studio.cpp` 只改了变量名和 `const` 等声明。`tier3.lib` 与官方文件一致，`tier1.lib` 和 `mathlib.lib` 不同，对画面的影响未验证。

## 输出

[run.ps1](run.ps1) 打印输出目录，默认位于系统临时目录，可用 `-Output` 指定尚不存在的目录。其中包含构建产物、`host.log`、RGB 和 PNG，检查后可整体删除。

[verify.py](verify.py) 将 512 × 512 的 RGB888 编码为 PNG，解码后逐字节核对，并打印 RGB 的 SHA-256。可用 `python ./experiments/pwmv-source-host/verify.py <输出目录>` 重新生成。

| 图片 | 内容 |
|---|---|
| `cold`、`bench`、`rotate`、`bench2` | 长椅首帧、第二帧、转向和恢复。恢复帧须与第二帧一致 |
| `cone`、`ragdoll` | 路锥和士兵的正面 |
| `actor`、`move`、`skin`、`actor2` | 士兵的初始姿态、动画时间变化、皮肤变化和恢复。恢复帧须与初始帧一致 |

## 实测记录

测试环境为 Windows 11 x64（Build 26300）、RTX 4090、驱动 `32.0.16.1088`、DX support level 95，使用 MSVC `14.52.37025`、Windows SDK `10.0.26100.0` 和 `revision-sdk` 自带的 `bone_setup.cpp` 构建。

| 运行时 | 版本 | 结果 |
|---|---|---|
| Source SDK Base 2013 Singleplayer | AppID 243730，`upcoming`，BuildID 397216 | 独立渲染目标与后缓冲的 10 对 RGB 逐字节一致 |
| Half-Life 2 | AppID 220，BuildID 19307283 | 两次冷启动均正常退出。长椅首帧与第二帧有差异，恢复帧与第二帧一致 |

| 模型 | 磁盘版本 | 画面变化 |
|---|---|---|
| `models/props_c17/bench01a.mdl` | v44 | 偏航角从 30° 改为 −30°，64,976 个像素改变，转回后差异为 0 |
| `models/props_junk/trafficcone001a.mdl` | v44 | 45,054 个非背景像素，色带与磨损纹理可辨 |
| `models/combine_soldier.mdl` | v46 | 序列 7 `cower` 从 0 到 0.35 秒，38,204 个像素改变。切换皮肤改变 35,383 个像素，恢复后差异为 0 |

磁盘版本取自单人版 VPK。模型缓存会把头版本统一报告为 v48。像素数只用于在相同环境中复测，任一通道不同即计为一个变化像素。

## 构建和读回注意事项

- **内存分配。** 构建须包含 `tier0/memoverride.cpp`，否则程序在退出阶段以 `0xC0000374` 崩溃，而图片看起来正常。
- **渲染目标。** `SetAdapter` 须传入 `MATERIAL_INIT_ALLOCATE_FULLSCREEN_TEXTURE`。缺少该标志时，单人版的 `ReadPixels` 不写入数据，也不报告错误。宿主通过检查角点的清屏颜色发现此问题。
- **首帧。** Half-Life 2 的长椅首帧与第二帧有 12,798 个像素不同，原因尚未确定。参考图应在画面稳定后采集。
- **显示适配器。** Windows 会话 0 枚举不到适配器，继续初始化会在 `shaderapidx9.dll` 中崩溃。宿主会提前返回 9。
- **缺失模型。** 查找不存在的模型会得到有效句柄，须用 `IsErrorModel` 判断。

## 限制

- 接口布局和预编译库只适用于单人版 x86。
- 虚拟模型回调只覆盖上述样本。材质代理为空，比较代理效果前须先实现对应代理。
- 与官方 HLMV 只做过目视核对，相机和光照未统一。
- 只使用本机可信的游戏安装。SDK、游戏 DLL、模型和参考图不进入仓库。
