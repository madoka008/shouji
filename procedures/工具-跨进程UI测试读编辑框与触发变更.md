# 工具-跨进程UI测试读编辑框与触发变更

> **触发**：UI 冒烟里 `GetWindowText(hwndEdit)` 永远空串（但截图里明明有字）；用 `WM_SETTEXT` 填字后 `TextChanged`/草稿计时器不触发。
> **验证**：改 `SendMessage(WM_GETTEXT)` 后读到 11 字中文；改 `EM_SETSEL + EM_REPLACESEL` 后草稿文件写出。

## 首选

**读**（跨进程 EDIT）：
```csharp
int len = (int)SendMessage(h, 0x000E, IntPtr.Zero, IntPtr.Zero); // WM_GETTEXTLENGTH
var sb = new StringBuilder(len + 2);
SendMessageW(h, 0x000D, new IntPtr(sb.Capacity), sb); // WM_GETTEXT
```
**写/模拟用户编辑**：
```csharp
SendMessage(h, 0x00B1, IntPtr.Zero, new IntPtr(-1)); // EM_SETSEL 全选
SendMessageW(h, 0x00C2, new IntPtr(1), text);        // EM_REPLACESEL
```

## 被挡时

- 按钮文字/顶层标题用 `GetWindowText` 可读；只有 EDIT 需要 WM_GETTEXT。
- 想省事可以在同进程测试里调 `TextBox.Text`；跨进程必须发消息。

## 别再来

| 弯路 | 为什么不通 |
| --- | --- |
| `GetWindowText` 读 Edit 空串就认为文本没恢复 | 其实界面已恢复；是跨进程规则 |
| `WM_SETTEXT` 填了字就断言 TextChanged / 草稿计时 | 它直接改原生文本，不产生 WinForms 用户编辑通知 |

## 注意

- 这是 UI 测试代码的坑，不是产品代码问题。
- `WM_GETTEXT` 用 StringBuilder 重载的 P/Invoke。

证据：2026-12-16 session session-2a5d4c15-5858-4e02-9828-20d5556df64a；`D:\项目\111\tests\ShouJi.UiSmoke\Program.cs`。
