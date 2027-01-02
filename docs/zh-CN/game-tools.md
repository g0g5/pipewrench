[中文首页](../../README_zhcn.md) · [English](../en/game-tools.md)

# 配置游戏并启动开发工具

[安装 `pipewrench`](installation.md) 后打开 PowerShell。每份配置记录一个游戏的安装目录、引擎和工具。将示例中的 `tf2`（Team Fortress 2）替换为自己的配置 ID，将 `D:\Assets` 下的路径换成实际路径。[解包](unpacking.md)和[反编译](decompilation.md)均无需配置游戏。

## 扫描 Steam 库

在交互式终端中运行扫描。Pipewrench 读取 Steam 库列表和应用清单，将已安装的游戏与内置模板匹配。

```powershell
pipewrench profile scan
pipewrench profile list
pipewrench profile show tf2
```

扫描界面默认勾选所有可应用的更改。用 ↑/↓ 移动，Page Up/Down 查看详情，空格切换当前行，A 全选可应用的行。按 Enter 应用，Esc 取消。`profile list` 列出已保存的 ID、引擎和安装目录。`profile show` 分别显示探测快照、用户覆盖项和自定义工具。

若想先预览、再单独应用某个游戏，执行以下命令。也可用空格分隔多个 ID，或用 `--all` 应用全部可用项。

```powershell
pipewrench profile scan --dry-run
pipewrench profile scan tf2
```

| 状态 | 操作 |
| --- | --- |
| `NEW` / `CHANGED` | 检查探测到的路径，应用后创建或刷新配置。 |
| `EXISTING` | 快照一致，无需更新。 |
| `CONFLICT` | 按提示检查配置 ID 或自定义工具 ID 冲突。调整 ID 前先备份设置。 |
| `NOT_FOUND` | 核对所请求的 ID、Steam 库及游戏安装状态。未列出的游戏可手动配置。 |

若列表为空，检查 `steamapps\libraryfolders.vdf` 和游戏的 `steamapps\appmanifest_*.acf`。若 Steam 使用特殊安装位置，在当前 PowerShell 窗口将 `$env:SteamPath` 设为 Steam 根目录后重试。该变量优先于注册表中的路径。

## 手动添加游戏或模组

为单独的安装目录选择未占用的 ID，例如 `my-mod`。Steam 以外的游戏和借用其他游戏工具的模组都可使用此表单。

```powershell
pipewrench profile create my-mod
pipewrench profile show my-mod
pipewrench tool list -p my-mod
```

1. 填写显示名称，例如 `My Mod`。ID 可使用英文字母、数字、`.`、`_` 和 `-`，开头不能是 `-`。
2. 选择 `source` 或 `goldsrc`。将 `installDir` 设为安装根目录的绝对路径，例如 `D:\Assets\MyMod`。表单会在 `bin\` 下探测已知工具。
3. 用 Tab 或 ↑/↓ 切换字段，←/→ 切换选项，按 Enter 保存或 Esc 取消。之后可用 `pipewrench profile edit my-mod` 修改目录。

若模组使用其他位置的工具，按下文方法用绝对路径添加程序。Source 工具需要模组内容目录时，可将 `args` 设为 `["-game","D:\\Assets\\MyMod\\content"]`，`env` 设为 `{"VPROJECT":"D:\\Assets\\MyMod\\content"}`，两者均指向包含 `gameinfo.txt` 的目录。[查看器](pwmv.md)可用 `--game-dir` 指定该目录。

## 核对工具并启动 Hammer

```powershell
pipewrench tool list -p tf2
pipewrench tool show hammer -p tf2
pipewrench run hammer -p tf2 --dry-run
```

`Ready` 表示解析出的可执行文件存在。遇到 `Missing` 时，根据实际安装位置核对 `path`。可安装缺少的游戏工具，或用 `pipewrench tool edit hammer -p tf2` 修正路径。若列表中没有该 ID，可刷新配置或添加自定义工具。

预演会显示计划使用的 `path`、`workingDir`、`args`、`env` 和 `mode`，不会启动进程。请同时确认工作目录存在。TF2 模板会为 Hammer 和 StudioMDL 设置 `-game` 和 `VPROJECT`。确认后，可直接启动 Hammer 或打开指定地图。

```powershell
pipewrench run hammer -p tf2
pipewrench run hammer -p tf2 --detach -- 'D:\Assets\maps\example.vmf'
```

## 用 StudioMDL 编译模型

确认 `studiomdl` 为 `Ready`，并准备好 QC 脚本及其引用的文件。编译器可能写入游戏内容目录，请先通过预演核对目标游戏。

```powershell
pipewrench run studiomdl -p tf2 --wait --dry-run -- 'D:\Assets\source\guard.qc'
pipewrench run studiomdl -p tf2 --wait -- 'D:\Assets\source\guard.qc'
$LASTEXITCODE
```

- Pipewrench 选项放在 `--` 前。其后的参数全部传给工具，包括 `--help`。含空格的路径请加引号。
- 额外参数追加在默认参数之后。`--no-default-args` 仅跳过本次启动的默认参数，环境变量仍生效。
- `--wait` 等待工具退出并返回其退出码。`--detach` 启动成功即返回 0。二者选其一，也可省略以使用保存的模式。Hammer 通常分离启动，StudioMDL 通常等待退出。

## 添加或调整工具

在配置内选择唯一的工具 ID，将示例路径换成已安装程序的实际路径。

```powershell
pipewrench tool add crowbar -p tf2 --path 'D:\Assets\tools\Crowbar.exe'
pipewrench tool edit crowbar -p tf2
pipewrench tool show crowbar -p tf2
pipewrench run crowbar -p tf2 --dry-run
```

编辑器中的 `args` 使用 JSON 字符串数组，`env` 使用 JSON 对象。修改时会替换整个参数数组，环境变量按名称合并。模式可选 `wait` 或 `detach`。可执行文件和工作目录的相对路径从安装根目录解析，默认工作目录为程序所在目录。

路径、参数和环境变量值可引用 `${installDir}` 和 `${profileId}`。程序路径确定后，`workingDir`、`args` 和 `env` 还可引用 `${toolDir}`。通过 JSON 提交这些设置的方法见[自动化指南](automation.md)。

## 备份并刷新配置

两个工具共用 `~\.config\pipewrench\profiles.toml`。保存配置后，将此文件复制到新的备份路径。恢复全部配置时，先关闭正在编辑配置的程序，再用备份覆盖原文件。单份配置可使用 [JSON 导出和导入](automation.md)。

```powershell
Copy-Item "$HOME\.config\pipewrench\profiles.toml" 'D:\Assets\profiles-backup.toml'
pipewrench profile refresh tf2 --dry-run
pipewrench profile refresh tf2
pipewrench tool list -p tf2
```

移动 Steam 游戏或安装新工具后，刷新配置可重新读取 Steam 模板或探测手动配置的 `bin\`。用户覆盖项和自定义工具会保留。若旧路径仍生效，请用 `profile show` 和 `tool show` 检查覆盖项。

以下操作立即生效，请按需单独执行。

| 命令 | 效果 |
| --- | --- |
| `pipewrench tool reset hammer -p tf2` | 清除该内置工具的所有覆盖项。 |
| `pipewrench tool remove crowbar -p tf2` | 移除自定义工具的配置，保留其 EXE。 |
| `pipewrench profile delete my-mod` | 删除该配置及其工具设置，保留游戏文件。 |
