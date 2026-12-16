# 工具-WinForms多行TextBox换行消失

> **触发**：字符串里有 `\n`，赋给 `TextBox.Text`（Multiline=true）后界面显示成一行或换行丢失；保存/比较逻辑看似正常。
> **验证**：显示前 `\n → \r\n`，截图里出现两行；重新读取 `TextBox.Text` 归一化后和存储文本相等。

## 首选

存储统一用 LF；显示前：

```csharp
string display = stored.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
textBox.Text = display;
```

（项目里封装为 `TextBoxUi.ToDisplayText`。）比较/保存前再归一化成 LF（`NoteStore.NormalizeText` / `NormalizeForCompare`）。

## 被挡时

- 直接给 TextBox 赋 LF 的文本会丢换行——不要绕，就用上面的显示转换。
- 回读 TextBox.Text 是 CRLF；与存储的 LF 做 `==` 永远 false，会让每次刷新重置光标。

## 别再来

| 弯路 | 为什么不通 |
| --- | --- |
| 在保存逻辑里查错 | 存储没丢；是 Win32 EDIT 控件要求 CRLF |

## 注意

- 这是「显示用 CRLF、存储用 LF」的边界；两边都要归一。

证据：2026-12-16 session session-2a5d4c15-5858-4e02-9828-20d5556df64a；`D:\项目\111\src\ShouJi.App\TextBoxUi.cs`。
