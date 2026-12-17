# 随手记 · Windows 速记收件箱

想到什么，先记下来。一个只存在这台电脑上的轻量速记工具：全局快捷键呼出、本地保存、搜索、贴到桌面、提醒和导出 Markdown。

![随手记主界面](docs/screenshots/main-note.png)

**v1.1 · Windows 10/11 · .NET Framework 4.8 · 无需登录、无需联网** · [更新日志](CHANGELOG.md) · [v1.1.0 发布说明](docs/RELEASE_v1.1.0.md)

## 为什么是它

这不是为了做题做的示例应用。它给每天使用 Windows 的人跑一个小闭环：

> 任意程序里想到一句话 → `Ctrl + Alt + N` → 打字 → `Enter` → 收起，继续手上的事。  
> 之后在主窗口搜索、编辑、归档，或者把它贴在桌面角上、设个提醒、导出成 Markdown 交给下一次对话。

## 马上使用

1. 双击 `dist\ShouJi.exe`，主窗口出现即可开始。默认全局快捷键是 **Ctrl + Alt + N**。
2. 想让桌面和开始菜单都有入口：双击根目录的 `install.cmd`（或在 PowerShell 运行 `scripts\install.ps1`）。它会把程序复制到 `%LOCALAPPDATA%\Programs\ShouJi` 并创建快捷方式；不会自动启用开机启动。
3. 要开机启动，在「设置」里勾选「开机自动启动」后保存。它把当前 exe 的启动命令写到 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 的 `ShouJiNote` 值。
4. 主窗口的最小化 / 关闭按钮只是**隐藏到系统托盘**。要彻底退出：右键托盘图标 →「退出」。

> 直接运行 `dist` 里的 exe 已经可以用。安装只是复制文件 + 建快捷方式，不写额外服务。

## 功能一览

- **速记窗口**：全局快捷键呼出；`Enter` 保存，`Shift + Enter` 换行，`Esc` 收起。
- **草稿自动保留**：输入停顿约 250ms 就写入草稿文件；收起或关闭后再次打开会自动恢复，清空或保存成功后删除。
- **主窗口**：搜索框即时过滤；「全部 / 已贴桌面 / 归档」三个视图；左侧记录列表，右侧只读预览。
- **编辑**：双击列表项、按 `Enter` 或点「编辑」进入编辑弹窗；`Ctrl + S` 保存，`Esc` 取消；有内容改动时才更新修改时间。
- **贴到桌面**：点「贴到桌面」生成一张置顶便签，记住位置；可拖动、双击打开主窗、右键编辑/查看/收回。便签文字随记录编辑同步；归档会自动收回便签。
- **提醒**：设置日期时间（含「1 小时后」「明天 09:00」两个快捷选择）。到点在屏幕右下角弹出一条不抢焦点的小通知；点击通知打开对应记录。只提醒一次；错过时间的提醒在下次打开程序时会补弹。
- **归档**：从「全部」列表收起，可在「归档」视图查看、恢复；归档不会被删除。
- **删除**：操作前有二次确认（默认按钮是「否」）；不可恢复，平时建议用归档。
- **导出 Markdown**：导出当前视图 / 当前搜索结果；按创建时间从旧到新排列，包含导出时间、范围、置顶/提醒/归档/更新时间标记。默认存到「文档」目录。
- **AI 通道**：`dist\shouji-cli.exe` 让同一个会话里的 AI 直接查、看、新建、改正文、归档/恢复同一份 `notes.json`；所有写入先预览，用户确认后加 `--confirm` 才落盘；App 开着时 500ms 内自动刷新。命令与协议见 [docs/AI-CHANNEL.md](docs/AI-CHANNEL.md)。
- **设置**：四个快捷键预设，也可点「录制快捷键」按下自定义组合（如 `Ctrl + P`；至少含 Ctrl / Alt / Shift 之一）；开机自动启动开关、打开数据文件夹。
- **数据安全**：记录只存本地；保存先写临时文件再替换，上一版留在 `notes.json.bak`；主文件损坏时自动从备份恢复并把损坏文件另存为 `notes.json.corrupt-...`。

## 按键速查

| 位置 | 按键 | 作用 |
| --- | --- | --- |
| 任意程序 | `Ctrl + Alt + N` | 默认全局呼出速记窗（可在设置改） |
| 速记窗 | `Enter` | 保存当前文字 |
| 速记窗 | `Shift + Enter` | 换行 |
| 速记窗 | `Esc` | 收起，保留草稿 |
| 主窗口 | `Ctrl + F` | 聚焦搜索并全选 |
| 主窗口 | `Ctrl + N` | 速记（同全局快捷键） |
| 主窗口 | `Ctrl + E` | 导出 Markdown |
| 主窗口列表 | `Enter` / 双击 | 编辑选中的记录 |
| 编辑弹窗 | `Ctrl + S` / `Esc` | 保存 / 取消（有修改会确认放弃） |

快捷键预设：`Ctrl+Alt+N`、`Ctrl+Shift+Space`、`Ctrl+Alt+Space`、`Alt+Shift+N`。也可以在设置里点「录制快捷键」，按一个自定义组合（例如 `Ctrl + P`）；须含 Ctrl / Alt / Shift 之一 + 一个普通键（字母、数字、F1–F24、空格等），Esc 取消录制。  
如果默认快捷键被别的程序占用，注册失败会在主窗口底部给出提示，可进设置换一个（保存失败会回滚，不会丢原来的快捷键）。程序日志在数据目录的 `app.log`。

## 数据放在哪里

默认在 `%LOCALAPPDATA%\ShouJi`：

| 文件 | 内容 |
| --- | --- |
| `notes.json` | 全部记录（JSON，UTF-8） |
| `notes.json.bak` | 上一次保存前的版本 |
| `notes.json.corrupt-...` | 主文件损坏时隔离保留的原文件 |
| `settings.json` | 快捷键、托盘提示开关、上次导出目录 |
| `draft.txt` | 速记窗里还没保存的草稿 |
| `app.log` | 启动、快捷键、设置和错误日志（约 1MB 截断） |

完全本地，没有账号、云同步或网络请求。`notes.json` 可直接读，也可以复制整个数据目录做手动备份。

## 安装与卸载

```powershell
# 构建产物已放在 dist\；也可以重新构建
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1

# 可选：安装（复制到本地程序目录 + 桌面/开始菜单快捷方式）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\install.ps1

# 可选：卸载程序。默认保留笔记数据
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\uninstall.ps1

# 连笔记数据一起删（默认数据目录）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\uninstall.ps1 -RemoveData
```

安装/卸载脚本都有 `-TargetDir` 参数，测试时可指向独立目录；`-NoShortcut`/`-NoLaunch` 可分别跳过快捷方式和安装后自动启动。卸载前请先从托盘退出随手记。

## 开发

环境：Windows 10/11，自带 .NET Framework 4.8（`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）。**不需要 .NET SDK、Node 或第三方包**。界面用 WinForms + 少量 Win32 P/Invoke；图标生成脚本 `scripts/make_icon.py` 才需要 Python + Pillow，生成结果已提交在 `assets\app.ico`。

```powershell
cd D:\项目\111

# 1. 构建 dist\ 下的 5 个发布文件（含 shouji-cli.exe）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1

# 2. 29 个核心库测试（存储、搜索、排序、提醒、备份恢复、导出、设置、外部重载、快捷键解析）+ 43 项 CLI 端到端检查
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1

# 3. 端到端 UI 冒烟（会先结束正在运行的随手记！）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\ui-smoke.ps1
```

`scripts\ui-smoke.ps1` 会结束任何正在运行的 `ShouJi`，用隔离的测试数据目录启动应用，用 Win32 消息模拟用户编辑、点击、快捷键消息和窗口关闭，并把截图写到 `artifacts\ui-smoke\ui-shots`。**在有未保存内容的随手记实例时不要运行它。**

源码结构：

| 路径 | 内容 |
| --- | --- |
| `src\ShouJi.Core\` | 纯存储/模型层：笔记、JSON 持久化、备份恢复、搜索、Markdown 导出、设置 |
| `src\ShouJi.App\` | WinForms 界面与 Windows 集成：主窗、速记窗、编辑/提醒/设置弹窗、桌面便签、托盘、全局热键 |
| `src\ShouJi.Cli\` | AI 通道命令行：查、看、新建、改正文、归档/恢复（写前必须预览，`--confirm` 才落盘） |
| `tests\ShouJi.Tests\` | 无依赖的 C# 测试运行器（29 项，含外部重载一致性、快捷键解析） |
| `tests\ShouJi.UiSmoke\` | 端到端 UI 冒烟（模拟 Win32 消息 + 实际屏幕截图） |
| `scripts\` | 构建、测试、UI 冒烟、CLI 测试、AI 通道测速、安装卸载、截图工具 |
| `docs\` | 产品说明、验收记录、决策、交接状态、AI 通道指南、测速记录、截图 |
| `dist\` | 可直接运行的发布文件：`ShouJi.exe`、`ShouJi.Core.dll`、`ShouJi.exe.config`、`System.Web.Extensions.dll`、`shouji-cli.exe` |

开发入口和交接请先读 [docs/STATE.md](docs/STATE.md)，设计取舍见 [docs/DECISIONS.md](docs/DECISIONS.md)，验收见 [docs/ACCEPTANCE.md](docs/ACCEPTANCE.md)，需求与边界见 [docs/PRODUCT.md](docs/PRODUCT.md)。

## 已知边界

- 纯本地、单用户；没有账号/云同步/多端。数据没有加密。
- 提醒只在随手记运行期间触发；程序完全退出后不会响。重新打开会补弹未提醒的到期项。
- 归档和删除都不可恢复；`.bak` 只保留上一版，不是完整版本历史。
- v1.0 的提醒是一次性的，没有重复提醒/稍后再响选项。
- AI 通道（`shouji-cli.exe`）首批只做查、看、新建、改正文、归档/恢复；不做删除、提醒、贴到桌面。App 与 CLI 同时写是「最后写入者胜」（个人单用户，不要并行写）；细节见 [docs/AI-CHANNEL.md](docs/AI-CHANNEL.md)。
- 默认 150% DPI 的主屏上做过完整 UI 冒烟；多显示器、不同缩放比例切换后建议再人工检查一次。
- 详见验收文档里的「未自动化覆盖」清单。
