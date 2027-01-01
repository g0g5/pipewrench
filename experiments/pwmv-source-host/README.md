# Source 模型查看器宿主实验（临时归档）

这是早期 C++ 宿主路线的本地实验，独立于 Pipewrench 和 PWMV 的构建、测试与发布。[当前实现计划](../../docs/design/pwmv-implementation-research.md)采用自研 C# 后端。保留[原生宿主调研和实测记录](native-research.md#37-source-宿主实测)供对照模型、动画和材质表现。正式测试接管这些用例后，删除整个 `experiments/pwmv-source-host/` 目录并清理调研文档中的归档链接。

## 复现

在已登录的 Windows 桌面会话中使用 PowerShell 7。准备下面的本机依赖。

- Visual Studio Build Tools 的 MSVC x86 工具、Windows SDK 和 `vswhere.exe`。
- 匹配的 Source SDK 2013 **单人版**源码及 Win32 库。`-SdkSrc` 指向含 `public`、`common` 和 `lib/public` 的 `sp/src`。实测为本地 `revision-sdk` 的 `35e45b6`，其 Git 忽略规则排除了 `*.lib`。务必核对本机配套库。实测 `lib/public/tier3.lib` 的 SHA-256 为 `e1861b0bcae58972cf16e9fe8d7eadfb1c80d1567b9f17b4ae3412803c104dfe`。
- 可信的 Source SDK Base 2013 Singleplayer 或 Half-Life 2 安装。根目录下应有 `bin` 和 `hl2/gameinfo.txt`，使用各自的游戏文件。以下示例路径按本机布局替换。
- 可从命令行调用的 `python.exe` 和 Pillow。实测为 Python 3.14 和 Pillow 12.3。

从仓库根执行。每次运行使用新的输出目录。

```powershell
$probe = './experiments/pwmv-source-host/run.ps1'
$sdk = 'D:/Dev/revision-sdk/sp/src'
$common = 'D:/SteamLibrary/steamapps/common'
$sp = "$common/Source SDK Base 2013 Singleplayer"

& $probe -SdkSrc $sdk -GameRoot $sp
& $probe -SdkSrc $sdk -GameRoot "$common/Half-Life 2"
& $probe -SdkSrc $sdk -GameRoot $sp -BackBuffer
& $probe -SdkSrc $sdk -GameRoot $sp -NoAllocation
```

前三条为正例。默认创建独立渲染目标，`-BackBuffer` 改读后缓冲。最后一条是单变量反例，取消 `MATERIAL_INIT_ALLOCATE_FULLSCREEN_TEXTURE`。实测宿主检测到角点仍为预填值，返回 3，脚本报告失败。无显示适配器时宿主在 `ModInit` 前返回 9。

## 查看输出

[run.ps1](run.ps1) 打印输出目录，默认位于系统临时目录，也可用 `-Output` 指定尚不存在的目录。构建产物、`host.log`、RGB 和 PNG 全部留在该目录，检查完可整体删除。[host.cpp](host.cpp) 固定加载三个游戏虚拟路径及一个不存在的路径，在同一线程操作隐藏窗口、模型缓存和渲染设备。

[verify.py](verify.py) 将 512 × 512、每行 1536 字节的 RGB888 编码为 PNG，解码后逐字节核对，并打印原始 RGB 的 SHA-256。只在同一次运行内检查重复性。可用 `python ./experiments/pwmv-source-host/verify.py <输出目录>` 重新生成 PNG 和统计。

| 图片 | 观察点 |
|---|---|
| `cold`、`bench`、`rotate`、`bench2` | 首帧单列，随后比较长椅转向及恢复。首帧差异只记录，恢复帧须与第二帧一致 |
| `cone`、`ragdoll` | 路锥和角色的正面参考。HLMV 目视核对单独进行 |
| `actor`、`move`、`skin`、`actor2` | 角色改变动画时间、切换皮肤和恢复。改变应产生差异，恢复应逐字节一致 |

此实验依赖 SP x86 的接口布局、预编译库及固定样本的名称、序列和材质。虚拟模型回调只覆盖这些样本，材质代理为空。只在本机可信安装上运行。归档仅含自写源码、脚本和说明。SDK、游戏 DLL、模型、参考图和生成物均由本机提供或生成。正式使用及分发前需单独核实授权条件。
