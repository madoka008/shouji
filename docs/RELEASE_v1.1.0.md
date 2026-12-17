# 随手记 v1.1.0 · AI 通道与自定义快捷键

发布日期：2026-12-17 · Release：https://github.com/madoka008/shouji/releases/tag/v1.1.0

这是 v1.0 之后的第一版功能更新：让同一个会话里的 AI 能直接查、写你的随手记；也让快捷键不再只限于 4 个预设。仍然完全本地、无需登录、无需联网、.NET Framework 4.8、零第三方依赖。

## 本次更新

### 1. AI 读写通道（`shouji-cli.exe`）

- 新增命令行 `dist\shouji-cli.exe`，直接读写同一份 `%LOCALAPPDATA%\ShouJi\notes.json`（没有镜像、没有索引库、没有网络请求）。
- 命令：`search` / `get` / `add` / `edit` / `archive` / `restore` / `help`。
  - `search` 按关键词和视图找，输出 8 位短 id + 120 字摘要；`get <短id>` 看全文。
  - `add` 新建、`edit` 整段改正文、`archive` / `restore` 归档/恢复。
- **写前必须预览**：写命令不带 `--confirm` 只打印拟写入的结果，不碰磁盘；用户明确确认后再加 `--confirm` 才落盘。
- `--stdin` 支持多行正文；`--data-dir` 可指到隔离目录（不碰真实数据）。
- App 开着时，CLI 写入 500ms 内自动刷新主窗、列表和桌面便签；App 写盘前也会先重载外部改动，避免旧内存覆盖 CLI 写入。
- 详细协议：[docs/AI-CHANNEL.md](https://github.com/madoka008/shouji/blob/master/docs/AI-CHANNEL.md)
- 200 条合成笔记测速：搜索+取一条的上下文文本 98,387 → 1,168 字符（**-98.8%，84×**）；编辑预览+确认 874 字符（**-99.1%，113×**）。诚实说明：CLI 每条含进程启动约 85–194ms，墙钟耗时没有 100×，收益主要在上下文体积。详见 [docs/BENCHMARK.md](https://github.com/madoka008/shouji/blob/master/docs/BENCHMARK.md)。

### 2. 自定义快捷键录制

- 设置里新增「录制快捷键」：点一下后直接按下想要的组合键（例如 `Ctrl + P`），预览显示 `Ctrl + P`，点「保存设置」生效。
- 保留原有 4 个预设（`Ctrl+Alt+N`、`Ctrl+Shift+Space`、`Ctrl+Alt+Space`、`Alt+Shift+N`）。
- 规则：至少一个 Ctrl / Alt / Shift 修饰键 + 一个普通键（字母、数字、F1–F24、空格等）；Esc 取消；不合法会给出中文提示。
- 注册失败沿用原有回滚逻辑：不会丢原快捷键；重启后自定义设置继续生效。
- 注：Win 组合只在解析层支持，录制界面只录 Ctrl/Alt/Shift（Windows 壳层会先接管 Win 组合）。

### 3. 修复与加固

- **并发读取保护**：`NoteStore.LoadInitial` 遇到 `File.Replace` 期间的瞬时 IO 异常会先重试（4×30ms）再判断损坏，避免把合法主文件误隔离并用旧 `.bak` 覆盖；新增回归测试。
- **安装器补齐**：`scripts\install.ps1` 现在会复制 `shouji-cli.exe`（之前漏了，安装后 AI 通道会缺 CLI）。
- 新增/更新测试：核心 29 项（原 15 + 外部重载 9 + 快捷键解析 5）、CLI 端到端 43 项、UI 冒烟含真实 `keybd_event` 录制 Ctrl+P 并用 Ctrl+P 触发速记。

## 下载与升级

- 下载本 Release 的 `ShouJi-v1.1.0.zip`（561,602 bytes；SHA-256 `99D70780A902C2BE03AA7EB264B17174B9F8B00F9199BB1E8121797A8B7C4C7F`），解压后全部放在同一文件夹（5 个运行文件，含 `shouji-cli.exe` 和 `ShouJi.exe.config`），双击 `ShouJi.exe` 即用；或运行仓库根目录 `install.cmd` 安装到 `%LOCALAPPDATA%\Programs\ShouJi` 并创建桌面/开始菜单快捷方式。
- 已有 v1.0 安装：退出随手记（右键托盘 → 退出），再运行新版 `scripts\install.ps1` 覆盖安装；笔记和设置保留在 `%LOCALAPPDATA%\ShouJi`。
- 从源码构建：`powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1`，再按需运行 `scripts\install.ps1`。
- 卸载：`scripts\uninstall.ps1`（默认保留笔记数据，加 `-RemoveData` 才删）。

## 验证（2026-12-17 13:54，最终 1.1.0.0 构建）

- `ShouJi.exe` 文件/产品版本 `1.1.0.0`；发布 zip 含 5 个运行文件。
- `scripts\test.ps1` → 核心 `RESULT passed=29 failed=0`；`CLI_TEST passed=43 failed=0`
- `scripts\ui-smoke.ps1` → `UI_SMOKE_PASS`（含真实按键录制 `Ctrl+P` 并呼出速记窗、重启后仍注册、App 开着时 CLI 写入自动刷新）
- 安装器隔离验证 5 个文件与 `dist\` 哈希一致；实际安装后桌面/开始菜单快捷方式指向 `%LOCALAPPDATA%\Programs\ShouJi\ShouJi.exe`（未启动，未写用户数据）。
- 最新截图见 [docs/screenshots](https://github.com/madoka008/shouji/tree/master/docs/screenshots)，验收记录见 [docs/ACCEPTANCE.md](https://github.com/madoka008/shouji/blob/master/docs/ACCEPTANCE.md)。

## 已知边界

- AI 通道首批只做查、看、新建、改正文、归档/恢复；不做删除、提醒、贴便签。
- App 与 CLI 同时写是「最后写入者胜」（个人单用户，别并行写同一份）。
- 提醒仍只会在随手记运行期间触发；归档/删除不可撤销（删除在界面里操作，有二次确认）。
- 多显示器 / 动态 DPI 未做自动化覆盖；建议升级后手按一次新快捷键确认。
