# 随手记 · 关键决策

日期：2026-12-16。AD 表示架构决策，尽量写清「为什么」和「被放弃的方案」。

## AD-01：.NET Framework 4.8 + WinForms + 少量 Win32

本机只有 .NET Framework 4.8 的 `csc.exe`，没有 dotnet SDK/Node SDK；装 Electron 或 .NET 8 SDK 都要额外下载。用系统自带运行时直接编译，产物小、启动快、无需安装框架。代价是 C# 5 语法与手写绘制，但可控。

## AD-02：数据文件存 JSON，记录正文统一存 LF

数据是可读的 UTF-8 JSON；不引 SQLite/第三方序列化库（`JavaScriptSerializer` 来自随 .NET 发布的 `System.Web.Extensions.dll`，发布时随 exe 同目录复制）。日期一律存 UTC ISO-8601 字符串。正文内部存 `\n`，只在显示进 Win32 多行 TextBox 时通过 `TextBoxUi.ToDisplayText` 转 `\r\n`。

## AD-03：保存 = 临时文件 + `File.Replace(..., .bak)`

先写 `notes.json.tmp` 并 flush，再替换主文件；替换前的版本留在 `notes.json.bak`。若主文件读不了且有 `.bak`：把损坏主文件改名成 `notes.json.corrupt-时间`，再从 backup 恢复、重建主文件。若没有可用备份，抛 `NoteStoreException` 不动原文件。所有修改在内存里回滚快照，写盘失败不污染内存。

## AD-04：数据目录与单实例

默认 `%LOCALAPPDATA%\ShouJi`；`--data-dir` 可覆盖；`SHOUJI_DATA_DIR` 环境变量也可。每个 data-dir 的 SHA1 前 16 位作为 mutex / 命名事件后缀，所以不同数据目录可以并行跑测试实例，同一目录只有一个实例。第二实例普通启动 → 发 ShowMain 事件；`--capture` → ShowCapture 事件；`--background` → 不弹窗（自启动用）。

## AD-05：Win32 全局热键由隐藏 NativeWindow 接收

`RegisterHotKey` 的 `WM_HOTKEY` 到 `MessageWindow`（caption `ShouJiMessageWindow`），再调用 UI 线程的 `ShowCapture`。跨进程唤醒用事件（Named Event）+ 后台监听线程 + `PostMessage` 回 UI 线程。默认 `Ctrl+Alt+N`；设置里有 4 个预设。注册失败不会阻止应用运行，会在 footer 与日志给出线索。

## AD-06：主窗口关闭行为与速记窗关闭行为不同

- 主窗口：在 `WndProc` 里先于 WinForms 的 `FormClosing` 截住 `WM_CLOSE`，直接 `HideMainToTray()`，窗口不进入关闭状态，后续 `Show()` 稳定。
- 速记窗：`Esc` / 右上 `×` 调 `HideCapture()`，草稿保留；`Alt+F4` / `WM_CLOSE` 允许真正关闭，`OnFormClosed` 前保存草稿，下一次 `ShowCapture` 发现 `CaptureWindow` 已释放则新建实例并自动载入草稿。
- 这是实测踩坑后的选择：在 `FormClosing` 里 `e.Cancel = true; Hide()` 之后再次 `Show()` 会卡住不显示（见 `procedures/` 卡）。不要「优化」回那个写法。

## AD-07：视觉与自绘

无系统边框窗口；DWM 11 圆角；背景 `#F7F4EE`，表面白，强调色 `#D9663D`；字体 Microsoft YaHei UI（按点大小随 150% DPI 缩放）。按钮用自绘 `PillButton`，选中记录用 ListBox OwnerDraw，空状态用 `EmptyStateControl`。`AllPaintingInWmPaint` 的自绘控件必须自己清背景，否则高 DPI 下出现别的控件文字/黑块残影。

## AD-08：导出 Markdown 的语义

导出当前视图和当前搜索结果（所见即所得），而不是强制全部记录。按记录创建时间升序（旧→新）；每条给出创建时间标题、可选的置顶/归档/提醒/更新于提示，然后原样输出正文（不转义用户 Markdown）。生成摘要包含导出时间、条数、范围（含搜索词）。

## AD-09：提醒语义

一次提醒；存 UTC 的 `remindAtUtc` 与 `reminderNotified`；归档记录不提醒；每 10 秒检查一次；启动后立刻检查一次（所以关闭期间到期的会在重开后补弹）。通知用自绘 `ToastForm`（TopMost + 无激活 + 20 秒自动关），点击打开对应记录。显示后立即标记 notified（即使通知窗口被别的窗口盖住也不会无限重复）。

## AD-10：测试方式

无 SDK 环境下不引测试框架：`tests\ShouJi.Tests` 自己输出 PASS/FAIL 和退出码。UI 冒烟由于 `cua.getApp` 在本环境超时，改用独立 C# 控制台 + Win32：`EnumWindows` 找窗口、`SendMessage/PostMessage` 做 `EM_REPLACESEL`/`BM_CLICK`/`WM_HOTKEY`/`WM_CLOSE`、`CopyFromScreen`（先 `SetProcessDPIAware`）真实截图，并通过 `NoteStore` 核对数据。跨进程读取 EDIT 控件不得用 `GetWindowText`（返回空），要 `SendMessage(WM_GETTEXT)`。

## AD-11：构建脚本与编码

Windows PowerShell 5.1 会把无 BOM 的 UTF-8 `.ps1` 当 ANSI，中文脚本会 ParserError。所有 `.ps1` 保持纯 ASCII，中文只出现在 C#（csc 统一 `/codepage:65001`）与 Markdown 文档。`dist` 必须带 `ShouJi.exe.config`（PerMonitorV2 DPI 配置）及 `System.Web.Extensions.dll`（Core 的 JSON 序列化依赖），否则会出现缩放异常或运行时找不到程序集。

## AD-12：AI 通道用独立 CLI，读写同一份 notes.json

微信 ClawBot 同一会话里的 AI 要能查/改随手记，又不想把整个文件塞进上下文。方案：新增 `shouji-cli.exe`（C# 5，.NET 4.8，引用 `ShouJi.Core.dll`），不引入 MCP server、HTTP 服务或第二份镜像数据。命令：`search` / `get` / `add` / `edit` / `archive` / `restore`。所有写命令默认只预览，必须再次带 `--confirm` 才落盘（用户明确确认协议）；首批写范围只有新建、改正文、归档/恢复（不做删除、提醒、贴便签）。

- CLI 每次启动都读文件最新内容；search 只打印短 id + 120 字摘要，`get` 才给全文，降低上下文文本量（200 条合成笔记：搜索+取一条 -98.8%，编辑预览+确认 -99.1%；见 [BENCHMARK.md](BENCHMARK.md)）。**墙钟耗时没有 100×**：每条命令含 .NET 进程启动约 85–194ms，进程内整份解析只要约 5ms——收益在上下文体积，不在机器时间。
- App 与 CLI 并存的同步：`NoteStore` 记录文件长度与修改时间戳，`ReloadIfChanged()` 由 500ms 的 WinForms 定时器调用，检测到外部改动就重载并触发原有 `Changed` → 主窗/便签自动刷新；`Mutate` 写前也先重载，避免旧内存覆盖 CLI 写入。若外部文件损坏，重载抛错并保留内存旧记录；定时器错误日志按消息去重。不做跨进程事务；个人单用户，最后写入者胜。
- 放弃的方案：MCP server / 常驻 HTTP 服务（新依赖、端口、生命周期）；把 notes.json 转成 Markdown 镜像（两份真相）；删除接口（风险高，不在用户批准的第一批）；让 AI 直接读整份 JSON（上下文太大）。
- 测试：`tests\ShouJi.Tests\ReloadTests.cs` 9 项；`scripts\test-cli.ps1` 43 项端到端；UI 冒烟外部 CLI 写入 → 主窗刷新。

## AD-13：自定义快捷键：纯解析放 Core + 设置里录制

用户反馈 4 个预设不合手（例：Ctrl+P）。在保留 4 个预设的前提下，允许录制一个「至少一个 Ctrl/Alt/Shift/Win 修饰键 + 一个普通键」的组合。

- **解析/格式化**放 `ShouJi.Core.HotkeySpec.cs`（无 WinForms 依赖，核心测试可直接覆盖）：规范名 `Ctrl+Shift+P`（固定顺序 Ctrl→Alt→Shift→Win）；显示 `Ctrl + Shift + P`（Space 显示「空格」，沿用旧预设显示）。支持字母、数字、F1–F24、空格及常见导航键；拒绝无修饰键/无普通键/两个普通键/未知键。
- **存储**继续用 `AppSettings.HotkeyPreset` 的字符串（自定义就是 `Ctrl+P` 这类规范名），不加新字段。上下文里所有读取 `HotkeyPreset` 的位置改为 `HotkeyOptions.Resolve` = 先 `Find` 预设，再 `HotkeySpecs.Parse`。解析失败仍回退默认 `Ctrl+Alt+N` 并写回（旧行为）。
- **录制 UI**：`SettingsForm` 新增只读 `TextBox` + 「录制快捷键」按钮；点击后由 `Form.ProcessCmdKey` 捕获按键，修饰键单独按忽略，Esc 取消，`HotkeyOptions.TryFromKeys(Keys keyData)` 转选项并给中文错误。成功则显示 `Ctrl + P` 并把预设 ComboBox 置 `SelectedIndex=-1`；用户再选预设会清掉自定义。设置窗加高 492→492×460；4 个预设在 ComboBox 的顺序不变（UI 冒烟按索引选预设）。
- **注册与回滚**：复用 `ShouJiApplicationContext.TryUpdateSettings` 原有事务：注册失败恢复旧热键、旧开机启动与旧设置值，`SettingsForm` 弹错并保持打开。Win 组合只在解析层支持，录制不提供（WinForms 按键数据没有 Win 修饰键，Windows 壳层会先接管 Win 组合；不支持低级钩子是刻意的，避免额外复杂度）。
- **测试**：核心解析 5 项；UI 冒烟用 `keybd_event` 合成真实键盘按 Ctrl+P 录制并保存（断言前台窗口），再在主窗按 Ctrl+P 验证真的呼出速记窗，重启后日志验证 `Ctrl + P` 仍被注册。
- **附带修复**：UI 冒烟暴露出并发 `new NoteStore` 撞上 `File.Replace` 瞬时 IOException 时会被误判为「损坏」并用 `.bak` 覆盖主文件。`LoadInitial` 已加短暂重试（4×30ms）与「主文件暂时不存在且 .bak 存在也稍等再确认」；新增 `TransientLockDoesNotTriggerBackupRecovery` 测试。详见 STATE。
