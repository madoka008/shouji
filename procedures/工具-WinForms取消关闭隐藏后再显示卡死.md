# 工具-WinForms取消关闭隐藏后再显示卡死

> **触发**：窗口收到 WM_CLOSE（Alt+F4/托盘类程序）时在 FormClosing 里 `e.Cancel=true` 并 Hide，下一次从热键/托盘/事件调 `Show()` 不出现，UI 线程像卡死。
> **验证**：日志在 Show 之前停了；改成下面做法后 UI 冒烟「WM_CLOSE → 隐藏 → 第二实例唤醒 → 可见」通过。

## 首选

**主窗**：在 `WndProc` 最前截住 WM_CLOSE，根本不进 FormClosing：

```csharp
protected override void WndProc(ref Message m)
{
    if (m.Msg == 0x0010 && !_app.IsExiting) // WM_CLOSE
    { _app.HideMainToTray(); return; }
    base.WndProc(ref m);
}
```

**速记窗/其它可重建的窗口**：允许 WM_CLOSE 真正关闭。`OnFormClosed` 开头保存草稿；context 监听 `FormClosed` 把引用置 null；`ShowCapture` 时 `CaptureWindow == null || CaptureWindow.IsDisposed` 就 `new QuickCaptureForm(this)`（构造函数自动 LoadDraft）。Esc/× 仍走原来的 Hide。

## 被挡时

- 无法重建的窗口就回到 `WndProc` 截 WM_CLOSE 隐藏，不要用 FormClosing 取消 + Hide。
- 临时只能 `Stop-Process` 后重启应用。

## 别再来

| 弯路 | 为什么不通 |
| --- | --- |
| FormClosing 里 `e.Cancel=true` 后同步 Hide，或 BeginInvoke Hide | 之后 Show() 卡住，BeginInvoke 一样中 |
| 加 Opacity=0→Show→Opacity=1 规避 | 无关；隐藏方式已经留下状态 |
| 认为所有 Hide 后 Show 都不行 | 正常 Hide（按钮/Esc）后 Show 正常；只中 cancel-close 路径 |

## 注意

- 只看日志里 Show 前后的日志定位；卡死时可看最后一条日志。
- WinForms 普通托盘范式在这里不适用，以实测 UI 冒烟为准。

证据：2026-12-16 会话 session-2a5d4c15-5858-4e02-9828-20d5556df64a；`D:\项目\111\docs\STATE.md` 关键不变量。
