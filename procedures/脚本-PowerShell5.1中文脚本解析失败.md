# 脚本-PowerShell5.1中文脚本解析失败

> **触发**：Windows PowerShell 5.1 运行含中文的 `.ps1` 直接 ParserError「表达式或语句中包含意外的标记」/ 中文乱码。
> **验证**：`$PSVersionTable.PSVersion` 5.1；脚本从含中文改成纯 ASCII 后构建通过。

## 首选

构建/测试/安装 `.ps1` **只写 ASCII**（报错信息、注释也用英文）；中文留在 C# 源码（csc 加 `/codepage:65001`）或 Markdown 文档。

## 被挡时

如果必须中文：把 `.ps1` 存成 UTF-8 **with BOM**，别用无 BOM。

```powershell
$enc = New-Object System.Text.UTF8Encoding($true)
[IO.File]::WriteAllText($p, $text, $enc)
```

## 别再来

| 弯路 | 为什么不通 |
| --- | --- |
| 用编辑器保存 UTF-8 无 BOM 就以为没问题 | PS5.1 按 ANSI 读，中文字符串/语法全乱 |
| 往 .ps1 直接写中文提示 | 改动方便但编辑器/apply_patch 常丢 BOM，下次又炸 |

## 注意

- `apply_patch` 新写的文件一般无 BOM。
- 文件名可以是中文（NTFS 正常），坏的是脚本内容解析。

证据：2026-12-16 session session-2a5d4c15-5858-4e02-9828-20d5556df64a；`D:\项目\111\scripts\build.ps1` 首次解析失败后重写为 ASCII。
