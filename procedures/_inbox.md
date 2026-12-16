# 待整理（踩坑当下记一行：现象 + 一句话解法）

- 2026-12-16 .NET Framework 老 csc 编译中文源码/DateTimeStyles.RoundtripKind|AdjustToUniversal 报错 → 编译加 /codepage:65001；TryParse 用 RoundtripKind 后再 ToUniversalTime。
- 2026-12-16 cua.getApp 取随手记窗口时挂起超时（listApps 看得到，getApp 120s 无返回）→ UI 验证改用 Win32 EnumWindows/PostMessage + CopyFromScreen 截图（必须先 SetProcessDPIAware），未找到 CUA 侧解法。
