[首页](../../README_zhcn.md) · [English](../en/pwmv.md)

# 使用 pwmv 检查模型并保存 PNG

在 Windows x64 上[安装 pwmv](installation.md)，然后打开 PowerShell。查看器使用 Direct3D 11 渲染，可回退到 WARP 软件渲染。请自行准备模型和资源。无需运行游戏，也无需 Source SDK 或游戏 DLL。

| 输入 | 使用条件 |
| --- | --- |
| 本地 GoldSrc MDL v10 | 可直接打开。若有 `guardT.mdl`、`guard01.mdl` 等外置纹理和序列文件，请与 `guard.mdl` 放在同一目录。 |
| Source MDL v44–48 | 需要 Source 游戏配置和包含 `gameinfo.txt` 的内容目录。保留与模型匹配的 `.vvd` 和 `.dx90.vtx`。 |
| Source MDL v49 | **仅供预览。** 游戏配置和内容目录要求同上。查看器优先选用 `.dx90.vtx`，还会尝试 `.dx11.vtx`、`.dx80.vtx`、`.sw.vtx` 和 `.vtx`。警告中会出现 `unverified_format`。 |

主模型必须具有可渲染网格。[反编译](decompilation.md)可识别更多版本，也能处理部分纯动画文件。已验证含多级细节的 v49 网格样例可反编译。

## 运行一次完整会话

将 `D:\Assets\models\guard.mdl` 替换为本地 GoldSrc 模型。**指定 `-o` 会覆盖该路径上已有的 PNG。** 省略 `-o` 时，每张图都使用独立的临时路径。`open` 会写入第一张预览图并返回会话 ID，后续命令使用此 ID。

```powershell
$m = pwmv open -i 'D:\Assets\models\guard.mdl' -o 'D:\Assets\preview\guard.png' --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw $m.error }
try {
    $m.image.path
    $m.session
    pwmv state -s $m.session
    pwmv inspect model -s $m.session
    pwmv set -s $m.session --view front
    pwmv shot -s $m.session --size 800x600 -o 'D:\Assets\preview\front.png'
    pwmv sheet -s $m.session --views 'front,left,back,right' --columns 2 -o 'D:\Assets\preview\views.png'
    pwmv reset -s $m.session
} finally {
    pwmv close -s $m.session
}
```

在 `D:\Assets\preview` 中查看首张预览图、正视图和四视图拼图。关闭会话会释放模型和渲染器，已保存的图片会保留。脚本和退出码详见[自动化指南](automation.md)。

## 打开 Source 资源

用 `pipewrench profile list` 查找[游戏配置](game-tools.md)，将 `tf2` 替换为实际游戏的配置 ID。使用《军团要塞 2》等游戏模板时，可自动定位内容目录（`tf`）。对于手动配置，或需要覆盖默认目录时，用 `--game-dir` 指定包含 `gameinfo.txt` 的目录。

以下两种方式任选一种，替换完整会话示例的 `open` 行。每次成功执行 `open` 都会启动独立会话。

**从游戏搜索路径加载**

```powershell
$m = pwmv open -p tf2 -i 'game:models/player/scout.mdl' --json | ConvertFrom-Json
```

**从本地解包目录加载**

```powershell
$m = pwmv open -p tf2 --game-dir 'D:\Assets\Team Fortress 2\tf' -i 'D:\Assets\content\models\props\mug.mdl' --json | ConvertFrom-Json
```

- `game:` 使用游戏已挂载资源中的虚拟路径。对于 Source，查看器读取 `gameinfo.txt` 中的 GAME 搜索路径，包括目录和资源包。两种引擎使用 `game:` 都需要匹配的游戏配置。
- 本地 Source 模型的完整路径必须恰好包含一级名为 `models` 的目录。按[解包示例](unpacking.md)将 `materials` 与 `models` 并列存放。查看器会先搜索本地资源根目录，再查找游戏挂载的资源。模型引用的动画文件和其他模型也应能在这些位置找到。

## 检查活动会话

请将下列示例放到**上例的 `try` 块内，在 `close` 之前执行**，或将 `$m.session` 替换为 `pwmv list` 返回的活动会话 ID。默认空闲超时为 900 秒，`list` 不会延长空闲期限。可在 `open` 时用 `--idle-timeout 0` 禁用超时，使用完毕后手动关闭会话。

```powershell
pwmv list
pwmv state -s $m.session --json
pwmv capabilities -s $m.session
pwmv inspect sequences -s $m.session --filter idle
pwmv inspect bones -s $m.session
pwmv inspect materials -s $m.session
pwmv inspect skins -s $m.session
pwmv inspect bodygroups -s $m.session
```

`state` 显示修订号、模型来源、依赖、当前设置和警告。查看 `capabilities` 中的 `inspect.sections`，以及 `features` 下各项的 `available` 标志、可选值和范围。支持 `--filter` 的检查项按名称子串匹配，忽略大小写。设置选项时使用从 0 开始的索引或精确名称。重名时请使用索引。

### 相机与渲染

```powershell
pwmv set -s $m.session --view left --background '#30343B'
pwmv set -s $m.session --yaw 45 --pitch 15 --roll 0 --fov 60
pwmv set -s $m.session --mode wireframe --overlay bones
pwmv set -s $m.session --overlay none
pwmv reset -s $m.session
```

`--view` 支持 `iso`、`front`、`left`、`back`、`right`、`top` 和 `bottom`。它会重置三个角度，同一命令中不能再指定角度。可用 `--target '0,0,36'` 和 `--distance 128` 按模型单位调整目标点与距离。水平视场角以度为单位，必须大于 0 且小于 180。

查看 `features.mode.values` 是否包含 `textured`、`wireframe`，以及 GoldSrc 的 `untextured`。可用叠加项包括线框（`wireframe`）、骨骼（`bones`）、附着点（`attachments`）和碰撞框（`hitboxes`），具体取决于模型。组合时使用带引号的列表，如 `--overlay 'bones,attachments'`。`reset` 可恢复打开模型时的设置。

### 动画、皮肤与部件组

根据 `inspect` 和 `capabilities` 的结果替换索引与帧号。仅在支持时使用 `inspect lods` 和 `--lod`。

```powershell
pwmv set -s $m.session --sequence 0 --frame 0
pwmv step -s $m.session --frames 2
pwmv step -s $m.session --frames -1
pwmv set -s $m.session --skin 0 --bodygroup '0=0'
pwmv inspect lods -s $m.session
pwmv set -s $m.session --lod 0
```

切换序列时默认从第 0 帧开始，也可用 `--frame` 指定帧号，支持小数。`step` 按整数帧前进或后退，到达端点即停止。`--bodygroup '0=0'` 选择第 0 组的第 0 个选项，其他组可重复指定。`set`、`step` 和 `reset` 都会输出预览图，成功后才应用更改。

### 截图和拼图

```powershell
pwmv shot -s $m.session -o 'D:\Assets\preview\current.png'
pwmv sheet -s $m.session --frames '0,1,2' --columns 3 --size 320x240 -o 'D:\Assets\preview\frames.png'
pwmv sheet -s $m.session --skins '0,1' --columns 2 -o 'D:\Assets\preview\skins.png'
```

拼图每次只选 `--views`、`--frames`、`--skins` 中的一种。上例的两张拼图分别要求至少三帧和两款皮肤。`--size` 指定 `shot` 的整图尺寸（默认 1024×1024）或拼图的单格尺寸（默认 512×512）。各格按行从左到右排列。尺寸和格数上限见 `capabilities`。截图和拼图都会保留当前会话视图。

## 排错

| 现象 | 处理方法 |
| --- | --- |
| `profile_required`、`profile_mismatch` 或 `game_dir_required` | 核对配置 ID、引擎和内容目录。对于 Source，请确认 `gameinfo.txt` 所在位置。 |
| `model_not_found` 或 `invalid_model_path` | 核对虚拟路径与挂载资源，或检查本地 `models` 目录结构。 |
| `missing_dependency` 或图像空白 | 检查报告中的路径、关联文件、材质和动画。尝试 `--view back` 或 `--mode wireframe`。即使渲染成功，也请检查 `warnings`。 |
| `unsupported_feature` 或 `frame_out_of_range` | 重新查看当前模型和序列的 `capabilities`。 |
| `session_not_found` | 通过 `pwmv list` 查找活动 ID，或重新打开会话。 |

用 `pwmv help set` 和 `pwmv sheet --help` 查看选项。在应用程序内使用查看器请参阅 [.NET API](dotnet-api.md)。
