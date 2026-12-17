# 随手记 · 交接状态

更新：2026-12-17 13:59（Asia/Tokyo）／作者：本次会话（lead）

## 当前状态（可直接使用）

**v1.1.0**（AI 读写通道 + 自定义快捷键录制 + 并发读取加固）已完成、已构建（`ShouJi.exe` 文件版本 1.1.0.0）、已通过自动测试，并已发布到 [GitHub Release v1.1.0](https://github.com/madoka008/shouji/releases/tag/v1.1.0)（更新说明 + `ShouJi-v1.1.0.zip`）。

发布版最终验证（同一最终 `dist\`，2026-12-17 13:54 JST）：

- `scripts\ui-smoke.ps1` → 内部重建最终 `dist\`（`ShouJi.exe` FileVersion 1.1.0.0）并 `UI_SMOKE_PASS`；数据目录 `artifacts\ui-smoke\ui-data-20261217-135310`；`app.log` 含录制 `Ctrl + P`、外部更新重载、重启后「全局快捷键已注册：Ctrl + P」
- `scripts\test.ps1`（针对最终 `dist\`，13:54:03 启动）→ 核心 `RESULT passed=29 failed=0`；CLI 端到端 `CLI_TEST passed=43 failed=0`（`artifacts\cli-test-20261217-135405-21672`）
- `scripts\benchmark-ai-channel.ps1`（02:05 记录，未在发布版重跑）→ 200 条合成笔记：读路径上下文 -98.8%（84×），编辑预览+确认 -99.1%（113×）；**墙钟耗时没有 100×**（CLI 每条约 85–194ms，含进程启动），详见 [BENCHMARK.md](BENCHMARK.md)

产物（dist\）：

- `ShouJi.exe`（1.1.0.0）、`ShouJi.Core.dll`、`ShouJi.exe.config`（PerMonitorV2，不能省）、`System.Web.Extensions.dll`（`JavaScriptSerializer` 依赖）
- `shouji-cli.exe`（约 12KB，引用 ShouJi.Core.dll；同目录三个依赖要一起分发）

截图：`docs\screenshots\`（15 张，功能验收时由成功 UI 冒烟归档，含 `settings-custom-hotkey.png`、`main-external-reload.png`）；发布版复跑的 15 张在 `artifacts\ui-smoke\ui-shots\`（被 `.gitignore` 排除）。

## v1.1.0 发布收尾（2026-12-17）

- 远端核对：发布前 `origin/master` 为 `62ceffb`（AI 通道、自定义快捷键、并发修复的功能提交已在远端，但 `AssemblyInfo.cs` 还是 1.0.0.0，README 还是 v1.0，没有 CHANGELOG / 更新说明 / Release / tag）。本次补齐并发布：发布提交 `d24a8e0`（`release: v1.1.0`），`master` 与 tag `v1.1.0` 均指向该提交；GitHub Release 正文与 `docs\RELEASE_v1.1.0.md` 逐字一致，附件 `ShouJi-v1.1.0.zip` 大小 561,602 bytes、SHA-256 与本地一致（已从 Release 重新下载校验）。
- 版本元数据：`src\ShouJi.App\AssemblyInfo.cs` → AssemblyVersion/FileVersion `1.1.0.0`；同次重建的 `dist\ShouJi.exe`、`dist\ShouJi.Core.dll`、`dist\shouji-cli.exe` 已纳入发布提交。
- 更新说明：`CHANGELOG.md`（仓库内）与 `docs\RELEASE_v1.1.0.md`（GitHub Release 正文：更新内容、下载升级、验证、已知边界）。
- 发布资产：`artifacts\release\ShouJi-v1.1.0.zip` → GitHub Release 资产 `ShouJi-v1.1.0.zip`，561,602 bytes，SHA-256 `99D70780A902C2BE03AA7EB264B17174B9F8B00F9199BB1E8121797A8B7C4C7F`；zip 内 5 个运行文件（`ShouJi.exe`、`ShouJi.Core.dll`、`ShouJi.exe.config`、`System.Web.Extensions.dll`、`shouji-cli.exe`）。
- 安装器修复：`scripts\install.ps1` 的复制清单补上 `shouji-cli.exe`。隔离测试 `-TargetDir artifacts\install-test-v1.1 -NoShortcut -NoLaunch`：5 个文件 SHA-256 与 `dist\` 一致。
- 已实际执行 `scripts\install.ps1 -NoLaunch`：安装到 `%LOCALAPPDATA%\Programs\ShouJi`（5 个文件 + `.shouji-install`，`ShouJi.exe` 1.1.0.0）；桌面 `%USERPROFILE%\Desktop\随手记.lnk`（本机 `C:\Users\madoka\Desktop\随手记.lnk`）与开始菜单 `%APPDATA%\Microsoft\Windows\Start Menu\Programs\随手记.lnk` 均用 `WScript.Shell` 校验：TargetPath=安装目录 `ShouJi.exe`、WorkingDirectory=安装目录、IconLocation=`ShouJi.exe,0`、Description=`ShouJi - a local quick-note inbox`。**未启动**安装版（不写真实 `%LOCALAPPDATA%\ShouJi` 数据目录）；安装时无 ShouJi 进程。

## 新会话从这里接

1. 读 [AI-CHANNEL.md](AI-CHANNEL.md)（给 AI 的操作协议）、本文件、必要时 [DECISIONS.md](DECISIONS.md)、[ACCEPTANCE.md](ACCEPTANCE.md)、[BENCHMARK.md](BENCHMARK.md)。
2. 看 `git status` 与 `git log --oneline -5`。本轮改动已 commit 并 push 到 `origin/master`（见 log）。
3. 改代码前读 `src\ShouJi.App\ShouJiApplicationContext.cs`（控制器/托盘/热键/设置/提醒/外部重载定时器）、`MainForm.cs`、`SettingsForm.cs`、`HotkeyManager.cs`；核心 API 在 `src\ShouJi.Core\NoteStore.cs`（含 `ReloadIfChanged`）与 `HotkeySpec.cs`；CLI 在 `src\ShouJi.Cli\Program.cs`。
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

## 本轮新增（AI 通道，commit 8e648b3）

- `src\ShouJi.Cli\Program.cs`：`search` / `get` / `add` / `edit` / `archive` / `restore` / `help`。
  - `--data-dir <dir>` 或 `--data-dir=<dir>` 可在任意位置；默认 `SHOUJI_DATA_DIR` → `%LOCALAPPDATA%\ShouJi`。
  - **写命令不带 `--confirm` 只打印预览，不写盘**；确认后同样参数加 `--confirm` 才执行。首批写范围只有新建、改正文、归档/恢复（不做删除/提醒/贴便签）。
  - `search` 默认 `all` = 未归档，`--view archived|pinned`；默认 limit 10，最大 200；每行首列 8 位短 id + 日期 + 标记 + 120 字摘要。`get` 要 ≥4 位前缀，同时查未归档与归档，打印全文。
  - 多行正文用 `--stdin`（UTF-8）；`edit` 是整段替换。用法错误退出 64，数据异常退出 1。
- `NoteStore`：记录文件状态（存在/长度/mtime）；`ReloadIfChanged()`（重载后触发 `Changed`）；`Mutate()` 写前 `TryReloadIfChangedLocked()`，避免旧内存覆盖 CLI 写入；外部文件损坏时抛错并保留内存旧记录；文件消失不算外部改动（不丢内存）。
- `ShouJiApplicationContext`：`_externalReloadTimer`（500ms，`SetupExternalReloadTimer()`，Exit/Dispose 停止）；成功重载写日志「检测到外部更新，已重新载入记录。」；错误日志按消息去重（`_externalReloadErrorLogged`）。
- `scripts\build.ps1`：编译 `src\ShouJi.Cli\*.cs` → `dist\shouji-cli.exe`。
- `scripts\test-cli.ps1`（纯 ASCII，43 项）并已挂到 `scripts\test.ps1` 末尾。
- `tests\ShouJi.Tests\ReloadTests.cs`（共 9 项，含下面的瞬时锁重试回归）；`tests\ShouJi.UiSmoke\Program.cs` 第 11b 步外部 CLI 写入 → 主窗刷新 → 清理。
- `scripts\benchmark-ai-channel.ps1`、`docs\BENCHMARK.md`、`docs\AI-CHANNEL.md`、README/DECISIONS AD-12。

## 本轮新增（自定义快捷键，第二个 commit）

- `src\ShouJi.Core\HotkeySpec.cs`：**纯解析/格式化**，不依赖 WinForms，可单测。
  - `HotkeySpecs.Parse("ctrl+shift+p")` → 规范 `Name="Ctrl+Shift+P"`、`DisplayName="Ctrl + Shift + P"`、modifiers、VirtualKey。
  - 规则：**至少一个 Ctrl/Alt/Shift/Win 修饰键 + 一个普通键**；规范顺序 Ctrl→Alt→Shift→Win；支持字母 A-Z、数字 0-9、F1–F24、Space（显示「空格」）、Tab/Enter/Backspace/Insert/Delete/Home/End/PageUp/PageDown/方向键。不接受无修饰键、无普通键、两个普通键、未知键。`Create(bool ctrl,bool alt,bool shift,bool win,uint vk)` 给录制的按键用。
- `src\ShouJi.App\HotkeyManager.cs`：`HotkeyOptions.Resolve(name)` = 先 `Find` 4 个预设，再 `HotkeySpecs.Parse` 自定义；`TryFromKeys(Keys keyData, out error)` 把 WinForms 录制数据转成 `HotkeyOption`（中文错误提示；Win 键 WinForms 录制拿不到，只在解析层支持手写）。
- `src\ShouJi.App\ShouJiApplicationContext.cs`：原 3 处 `HotkeyOptions.Find(_settings.HotkeyPreset)`（`CurrentHotkeyDisplay`、构造启动注册、`TryUpdateSettings` fallbackOld）全改成 `Resolve`。设置值仍是 `AppSettings.HotkeyPreset`（自定义时存 `Ctrl+P` 这样的规范串）。注册失败时复用原有回滚逻辑：恢复旧热键/旧开机启动/旧设置值并返回 false。
- `src\ShouJi.App\SettingsForm.cs`：
  - 窗口 492×460（原 492×408）；保留原 4 预设 `ComboBox`（索引顺序没变！）。
  - 新增只读 `TextBox`（Name=`CustomHotkeyBox`，默认「未使用（用上面的预设）」）+ 按钮「录制快捷键」（Name=`RecordHotkeyButton`）+ 说明标签。
  - 录制：点按钮 → `ProcessCmdKey` 捕获（修饰键单独按忽略；Esc 取消；无修饰键/不支持的键在红字 errorLabel 提示）→ 成功显示 `Ctrl + P`，ComboBox `SelectedIndex=-1`，记 `_customHotkey`；再点保存 → `_app.TryUpdateSettings`。选回预设 ComboBox 会清除 `_customHotkey`。重新打开设置时 `LoadValues` 用 `Resolve`，当前自定义组合显示在框里。
  - 旧保存逻辑：`_hotkeyCombo.SelectedIndex<0` 现在合法（自定义）。
- 核心测试新增 5 项（`tests\ShouJi.Tests\HotkeySpecTests.cs`）：ParseCtrlP / ParseAcceptsCaseAndOrder / ParseSpaceKeepsDisplay / ParseRejectsInvalidCombinations / CreateFromRecordedKeys。
- UI 冒烟新增（真实 `keybd_event`，把设置窗 `SetForegroundWindow` 后断言 `GetForegroundWindow()` 才发键）：
  - 步骤「custom hotkey recording saves Ctrl+P and registers it」：点「录制快捷键」→ 真按 Ctrl+P → 文本框出现 `Ctrl + P`（截图 `09b-settings-custom-hotkey.png`）→ 保存 → `settings.json` 含 `Ctrl+P`，日志有「已录制自定义快捷键：Ctrl + P」「设置已更新：快捷键=Ctrl + P」。
  - 步骤「custom Ctrl+P hotkey opens quick capture from the main window」：把主窗置前、真按 Ctrl+P → `随手记 · 记一笔` 出现 → 点 × 关闭。**这验证了物理（合成按键）全局热键激活**。
  - 重启后日志出现「全局快捷键已注册：Ctrl + P」（自定义保存在重启后仍生效）。

## 本轮踩坑并已修：并发读取把瞬时 IO 当损坏

- 现象：加了真实 Ctrl+P 步骤后 UI 冒烟在「restore persisted」超时；数据目录出现 `notes.json.corrupt-20261217-015900`，其内容其实是**合法**的 `isArchived:false` 那一版；`notes.json` 被改回旧的 `isArchived:true`，日志出现「检测到外部更新」。
- 根因：UI 冒烟的 `LoadNote()` 在 WaitUntil 里每 40ms `new NoteStore(path)` 轮询，恰好撞上 App 的 `File.Replace` 瞬间：`File.ReadAllText` 抛 IOException（瞬时被占用/短暂消失）→ 旧 `LoadInitial` 把任何读失败都当「损坏」→ 隔离主文件、用 `.bak`（上一版 archived）恢复并覆盖主文件 → App 的 500ms 定时器看到外部变化又重载回 archived。
- 修法（`NoteStore.LoadInitial`）：`IOException`/`UnauthorizedAccessException` 先重试 4 次×30ms 再判断损坏；主文件暂时不存在且 `.bak` 存在时也稍等再确认（避免「丢失」瞬间误判）；quarantine 前用 `File.Exists(FilePath)` 重新判断。格式/内容错误仍走原来的备份恢复路径（TestBackupRecovery / MissingMain 仍通过）。
- 新增核心测试 `ReloadTests.TransientLockDoesNotTriggerBackupRecovery`：独占锁 80ms 期间 `new NoteStore` 应重试成功，不置 LoadedFromBackup、不生成 corrupt 文件。核心总数 29。
- 注意：这个问题以前就潜伏着（旧冒烟也每 40ms 轮询）；本轮 AI 通道让外部读更常见，所以必须修。CLI 也受益。

## 接下来可以做什么（按价值/风险排序）

1. UI 冒烟补删除确认（点「删除」→ 等标题「删除记录」MessageBox → 点「否」→ 记录还在；「是」可放到最后或新建第二条）。
2. 开机启动开关自动化（设置 BM_CLICK CheckBox → 保存 → 检查/清理 `HKCU\...\Run\ShouJiNote`，不要留下启动项）。
3. 多显示器/不同 DPI 冒烟；默认便签落点是否压主窗边缘。
4. 用户反馈后再加：提醒重复/稍后、回收站/撤销删除、备份导入界面、导出范围选项（全部 vs 当前结果）。
5. 可选：`shouji-cli` 仅支持 Ctrl/Alt/Shift 录制（Win 只解析不录制，因 Windows 壳层先接管 Win 组合）；如要支持 Win 录制需低级键盘钩子，成本和风险高，暂不做。`edit` 相同正文也会更新 `updatedAtUtc`。

## 关键不变量（改坏了会回到旧坑）

- C# 用系统 .NET Framework 4.8 的旧 csc（C# 5：不能用字符串插值、`?.`、元组、`nameof`）；编译必须保留 `/codepage:65001`。PowerShell 脚本保持 **纯 ASCII**（5.1 会误读无 BOM UTF-8 中文）——`test-cli.ps1`、`benchmark-ai-channel.ps1` 也是全 ASCII（中文用码点拼），别引入非 ASCII 字符。
- 公开数据目录为 `%LOCALAPPDATA%\ShouJi`；测试实例一律用 `--data-dir` 到 `artifacts\`，不要动真实用户数据。
- `NoteStore` 内存中正文统一 LF。显示到多行 TextBox 前用 `TextBoxUi.ToDisplayText`（转 CRLF），否则换行消失；保存回 Core 前 `NoteStore.NormalizeText` 会统一为 LF。滚动条由 `TextBoxUi.RefreshScrollBar` 按内容按需显示。
- 自绘控件（`PillButton` 等）在 `OnPaint` 开头必须清背景（`g.Clear(parentBackColor)`），否则 150% 下出现其他控件文字/黑块的残影。
- **不要**在 `FormClosing` 里 `e.Cancel=true` + `Hide()` 后指望再 `Show()`：实测会卡住不显示。主窗在 `WndProc` 中截 `WM_CLOSE` → `HideMainToTray`；速记窗的 `WM_CLOSE` 走真正关闭，下一次 `ShowCapture` 由 context 重新 new `QuickCaptureForm`（草稿在 `OnFormClosed` 前存好）。
- `QuickCaptureForm` 的 `Esc` / `×` 才是隐藏并保留同一个草稿框；`WM_CLOSE` 会重建实例、从 `draft.txt` 恢复。别把两种关闭混了。
- UI 冒烟的跨进程读 EDIT 必须 `SendMessage(WM_GETTEXT)`（`GetWindowText` 对别的进程 EDIT 返回空串）；改文本用 `EM_SETSEL`+`EM_REPLACESEL` 才会触发 WinForms `TextChanged`（`WM_SETTEXT` 不触发）。
- UI 冒烟里**不要打乱 4 个预设 ComboBox 的索引顺序**（冒烟 `CB_SETCURSEL 1` → 期待 `Ctrl+Shift+Space`）；自定义录制步骤依赖 `keybd_event` 真按键 + `GetForegroundWindow()==settings2` 断言，改动焦点/窗口可能让这个测试变 flaky。重启后不再用 Ctrl+P 的物理按键，只用 `PostMessage(WM_HOTKEY)`。
- AI 通道：写命令没有 `--confirm` 绝不能落盘；不要在文档里承诺删除/提醒/便签；不要用真实数据目录做测试。`test-cli.ps1` 在 `artifacts\cli-test-*`，`benchmark` 在 `artifacts\benchmark-ai-channel-*`。
- `NoteStore.LoadInitial` 的重试不要删：并发 `new NoteStore` 撞上 `File.Replace` 的瞬时 IOException 绝不能触发 `.bak` 恢复（否则旧备份覆盖新数据，冒烟曾因此失败）。
- 细节踩坑归档在 `procedures\`（文件名即索引）；`D:\dsh\im\procedures\_inbox.md` 也有少量。

## 网络 / 推送

- 2026-12-17 01:48 `git push` 成功，`origin/master` 已含 AI 通道 commit `8e648b3`。之前一次 `git fetch` 曾 `Recv failure: Connection was reset`，重试/再 push 即好，不是持续故障。自定义快捷键与并发修复在下一个 commit（见 `git log`）。
- 2026-12-17 13:56 `git push origin master`（`62ceffb..d24a8e0`）与 `git push origin v1.1.0` 成功；`gh release create v1.1.0` 成功（非 draft、非 prerelease，`2026-12-17T04:56:47Z` 发布），资产 SHA-256 回下载校验一致。
- `gh issue list -R madoka008/shouji --state all` 之前只有 #1（v1.0 spec, OPEN, ready-for-agent）。未开新 issue、未发评论；若要更新 issue 记得先看 `docs\agents\issue-tracker.md`。

## 本次实现地图（方便定位）

- `NoteStore`：JSON schema v1；`Add/Update/Delete/SetPinned/SetStickyPosition/SetArchived/SetReminder/MarkReminderNotified/GetDueReminders/Query/Count/Get`；原子保存 + `.bak` 恢复 + `.corrupt-` 隔离；`ReloadIfChanged` + 写前重载 + `LoadInitial` 瞬时 IO 重试。
- `HotkeySpec.cs`（Core）：`HotkeySpec`、`HotkeySpecs.Parse/Create/IsSupportedKey/KeyDisplayName`。
- `MarkdownExporter.Build`：按 CreatedAtUtc 升序；标题 + 元信息 + 正文。`SaveToFile` 用无 BOM UTF-8。
- `ShouJiApplicationContext`：单实例事件线程、热键、托盘、提醒 timer、外部重载 timer、Toast 管理、设置变更事务（自动启动/热键失败时回滚）、速记窗重建。
- `MainForm`：自绘标题栏、搜索、chips、OwnerDraw 列表、详情预览、操作按钮、导出 SaveFileDialog、快捷键处理。
- `QuickCaptureForm`：草稿（250ms debounce + 隐藏/关闭时强制存）、Enter 保存、Shift+Enter 换行、Esc/× 隐藏。
- `StickyManager` / `StickyNoteForm`：按 `IsPinned && !IsArchived` 同步窗户；记住位置（拖完 `WM_EXITSIZEMOVE` 存 Left/Top）；NOACTIVATE 不抢焦点。
- `ReminderDialog`、`NoteEditorDialog`、`SettingsForm`、`ToastForm`：模态弹窗与右下角非激活 toast。
- `HotkeyManager.cs`：`HotkeyOption`、`HotkeyOptions.All` 4 预设 + `Find`/`Resolve`/`TryFromKeys`/`Default`；`HotkeyManager.TryRegister/Unregister`。
- `tests\ShouJi.Tests`：29 个无框架单测（0-14 原有 15 + ReloadTests 9 + HotkeySpecTests 5）。注：ReloadTests 文件内是 8 个最初重载测试 + TransientLock 共 9。`tests\ShouJi.UiSmoke`：完整 UI 冒烟。`scripts\test-cli.ps1`：43 项 CLI 检查。

## 本次最后一轮结果（发布版最终构建）

- 29/29 core pass；43/43 CLI pass；UI_SMOKE_PASS（数据目录 `artifacts\ui-smoke\ui-data-20261217-135310`；15 张截图在 `artifacts\ui-smoke\ui-shots`）；无遗留 ShouJi 进程；真实 `%LOCALAPPDATA%\ShouJi` 未用于测试。
- 安装器隔离测试通过；已安装到 `%LOCALAPPDATA%\Programs\ShouJi` 并在桌面/开始菜单放好 `随手记.lnk`（未启动）。
- `artifacts\` 与校验数据已被 `.gitignore` 排除，不提交（发布资产 `artifacts\release\ShouJi-v1.1.0.zip` 已上传 GitHub Release v1.1.0，回下载 SHA-256 一致；发布提交 `d24a8e0`）。
