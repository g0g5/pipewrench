# pwmv 命令行交互设计

`pwmv` 是 Pipewrench 自有的模型查看器模块，也是可独立调用的命令行程序。每个会话加载一个模型，保留相机、动画和显示状态。用户或 AI Agent 可以跨命令观察图片、调整参数、比较结果，最后关闭会话。

采用**显式会话、默认暂停、操作后出图**的交互方式。以下是面向 Windows x64 的交互约定，后端结构、渲染基准和验收方法见[实现设计](pwmv-implementation-design.md)。

## 1. 从打开模型到比较图片

以下 PowerShell 示例假设已有名为 `demo-source` 的 Profile，游戏资源中存在 `models/demo/guard.mdl`，模型有可用的骨骼和挂点，序列 0 至少有 16 帧。模型名、索引和输出均为示例。

```powershell
pipewrench profile list --json

$m = pwmv open -i 'game:models/demo/guard.mdl' -p demo-source --json |
    ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw $m.error }

$s = $m.session
$m.image.path

try {
    pwmv capabilities -s $s --json
    pwmv inspect sequences -s $s --json
    pwmv inspect bodygroups -s $s --json

    # 从正面检查骨骼和挂点
    pwmv set -s $s --view front --overlay 'bones,attachments'

    # 定位动画，然后前进、后退一帧
    pwmv set -s $s --sequence 0 --frame 0 --overlay none
    pwmv step -s $s
    pwmv step -s $s --frames '-1'

    # 保存当前视图，再比较不同方向和动画帧
    pwmv shot -s $s -o '.\preview.png' --json
    pwmv sheet -s $s --views 'front,right,back,left' `
        --columns 2 -o '.\views.png' --json
    pwmv sheet -s $s --frames '0,5,10,15' `
        --columns 4 -o '.\motion.png' --json
}
finally {
    pwmv close -s $s
}
```

GoldSrc 独立模型可以直接打开：

```powershell
pwmv open -i '.\models\guard.mdl' --json
```

`open` 返回的图片就是初始预览。后续命令可以从另一终端或另一个 Agent 进程发出，只需保留会话 ID；遗失 ID 时用 `pwmv list --json` 查询。

## 2. 命令树

```text
pwmv open -i <model> [-p <profile>] [--game-dir <directory>]
          [--idle-timeout <seconds>] [-o <png>]
pwmv list
pwmv state -s <id>
pwmv capabilities -s <id>
pwmv inspect <section> -s <id> [--filter <text>]
pwmv set -s <id> <options... | --from-json> [-o <png>]
pwmv step -s <id> [--frames <integer>] [-o <png>]
pwmv reset -s <id> [-o <png>]
pwmv shot -s <id> [-o <png>] [--size <WxH>]
pwmv sheet -s <id> (--views <list> | --frames <list> | --skins <list>)
           [--columns <n>] [--size <WxH>] [-o <png>]
pwmv close -s <id>
```

- 简写为 `-i/--input`、`-o/--output`、`-p/--profile`、`-s/--session`。所有业务命令接受 `--json`；所有指定会话的命令接受 `--if-revision <n>`。
- `pwmv`、`pwmv help`、`pwmv -h`、`pwmv --help` 显示总览；`pwmv help set` 与 `pwmv set --help` 等价。帮助优先于配置读取和会话连接。
- 模型内部索引从 0 开始。支持名称的参数接受原始索引或精确名称；重名时要求索引。拒绝未知选项、缺少值、重复标量及互斥参数。
- 数值使用小数点。解析器按参数类型识别负数，不能把所有以 `-` 开头的值都当作新选项。PowerShell 示例对负数、逗号列表和颜色值加引号。

沿用 Pipewrench 的[帮助约定](../../src/Pipewrench.Cli/CommandHelp.cs)和[帮助测试](../../tests/Pipewrench.Tests/HelpTests.cs)。`pwmv` 无须通过 `pipewrench run` 调用，也不改变现有外部 `hlmv` 工具的含义。

## 3. 模型路径与游戏环境

每次 `open` 只接受一个主 MDL。模型自身的纹理、序列组、外部动画及包含模型等依赖属于同一会话，不提供追加第二个根模型的入口。

| 输入 | 解析方式 |
|---|---|
| `.\models\a.mdl` 或绝对路径 | 本地文件；相对路径以本次调用的工作目录为准 |
| `game:models/a.mdl` | 游戏虚拟路径；必须提供 Profile，按后端支持的内容搜索顺序解析 |

Profile 使用 [Pipewrench 游戏环境](game-tool-management.md)中的有效 `engine` 和 `installDir`。内容目录优先取 `--game-dir`，其次取匹配模板的 `Mod`；手动 Profile 无法确定时返回 `game_dir_required`。打开时固定本次环境，后续配置修改不影响存活会话。

资源包格式与 `upack` 一致。`pwmv` 首版只接受 GoldSrc MDL v10 和 Source MDL v44–49。根模型的 `IDST` 签名和版本字段完整时，其他版本统一返回 `unsupported_mdl_version`（退出码 1），不发布会话或图片。签名错误或版本字段不完整时返回 `invalid_model`。

后端由 MDL 版本决定。模型与 Profile 的引擎不一致时返回 `profile_mismatch`。`baseline` 标明本次绘制选用的规则，Source 按 Profile 的 `template` 选择。

| `baseline` | 参考运行时 | 选用条件 |
|---|---|---|
| `hl25` | Half-Life 25 周年版 | GoldSrc v10 |
| `sdk2013sp` | Source SDK Base 2013 Singleplayer x86，`upcoming` | Source v44–49，模板为 `sdk2013sp` |
| `sdk2013mp` | Source SDK Base 2013 Multiplayer x64，`public` | 其余 Source Profile，包括 `hl2`、`gmod`、`ez2` 模板和无模板的手动 Profile |

**v49 仅供预览。** 无论选用哪个 Source 基准，v49 的 `state` 和每次成功出图的结果都含一条 `unverified_format` 警告，拼图按整张汇总。v10 和 v44–48 的画面对齐目标见[支持范围](pwmv-implementation-design.md#12-支持范围)。

### Source

必须指定 Profile，用有效 `installDir` 定位内容。`--game-dir` 指向包含 `gameinfo.txt` 的目录。后端 `source-managed` 读取松散文件和资源包，用自研渲染器绘制。

```powershell
pwmv open -p demo-source -i 'game:models/demo/guard.mdl'
pwmv open -p demo-source -i 'D:\work\my-mod\models\demo\guard.mdl'
```

第一条命令按 `gameinfo.txt` 中支持的 `SearchPaths` 顺序查找资源，不能解析的挂载形式通过警告说明。第二条命令将 `D:\work\my-mod` 识别为本地内容根，优先从该目录查找 `models/demo/guard.mdl`、模型伴随文件及配套的 `materials`，再查找游戏内容。

本地输入须能从目录结构唯一确定 `models/…` 虚拟路径。无法确定时返回 `invalid_model_path`，提示将文件置于 `<内容根>\models\…`；不猜测材质目录，不把文件复制进游戏。若实际解析到其他同名模型，加载失败并报告冲突。

**标准 Shader 按渲染基准绘制。** 材质用到尚未实现的参数时，绘制已支持的部分，并返回 `material_incomplete` 警告。

**其他材质逐个回退。** 自定义 Shader 有可读基础贴图时，使用该贴图和默认光照，按不透明材质绘制。材质缺失、损坏或基础贴图不可用时，使用有光照的不透明中性灰。两种情况都返回 `material_fallback` 警告，其他网格保持原效果。即使全部材质回退，几何有效时仍可打开、检查动作和出图。

- `state` 和图片结果的 `warnings` 按警告码汇总受影响的材质数量和原因。`inspect materials` 逐项列出原 Shader、实际绘制方式、未实现的参数和可确定的缺失路径。回退自动生效，`settings.mode` 保持 `textured`。
- 几何需要配套的 `.vvd` 和 VTX。v44–48 只用 `.dx90.vtx`，v49 优先用 `.dx90.vtx`，其他候选见[模型读取](pwmv-implementation-design.md#32-模型读取)。缺少必需的几何伴随文件返回 `missing_dependency`，根模型损坏、几何不匹配或索引越界返回 `invalid_model`。
- 包含模型或外部动画不可用时，保留可独立采样的动作，报告受影响的序列。无可用动作时使用绑定姿态。

### GoldSrc

后端 `goldsrc-managed` 读取 MDL v10。本地文件可省略 Profile。`game:` 输入从内容目录开始，按 Mod 的继承关系查找。

- 主模型缺失、结构损坏、输入实际为纹理文件或序列组时，打开失败。
- 缺少外部 `名称T.mdl` 时，允许白模预览，初始模式改为 `untextured`，报告缺失路径并禁用依赖该文件的纹理和皮肤功能。
- 缺少 `名称01.mdl` 等序列组时，仅禁用对应序列，保留其原始索引。默认选择首个可用序列；没有可用序列时显示静止姿态。
- 请求因缺少伴随文件而不可用的序列、皮肤或贴图模式时，返回 `missing_dependency`。部分预览的警告随 `state` 和相关图片返回，明确指出实际显示效果和受影响的功能。

`state` 和 `inspect model` 应能查到输入路径、实际来源、有效内容目录、后端、渲染基准及缺失依赖。绘制设备不可用时返回 `backend_unavailable`。

## 4. 会话、版本与并发

`open` 启动独立于本次 CLI 调用的后台会话。模型加载、首帧渲染和图片发布均成功后，才返回会话 ID，初始 `revision` 为 1。失败或确认取消时清理未就绪会话。CLI 返回最终结果后立即结束输出，后台会话继续运行，关闭原终端不影响后续操作。

`list` 列出本机当前用户的存活会话，包括 ID、模型、Profile、后端、状态、版本号和空闲截止时间。ID 自动生成且不复用。除了 `open`、`list` 与帮助，其余命令必须显式指定 `-s`，即使只有一个会话。

| 操作 | 状态与生命周期 |
|---|---|
| `state` | 返回完整有效设置、动画位置、环境和版本号 |
| `set`、`step` | 成功提交一次修改，版本号加 1 |
| `reset` | 恢复打开时的初始设置，保留模型和环境，版本号加 1 |
| `inspect`、`capabilities`、`shot`、`sheet` | 读取同一版本的快照，不改变版本号 |
| `close` | 等待先前操作结束，释放资源并注销会话；换模型须重新打开 |

同一会话按接收顺序串行执行，不同会话独立运行。`--if-revision` 在命令开始执行时检查版本；不一致则返回 `revision_conflict` 和当前版本，不执行操作。多个 Agent 共享会话时应携带这一条件。

```powershell
$before = pwmv state -s $s --json | ConvertFrom-Json
pwmv step -s $s --frames 3 --if-revision $before.revision --json
```

空闲超时默认 900 秒，`--idle-timeout 0` 仅显式关闭。操作执行期间不回收；成功操作会话后重新计时，`list` 不续期。会话控制进程异常退出时，发现失效登记的请求返回 `session_lost`，清理登记；此后访问该 ID 返回 `session_not_found`。不自动重载模型或恢复未经确认的状态。

## 5. 查询模型和后端能力

`capabilities` 回答当前模型和后端**能做什么**，包括可用命令、查询分区、选项、枚举、单位、范围、默认值和输出限制。`inspect` 回答模型中**具体有什么**。

以下为 `capabilities --json` 的输出节选，尺寸和格数上限为示例值：

```json
{
  "session": "mv_7k4p9c",
  "revision": 1,
  "engine": "source",
  "backend": "source-managed",
  "baseline": "sdk2013mp",
  "commands": ["state", "capabilities", "inspect", "set", "step", "reset", "shot", "sheet", "close"],
  "inspect": {
    "sections": ["model", "sequences", "events", "skins", "bodygroups", "bones", "attachments", "hitboxes", "materials", "lods"]
  },
  "features": {
    "mode": {
      "available": true,
      "values": ["textured", "wireframe"],
      "default": "textured"
    },
    "overlay": {
      "available": true,
      "values": ["wireframe", "bones", "attachments", "hitboxes"]
    },
    "skin": { "available": true, "min": 0, "max": 2 },
    "flex": { "available": false, "reason": "model_missing" },
    "colormap": { "available": false, "reason": "backend_unsupported" }
  },
  "sheet": {
    "axes": ["views", "frames", "skins"],
    "maxCells": 64,
    "maxWidth": 8192,
    "maxHeight": 8192
  },
  "image": {
    "maxWidth": 4096,
    "maxHeight": 4096
  }
}
```

`commands` 列出当前会话可执行的命令，`inspect.sections` 对应查询分区。`features` 的枚举值可直接作为相应选项的值；例如 `overlay.values` 中的名称可组成 `--overlay 'bones,attachments'`。`none` 是清空叠加层的专用值。`sheet.axes` 对应 `--views`、`--frames`、`--skins` 等采样选项。`image` 的尺寸上限适用于单图和拼图单格，`sheet` 的尺寸上限适用于最终拼图。

能力查询与实际操作使用一致的不可用原因：

| 情况 | 操作失败时的响应 |
|---|---|
| 后端未实现该功能 | `code: unsupported_feature`，`reason: backend_unsupported` |
| 当前模型没有该类数据 | `code: unsupported_feature`，`reason: model_missing` |
| 请求的功能因缺少依赖而不可用 | `code: missing_dependency`，附依赖路径 |
| 功能可用，但输入值越界 | 参数错误，附 `field` 和有效范围 |
| 找不到根模型、根模型格式无效或版本不受支持 | 分别返回 `model_not_found`、`invalid_model`、`unsupported_mdl_version` |

`model_missing` 只描述已加载模型缺少某种能力。例如模型没有 Flex，不代表整个后端不支持 Flex。因缺少依赖而不可用的条目应保留在相应查询结果中，说明原因和路径。

| `inspect` 分区 | 主要内容 |
|---|---|
| `model` | 版本、来源、依赖、包围范围、顶点和三角形等统计 |
| `sequences`、`events` | 序列、活动、帧范围、时长、循环标志、事件及参数 |
| `skins`、`bodygroups` | 皮肤族映射、身体组及可选子模型 |
| `controllers`、`poses`、`flexes` | 控制器、混合轴、姿态参数、面部控制及有效范围 |
| `bones`、`attachments`、`hitboxes` | 层级、当前姿态变换、挂点、命中框及所属集合 |
| `materials`、`textures` | 材质名、Shader、实际绘制方式、未实现的参数、回退原因、纹理尺寸、标志和缺失资源 |
| `lods`、`physics` | LOD、切换阈值、碰撞分块、约束 |

`--filter` 按名称进行不区分大小写的子串过滤。没有名称的条目不参与匹配；没有名称字段的分区不接受 `--filter`，例如 `model`。列表保留模型原始索引和可用性，不因筛选或排序重新编号。

```powershell
pwmv inspect sequences -s $s --filter idle --json
pwmv inspect bones -s $s --filter hand --json
pwmv inspect materials -s $s --json
```

## 6. 修改预览状态

`set` 仅修改指定字段，先校验合并后的完整状态，再渲染和提交。下表列出目标参数；实际开放范围由 `capabilities` 决定。

| 参数 | 含义及初始值 |
|---|---|
| `--view <name>` | 标准方向，初始 `iso` |
| `--yaw`、`--pitch`、`--roll` | 绝对角度，单位为度 |
| `--target x,y,z`、`--distance <n>` | 注视点及相机距离，使用模型单位 |
| `--fov <degrees>`、`--projection <type>` | 水平视场角 60°，初始 `perspective`；后续支持 `ortho` |
| `--sequence <id>`、`--frame <n>` | 有可用序列时选择首个可用序列的第 0 帧，否则显示静止姿态 |
| `--skin <id>`、`--bodygroup <id>=<value>` | 有可用皮肤时选择皮肤 0，各身体组默认选择 0。GoldSrc 默认组合无网格时选用首个有网格的子模型 |
| `--controller`、`--blend`、`--pose`、`--flex` | 均用 `<id>=<value>`，按模型定义的单位和默认值 |
| `--lod <id>` | 支持时默认最高可用细节级别；后续支持 `auto` |
| `--mode <name>` | 通常为 `textured`，GoldSrc 缺少外部纹理时为 `untextured`；另有 `wireframe`，后续扩展 `smooth`、`flat`、`weights`、`uv`、`texture` |
| `--overlay <list>` | 初始 `none`，逗号分隔，整体替换 |
| `--background <#RRGGBB>` | 初始 `#30343B` |
| `--ground`、`--shadow` | 分别控制地面和阴影，取值为 `on` 或 `off`，初始关闭 |

身体组及各类控制参数可以按不同 ID 重复，同一 ID 重复赋值时报错。`set --from-json` 从 stdin 读取一个对象，与命令行状态修改选项互斥；`--json` 独立控制输出。

```powershell
pwmv set -s $s --yaw '-35' --pitch 12 --roll 0 `
    --target '0,0,36' --distance 140 --fov 50 `
    --background '#30343B'

'{"view":"front","skin":1,"bodygroups":{"0":2},"overlay":["bones","hitboxes"]}' |
    pwmv set -s $s --from-json --json
```

JSON 使用 camelCase，拒绝未知字段、重复键及无效值。输入解析见 [Arguments.ReadChanges](../../src/Pwmv.Cli/Arguments.cs)，字段校验见 [Settings.Merge](../../src/Pwmv.Core/Commands/Settings.cs)。

`state.settings` 只包含当前有效且可写回的设置。没有可用序列时省略 `sequence` 和 `frame`，没有可用皮肤时省略 `skin`；白模预览返回实际生效的 `mode: "untextured"`。环境、版本号、计算出的统计量和警告置于 `settings` 之外。不可用原因通过 `capabilities` 和 `warnings` 返回。

任何成功打开的会话，包括部分预览，都应支持将自身的 `settings` 原样传回 `set --from-json`，重现相同的预览状态：

```powershell
$current = pwmv state -s $s --json | ConvertFrom-Json
$current.settings | ConvertTo-Json -Depth 20 -Compress |
    pwmv set -s $s --from-json --if-revision $current.revision --json
```

### 6.1 可复现的相机

统一采用模型空间 `+X` 向前、`+Y` 向左、`+Z` 向上。角度描述从注视点指向相机的位置，yaw 从 `+X` 朝 `+Y` 增大，pitch 向上为正；roll 为相机沿视线看去的顺时针旋转。相机位置为：

```text
eye = target + distance ×
      (cos(pitch) cos(yaw), cos(pitch) sin(yaw), sin(pitch))
```

`front`、`left`、`back`、`right` 的 yaw 分别为 0°、90°、180°、−90°，pitch 为 0°。`top`、`bottom` 的 pitch 分别为 90°、−90°，yaw 为 0°，以 yaw 固定极点方向；`iso` 为 yaw −45°、pitch 35.264°。标准视图将 roll 归零。

打开时用初始可见几何的包围球确定中心和距离，按较窄方向的视场角留出边距。之后切换方向只改变角度，不重新缩放。`--view` 与显式角度互斥，可与距离、注视点共同使用。`state.settings` 返回实际数值而非预设名，便于精确重放。

### 6.2 动画与逐帧

会话默认暂停。两次命令之间经过的真实时间不改变动画位置。

- `inspect sequences` 返回 `frameCount`、`maxFrame`、`fps`、`duration`（秒）和 `looping`。帧范围为 `0..maxFrame`。单帧静态序列统一报告 `frameCount=1`、`maxFrame=0`，只接受第 0 帧。
- 没有可用序列的静止姿态不占用帧号。此时执行 `step`、`set --frame` 或 `sheet --frames`，因缺少动画依赖而不可用时返回 `missing_dependency`，模型本身没有序列时返回 `unsupported_feature` 和 `reason: model_missing`，后端无法采样时返回 `unsupported_feature` 和 `reason: backend_unsupported`。
- `--frame` 接受有限小数，表示相邻帧间插值。切换序列默认回到第 0 帧，同次指定帧时直接定位。
- `step --frames` 接受整数，默认 `1`，支持负数。绝对定位越界时报错；相对步进停在端点并报告 `clamped`，即使循环动作也不自动回绕。
- 改变姿态参数后重新计算有效帧范围；原帧失效则要求同时指定有效帧。Source 的周期和时长由后端根据动画数据和有效混合权重计算，不能一律用 `frameCount / fps` 推算。
- 截图和拼图不推进时间。尚未实现或无法固定采样时间的自动叠层、IK、动态骨骼及材质代理等效果由 `capabilities` 说明，预览保留可确定的基础姿态和材质。

### 6.3 调试叠加层

`--overlay none` 清空叠加层，不能与其他值混用。`wireframe` 叠加在当前着色结果上，与只显示线框的 `--mode wireframe` 不同。

| 分类 | 名称 |
|---|---|
| 首版通用 | `wireframe`、`bones`、`attachments`、`hitboxes` |
| 通用扩展 | `bounds`、`axes`、`normals`、`controllers`、`origin` |
| GoldSrc 扩展 | `eye-position`、`clip-box` |
| Source 扩展 | `tangents`、`illum-position`、`physics`、`constraints` |
| 武器视图扩展 | `crosshair`、`safe-frame` |

不可用的叠加层按第 5 节的错误规则报告，并指出具体名称。列表中任一项不可用，整次修改均不生效。叠加只影响画面，不修改模型数据。

## 7. 图片、拼图与提交时机

`open`、`set`、`step`、`reset` 成功时自动出图；`shot` 重新渲染当前状态，`sheet` 生成拼图。其余命令只返回数据。单图默认 1024×1024、PNG、无界面元素。`--size` 只影响本次截图或拼图单格。

省略 `-o` 时，在当前用户临时目录 `pwmv/<session>/` 生成唯一文件名，返回绝对路径。关闭会话后图片仍可读取，临时图至少保留 24 小时。指定 `-o` 时创建必要目录，先在目标目录写临时文件，完成后替换同名 PNG。用户指定的图片不参与临时清理。

```powershell
pwmv shot -s $s --size 1600x900 -o '.\wide.png'
pwmv sheet -s $s --views 'front,right,back,left,top,bottom' --columns 3
pwmv sheet -s $s --frames '0,2.5,5,7.5' --columns 4
pwmv sheet -s $s --skins '0,1,2' -o '.\skins.png'
```

三种采样轴互斥。每格默认 512×512，默认列数为格数平方根向上取整，按输入顺序从左到右、从上到下排列。各格来自同一快照，只改变采样轴，保持构图尺度。返回 `cells`，逐格列出索引、采样值和以左上角为原点的像素矩形 `x,y,width,height`。

**修改、渲染和存盘按一次操作处理。** 校验、渲染、编码或最终替换失败，均不提交新状态或增加版本号，保留原目标文件；`open` 失败不留下可操作会话。拼图全部成功才发布，结束后恢复原状态，包括查询可见的骨骼变换。

**取消针对本次请求，不关闭整个会话。** 按下 Ctrl+C 后，CLI 按请求 ID 发出取消通知并等待最终结果：

- 请求尚在排队时可以撤销。执行中的请求若在进入最终提交阶段前确认取消，丢弃候选状态及临时文件，保留原图片和版本号，返回退出码 `130` 和 `code: "cancelled"`。取消 `open` 时同时销毁未就绪会话。
- 一旦开始最终提交，即不再接受取消，按实际执行结果返回成功或失败。对于出图命令，最终提交从发布目标 PNG 开始；对于 `close`，从开始释放会话资源算起。
- 客户端断连未取得最终确认时，提交结果未知，不能当作已取消。重新连接后先读取 `state`，核对版本及有效设置，再决定是否重试，尤其不要直接重复 `step`。若失去的是 `open` 的响应，先用 `list` 检查是否已有新会话。

## 8. 输出与错误

文本模式突出会话 ID、当前帧和图片路径。正常结果写 stdout，诊断写 stderr。`--json` 时 stdout 只含一个 JSON 值；`list` 成功时为数组，其余成功结果和所有失败结果为对象。图片以路径返回，不嵌入 Base64。

`open --json` 示例：

```json
{
  "command": "open",
  "session": "mv_7k4p9c",
  "revision": 1,
  "profile": "demo-source",
  "engine": "source",
  "backend": "source-managed",
  "baseline": "sdk2013mp",
  "model": "game:models/demo/guard.mdl",
  "image": {
    "path": "C:\\Temp\\pwmv\\mv_7k4p9c\\000001.png",
    "width": 1024,
    "height": 1024
  },
  "warnings": []
}
```

修改成功时同时返回生效的关键字段和图片：

```json
{
  "command": "step",
  "session": "mv_7k4p9c",
  "revision": 4,
  "sequence": 0,
  "frame": 1,
  "clamped": false,
  "image": {
    "path": "C:\\Temp\\pwmv\\mv_7k4p9c\\000004.png",
    "width": 1024,
    "height": 1024
  },
  "warnings": []
}
```

`warnings` 的每一项含 `code` 和 `message`，并按需附 `count`（受影响的条目数）和 `path`。同一原因合并为一项，逐项详情用 `inspect` 查询。

```json
{
  "code": "material_fallback",
  "message": "2 materials use an unsupported shader.",
  "count": 2
}
```

| 警告码 | 含义 |
|---|---|
| `unverified_format` | Source v49 根模型仅供预览，画面未经完整对齐验证 |
| `material_incomplete` | 标准材质含尚未实现的参数或代理 |
| `material_fallback` | 材质按基础贴图或中性灰绘制 |
| `pose_incomplete` | 当前序列用到尚未实现的姿态功能 |
| `missing_dependency` | 缺少伴随文件，部分功能不可用 |
| `invalid_dependency` | 可选依赖损坏或不匹配，保留可用功能 |
| `missing_mount` | 内容目录或资源包未能挂载 |

失败对象保留可确定的会话和当前版本，提供稳定的机器可读错误码：

```json
{
  "command": "set",
  "session": "mv_7k4p9c",
  "revision": 4,
  "code": "frame_out_of_range",
  "error": "Frame 60 is outside 0..29.",
  "field": "frame",
  "min": 0,
  "max": 29
}
```

```json
{"command":"close","session":"mv_7k4p9c","revision":4,"closed":true}
```

| 退出码 | 条件及典型错误码 |
|---|---|
| `0` | 成功，可附带已说明的部分预览警告 |
| `1` | `model_not_found`、`invalid_model`、`unsupported_mdl_version`、`backend_unavailable`、`missing_dependency`、`unsupported_feature`、`revision_conflict`、`session_not_found`、`session_lost`、`render_failed`、`output_failed` |
| `2` | 参数错误、`profile_required`、`profile_mismatch`、`game_dir_required`、`invalid_model_path`、`frame_out_of_range` |
| `130` | 本次请求已确认取消，`cancelled` |

退出码沿用[资产命令](../../src/Pipewrench.Cli/Assets/AssetCommand.cs#L134-L169)的基本分类。运行时错误应指出失败阶段；缺少资源时给出路径，版本冲突时给出预期值和实际值。

## 9. 传统查看器能力覆盖

下表列出 GoldSrc v10 和 Source v44–48 的验收目标。实际可用功能以当前会话的 `capabilities` 为准。Source v49 按第 3 节的预览约定验收。`—` 表示常规模型无对应语义。

| 预览能力 | GoldSrc | Source |
|---|---|---|
| 居中、旋转、缩放、平移、标准方向、FOV | 首版 | 首版 |
| 正交、第一人称武器视图、准星、安全框 | 扩展，含镜像 | 扩展，按分支验证 |
| 贴图、线框、线框叠加、纯色背景 | 首版 | 首版 |
| 平面、平滑、剔除、手动调节透明度、地面、灯光及阴影 | 扩展 | 扩展，依材质支持 |
| 皮肤、身体组、子模型、模型统计 | 首版 | 首版 |
| 序列、帧定位、事件列表 | 首版 | 首版 |
| 默认参数下的完整姿态 | 首版，含多路混合 | 首版，含混合、自动叠层、程序骨骼和 IK |
| 调节控制器和混合参数、活动信息 | 扩展，含双轴及特殊混合 | 扩展，含姿态参数 |
| 骨骼、挂点、命中框 | 首版 | 首版，含命中框组查询 |
| 法线、包围盒、轴线及选中高亮 | 扩展，含眼位、裁剪盒 | 扩展，含切线、骨权重、照明原点 |
| 纹理、UV、材质检查 | 扩展，含调色板和上下色 | 首版提供材质与回退诊断，纹理和 UV 详查为扩展 |
| 标准材质效果 | 首版，含遮罩、加色和 Chrome，对齐 `hl25` | 首版，含透明、法线、反射、自发光、Phong、眼睛和牙齿，对齐所选 SDK 2013 基准 |
| LOD | — | 首版指定，自动选择扩展 |
| Flex、头眼控制、物理及约束 | — | 扩展 |
| 单图、视角拼图、逐帧拼图、皮肤拼图 | 首版 | 首版 |

功能基准见 [HLAM 手册](https://github.com/SamVanheer/HalfLifeAssetManager/blob/4df74a58a50438b8f4b974e04ab9f24fdfcbb811/docs/manual/HalfLifeAssetManagerManual.md#L646-L903)、[Source SDK 2006 HLMV 控制面板](https://github.com/Source-SDK-Archives/source-sdk-2006-ep1/blob/e0b3d19b206ccf3764d851d63963471b30bb5451/utils/hlmv/controlpanel.cpp#L1224-L1662)和[查看器菜单](https://github.com/Source-SDK-Archives/source-sdk-2006-ep1/blob/e0b3d19b206ccf3764d851d63963471b30bb5451/utils/hlmv/mdlviewer.cpp#L226-L275)。首版先打通打开、查询、修改、出图、比较和关闭的完整工作流，再按[里程碑](pwmv-implementation-design.md#63-里程碑)逐项完成渲染对齐，并公布已通过验收的模型版本和材质效果。
