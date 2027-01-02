[English home](../../README.md) · [简体中文](../zh-CN/automation.md)

# Automate Pipewrench and pwmv

[Install the commands you need](installation.md). These examples use PowerShell 7, a [TF2 profile](game-tools.md) named `tf2` and example files under `D:\Assets`. Substitute your own IDs and paths. Run the sections independently.

## Install the agent skill

From your project directory, choose one command. Each installs or replaces `SKILL.md` with instructions for profiles, tools, unpacking and decompilation. Repeat the same command after upgrading Pipewrench.

| Command | Destination |
| --- | --- |
| `pipewrench install-skill` | `.\.agents\skills\pipewrench\SKILL.md` |
| `pipewrench install-skill --agent codex` | `.\.codex\skills\pipewrench\SKILL.md` |
| `pipewrench install-skill --global` | `~\.agents\skills\pipewrench\SKILL.md` |
| `pipewrench install-skill --global --agent codex` | `~\.codex\skills\pipewrench\SKILL.md` |

Supply the agent directory name without the leading dot. `install-skill` prints the destination as text.

## Run without prompts

- Supply IDs explicitly. Pipewrench disables interactive forms with `--json`, `--from-json` or redirected input or output. For scans, pass `--dry-run`, a list of IDs or `--all`.
- Request structured stdout with `--json`. Keep stderr separate so diagnostics cannot corrupt the JSON. Help always returns text. Profile and tool errors can leave stdout empty.
- Read `$LASTEXITCODE` before starting another native command. PowerShell normally continues after a nonzero exit. These examples use that default behavior.

```powershell
$scan = pipewrench profile scan --dry-run --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw 'Steam scan failed' }
$scan | Format-Table id, status, reason

$tools = pipewrench tool list -p tf2 --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw 'Cannot list tools for tf2' }
$tools | Where-Object status -eq 'Ready' | Format-Table id, name, status
```

If the profile is missing, review the scan and run `pipewrench profile scan tf2 --json` for that game before listing tools. A scan returns an array. Check `status`, `changes` and `reason` per game. Applied changes to other games can persist even when one fails. A single `pipewrench profile refresh tf2 --dry-run --json` returns one object.

For `run`, JSON is available only in a dry run. Verify `path`, `workingDir`, `args`, `env` and `mode`. To launch the compiler, remove both preview flags. Everything after `--` is passed to the tool.

```powershell
pipewrench run studiomdl -p tf2 --wait --dry-run --json -- 'D:\Assets\source\guard.qc'
```

```powershell
pipewrench run studiomdl -p tf2 --wait -- 'D:\Assets\source\guard.qc'
if ($LASTEXITCODE -ne 0) { throw "StudioMDL exited with $LASTEXITCODE" }
```

## Supply settings as JSON

Pipe **one object** to `--from-json`. Use camelCase field names and quote each Windows backslash as `\\` in JSON. Single-quoted PowerShell strings preserve placeholders like `${toolDir}`. The command-line ID and JSON `id` must agree if both are present.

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

For manual profiles, supply `name`, `engine` (`source` or `goldsrc`) and an absolute `installDir`. Use `edit` with the changed fields only. Editing a tool replaces its `args` array and merges `env` by key. To generate JSON from nested PowerShell objects, use `ConvertTo-Json -Depth 20`.

## Export or restore a complete profile

Save stdout only after checking the exit code. The export contains `id`, `template`, `snapshot`, `overrides` and `customTools`. Review executable paths, arguments and environment values before importing or sharing it.

```powershell
$profileJson = pipewrench profile show tf2 --json
if ($LASTEXITCODE -ne 0) { throw 'Export failed' }
$profileJson | Set-Content -Encoding utf8 'D:\Assets\tf2.json'
```

On a new PC, create the profile from the saved file. If the ID already exists, back it up and add `--replace` to `profile create` **only to replace the entire profile**. Check paths again after moving between PCs.

```powershell
Get-Content 'D:\Assets\tf2.json' -Raw | pipewrench profile create --from-json --json
if ($LASTEXITCODE -ne 0) { throw 'Import failed' }
pipewrench profile show tf2 --json
```

## Diagnose an asset batch

Use [unpacking](unpacking.md) to find model paths in a VPK. Inspect `items[].entries` for each entry's `path` and `kind`. To preview extraction of the `models/` subtree, use a separate output directory. Both extraction and [decompilation](decompilation.md) overwrite matching files when run without `--dry-run`.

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

After reviewing the preview, rerun the extraction command without `--dry-run`. For a model batch, replace the `$report` assignment with the following line and keep the checks that follow it.

```powershell
$report = pipewrench decompile -i 'D:\Assets\unpacked\models' -o 'D:\Assets\source' --dry-run --json | ConvertFrom-Json
```

- A preview reports `planned`. If `outputsUndetermined` is true, some output names are known only during execution. After writing, inspect `succeeded`, `partial`, `failed`, `filesWritten` and `overwritten` in `summary`. Successful writes survive a partial failure.
- Check top-level `diagnostics` even on success. `unmatched_include` flags unmatched selectors. `no_matches` means no selector matched across the batch and nothing was written.
- For `missing_volume`, check `path` and `affectedEntries`. Restore the volume or narrow the selection. For `model_output_conflict`, retry the skipped model in a different directory.

## Close viewer sessions even on failure

Use a local GoldSrc v10 model and its companion files. This example passes a view change to `pwmv set` as JSON, writes or replaces `guard.png` and closes the session in `finally`. A confirmed close leaves the PNG available.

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

Use `pwmv list --json` to find sessions after an interruption. If several callers share a session, use `--if-revision` with the last known revision and reread `state` on `revision_conflict`. See the [viewer guide](pwmv.md) for settings and the [.NET API guide](dotnet-api.md) for in-process use.

## Interpret exit codes

| Command | Meaning |
| --- | --- |
| `pipewrench profile` / `tool` | 0 for success or interactive cancellation, 1 for an error. Read stderr and any scan results. |
| `pipewrench run` | 0 for a successful preview or detached launch, 1 for a launch or configuration error. Waiting returns the child process's own exit code. |
| `pipewrench install-skill` | 0 for success, 1 for installation failure, 2 for invalid arguments. |
| `pipewrench upack` / `decompile` | 0 for success, 1 for batch errors or no matches, 2 for invalid arguments or paths, 130 for cancellation. |
| `pwmv` | 0 for success (check `warnings`), 1 for a runtime or session error, 2 for invalid input or settings, 130 for confirmed cancellation. Read `code`, `error` and any `stage` or `path`. |
