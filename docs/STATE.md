# 随手记 · 交接状态

更新：2026-12-16 20:05（Asia/Tokyo）／作者：本次会话（lead）

## 当前状态（可直接使用）

v1.0.0 已完成、已构建、已通过自动测试。目标「做一个真正用得上、能长期用的 Windows 速记收件箱」已经达到；后续是可选的体验打磨。

最近验证（同一构建）：

- `scripts\test.ps1` → `RESULT passed=15 failed=0`
- `scripts\ui-smoke.ps1` → `UI_SMOKE_PASS`（最近运行 output 见 artifacts；数据目录 `artifacts\ui-smoke\ui-data-20261216-200458`）
- 安装/卸载脚本在 `artifacts\install-test` 验证通过并已清理（含桌面与开始菜单快捷方式的创建/移除）

产物：

- `dist\ShouJi.exe`（含图标、版本 1.0.0）
- `dist\ShouJi.Core.dll`
- `dist\ShouJi.exe.config`（PerMonitorV2 DPI 配置，不能省）
- `dist\System.Web.Extensions.dll`（Core 用 `JavaScriptSerializer`，需随 exe 同目录）

截图：`docs\screenshots\`（由 UI 冒烟真实屏幕抓取，其中 `failure-screen.png` 不存在于通过轮次）。

## 新会话从这里接

1. 读 [README.md](../README.md)（用户用法/按键/数据位置），本文件（状态/下一步），必要时 [DECISIONS.md](DECISIONS.md)、[ACCEPTANCE.md](ACCEPTANCE.md)。
2. 看 `git status` 与 `git log --oneline -5`。正常起步应为干净。
3. 修改代码前先读 `src\ShouJi.App\ShouJiApplicationContext.cs`（控制器/托盘/热键/设置/提醒）和 `MainForm.cs`；核心 API 在 `src\ShouJi.Core\NoteStore.cs`。
4. 改完按顺序跑：`scripts\build.ps1` → `scripts\test.ps1` → `scripts\ui-smoke.ps1`。UI 冒烟会**强制结束所有 ShouJi 进程**（包括真实实例），不要在用户正在用的时候跑。

常用命令（PowerShell）：

```powershell
cd D:\项目\111
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\ui-smoke.ps1
git status
```

## 关键不变量（改坏了会回到旧坑）

- C# 用系统 .NET Framework 4.8 的旧 csc（C# 5：不能用字符串插值、`?.`、元组、`nameof`）；编译必须保留 `/codepage:65001`。PowerShell 脚本保持 **纯 ASCII**（5.1 会误读无 BOM UTF-8 中文）。
- 公开数据目录为 `%LOCALAPPDATA%\ShouJi`；测试实例一律用 `--data-dir` 到 `artifacts\`，不要动真实用户数据。
- `NoteStore` 内存中正文统一 LF。显示到多行 TextBox 前用 `TextBoxUi.ToDisplayText`（转 CRLF），否则换行消失；保存回 Core 前 `NoteStore.NormalizeText` 会统一为 LF。滚动条由 `TextBoxUi.RefreshScrollBar` 按内容按需显示。
- 自绘控件（`PillButton` 等）在 `OnPaint` 开头必须清背景（`g.Clear(parentBackColor)`），否则 150% 下出现其他控件文字/黑块的残影。
- **不要**在 `FormClosing` 里 `e.Cancel=true` + `Hide()` 后指望再 `Show()`：实测会卡住不显示。主窗在 `WndProc` 中截 `WM_CLOSE` → `HideMainToTray`；速记窗的 `WM_CLOSE` 走真正关闭，下一次 `ShowCapture` 由 context 重新 new `QuickCaptureForm`（草稿在 `OnFormClosed` 前存好）。
- `QuickCaptureForm` 的 `Esc` / `×` 才是隐藏并保留同一个草稿框；`WM_CLOSE` 会重建实例、从 `draft.txt` 恢复。别把两种关闭混了。
- UI 冒烟的跨进程读 EDIT 必须 `SendMessage(WM_GETTEXT)`（`GetWindowText` 对别的进程 EDIT 返回空串）；改文本用 `EM_SETSEL`+`EM_REPLACESEL` 才会触发 WinForms `TextChanged`（`WM_SETTEXT` 不触发）。这是测试代码约束，不是产品代码。
- 细节踩坑已归档到 `procedures\`（文件名即索引）；下一步读 `procedures\INDEX.md` 即可。不要把卡内容复制进指令文件。

## 接下来可以做什么（按价值/风险排序）

1. **UI 冒烟补删除确认**：点「删除」→ 等标题「删除记录」的 MessageBox → 点「否」→ 验证记录还在；轮到「是」会破坏唯一测试记录，可新建第二条或放到最后。
2. **开机启动开关的自动化**：设置中 BM_CLICK CheckBox → 保存 → 检查/清理 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\ShouJiNote`，再设置里关闭还原。小心不要留下启动项。
3. **人工验证全局热键物理按键** 与 **导出对话框点击保存**（目前自动测试分别只验证消息链路/打开对话框）。
4. 多显示器/不同 DPI 下跑一次 UI 冒烟；默认便签落点检查主窗覆盖情况（当前默认在右下角，可能压到主窗边缘 40px）。
5. 用户反馈后再加：便签尺寸/配色、提醒重复/稍后、回收站/撤销删除、备份导入界面、导出选项（全部 vs 当前结果）。
6. 可选的打包：当前是 4 个文件在 `dist\`，安装脚本复制；没有签名/安装程序。

## 本次实现地图（方便定位）

- `NoteStore`：JSON schema v1；`Add/Update/Delete/SetPinned/SetStickyPosition/SetArchived/SetReminder/MarkReminderNotified/GetDueReminders/Query/Count/Get`；原子保存 + `.bak` 恢复 + `.corrupt-` 隔离。
- `MarkdownExporter.Build`：按 CreatedAtUtc 升序；标题 + 元信息 + 正文。`SaveToFile` 用无 BOM UTF-8。
- `ShouJiApplicationContext`：单实例事件线程、热键、托盘、提醒 timer、Toast 管理、设置变更事务（自动启动/热键失败时回滚）、速记窗重建。
- `MainForm`：自绘标题栏、搜索、chips、OwnerDraw 列表、详情预览、操作按钮、导出 SaveFileDialog、快捷键处理。
- `QuickCaptureForm`：草稿（250ms debounce + 隐藏/关闭时强制存）、Enter 保存、Shift+Enter 换行、Esc/× 隐藏。
- `StickyManager` / `StickyNoteForm`：按 `IsPinned && !IsArchived` 同步窗户；记住位置（拖完 `WM_EXITSIZEMOVE` 存 Left/Top）；NOACTIVATE 不抢焦点。
- `ReminderDialog`、`NoteEditorDialog`、`SettingsForm`、`ToastForm`：模态弹窗与右下角非激活 toast。
- `tests\ShouJi.Tests`：15 个无框架单测；`tests\ShouJi.UiSmoke`：完整 UI 冒烟（截图 + 断言）。

## 本次最后一轮结果

- 15/15 core pass；UI_SMOKE_PASS；安装卸载 temp 目录通过；无遗留 ShouJi 进程。
- 生产源码已加入 `procedures\` 的踩坑卡和更新了 inbox；构建产物保留。
- 注意：`artifacts\` 与其中的 test 数据已被 `.gitignore` 排除，历史失败截图不提交；`docs\screenshots` 是最近成功轮次的手工归档。
