# 更新日志

## v1.1.0 — 2026-12-17

v1.0 之后的第一版功能更新：AI 读写通道 + 自定义快捷键录制。仍然完全本地、零第三方依赖、.NET Framework 4.8。

### 新增：AI 读写通道（shouji-cli.exe）

- 同一会话里的 AI 可以通过 `dist\shouji-cli.exe` 直接读写 `%LOCALAPPDATA%\ShouJi\notes.json`：`search` / `get` / `add` / `edit` / `archive` / `restore`。
- 所有写命令先预览，确认后加 `--confirm` 才落盘；首批只包含新建、改正文、归档/恢复（不含删除、提醒、便签）。
- `search` 只回 8 位短 id + 120 字摘要，`get` 才给全文；`--stdin` 支持多行正文。
- 随手记 App 每 500ms 检查外部改动并自动刷新主窗、列表和便签；App 写盘前也会先重载外部改动，避免用旧内存覆盖 CLI 写入。
- 指导：[docs/AI-CHANNEL.md](docs/AI-CHANNEL.md)；200 条合成测速：[docs/BENCHMARK.md](docs/BENCHMARK.md)（上下文文本 -98.8% ~ -99.1%；CLI 单条 85–194ms 含进程启动，未达 100× 墙钟提速）。

### 新增：自定义快捷键

- 设置里新增「录制快捷键」：点一下，直接按组合键（例 `Ctrl + P`）即可保存；保留原有 4 个预设。
- 规则：至少一个 Ctrl / Alt / Shift 修饰键 + 一个普通键（字母、数字、F1–F24、空格等）；Esc 取消；非法组合有中文提示。
- 解析纯逻辑在 `src\ShouJi.Core\HotkeySpec.cs`；启动、设置显示、热键回退都能识别自定义串；注册失败沿用原有完整回滚。

### 修复与加固

- **并发读瞬时 IO**：`NoteStore.LoadInitial` 在遇到 `File.Replace` 期间的瞬时 IOException 时会先重试（4×30ms）再判断损坏；主文件暂时消失且 `.bak` 存在也会稍等确认；避免误把合法主文件隔离并用旧备份覆盖。新增回归测试。
- **安装器**：`scripts\install.ps1` 的复制清单补上 `shouji-cli.exe`（之前只有 4 个文件，安装后 AI 通道会缺 CLI）。
- 文档补齐；`docs\screenshots` 更新 15 张最新截图。

### 验证

- 最终 `1.1.0.0` 构建（2026-12-17 13:54 JST）：核心测试 29/29；CLI 端到端 43/43；UI 冒烟 UI_SMOKE_PASS（含外部 CLI 写入刷新、真实 `keybd_event` 录制 Ctrl+P 并用 Ctrl+P 触发速记、重启仍注册）。
- 安装器隔离验证 5 个文件（含 `shouji-cli.exe`）复制齐全；本机安装后桌面和开始菜单快捷方式指向 `1.1.0.0` 可执行文件。
- 详细：[docs/ACCEPTANCE.md](docs/ACCEPTANCE.md)；发布说明：[docs/RELEASE_v1.1.0.md](docs/RELEASE_v1.1.0.md)。

## v1.0.0 — 2026-12-16

- 首个版本：本地速记收件箱（全局快捷键、草稿、搜索、编辑、贴桌面便签、提醒、归档、导出 Markdown、设置、托盘、本地 JSON + 自动备份/损坏恢复）。
