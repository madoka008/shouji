# 随手记 · 交接状态

更新：2026-12-17 01:46（Asia/Tokyo）／作者：本次会话（lead）

## 当前状态（可直接使用）

v1.0 + **AI 读写通道（shouji-cli.exe）** 已完成、已构建、已通过自动测试。下一步是用户已同意的**自定义热键录制**（见下）。

最近验证（同一构建，2026-12-17 01:39）：

- `scripts\build.ps1` → 生成 `dist\` 5 个文件
- `scripts\test.ps1` → 核心 `RESULT passed=23 failed=0`（原 15 项 + 外部重载 8 项）；CLI 端到端 `CLI_TEST passed=43 failed=0`
- `scripts\ui-smoke.ps1` → `UI_SMOKE_PASS`；数据目录 `artifacts\ui-smoke\ui-data-20261217-013914`；新增第 11b 步「外部 CLI 写入 → 主窗 500ms 内刷新 → 清理后恢复」
- `scripts\benchmark-ai-channel.ps1` → 200 条合成笔记：读路径上下文 -98.8%（84×），编辑预览+确认 -99.1%（113×）；**墙钟耗时没有 100×**（CLI 每条约 85–194ms，含进程启动），详见 [BENCHMARK.md](BENCHMARK.md)

产物（dist\）：

- `ShouJi.exe`、`ShouJi.Core.dll`、`ShouJi.exe.config`（PerMonitorV2，不能省）、`System.Web.Extensions.dll`（`JavaScriptSerializer` 依赖）
- **新增 `shouji-cli.exe`**（约 12KB，引用 ShouJi.Core.dll；同目录三个依赖要一起分发）

截图：`docs\screenshots\`（最近成功轮次的手工归档）。UI 冒烟新增 `11b-main-external-reload.png`（在 `artifacts\ui-smoke\ui-shots`）。

## 新会话从这里接

1. 读 [AI-CHANNEL.md](AI-CHANNEL.md)（给 AI 的操作协议）、本文件、必要时 [DECISIONS.md](DECISIONS.md)、[ACCEPTANCE.md](ACCEPTANCE.md)、[BENCHMARK.md](BENCHMARK.md)。
2. 看 `git status` 与 `git log --oneline -5`。本轮改动已 commit；origin 推送见下方「网络」。
3. 改代码前读 `src\ShouJi.App\ShouJiApplicationContext.cs`（控制器/托盘/热键/设置/提醒/外部重载定时器）、`MainForm.cs`、`SettingsForm.cs`、`HotkeyManager.cs`；核心 API 在 `src\ShouJi.Core\NoteStore.cs`；CLI 在 `src\ShouJi.Cli\Program.cs`。
4. 改完按顺序跑：`scripts\build.ps1` → `scripts\test.ps1` → `scripts\ui-smoke.ps1`。UI 冒烟会**强制结束所有 ShouJi 进程**，不要在用户正在用的时候跑。

常用命令（PowerShell）：

```powershell
cd D:\项目\111
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\ui-smoke.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test-cli.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\benchmark-ai-channel.ps1
git status
```

## 本轮新增（AI 通道）

- `src\ShouJi.Cli\Program.cs`：`search` / `get` / `add` / `edit` / `archive` / `restore` / `help`。
  - `--data-dir <dir>` 或 `--data-dir=<dir>` 可在任意位置；默认 `SHOUJI_DATA_DIR` → `%LOCALAPPDATA%\ShouJi`。
  - **写命令不带 `--confirm` 只打印预览，不写盘**；确认后同样参数加 `--confirm` 才执行。首批写范围只有新建、改正文、归档/恢复（不做删除/提醒/贴便签）。
  - `search` 默认 `all` = 未归档，`--view archived|pinned`；默认 limit 10，最大 200；每行首列 8 位短 id + 日期 + 标记 + 120 字摘要。`get` 要 ≥4 位前缀，同时查未归档与归档，打印全文。
  - 多行正文用 `--stdin`（UTF-8）；`edit` 是整段替换。用法错误退出 64，数据异常退出 1。
- `src\ShouJi.Core\NoteStore.cs`：记录 `_fileExistsAtLastSync/_fileLengthAtLastSync/_fileLastWriteUtcAtLastSync`；`CaptureFileState()`；`ReloadIfChanged()`（500ms 定时器调用，重载后触发 `Changed`）；`Mutate()` 写前 `TryReloadIfChangedLocked()`，避免旧内存覆盖 CLI 写入；外部文件损坏时抛错并保留内存旧记录；文件消失不算外部改动（不丢内存）。
- `src\ShouJi.App\ShouJiApplicationContext.cs`：`_externalReloadTimer`（500ms，`SetupExternalReloadTimer()`，Exit/Dispose 停止）；成功重载写日志「检测到外部更新，已重新载入记录。」；错误日志按消息去重（`_externalReloadErrorLogged`）。
- `scripts\build.ps1`：编译 `src\ShouJi.Cli\*.cs` → `dist\shouji-cli.exe`（`/target:exe`，引用 `ShouJi.Core.dll`）。
- `scripts\test-cli.ps1`（纯 ASCII，43 项）：隔离 `artifacts\cli-test-*` 上验证预览不写盘、confirm 写入、stdin 多行、search/view/limit、get、edit、archive/restore、错误退出码；`scripts\test.ps1` 末尾会调用它。
- `tests\ShouJi.Tests\ReloadTests.cs`（8 项）与 `Program.cs` 注册。
- `tests\ShouJi.UiSmoke\Program.cs`：第 11b 步用真实的 `shouji-cli.exe add --confirm` 外部写入，等主窗显示「全部 2」和日志，再删掉外部记录验证回到「全部 1」；截图 `11b-main-external-reload.png`。
- `scripts\benchmark-ai-channel.ps1`、`docs\BENCHMARK.md`、`docs\AI-CHANNEL.md`、README 更新、DECISIONS AD-12。

## 接下来（已与用户约定，按顺序）

1. **自定义热键（下一步，尚未实现）**：
   - 用户痛点：预设不合手，「ctrl+p 就不错」。要求支持录制形如 `Ctrl+P` 的组合（至少一个 Ctrl/Alt/Shift/Win 修饰键 + 一个普通键），**保留 4 个预设**，注册失败要提示并保存回滚。
   - 设计草案（上一轮共识）：`HotkeyOption` 的解析/格式化 + 录制控件加到 `SettingsForm`；存到 `AppSettings.HotkeyPreset`（任意合法字符串）；`ShouJiApplicationContext` 构造、`CurrentHotkeyDisplay`、`TryUpdateSettings` 中凡 `HotkeyOptions.Find(settings.HotkeyPreset)` 的地方都要换成「先 Find 预设，失败再解析自定义」；解析失败仍回退默认 `Ctrl+Alt+N`；`TryUpdateSettings` 已有注册失败回滚逻辑，复用。
   - 可把纯解析放到 Core（便于单测）或独立类型；C# 5 语法。录制可用 `Form.ProcessCmdKey`：修饰键单独按忽略，Esc 取消，无修饰键提示，支持字母/数字/F1–F24/空格等。注意 UI 冒烟目前用 `CB_SETCURSEL 1` 选预设 2 保存，不能破坏；录制交互的自动化可能较难（需真实键盘状态），可只做单测 + 人工。
2. 可选：UI 冒烟补删除确认（否/是）；开机启动开关自动化（HKCU Run `ShouJiNote`，不要留启动项）；多显示器/DPI；导出保存路径。
3. 用户反馈后再加功能（删除、提醒重复/稍后、回收站/备份导入界面、导出范围选项等）。

## 关键不变量（改坏了会回到旧坑）

- C# 用系统 .NET Framework 4.8 的旧 csc（C# 5：不能用字符串插值、`?.`、元组、`nameof`）；编译必须保留 `/codepage:65001`。PowerShell 脚本保持 **纯 ASCII**（5.1 会误读无 BOM UTF-8 中文）——新增的 `test-cli.ps1`、`benchmark-ai-channel.ps1` 也用代码点拼中文/全 ASCII，别引入非 ASCII 字符。
- 公开数据目录为 `%LOCALAPPDATA%\ShouJi`；测试实例一律用 `--data-dir` 到 `artifacts\`，不要动真实用户数据。
- `NoteStore` 内存中正文统一 LF。显示到多行 TextBox 前用 `TextBoxUi.ToDisplayText`（转 CRLF），否则换行消失；保存回 Core 前 `NoteStore.NormalizeText` 会统一为 LF。滚动条由 `TextBoxUi.RefreshScrollBar` 按内容按需显示。
- 自绘控件（`PillButton` 等）在 `OnPaint` 开头必须清背景（`g.Clear(parentBackColor)`），否则 150% 下出现其他控件文字/黑块的残影。
- **不要**在 `FormClosing` 里 `e.Cancel=true` + `Hide()` 后指望再 `Show()`：实测会卡住不显示。主窗在 `WndProc` 中截 `WM_CLOSE` → `HideMainToTray`；速记窗的 `WM_CLOSE` 走真正关闭，下一次 `ShowCapture` 由 context 重新 new `QuickCaptureForm`（草稿在 `OnFormClosed` 前存好）。
- `QuickCaptureForm` 的 `Esc` / `×` 才是隐藏并保留同一个草稿框；`WM_CLOSE` 会重建实例、从 `draft.txt` 恢复。别把两种关闭混了。
- UI 冒烟的跨进程读 EDIT 必须 `SendMessage(WM_GETTEXT)`（`GetWindowText` 对别的进程 EDIT 返回空串）；改文本用 `EM_SETSEL`+`EM_REPLACESEL` 才会触发 WinForms `TextChanged`（`WM_SETTEXT` 不触发）。这是测试代码约束，不是产品代码。
- AI 通道：写命令没有 `--confirm` 绝不能落盘；不要在文档里承诺删除/提醒/便签；不要用真实数据目录做测试。`test-cli.ps1` 跑在 `artifacts\cli-test-*`，`benchmark` 跑在 `artifacts\benchmark-ai-channel-*`。
- 细节踩坑已归档到 `procedures\`（文件名即索引）；下一步读 `procedures\INDEX.md` 即可。不要把卡内容复制进指令文件。

## 网络 / 推送

- 2026-12-17 01:43 `git fetch` 到 `https://github.com/madoka008/shouji.git` 报 `Recv failure: Connection was reset`。若网络仍不通，commit 留在本地并在回复里说明未推送（不要强行改 remote）。`gh` 之前查过 issue #1 是 v1.0 spec（OPEN, ready-for-agent）。
- 参考 `procedures\` 与 `D:\dsh\im\procedures\_inbox.md` 的 GitHub 加速/沙箱经验（需要时再读）。

## 本次实现地图（方便定位）

- `NoteStore`：JSON schema v1；`Add/Update/Delete/SetPinned/SetStickyPosition/SetArchived/SetReminder/MarkReminderNotified/GetDueReminders/Query/Count/Get`；原子保存 + `.bak` 恢复 + `.corrupt-` 隔离；**新增 `ReloadIfChanged` 与写前重载**。
- `MarkdownExporter.Build`：按 CreatedAtUtc 升序；标题 + 元信息 + 正文。`SaveToFile` 用无 BOM UTF-8。
- `ShouJiApplicationContext`：单实例事件线程、热键、托盘、提醒 timer、**外部重载 timer**、Toast 管理、设置变更事务（自动启动/热键失败时回滚）、速记窗重建。
- `MainForm`：自绘标题栏、搜索、chips、OwnerDraw 列表、详情预览、操作按钮、导出 SaveFileDialog、快捷键处理。
- `QuickCaptureForm`：草稿（250ms debounce + 隐藏/关闭时强制存）、Enter 保存、Shift+Enter 换行、Esc/× 隐藏。
- `StickyManager` / `StickyNoteForm`：按 `IsPinned && !IsArchived` 同步窗户；记住位置（拖完 `WM_EXITSIZEMOVE` 存 Left/Top）；NOACTIVATE 不抢焦点。
- `ReminderDialog`、`NoteEditorDialog`、`SettingsForm`、`ToastForm`：模态弹窗与右下角非激活 toast。
- `HotkeyManager.cs`：`HotkeyOption`（Name/DisplayName/Modifiers/VirtualKey）、`HotkeyOptions.All` 4 个预设 + `Find`/`Default`；`HotkeyManager.TryRegister/Unregister`。**自定义解析未做**。
- `tests\ShouJi.Tests`：23 个无框架单测（含 ReloadTests 8）；`tests\ShouJi.UiSmoke`：完整 UI 冒烟（截图 + 断言）；`scripts\test-cli.ps1`：43 项 CLI 检查。

## 本次最后一轮结果

- 23/23 core pass；43/43 CLI pass；UI_SMOKE_PASS；无遗留 ShouJi 进程。
- 未提交改动在 commit 中说明（`git log`）。
- 注意：`artifacts\` 与其校验数据已被 `.gitignore` 排除，历史失败截图不提交；`docs\screenshots` 是最近成功轮次的手工归档。
