# 随手记 AI 通道（shouji-cli.exe）

让同一个会话里的 AI（例如微信 ClawBot 接入的 agent）直接读写随手记的数据：**唯一数据源仍是 `%LOCALAPPDATA%\ShouJi\notes.json`**，没有镜像库、没有索引文件、没有网络请求。CLI 每次启动都读最新文件；随手记 App 每 500ms 检查外部改动，CLI 写入后主窗、列表、便签会自动刷新。

> 用户明确同意的写范围只有：**新建、改正文、归档、恢复**。不做删除、提醒、贴到桌面。想删除请让用户在界面里操作。

## 给 AI 的硬规则

1. **写之前先预览**：`add` / `edit` / `archive` / `restore` 不带 `--confirm` 时只打印「将写入的结果」，不碰磁盘。把预览结果给用户看，等用户明确说“确认”（或等价许可）后，**用同样参数加 `--confirm` 再跑一次**才真正写入。
2. **不要直接改 `notes.json`**：不要用写文件、脚本、PowerShell `Set-Content` 去改数据；只通过 `shouji-cli.exe`。不要上传、贴出或提交笔记内容。
3. **真实数据目录**只有 `%LOCALAPPDATA%\ShouJi`。测试、实验、性能测量必须用 `--data-dir` 指到仓库的 `artifacts\` 下临时目录，不要删改真实数据目录。
4. 先 `search` 找到短 id，再 `get` 看全文；`edit` 是**整段替换正文**，不是补丁，请把新的完整正文交给它。
5. 如果预览后文件又被改过，重新预览；不要并行写同一份数据。

## 位置

- 可执行文件：`dist\shouji-cli.exe`（和 `ShouJi.Core.dll`、`System.Web.Extensions.dll` 放同一目录；随 `dist\` 整套分发）。
- 数据目录解析顺序：`--data-dir <目录>` / `--data-dir=<目录>`（可放在命令前或命令后） → 环境变量 `SHOUJI_DATA_DIR` → `%LOCALAPPDATA%\ShouJi`。
- 退出码：`0` 成功（包括预览）；`64` 用法错误（未知命令、找不到/不唯一的 id 前缀等）；`1` 读写数据出错。

## 命令一览

```text
shouji-cli.exe [--data-dir <目录>] <命令> ...

search [关键词...] [--view all|archived|pinned] [--limit N]
get <id前缀>
add [--confirm] [--stdin] [-- 正文...]
edit <id前缀> [--confirm] [--stdin] [-- 新正文...]
archive <id前缀> [--confirm]
restore <id前缀> [--confirm]
help
```

### search

- 不带关键词：按视图列出全部记录。关键词是**子串**搜索（不区分大小写，中文/英文都可），也可匹配创建时间的本地日期文本；多个词用空格分隔（整体作为一个查询）。
- 默认 `--view all` = **未归档**（和界面的「全部」一致）；`--view archived` 看归档；`--view pinned` 看置顶（便签）。
- 默认最多 10 条，`--limit N` 最高 200。输出第一行 `matches: N` 是匹配总数；超过显示数会提示 `(N more; ...)`。
- 每行以 **8 位短 id** 开头，后面是本地创建时间、`[archived]` / `[pinned]` 标记、把空白压成单行后的 120 字摘要。
- 空结果 `matches: 0`；不会创建数据文件。

### get

- 参数是 **至少 4 位的 id 前缀**（search 输出的 8 位前缀可直接用）。前缀要唯一，否则报错并列出候选让你多给几位。
- 同时查找未归档和已归档记录；输出完整 id、创建/更新时间、状态（active/archived、pinned、remind=…）和 `---` 之后的**完整正文**（保留换行）。

### add

```powershell
dist\shouji-cli.exe add "买牛奶"
dist\shouji-cli.exe add --confirm "买牛奶"
# 多行正文从 UTF-8 标准输入读：
Get-Content -Raw -Encoding UTF8 draft.txt | dist\shouji-cli.exe add --confirm --stdin
```

- 不带 `--confirm` 输出 `PREVIEW add — 未写入…` 和规范化后的正文，不写盘。
- 带 `--confirm` 新建一条，输出 `ADDED <8位短id> <本地时间>` 和全文。正文会规范化换行（CRLF→LF）、去掉尾部空白；空正文会被拒绝。

### edit

```powershell
dist\shouji-cli.exe edit 3f9a12bc "新的完整正文"        # 预览 OLD / NEW，不写盘
dist\shouji-cli.exe edit 3f9a12bc --confirm "新的完整正文"
```

- **整段替换**正文（不是补丁）。预览打印 `PREVIEW edit <id>`、`OLD:` 旧全文、`NEW:` 新全文，等用户确认。
- 多行同样用 `--stdin`。记录不存在或 id 有歧义会报错（退出码 64）。
- 写入会把 `updatedAtUtc` 更新为当前时间（与核心库 `Update` 一致；界面编辑弹窗在正文没改动时不会调用它）。

### archive / restore

```powershell
dist\shouji-cli.exe archive 3f9a12bc           # 预览 OLD/NEW status
dist\shouji-cli.exe archive 3f9a12bc --confirm # 真正归档
dist\shouji-cli.exe restore 3f9a12bc --confirm # 取消归档
```

- 归档会同时取消置顶（和界面一致）；归档记录离开「全部」列表，在 `search --view archived` 可见。
- 不改正文。

## 典型对话流程

1. 用户问「我那条买牛奶的记在哪？」→ `search 牛奶` → 取第一列短 id → `get <短id>` → 用自然语言回答。
2. 用户要新增 → `add "用户原话"` → 把预览发给用户 → 用户说确认 → `add --confirm "..."` → 报告 `ADDED …`。
3. 用户要改 → 先找到并 `get` 看原正文 → `edit <短id> "完整新正文"` → 把 OLD/NEW 给用户确认 → `edit <短id> --confirm "完整新正文"`。
4. 用户要整理 → `archive <短id>` 预览 → 确认 → `archive <短id> --confirm`。
5. 用户要找归档 → `search 关键词 --view archived`，或 `search --view archived` 列出；`restore` 同理先预览。

## 多行文本与编码

- CLI 输出是 UTF-8（无 BOM）。
- Windows PowerShell 5.1 往原生程序管道送文本前，设置 `$OutputEncoding = New-Object System.Text.UTF8Encoding($false)`；PowerShell 7 默认 UTF-8。也可以把正文写到临时 UTF-8 文件再 `Get-Content -Raw -Encoding UTF8 file | shouji-cli ... --stdin`。
- 正文内部统一存 LF；换行在界面上显示为多行。

## 与 App 并存

- App 未运行也可以用 CLI：数据就在文件里。
- App 运行时：`ShouJiApplicationContext` 的 500ms 定时器调用 `NoteStore.ReloadIfChanged()`，发现 `notes.json` 长度或修改时间变化就重载并触发 `Changed`，主窗、搜索视图、便签会跟着刷新；日志（数据目录 `app.log`）会出现「检测到外部更新，已重新载入记录。」。
- 反向：App 每次修改前会先做同样的检查再改（`NoteStore.Mutate`），不会用旧内存覆盖 CLI 刚写入的记录。
- 并发边界：个人单用户场景。不是数据库级事务；两个写者几乎同时改同一条时最后写入者胜。不要同时跑多个写命令。
- 数据安全沿用 NoteStore：临时文件 + `File.Replace` + `.bak`；外部文件损坏时定时器只记录错误、不丢弃内存里的记录（自动化覆盖见 `tests\ShouJi.Tests\ReloadTests.cs`）。

## 测试与测速

- `scripts\test-cli.ps1`：43 项 CLI 端到端检查（隔离数据目录）：预览不写盘、confirm 写入、stdin 多行、search/view/limit、get、edit、archive/restore、用法错误退出码。
- `tests\ShouJi.Tests\ReloadTests.cs`：9 项外部重载/写前重载/损坏保护/瞬时 IO 重试核心测试。
- `scripts\benchmark-ai-channel.ps1`：200 条合成笔记的上下文体积与耗时测量，结果见 [BENCHMARK.md](BENCHMARK.md)。
- UI 冒烟新增：App 打开时用 `shouji-cli.exe add --confirm` 写入，主窗 5 秒内出现「全部 2」并写日志；清理后回到「全部 1」。截图 `artifacts\ui-smoke\ui-shots\11b-main-external-reload.png`。
