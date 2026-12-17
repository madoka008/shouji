# 随手记 v1.1.0 · 验收记录

发布版最终复核：2026-12-17 13:54（Asia/Tokyo）。机器：Windows 10.0.26300，主屏 2560×1600 @150%，显示工作区足够 1440×960 物理像素的主窗体。

## v1.1.0 发布版最终构建复核（2026-12-17 13:54 JST）

- **构建/版本**：`scripts\ui-smoke.ps1` 内置构建最终 `dist\`；`ShouJi.exe` FileVersion/ProductVersion = `1.1.0.0`。`scripts\build.ps1`（13:52）同样成功。最终 `dist\` 5 文件 SHA-256：
  - `ShouJi.exe`：`59B193F17DE54EBAF75889FCC4A058B1CB56966DC9C82D56E7415AEFD1FC90F7`
  - `ShouJi.Core.dll`：`81DFF877D0350E8CE623F669E3B340BE2D4071B2A295BB2896454E0CCE495A13`
  - `shouji-cli.exe`：`174B227B32B5D22C2D465C87597ACF6377A90EA09908076188113E889FBCF94C`
  - `ShouJi.exe.config`：`15ECA9575213A40688837E0AEB20CBB02F7469248AE185DA93124590AD9D9946`
  - `System.Web.Extensions.dll`：`5F53B1DCB10DDDF11D0B0CE826334BBDBAB971F12B789ED4AB3947103AA648D2`
- **核心 + CLI**：`scripts\test.ps1`（13:54:03 启动，使用最终 `dist\`）→ `RESULT passed=29 failed=0`；`CLI_TEST passed=43 failed=0`（隔离目录 `artifacts\cli-test-20261217-135405-21672`）。
- **UI 冒烟**：`scripts\ui-smoke.ps1` → `UI_SMOKE_PASS`，退出码 0；隔离数据目录 `artifacts\ui-smoke\ui-data-20261217-135310`；15 张截图在 `artifacts\ui-smoke\ui-shots`。`app.log` 核验：`已录制自定义快捷键：Ctrl + P`、`设置已更新：快捷键=Ctrl + P`、`检测到外部更新，已重新载入记录。`（两次）、重启后 `全局快捷键已注册：Ctrl + P`。
- **安装器修复验证**：`scripts\install.ps1 -TargetDir artifacts\install-test-v1.1 -NoShortcut -NoLaunch` → 5 个文件（补上 `shouji-cli.exe`）复制齐全且 SHA-256 与 `dist\` 一致。
- **桌面快捷方式（实际安装）**：`scripts\install.ps1 -NoLaunch` → `%LOCALAPPDATA%\Programs\ShouJi`（5 个文件 + `.shouji-install`，`ShouJi.exe` 1.1.0.0）；创建并校验 `%USERPROFILE%\Desktop\随手记.lnk` 与开始菜单 `%APPDATA%\Microsoft\Windows\Start Menu\Programs\随手记.lnk`：`TargetPath`=`%LOCALAPPDATA%\Programs\ShouJi\ShouJi.exe`、`WorkingDirectory`=安装目录、`IconLocation`=`%LOCALAPPDATA%\Programs\ShouJi\ShouJi.exe,0`、`Description`=`ShouJi - a local quick-note inbox`。安装时无 ShouJi 进程；未启动安装版（不触碰真实数据目录）。
- **GitHub Release**：发布提交 `d24a8e0`（`release: v1.1.0`），`master` 与 tag `v1.1.0` 均指向该提交；tag `v1.1.0` 已发布（2026-12-17T04:56:47Z，非 draft、非 prerelease），正文与 `docs\RELEASE_v1.1.0.md` 逐字一致，资产 `ShouJi-v1.1.0.zip`（561,602 bytes，SHA-256 `99D70780A902C2BE03AA7EB264B17174B9F8B00F9199BB1E8121797A8B7C4C7F`）已从 Release 重新下载校验，哈希一致且 zip 内 5 个运行文件齐全。发布前远端 `master` 为 `62ceffb`（功能代码已上传但版本号仍 1.0.0.0，无 CHANGELOG / 更新说明 / Release / tag）；本次发布补齐版本号、文档、安装器修复与二进制。

以下为功能开发阶段的完整验收记录（2026-12-17 02:03，同一源码）：

## 自动验证（2026-12-17 02:03 同一构建）

| 项目 | 命令 | 结果 |
| --- | --- | --- |
| 构建 | `scripts\build.ps1` | 通过，生成 `dist\ShouJi.exe`、`ShouJi.Core.dll`、`ShouJi.exe.config`、`System.Web.Extensions.dll`、`shouji-cli.exe` |
| 核心测试 | `scripts\test.ps1` | **29/29 PASS**（`RESULT passed=29 failed=0`）：原 15 + 外部重载 9（含瞬时锁重试）+ 快捷键解析 5 |
| CLI 端到端 | `scripts\test-cli.ps1`（`test.ps1` 末尾自动调用） | **CLI_TEST passed=43 failed=0**；隔离数据目录 `artifacts\cli-test-*` |
| UI 冒烟 | `scripts\ui-smoke.ps1` | **UI_SMOKE_PASS**，退出码 0；数据目录 `artifacts\ui-smoke\ui-data-20261217-020337`；截图在 `artifacts\ui-smoke\ui-shots` → 归档 `docs\screenshots`（15 张） |
| AI 通道测速 | `scripts\benchmark-ai-channel.ps1` | 200 条合成笔记：读路径 98,387→1,168 字符（-98.8%，84×），编辑预览+确认 98,387→874 字符（-99.1%，113×）；详见 [BENCHMARK.md](BENCHMARK.md) |

## 核心测试覆盖（29 项）

原 15 项：新增/持久化、空内容拒绝、编辑与时间戳、中文与英文大小写搜索、置顶排序、归档/恢复/自动取消置顶、提醒到点/清除/已通知、删除持久化、备份恢复（主文件损坏/主文件缺失）、无备份损坏抛错、Markdown 导出内容与排序、设置读写/损坏默认值、成功才触发 Changed、长文本与 Unicode 往返。

外部重载 9 项（`tests\ShouJi.Tests\ReloadTests.cs`）：

1. `ReloadSeesExternalAdd`：另一个 store 新建 → `ReloadIfChanged()` 返回 true 且 Changed 只触发一次；再次重载 false。
2. `ReloadSeesExternalEditAndArchive`：外部改正文、归档、恢复都被重载看到。
3. `ReloadDetectsSameLengthEdit`：长度相同、mtime 变的外部编辑也能检测（显式拨后 mtime 避免时钟粒度）。
4. `MutateReloadsBeforeWriting`：界面 store 旧内存写入前先重载，不覆盖 CLI 新增；两边内容都在。
5. `ReloadAfterInitialEmptyFile`：构造时无 notes.json，CLI 首次创建后有第一条。
6. `CorruptExternalFileKeepsMemory`：外部文件损坏 → 重载抛错、不触发 Changed、内存旧记录保留。
7. `FailedMutateAfterReloadStillNotifies`：先重载外部状态后修改失败（不存在 id）仍发 Changed，让界面能看到新状态。
8. `ReloadIgnoresMissingFile`：主文件被删不算外部改动，内存记录保留。
9. `TransientLockDoesNotTriggerBackupRecovery`：另线程独占锁住 notes.json 80ms 期间 `new NoteStore` 重试成功、`LoadedFromBackup=false`、不生成 `.corrupt-` 文件（回归：并发读撞上 `File.Replace` 不能触发旧备份恢复）。

快捷键解析 5 项（`tests\ShouJi.Tests\HotkeySpecTests.cs`）：

- `ParseCtrlP`：`Ctrl+P` → Name `Ctrl+P` / Display `Ctrl + P` / 修饰符与 vk。
- `ParseAcceptsCaseAndOrder`：`shift+CTRL+p` 规范成 `Ctrl+Shift+P`；四修饰键 + F12；F12 vk=0x7B。
- `ParseSpaceKeepsDisplay`：`Ctrl+Shift+Space` → Display `Ctrl + Shift + 空格`（沿用预设显示），中文「空格」也接受。
- `ParseRejectsInvalidCombinations`：无修饰键 / 无普通键 / 两个普通键 / 未知键 / 空 token / F25 都为 null；`Shift+1`、`Alt+Tab` 接受。
- `CreateFromRecordedKeys`：`Create(ctrl=true,...vk=0x50)` → `Ctrl+P` 并可 roundtrip；修饰键作主键（0x12）、Escape、F25 不支持；F1–F24 支持。

## CLI 端到端检查覆盖（43 项，`scripts\test-cli.ps1`，纯 ASCII 脚本）

- 空数据目录 `search` 不创建文件；`matches: 0`。
- `add` 预览有 `PREVIEW add` 且不写盘；`--confirm` 落盘 1 条、`ADDED <8位短id>` 与 UTF-8 中文正文正确（脚本用码点拼中文保持 ASCII）。
- 第二条 add；`--stdin` 多行 → 保存为 LF 两行；`search 'line two'` 命中并显示短 id；`--limit 2` 报总数与截断提示；`--view archived` 为空。
- `get <短id>` 输出完整 id 与全文。
- `edit` 预览不写盘；`--confirm` 改写正文。
- `archive` 预览不写盘；`--confirm` 置 `isArchived=true`，默认 search 不再出现，`--view archived` 出现；`restore --confirm` 恢复并回默认视图。
- `get zzzz`、未知命令退出码均为 64。

## UI 冒烟实际走通的链路

数据目录 `artifacts\ui-smoke\ui-data-20261217-020337`（每次运行新建）。

1. 启动主窗口为空白收件箱，截图 `01-main-empty.png`；`app.log` 显示「全局快捷键已注册」。
2. 向隐藏消息窗口投递 `WM_HOTKEY` 显示速记窗，截图 `02-quick-capture-empty.png`。
3. 向速记 TextBox 输入两行文字，投递 `Enter` 键消息 → 保存并收起；核验 `notes.json` 文本按 LF 存了换行；主窗右栏正确显示两行。
4. 点「贴到桌面」→ 生成桌面便签 `随手记便签`，主窗按钮变为「收回便签」，核验 `isPinned`，截图便签。
5. 第二实例 `--capture` 唤醒现有进程 → 输入草稿 → 等待草稿落盘 → `WM_CLOSE` 真正关闭速记窗 → 再投 `WM_HOTKEY` → **新速记窗恢复出 11 字草稿** → 清空后草稿文件被删除 → 点 `×` 隐藏。
6. 主窗点「编辑」→ 预填、改成三行、点「保存」→ 数据更新且桌面便签文字同步更新；截图编辑弹窗。
7. 点「提醒」→ 保存默认（约一小时后）→ `remindAtUtc` 落盘、主窗显示「改提醒」；截图。
8. 设置里当前快捷键 = `Ctrl + Alt + N`，选第 2 个预设并保存 → `settings.json` 出现 `Ctrl+Shift+Space`，日志出现「设置已更新」；截图 `09-settings.png`（738×690）。
9. **新增**：再开设置 → 点「录制快捷键」→ 用 `keybd_event` 真按 Ctrl+P（先 `SetForegroundWindow(settings)` 并断言 `GetForegroundWindow()==settings`）→ `CustomHotkeyBox` 显示 `Ctrl + P`（截图 `09b-settings-custom-hotkey.png`）→ 保存 → `settings.json` 含 `"hotkeyPreset":"Ctrl+P"`；日志有「已录制自定义快捷键：Ctrl + P」「设置已更新：快捷键=Ctrl + P」。
10. **新增**：主窗置前后用 `keybd_event` 真按 Ctrl+P → 快捷窗 `随手记 · 记一笔` 出现 → 点 × 隐藏。**这验证了注册成功的全局热键能由真实键盘输入触发**（不只是投递 WM_HOTKEY 消息）。
11. 点「归档」→ `isArchived=true`、`isPinned=false`，桌面便签消失，chip 变「归档 1」→ 切「归档」显示可「恢复」→ 恢复后回「全部 1」。
12. 搜索「不存在关键词xyz」→「找到 0 条」；搜「牛奶」→「找到 1 条」；清空恢复「共 1 条记录」；截图。
13. **新增 11b**：App 打开期间启动真实 `shouji-cli.exe --data-dir <隔离目录> add --confirm -- 外部写入测试` → 退出码 0；主窗 5 秒内出现「全部 2」；`app.log` 出现「检测到外部更新，已重新载入记录。」；截图 `11b-main-external-reload.png`；用 `NoteStore` 删掉外部记录 → 主窗回到「全部 1」。
14. 主窗收到 `WM_CLOSE` → 隐藏到托盘；普通第二实例启动 → 主窗重新可见。
15. 点「导出 Markdown」→ 真实弹出原生「导出 Markdown」保存对话框，截图后取消。
16. 向隐藏消息窗口投 `WM_CLOSE` → 进程正常退出（退出码 0）。
17. 用核心库把提醒改成过去时间后重启：启动即弹出「随手记通知」toast（截图）；断言重启后日志有「全局快捷键已注册：Ctrl + P」（自定义热键重启后仍生效）；`reminderNotified=true`；再优雅退出。

补充：`install.ps1`/`uninstall.ps1` 上轮已在 `artifacts\install-test` 验证：复制文件、创建桌面和开始菜单「随手记.lnk」、卸载时移除快捷方式和程序目录；默认数据未删。当时未重跑安装脚本、未验证 `shouji-cli.exe` 随装；该缺口已在 v1.1.0 发布收尾中补齐验证（见文首）。

### 本轮中途发现并修复的并发读回归

在加入真实 Ctrl+P 步骤后的第一次冒烟在「restore persisted」超时。数据目录出现 `notes.json.corrupt-20261217-015900`，内容其实是合法的 `isArchived:false` 那一版；主文件被改回旧的 archived 版。根因：冒烟的 `LoadNote()` 用 `new NoteStore` 每 40ms 轮询，撞上 App 写盘的 `File.Replace` 瞬时 IO 异常，旧 `LoadInitial` 把任何读失败都当「损坏」→ 隔离主文件、用 `.bak` 恢复并覆盖。

已修（`NoteStore.LoadInitial`）：IOException/UnauthorizedAccessException 先重试 4×30ms 再判断损坏；主文件暂时不存在且有 .bak 时稍等再确认；quarantine 前重新 `File.Exists(FilePath)`。新增 `TransientLockDoesNotTriggerBackupRecovery` 核心测试；修后同一轮（02:03）29/29 + 43/43 + UI_SMOKE_PASS。仍存在正常损坏（格式错误）走备份恢复的原有测试（BackupRecovery / BackupRecoveryMissingMain）通过。

## 未自动化覆盖 / 使用前可人工确认

- **导出保存对话框的“保存”路径**：UI 冒烟只打开并取消了真实保存对话框；`MarkdownExporter` 的生成/写文件由核心测试覆盖。可以在主窗人工导出一次确认文件名/目录。
- **删除确认**：删除按钮接入标准 MessageBox 二次确认（默认按钮「否」）；核心库的删除/持久化有单测。本轮 UI 冒烟没有点击删除确认框（避免破坏提醒测试用的唯一记录）。
- **开机自动启动开关**：设置界面包含复选框，代码写入 `HKCU\...\Run` 的 `ShouJiNote`，卸载脚本会清掉该值；为避免改动测试机启动项，本轮自动化没有实际切换它。建议首次勾选后重启一次验证。
- **多显示器 / 动态 DPI**：在 150% 单屏下完整通过。跨屏拖动、不同缩放显示器间的动态迁移未在自动化中覆盖。
- **清理测试进程**：`ui-smoke.ps1` 会强制结束所有 `ShouJi` 实例，请不要开着有未保存内容的速记窗运行它。
- **AI 通道并发边界**：核心测试模拟了「另一 NoteStore 写入 → 本 store 重载/写前重载」，但没有跑真实的两进程毫秒级写竞争；个人单用户，最后写入者胜。真实 `%LOCALAPPDATA%\ShouJi` 未用于本轮任何测试。
- **Win 修饰键录制**：`HotkeySpecs.Parse` 支持 `Win+...`，但 WinForms 录制拿不到 Win 键（Windows 壳层先接管），设置界面只录制 Ctrl/Alt/Shift 组合；如需要可手改 `settings.json` 的 `hotkeyPreset`（未在 UI 冒烟覆盖）。
- **自定义热键冲突**：注册失败回滚逻辑沿用原有 `TryUpdateSettings`（未改动），本轮没有专门测「目标组合已被别的全局热键占用」这一分支（需要另一个程序占住组合）；代码走 `TryRegister` 失败 → 恢复旧热键/开机启动/设置并弹 MessageBox。录制的错误提示分支（无修饰键等）也未在 UI 冒烟覆盖（纯解析由核心测试覆盖）。
- **物理键盘**：UI 冒烟用 `keybd_event` 合成真实键盘输入（系统级、需要窗口在前台并断言了 `GetForegroundWindow`），不是人手按键；普通使用前仍建议手按一次 Ctrl+P（或改回预设）。

## 人工快速体验（建议 3 分钟）

1. 运行 `dist\ShouJi.exe`，按默认全局热键 → 输入 → `Enter`。
2. 主窗搜索「牛奶」或自己写的关键词；双击编辑；试一次贴到桌面 / 收回。
3. 设一个 1 分钟后的提醒，退出主窗（不是「退出」），等 toast。
4. 设置里换一次快捷键（记得改回或使用新的）；试一次导出 Markdown。
5. 设置里点「录制快捷键」→ 按 Ctrl+P → 保存 → 在主窗按 Ctrl+P 应该呼出速记窗；不喜欢可再选回预设。
6. 右键托盘退出后，到 `%LOCALAPPDATA%\ShouJi` 看 `notes.json` 和 `notes.json.bak`。
7. 另开终端：`dist\shouji-cli.exe search 牛奶` → 复制短 id → `dist\shouji-cli.exe get <短id>`；打开着 App 时试试 `add "测试"`（无 `--confirm` 只预览）→ `add --confirm "测试"`，看主窗是否自动多一条（测完在界面删除或用隔离数据目录）。
