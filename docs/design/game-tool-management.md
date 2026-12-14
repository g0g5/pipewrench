# 游戏开发工具管理：命令行交互设计

Pipewrench 用 Profile 描述一个 Source 或 GoldSrc 游戏的开发环境。用户通常只需扫描一次游戏库，之后就可以用工具 ID 和 Profile ID 启动工具。

```powershell
pipewrench profile scan                        # 勾选已安装的游戏，创建默认 Profile
pipewrench tool list -p tf2                    # 查看该游戏可用的工具
pipewrench tool add crowbar -p tf2 --path 'D:\Tools\Crowbar\Crowbar.exe'
pipewrench run hammer -p tf2                   # 启动图形工具，立即返回终端
pipewrench run studiomdl -p tf2 -- 'D:\Models\example.qc'
$LASTEXITCODE                                  # 等待命令行工具退出后读取退出码
```

首版提供三个入口：`profile` 管理开发环境，`tool` 管理其中的工具，`run` 启动工具。以下命令和输出为设计示例，使用 PowerShell 语法。

## 1. Profile 与工具的归属

- **Template（游戏模板）**：Pipewrench 将 [Crowbar](https://github.com/ZeqMacaw/Crowbar) 当前支持的游戏预置信息转换为模板，保存在 Pipewrench 源代码中。模板定义如何识别 Steam 游戏、生成默认 Profile，以及如何配置随游戏提供的工具。
- **Profile（开发环境）** 有唯一的 `id`、可修改的显示名称 `name`、引擎 `engine`、安装目录 `installDir` 和工具集合。命令使用稳定的短 ID（如 `tf2`）引用 Profile，修改显示名称不会改变 ID。
- **Tool（工具）** 在所属 Profile 内有唯一 ID。内置工具（`builtin`）由模板或目录探测生成；额外工具（`custom`）由用户添加。两类工具共用同一个 ID 空间和启动方式。

Steam 扫描为每款匹配的游戏维护一个默认 Profile。需要为同一安装目录配置不同开发环境时，首版用 `profile create` 手动创建其他 ID 的 Profile，例如 `tf2-mapping`；`profile clone` 留待后续版本考虑。

即使两个 Profile 的 Crowbar 指向同一个可执行文件，它们的参数、环境变量和启动方式也分别保存、独立修改。

## 2. 创建与刷新开发环境

### 2.1 自动扫描 Steam 游戏

`pipewrench profile scan` 遍历本机所有 Steam 库，将已安装的游戏与 Pipewrench 的游戏模板匹配。扫描结果按游戏列出，显示默认 Profile ID、安装位置、引擎、工具数量和预计操作。

```text
  Discover installed games

    [x] tf2     Team Fortress 2     Source     NEW
  > [x] hl2     Half-Life 2         Source     CHANGED
    [ ] l4d2    Left 4 Dead 2       Source     EXISTING
    [ ] hl      Half-Life           GoldSrc    CONFLICT

  hl2 · 6 built-in tools
  Install directory
    D:\Games\Half-Life 2 → E:\Games\Half-Life 2
  Hammer arguments changed · user override retained

  ↑↓ Navigate   Space Select   A Select all   Enter Apply   Esc Cancel
```

| 状态 | 判定 | 默认勾选及 `--all` 行为 |
| --- | --- | --- |
| `NEW` | 默认 ID 可用，尚未创建 | 创建 |
| `CHANGED` | 同一模板管理的默认 Profile 与新快照有差异 | 刷新 |
| `EXISTING` | 已有快照与本次结果一致 | 跳过 |
| `CONFLICT` | 默认 ID 已由手动 Profile 或其他模板占用，或新增内置工具与额外工具同 ID | 跳过并报告冲突 |

移动光标可预览路径、工具清单和默认设置的差异，并查看哪些改动会被用户设置覆盖。空格切换当前项，A 全选可处理项，Enter 应用选中项，Esc 取消且不写入。扫描未发现的已有 Profile 保持原样，例如游戏所在的磁盘暂时离线时。

```powershell
pipewrench profile scan --all             # 自动应用所有 NEW 和 CHANGED 项
pipewrench profile scan tf2 hl2           # 按模板给出的默认 ID 选择游戏
pipewrench profile scan --dry-run --json # 只输出扫描计划和差异
```

`--all` 和指定 ID 列表是两种互斥的选择方式，均跳过 TUI。`--dry-run` 只预览，省略选择范围时列出全部候选。Agent 可以先读取计划，再按 ID 应用所需项目。单独指定 `scan --json` 时缺少选择范围，应提示使用 `--dry-run`、`--all` 或 ID 列表。

应用结果逐项报告创建、刷新、跳过或失败的原因。请求范围内有 ID 冲突或指定游戏未找到时，返回非零退出码，已成功的项目保留。

### 2.2 手动创建与重新探测

非 Steam 安装、Mod 或同一安装目录的另一套开发环境使用 `profile create [id]`。交互表单包含 ID、显示名称、引擎（`source` 或 `goldsrc`）和安装目录。命令行给出的 ID 用作预填值。

```text
  Create profile

  Profile ID          [my-mod                       ]
  Display name        [My Source Mod                ]
  Engine              [Source                     ▾]
  Install directory   [D:\Games\MyMod               ]

  Detected in bin     hammer, hlmv

  Tab Next field   Enter Create   Esc Cancel
```

选定引擎和安装目录后，Pipewrench 按该引擎的已知工具清单探测 `bin` 下的可执行文件，将匹配项及默认设置存入快照。未发现内置工具也可以完成创建，随后用 `tool add` 配置额外工具。

```powershell
pipewrench profile create my-mod
pipewrench profile refresh my-mod --dry-run  # 查看重新探测的差异
pipewrench profile refresh my-mod            # 应用差异
```

`profile refresh <id>` 以已有 Profile 为目标。手动 Profile 使用当前引擎和安装目录重新探测；Steam 默认 Profile 按关联模板重新定位该游戏并刷新。找不到关联游戏时保留原快照并报告原因。批量 Steam 扫描只处理模板管理的默认 Profile。

### 2.3 快照与用户修改

用户级配置统一保存在 `~/.config/pipewrench/profiles.toml` 中，包括各 Profile 的基础配置快照、用户覆盖项和额外工具配置。

升级 Pipewrench 后，即使内置模板发生变化，已有 Profile 仍按已保存的快照运行。执行扫描或显式刷新时，先比较**新旧快照**，再将用户修改应用到新快照上。

| 配置 | 刷新时的处理 |
| --- | --- |
| 自动发现的安装位置、引擎、模板默认名称 | 更新基础值，保留用户指定的值 |
| 内置工具清单及默认路径、参数、环境变量、工作目录、启动方式 | 按新快照更新 |
| 用户对内置工具的修改 | 按工具 ID 保留，只覆盖修改过的字段 |
| 用户添加的额外工具 | 完整保留 |

例如，用户修改了 Hammer 的参数，模板随后同时更新了 Hammer 的参数和工作目录。刷新后，Hammer 使用**用户的参数和新的工作目录**。执行 `tool reset hammer -p tf2` 后，才会使用新快照中的默认参数。

如果某个内置工具从快照中消失，保留其用户修改，工具重新出现时再应用。若新增内置工具与已有额外工具同 ID，预览中标为冲突，保留该 Profile 的原配置，待用户解决重名后再刷新。

## 3. 查看和修改 Profile

| 命令 | 行为 |
| --- | --- |
| `pipewrench profile` 或 `pipewrench profile list` | 列出 ID、显示名称、引擎、工具数量和安装目录 |
| `pipewrench profile show <id>` | 显示完整配置，按内置工具、额外工具分组，标明用户修改 |
| `pipewrench profile create [id]` | 新建 Profile；同 ID 已存在时报错 |
| `pipewrench profile create [id] --replace` | 按完整输入创建或替换，包括工具和覆盖项 |
| `pipewrench profile edit <id>` | 预填已有配置供编辑；只修改提交的字段 |
| `pipewrench profile delete <id>` | 直接删除该 Profile 的配置，不二次确认；游戏、工具和资源文件保持原样 |

列表为空时提示用户运行 `profile scan` 或 `profile create`。编辑表单复用创建表单，ID 只读。修改手动 Profile 的引擎或安装目录时，表单同步预览新的探测结果，确认后一起保存。编辑不存在的 ID 时报错。

## 4. 管理单个工具

工具管理命令使用 `-p <profile-id>` 或 `--profile <profile-id>` 指定所属 Profile。下表以 `tf2` 为例。

| 命令 | 行为 |
| --- | --- |
| `pipewrench tool list -p tf2` | 列出工具 ID、名称、类型和可执行文件状态（`Ready` / `Missing`） |
| `pipewrench tool show hammer -p tf2` | 查看有效路径、工作目录、参数、环境变量和启动方式，标明覆盖项 |
| `pipewrench tool add [id] -p tf2` | 填表添加额外工具；也可给出 ID 和 `--path` 快速添加 |
| `pipewrench tool edit <id> -p tf2` | 编辑内置工具的覆盖项或额外工具的配置 |
| `pipewrench tool remove <id> -p tf2` | 移除额外工具的配置，保留可执行文件 |
| `pipewrench tool reset <id> -p tf2` | 清除指定内置工具的全部用户修改，恢复当前快照的默认值 |

新增工具时 ID 必须在当前 Profile 内可用。对内置工具执行 `remove` 或对额外工具执行 `reset` 时，说明该操作适用的工具类型并返回错误。

### 工具的启动配置

| 字段 | 含义 |
| --- | --- |
| `name` | 显示名称，省略时使用工具 ID |
| `path` | 可执行文件路径；相对路径以 Profile 安装目录为基准 |
| `workingDir` | 工作目录；缺省为可执行文件所在目录 |
| `args` | 默认参数字符串数组，每个元素是一个独立参数 |
| `env` | 注入子进程的环境变量键值对 |
| `mode` | 启动方式：`wait` 等待退出，`detach` 启动后返回 |

模板和探测规则为已知 GUI 工具预设 `detach`，为命令行工具预设 `wait`。添加额外工具时可以在表单中选择启动方式；仅提供路径且无法确定工具类型时默认等待，用户可用 `tool edit` 修改。

配置支持 `${installDir}`（安装目录）、`${profileId}`（Profile ID）和 `${toolDir}`（可执行文件所在目录）。先解析可执行文件路径，再在工作目录、默认参数和环境变量值中展开 `${toolDir}`。这样，迁移游戏库后，引用安装目录的配置可以跟随新的路径。

## 5. 启动工具

```text
pipewrench run [tool-id] [-p <profile-id>] [--wait | --detach]
               [--no-default-args] [--dry-run [--json]] [-- <args>...]
```

| 调用 | 选择方式 |
| --- | --- |
| `pipewrench run hammer -p tf2` | 直接使用指定 Profile 中的工具 |
| `pipewrench run hammer` | 只有一个匹配的 Profile 时直接启动；多个匹配时列出候选供选择 |
| `pipewrench run -p tf2` | 从该 Profile 的工具列表中选择 |
| `pipewrench run` | 先选 Profile，再选工具 |

显式指定的 Profile 或工具不存在时，直接报告错误并提示相应的 `list` 命令。可执行文件缺失时，显示解析后的路径。每次调用独立解析目标，不依赖上一次的选择。

```powershell
pipewrench run hammer -p tf2 --wait -- 'D:\Maps\example.vmf'
pipewrench run studiomdl -p tf2 -- -verbose 'D:\Models\example.qc'
pipewrench run studiomdl -p tf2 --no-default-args -- 'D:\Models\example.qc'
pipewrench run hammer -p tf2 --dry-run --json
```

启动时按以下顺序处理：

1. 读取快照并应用用户修改，或读取该 Profile 的额外工具配置。解析可执行文件路径和工作目录。
2. 将 `--` 后的参数逐项追加到默认参数之后；`--no-default-args` 只对本次调用忽略默认参数。`--` 后的选项全部交给工具，包括与 Pipewrench 同名的选项。
3. 子进程继承当前环境，再按名称应用工具的环境变量。修改只在该子进程及其后代中生效。
4. 按工具的 `mode` 启动，显式传入的 `--wait` 或 `--detach` 优先，两者互斥。等待模式连接标准输入、输出和错误流，并返回工具退出码；分离模式在进程成功创建后返回 0，进程创建失败时返回非零值。

`--dry-run` 在创建进程前停止，显示本次实际使用的可执行文件、工作目录、完整参数数组、环境变量覆盖项和启动方式。它适合诊断“为什么从 Pipewrench 启动和直接双击效果不同”。

## 6. JSON 与非交互调用

`--from-json` 从标准输入读取一个 JSON 对象，适用于 `profile create/edit` 和 `tool add/edit`。`--json` 指定结构化输出，适用于管理命令和 `run --dry-run`。输入与输出可以独立组合。

```powershell
# 局部修改名称，保留工具与其他设置
'{"name":"TF2 Development"}' | pipewrench profile edit tf2 --from-json --json

# 仅修改 Hammer 的启动方式
'{"mode":"wait"}' | pipewrench tool edit hammer -p tf2 --from-json

# 导出后可直接恢复同一份配置
pipewrench profile show tf2 --json > .\tf2.json
Get-Content .\tf2.json -Raw | pipewrench profile create --from-json --replace
```

### 6.1 导出配置与启动预览

`profile show tf2 --json` 输出可直接导入的配置对象。以下示例只列一个内置工具和一个额外工具，路径与参数用于说明解析规则。

```json
{
  "id": "tf2",
  "template": "tf2",
  "snapshot": {
    "name": "Team Fortress 2",
    "engine": "source",
    "installDir": "D:\\Games\\Team Fortress 2",
    "builtins": {
      "hammer": {
        "name": "Hammer Editor",
        "path": "bin\\hammer.exe",
        "args": ["-game", "${installDir}\\tf"],
        "env": { "VPROJECT": "${installDir}\\tf" },
        "mode": "detach"
      }
    }
  },
  "overrides": {
    "name": "TF2 Development",
    "builtins": {
      "hammer": { "mode": "wait" }
    }
  },
  "customTools": {
    "crowbar": {
      "name": "Crowbar",
      "path": "D:\\Tools\\Crowbar\\Crowbar.exe",
      "mode": "detach"
    }
  }
}
```

完整导入时保留模板关联、快照、用户覆盖项和额外工具，按导入内容恢复，不重新扫描。手动 Profile 的 `template` 为 `null`。从零创建手动 Profile 时也可以只提交创建表单中的字段，由 Pipewrench 探测并生成初始快照：

```powershell
'{"id":"my-mod","name":"My Source Mod","engine":"source","installDir":"D:\\Games\\MyMod"}' |
    pipewrench profile create --from-json
```

对上面的 `tf2` 配置执行 `pipewrench run hammer -p tf2 --dry-run --json`，得到本次启动的解析结果。注意启动方式已采用用户设置的 `wait`：

```json
{
  "path": "D:\\Games\\Team Fortress 2\\bin\\hammer.exe",
  "workingDir": "D:\\Games\\Team Fortress 2\\bin",
  "args": ["-game", "D:\\Games\\Team Fortress 2\\tf"],
  "env": { "VPROJECT": "D:\\Games\\Team Fortress 2\\tf" },
  "mode": "wait"
}
```

### 6.2 输入、输出与错误

- `edit` 仅修改提供的字段；`args` 按完整数组替换，`env` 按变量名合并。对内置工具的修改写入覆盖项。`create --replace` 则使用完整输入替换旧配置。
- 同时提供命令行 ID 和 JSON ID 时，两者必须一致。输入无效时，指出有问题的字段，保留原配置。
- 参数充分时直接执行。需要补充信息或选择目标时，只有交互式终端才显示 TUI。使用 `--json`、`--from-json` 或处于非交互环境时，缺少必要信息即报错，并提示应补充的参数。
- 管理命令的正常结果写入 stdout，诊断写入 stderr。JSON 模式下，stdout 仅包含 JSON，列表输出数组，单个对象直接输出对象；写入命令返回操作结果。成功返回 0，失败返回非零值。实际运行工具时按第 5 节处理进程输出和退出码。

## 7. 首版验收场景

| 场景 | 预期结果 |
| --- | --- |
| 多个 Steam 库中有匹配游戏、无模板游戏和与手动 Profile 重名的游戏 | 只列出匹配模板的游戏；重名项标记冲突，手动配置保留 |
| 首次扫描后立即重复扫描 | 已创建且未变化的项目显示 `EXISTING`，不重复创建 |
| 手动 Profile 的 `bin` 中新增已知工具 | Steam 扫描不改变该 Profile；显式刷新后工具可用 |
| 模板升级，用户此前修改过一个内置工具字段 | 刷新前仍用旧快照；刷新后保留用户字段，重置工具后使用新默认值 |
| 两个 Profile 指向同一个 Crowbar | 修改或移除其中一份配置，另一份仍可按原配置启动 |
| GUI 工具使用 `--wait`，命令行工具使用 `--detach` | 本次调用按显式选项执行，下次恢复各自的配置 |
| 导出后升级模板，再导入原配置 | 快照与覆盖项分别保留；在相同环境下启动预览与导出前一致 |
| 脚本未指定 Profile，多个 Profile 都有同名工具 | 返回非零退出码，提示指定 `-p`，不等待键盘输入 |
