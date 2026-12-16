# 随手记 v1.0 + AI 通道 · 验收记录

最后验证：2026-12-17（Asia/Tokyo）。机器：Windows 10.0.26300，主屏 2560×1600 @150%，显示工作区足够 1440×960 物理像素的主窗体。

## 自动验证（2026-12-17 01:39 同一构建）

| 项目 | 命令 | 结果 |
| --- | --- | --- |
| 构建 | `scripts\build.ps1` | 通过，生成 `dist\ShouJi.exe`、`ShouJi.Core.dll`、`ShouJi.exe.config`、`System.Web.Extensions.dll`、`shouji-cli.exe` |
| 核心测试 | `scripts\test.ps1` | **23/23 PASS**（`RESULT passed=23 failed=0`）；新增 8 项外部重载一致性 |
| CLI 端到端 | `scripts\test-cli.ps1`（`test.ps1` 末尾自动调用） | **CLI_TEST passed=43 failed=0**；隔离数据目录 `artifacts\cli-test-20261217-013901-22764` |
| UI 冒烟 | `scripts\ui-smoke.ps1` | **UI_SMOKE_PASS**，退出码 0；数据目录 `artifacts\ui-smoke\ui-data-20261217-013914`；截图在 `artifacts\ui-smoke\ui-shots`，最近一次归档到 `docs\screenshots` |
| AI 通道测速 | `scripts\benchmark-ai-channel.ps1` | 200 条合成笔记：读路径 98,387→1,168 字符（-98.8%，84×），编辑预览+确认 98,387→874 字符（-99.1%，113×）；详见 [BENCHMARK.md](BENCHMARK.md) |

## 核心测试覆盖（23 项）

原 15 项：新增/持久化、空内容拒绝、编辑与时间戳、中文与英文大小写搜索、置顶排序、归档/恢复/自动取消置顶、提醒到点/清除/已通知、删除持久化、备份恢复（主文件损坏/主文件缺失）、无备份损坏抛错、Markdown 导出内容与排序、设置读写/损坏默认值、成功才触发 Changed、长文本与 Unicode 往返。

新增 8 项（`tests\ShouJi.Tests\ReloadTests.cs`）：

1. `ReloadSeesExternalAdd`：另一个 store 新建 → `ReloadIfChanged()` 返回 true 且 Changed 只触发一次；再次重载 false。
2. `ReloadSeesExternalEditAndArchive`：外部改正文、归档、恢复都被重载看到。
3. `ReloadDetectsSameLengthEdit`：长度相同、mtime 变的外部编辑也能检测（显式拨后 mtime 避免时钟粒度）。
4. `MutateReloadsBeforeWriting`：界面 store 旧内存写入前先重载，不覆盖 CLI 新增；两边内容都在。
5. `ReloadAfterInitialEmptyFile`：构造时无 notes.json，CLI 首次创建后有第一条。
6. `CorruptExternalFileKeepsMemory`：外部文件损坏 → 重载抛错、不触发 Changed、内存旧记录保留。
7. `FailedMutateAfterReloadStillNotifies`：先重载外部状态后修改失败（不存在 id）仍发 Changed，让界面能看到新状态。
8. `ReloadIgnoresMissingFile`：主文件被删不算外部改动，内存记录保留。

## CLI 端到端检查覆盖（43 项，`scripts\test-cli.ps1`，纯 ASCII 脚本）

- 空数据目录 `search` 不创建文件；`matches: 0`。
- `add` 预览有 `PREVIEW add` 且不写盘；`--confirm` 落盘 1 条、`ADDED <8位短id>` 与 UTF-8 中文正文正确（脚本用码点拼中文保持 ASCII）。
- 第二条 add；`--stdin` 多行 → 保存为 LF 两行；`search 'line two'` 命中并显示短 id；`--limit 2` 报总数与截断提示；`--view archived` 为空。
- `get <短id>` 输出完整 id 与全文。
- `edit` 预览不写盘；`--confirm` 改写正文。
- `archive` 预览不写盘；`--confirm` 置 `isArchived=true`，默认 search 不再出现，`--view archived` 出现；`restore --confirm` 恢复并回默认视图。
- `get zzzz`、未知命令退出码均为 64。

## UI 冒烟实际走通的链路

数据目录示例：`artifacts\ui-smoke\ui-data-20261217-013914`（每次运行新建）。

1. 启动主窗口为空白收件箱，截图 `01-main-empty.png`；`app.log` 显示「全局快捷键已注册」。
2. 向隐藏消息窗口投递 `WM_HOTKEY` 显示速记窗，截图 `02-quick-capture-empty.png`。
3. 向速记 TextBox 输入两行文字，投递 `Enter` 键消息 → 保存并收起；核验 `notes.json` 文本按 LF 存了换行；主窗右栏正确显示两行。
4. 点「贴到桌面」→ 生成桌面便签 `随手记便签`，主窗按钮变为「收回便签」，核验 `isPinned`，截图便签。
5. 第二实例 `--capture` 唤醒现有进程（不新开主窗）→ 输入草稿 → 等待草稿落盘 → 用 `WM_CLOSE` 真正关闭速记窗 → 再投 `WM_HOTKEY` → **新速记窗恢复出 11 字草稿**（草稿文件与显示文本核对）→ 清空后草稿文件被删除 → 点 `×` 隐藏。
6. 主窗点「编辑」→ 预填、改成三行、点「保存」→ 数据更新且桌面便签文字同步更新；截图编辑弹窗。
7. 点「提醒」→ 不改默认（约一小时后）点「保存提醒」→ `remindAtUtc` 落盘、主窗显示「提醒 …」「改提醒」；截图。
8. 设置里当前快捷键 = `Ctrl + Alt + N`，在组合框选第 2 项并保存 → `settings.json` 出现 `Ctrl+Shift+Space`，日志出现「设置已更新」；设置窗截图。
9. 点「归档」→ `isArchived=true`、`isPinned=false`，桌面便签消失，chip 变「归档 1」→ 切「归档」显示便签禁用贴桌面/改提醒、可「恢复」→ 恢复后回「全部 1」。
10. 搜索「不存在关键词xyz」→「找到 0 条」；搜「牛奶」→「找到 1 条」；清空恢复「共 1 条记录」；截图。
11. **新增 11b**：App 打开期间启动真实 `shouji-cli.exe --data-dir <隔离目录> add --confirm -- 外部写入测试` → 退出码 0；主窗 5 秒内出现「全部 2」；`app.log` 出现「检测到外部更新，已重新载入记录。」；截图 `11b-main-external-reload.png`；用 `NoteStore` 删掉外部记录 → 主窗回到「全部 1」。
12. 主窗收到 `WM_CLOSE` → 隐藏到托盘；普通第二实例启动 → 主窗重新可见。验证了不是“关掉再 Show 卡死”的状态。
13. 点「导出 Markdown」→ 真实弹出原生「导出 Markdown」保存对话框（1280×800、默认文件名 `随手记-20261216-2002.md`、文档目录），截图后取消。
14. 向隐藏消息窗口投 `WM_CLOSE` → 进程正常退出（退出码 0）。
15. 用核心库把提醒改成过去时间后重启：启动即弹出「随手记通知」toast（截图），`reminderNotified=true`；再优雅退出。

补充：`install.ps1`/`uninstall.ps1` 上轮已在 `artifacts\install-test` 验证：复制文件、创建桌面和开始菜单「随手记.lnk」、卸载时移除快捷方式和程序目录；默认数据未删。测试后没有留下快捷方式或安装目录。（本轮安装脚本未重新验证复制清单是否包含新 `shouji-cli.exe` —— 安装脚本按目录复制 `dist\*`，见 `scripts\install.ps1`。）

## 未自动化覆盖 / 使用前可人工确认

- **全局热键的实际物理按键**：`RegisterHotKey` 返回成功并写日志，且 `WM_HOTKEY` 消息进入正确处理链路；但 CI 式冒烟没有用实体键盘按组合键（CUA 的 `systemInput` 在此会话为 false）。建议第一次使用时手按一次 `Ctrl + Alt + N`。
- **导出保存对话框的“保存”路径**：UI 冒烟只打开并取消了真实保存对话框；`MarkdownExporter` 的生成/写文件由核心测试覆盖。可以在主窗人工导出一次确认文件名/目录。
- **删除确认**：删除按钮接入标准 MessageBox 二次确认（默认按钮「否」）；核心库的删除/持久化有单测。本轮 UI 冒烟没有点击删除确认框（避免破坏提醒测试用的唯一记录）。
- **开机自动启动开关**：设置界面包含复选框，代码写入 `HKCU\...\Run` 的 `ShouJiNote`，卸载脚本会清掉该值；为避免改动测试机启动项，本轮自动化没有实际切换它。建议首次勾选后重启一次验证。
- **多显示器 / 动态 DPI**：在 150% 单屏下完整通过。代码在创建时按 DPI 相应缩放和探测便签位置；跨屏拖动、不同缩放显示器间的动态迁移未在自动化中覆盖。
- **清理测试进程**：`ui-smoke.ps1` 会强制结束所有 `ShouJi` 实例，请不要开着有未保存内容的速记窗运行它。
- **AI 通道并发边界**：核心测试模拟了「另一 NoteStore 写入 → 本 store 重载/写前重载」，但没有跑真实的两进程毫秒级写竞争；个人单用户，最后写入者胜。真实 `%LOCALAPPDATA%\ShouJi` 未用于本轮任何测试。
- **CLI 输出在 Windows PowerShell 5.1 的编码**：`test-cli.ps1` 已设置 `[Console]::OutputEncoding`/`$OutputEncoding` 为 UTF-8 并在 PS 5.1 下 43/43 通过；交互式控制台的默认代码页可能显示中文输出为乱码但不影响写入。

## 人工快速体验（建议 3 分钟）

1. 运行 `dist\ShouJi.exe`，按默认全局热键 → 输入 → `Enter`。
2. 主窗搜索「牛奶」或自己写的关键词；双击编辑；试一次贴到桌面 / 收回。
3. 设一个 1 分钟后的提醒，退出主窗（不是「退出」），等 toast。
4. 设置里换一次快捷键（记得改回或使用新的）；试一次导出 Markdown。
5. 右键托盘退出后，到 `%LOCALAPPDATA%\ShouJi` 看 `notes.json` 和 `notes.json.bak`。
6. 另开一个终端：`dist\shouji-cli.exe search 牛奶` → 复制短 id → `dist\shouji-cli.exe get <短id>`；打开着 App 时试试 `add "测试"`（无 `--confirm` 只预览）→ `add --confirm "测试"`，看主窗是否自动多一条（测完在界面删除或用隔离数据目录）。
