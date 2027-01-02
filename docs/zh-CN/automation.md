[中文首页](../../README_zhcn.md) · [English](../en/automation.md)

# 自动化调用 Pipewrench 和 pwmv

先[安装所需命令](installation.md)。示例使用 PowerShell 7、ID 为 `tf2` 的 [TF2 配置](game-tools.md)和 `D:\Assets` 下的示例文件。请换成实际 ID 和路径，各节可单独使用。

## 安装 Agent 技能

在项目目录中选择一条命令。每条命令都会安装或替换 `SKILL.md`，其中包含管理配置、运行工具、解包和反编译的说明。升级 Pipewrench 后重新执行原命令即可更新技能。

| 命令 | 目标位置 |
| --- | --- |
| `pipewrench install-skill` | `.\.agents\skills\pipewrench\SKILL.md` |
| `pipewrench install-skill --agent codex` | `.\.codex\skills\pipewrench\SKILL.md` |
| `pipewrench install-skill --global` | `~\.agents\skills\pipewrench\SKILL.md` |
| `pipewrench install-skill --global --agent codex` | `~\.codex\skills\pipewrench\SKILL.md` |

`--agent` 接受去掉开头点号的目录名。`install-skill` 以纯文本输出目标路径。

## 非交互调用

- 显式提供 ID。使用 `--json`、`--from-json` 或重定向输入输出时，Pipewrench 会禁用交互表单。扫描时请指定 `--dry-run`、ID 列表或 `--all`。
- 用 `--json` 获取结构化标准输出。单独读取标准错误，避免诊断信息混入 JSON。帮助始终输出文本。配置和工具命令出错时，标准输出可能为空。
- 在运行下一条外部命令前读取 `$LASTEXITCODE`。以下示例采用 PowerShell 的默认行为，外部命令以非零码退出后脚本仍可继续。

```powershell
$scan = pipewrench profile scan --dry-run --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw 'Steam scan failed' }
$scan | Format-Table id, status, reason

$tools = pipewrench tool list -p tf2 --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw 'Cannot list tools for tf2' }
$tools | Where-Object status -eq 'Ready' | Format-Table id, name, status
```

若尚无配置，查看预演结果后，先运行 `pipewrench profile scan tf2 --json` 应用该游戏，再列出工具。扫描返回数组，请逐个查看 `status`、`changes` 和 `reason`。某个游戏失败时，其他成功应用的配置仍可能已保存。`pipewrench profile refresh tf2 --dry-run --json` 只返回一个对象。

`run` 仅在预演时支持 JSON。请核对 `path`、`workingDir`、`args`、`env` 和 `mode`。实际启动编译器时去掉 `--dry-run` 和 `--json`，`--` 后的内容全部传给工具。

```powershell
pipewrench run studiomdl -p tf2 --wait --dry-run --json -- 'D:\Assets\source\guard.qc'
```

```powershell
pipewrench run studiomdl -p tf2 --wait -- 'D:\Assets\source\guard.qc'
if ($LASTEXITCODE -ne 0) { throw "StudioMDL exited with $LASTEXITCODE" }
```

## 用 JSON 提供设置

向 `--from-json` 的标准输入传入**一个对象**。字段名使用小驼峰命名，JSON 中的 Windows 反斜杠写成 `\\`。PowerShell 单引号字符串可保留 `${toolDir}` 等占位符。若命令行和 JSON 都提供 ID，两者必须一致。

```powershell
'{"id":"my-mod","name":"My Mod","engine":"source","installDir":"D:\\Assets\\MyMod"}' |
    pipewrench profile create --from-json --json
if ($LASTEXITCODE -ne 0) { throw 'Profile creation failed' }

'{"name":"Mapping"}' | pipewrench profile edit my-mod --from-json --json
if ($LASTEXITCODE -ne 0) { throw 'Profile edit failed' }

'{"id":"crowbar","path":"D:\\Assets\\tools\\Crowbar.exe","mode":"detach"}' |
    pipewrench tool add -p my-mod --from-json --json
if ($LASTEXITCODE -ne 0) { throw 'Tool creation failed' }

'{"workingDir":"${toolDir}","args":[],"env":{"GAME_PROFILE":"${profileId}"}}' |
    pipewrench tool edit crowbar -p my-mod --from-json --json
if ($LASTEXITCODE -ne 0) { throw 'Tool edit failed' }
```

手动配置需要 `name`、`engine`（`source` 或 `goldsrc`）和绝对路径 `installDir`。用 `edit` 时只需传入待修改字段。编辑工具会替换 `args` 数组，按键合并 `env`。若从嵌套 PowerShell 对象生成 JSON，可使用 `ConvertTo-Json -Depth 20`。

## 导出或恢复完整配置

确认退出码后再保存标准输出。导出内容包含 `id`、`template`、`snapshot`、`overrides` 和 `customTools`。导入或分享前请检查可执行文件路径、参数和环境变量值。

```powershell
$profileJson = pipewrench profile show tf2 --json
if ($LASTEXITCODE -ne 0) { throw 'Export failed' }
$profileJson | Set-Content -Encoding utf8 'D:\Assets\tf2.json'
```

在新电脑上从文件创建配置。若 ID 已存在，请先备份。**确定要整体替换配置时**，才为 `profile create` 加上 `--replace`。跨电脑迁移后请再次核对路径。

```powershell
Get-Content 'D:\Assets\tf2.json' -Raw | pipewrench profile create --from-json --json
if ($LASTEXITCODE -ne 0) { throw 'Import failed' }
pipewrench profile show tf2 --json
```

## 诊断资源批处理

先按[解包指南](unpacking.md)查找 VPK 内的模型路径，在 `items[].entries` 中查看各条目的 `path` 和 `kind`。预演提取 `models/` 子树时请指定独立输出目录。解包和[反编译](decompilation.md)去掉 `--dry-run` 后都会覆盖同路径文件。

```powershell
$index = pipewrench upack -i 'D:\Assets\pak01_dir.vpk' --list --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw 'Cannot read archive index' }
$index.items.entries | Format-Table path, kind

$report = pipewrench upack -i 'D:\Assets\pak01_dir.vpk' -o 'D:\Assets\unpacked' --include 'models/' --dry-run --json | ConvertFrom-Json
$code = $LASTEXITCODE
if ($code -eq 2) { throw $report.error }
$report.summary | Format-List
$report.diagnostics | Format-List code, path, message
foreach ($item in $report.items) {
    $item | Format-List input, status, dependencies, plannedOutputs, plannedOverwrites, outputsUndetermined
    $item.diagnostics | Format-List code, path, message, affectedEntries
}
if ($code -ne 0) { throw "Preview exited with $code" }
```

检查预演结果后，去掉 `--dry-run` 再执行解包命令。要预演模型批处理，请用下一行替换上面的 `$report` 赋值，保留其后的检查步骤。

```powershell
$report = pipewrench decompile -i 'D:\Assets\unpacked\models' -o 'D:\Assets\source' --dry-run --json | ConvertFrom-Json
```

- 预演以 `planned` 计数。若 `outputsUndetermined` 为真，部分输出名称要到执行时才能确定。实际写入后，检查 `summary` 中的 `succeeded`、`partial`、`failed`、`filesWritten` 和 `overwritten`。部分失败时，成功写入的文件会保留。
- 成功时也应查看顶层 `diagnostics`。`unmatched_include` 提示部分选择条件未命中。`no_matches` 表示整批没有任何匹配项，未写入文件。
- 遇到 `missing_volume` 时，查看 `path` 和 `affectedEntries`，补齐分卷或缩小选择范围。遇到 `model_output_conflict` 时，将跳过的模型单独输出到其他目录。

## 发生错误时也关闭查看器会话

准备一个本地 GoldSrc v10 模型及其关联文件。示例用 JSON 向 `pwmv set` 传入视角设置，写入或替换 `guard.png`，并在 `finally` 中关闭会话。关闭后 PNG 仍会保留。

```powershell
$model = pwmv open -i 'D:\Assets\models\guard.mdl' --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw $model.error }
try {
    $view = '{"view":"front"}' | pwmv set -s $model.session --from-json --json | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0) { throw $view.error }
    $shot = pwmv shot -s $model.session --size 800x600 -o 'D:\Assets\guard.png' --json | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0) { throw $shot.error }
    $shot.image.path
    $shot.warnings
} finally {
    $closed = pwmv close -s $model.session --json | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0) { Write-Warning "Close failed for $($model.session): $($closed.error)" }
}
```

若脚本中断，可用 `pwmv list --json` 查找会话。多个调用方共享会话时，可用 `--if-revision` 指定上次读取的版本号。遇到 `revision_conflict` 时重新读取 `state`。设置说明见[查看器指南](pwmv.md)，进程内调用见 [.NET API 指南](dotnet-api.md)。

## 判断退出码

| 命令 | 含义 |
| --- | --- |
| `pipewrench profile` / `tool` | 0 表示成功或取消交互，1 表示出错。检查标准错误和扫描结果。 |
| `pipewrench run` | 预演或分离启动成功返回 0，配置或启动失败返回 1。等待模式直接返回子进程的退出码。 |
| `pipewrench install-skill` | 0 表示成功，1 表示安装失败，2 表示参数有误。 |
| `pipewrench upack` / `decompile` | 0 表示成功，1 表示批处理出错或无匹配，2 表示参数或路径有误，130 表示取消。 |
| `pwmv` | 0 表示成功（仍需检查 `warnings`），1 表示运行或会话错误，2 表示输入或设置有误，130 表示已确认取消。检查 `code`、`error` 以及可能返回的 `stage` 或 `path`。 |
