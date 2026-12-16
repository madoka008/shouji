# 随手记 · 项目约定

给接手这个工作区的 agent：

- 先用中文回答用户。动手前读 [docs/STATE.md](docs/STATE.md)，它会指出当前状态、运行命令和不能改坏的约定；需要背景再看 [README.md](README.md) 与 [docs/DECISIONS.md](docs/DECISIONS.md)。
- 这是 `D:\项目\111` 的工作区根目录。用户真实数据在 `%LOCALAPPDATA%\ShouJi`，不要清理或拿来测试；自动化测试只能用 `--data-dir` 指向 `artifacts\` 的临时目录。
- 运行 `scripts\ui-smoke.ps1` 会强制结束所有 `ShouJi` 进程、把窗口置顶并截图；不要在用户正开着未保存速记时直接跑。
- 每次代码改动后按顺序跑：`scripts\build.ps1` → `scripts\test.ps1` → `scripts\ui-smoke.ps1`，并更新 [docs/ACCEPTANCE.md](docs/ACCEPTANCE.md) / [docs/STATE.md](docs/STATE.md)。
- `.ps1` 只能写 ASCII（Windows PowerShell 5.1 会把无 BOM UTF-8 当 ANSI）；C# 由旧 csc 编译，保持 C# 5 语法并用 `/codepage:65001`。
- 已踩过的坑和对应处理在 `procedures\`（文件名即索引），不要往指令文件里复制卡片全文。

## Agent skills

### Issue tracker

GitHub Issues in `madoka008/shouji`, managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Default labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context layout: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.
