# 工具-WinForms高DPI自绘控件残影

> **触发**：WinForms 150% DPI 下自绘按钮/栏出现别的控件文字、黑块、橙色残影；控件位置和文字枚举都正确，截图像素却像串场。
> **验证**：OnPaint 开头按父容器 BackColor `Clear` 后重启，DPI-aware 进程拷贝真实屏幕像素，残影消失。

## 首选

设了 `ControlStyles.UserPaint | AllPaintingInWmPaint | SupportsTransparentBackColor` 的控件，在 `OnPaint(PaintEventArgs e)` 第一行：

```csharp
Color bg = Parent != null ? Parent.BackColor : Theme.Bg;
e.Graphics.Clear(bg.A == 255 ? bg : Theme.Bg);
```

再画自己的圆角填充和 `TextRenderer.DrawText`。RoundedPanel 也在 `OnPaint` 开头 `e.Graphics.Clear(BackColor);` 再 `base.OnPaint(e)`。

## 被挡时

- 自定义控件太多：统一放进基类/helper 的 OnPaint，不要一个个漏。
- 用的控件不支持 BackColor 不透明：取 `this.BackColor` 或 `Parent.BackColor`，别取 `Color.Transparent`。

## 别再来

| 弯路 | 为什么不通 |
| --- | --- |
| 以为要等重绘：调 RedrawWindow / 最小化再恢复 / 等更久 | 残影一直在；根因是自绘控件从没擦掉背景 |
| 设 BackColor=Transparent 靠 WinForms 自动清 | AllPaintingInWmPaint 下背景不会替你清，留旧像素 |
| 只用 `PrintWindow(h, hdc, 2)` 验证 WinForms | 高 DPI 下它本身会错位/重复文字；用 `SetProcessDPIAware` 后 `CopyFromScreen` 实屏截图确认 |

## 注意

- `AllPaintingInWmPaint=true` 意味着自己负责整块背景。
- 透明/alpha 的 backgroundColor 不能用于 Clear；取父容器实际 RGB 色。

证据：2026-12-16 会话 session-2a5d4c15-5858-4e02-9828-20d5556df64a；`D:\项目\111\src\ShouJi.App\UiControls.cs`；`docs\screenshots\main-note.png`。
