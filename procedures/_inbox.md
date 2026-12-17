# 待整理（踩坑当下记一行：现象 + 一句话解法）

- 2026-12-16 .NET Framework 老 csc 编译中文源码/DateTimeStyles.RoundtripKind|AdjustToUniversal 报错 → 编译加 /codepage:65001；TryParse 用 RoundtripKind 后再 ToUniversalTime。
- 2026-12-16 cua.getApp 取随手记窗口时挂起超时（listApps 看得到，getApp 120s 无返回）→ UI 验证改用 Win32 EnumWindows/PostMessage + CopyFromScreen 截图（必须先 SetProcessDPIAware），未找到 CUA 侧解法。
- 2026-12-17 UI 冒烟 restore 超时、notes.json 出现 .corrupt-* 但内容合法且状态回退旧版 → 冒烟进程 new NoteStore 轮询撞上 App File.Replace 的瞬时 IOException，旧 LoadInitial 误判损坏并拿 .bak 覆盖；修成 LoadInitial 对 IO 重试 4x30ms + 主文件暂缺也稍等 + quarantine 前重新 File.Exists（见 docs/STATE.md）。
- 2026-12-17 自定义热键录制的 UI 冒烟：PostMessage WM_KEYDOWN 没有真实修饰键状态（WinForms 读 Control.ModifierKeys）→ 用 keybd_event 合成 Ctrl+P，发键前 SetForegroundWindow 并断言 GetForegroundWindow()==settings。
- 2026-12-17 PowerShell 5.1 调 `gh api ... --jq` 时表达式内的双引号被拆成额外位置参数，报 `accepts 1 arg(s), received N` → `--jq` 里只用单引号字面量，或去掉 `--jq` 把 JSON 管道给 `ConvertFrom-Json` 解析。
