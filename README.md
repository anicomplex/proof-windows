# 交稿 Proof

正式提交前的文档检查与辅助修复。Windows 桌面软件，WPF（.NET 10）实现，编译后是单个 exe，不需要安装运行环境或其他软件。

支持 Word（docx、docm、dotx）、Excel（xlsx、xlsm、csv）、PowerPoint（pptx、pptm）和 PDF。旧格式 doc、xls、ppt 以及 WPS 的 wps、et、dps 需要本机装有 Office 或 WPS，由它们转换后再检查。

## 现状

| 部分 | 状态 |
| --- | --- |
| `Core/` 文档读取、检查规则、修复、模板提取、报告、AI 接口、本机记录 | 完成，命令行测试通过 |
| `Layout/` 分页排版预览、PDF 写出 | 完成 |
| `UI/` 全部页面与对话框 | 完成，在 Wine 9 中逐页操作并核对过截图 |
| 打包单个 exe | 完成，约 73 MB |

还没有验证过的部分：

- 真实 Windows 10 / 11 上的运行效果。目前只在 Wine 中测试过，窗口阴影、最大化边距、多显示器缩放、系统通知和从资源管理器拖入文件需要在真机上看一遍
- 用 Office 或 WPS 转换旧格式。代码已写好，测试环境里没有这两种软件
- 真实的语言模型。在线与本机两条通道都用模拟服务测过收发内容和引文核对，没有测过真实模型的判断质量

## 已知限制

- 预览是软件自己排的版，与 Word 的分页可能差一两页；以 Word 中的显示为准
- PDF 只检查不修复，不核对表格合计；扫描件需要先识别文字
- 图片里的文字、签字与盖章不检查，会列在“未检查项目”中
- exe 没有代码签名，首次运行时 Windows 可能提示“已保护你的电脑”

## 编译

需要 .NET 10 SDK。在 Windows 或 Linux 上都可以编译：

```
dotnet publish Proof.csproj -c Release -o publish
```

产物是 `publish/交稿Proof.exe`。

## 测试

```
dotnet run --project Tests/Core
```

检查引擎测试可以在 Windows 和 Linux 上运行。`Tests/Layout/` 把排版结果输出为图片，需要 Windows 或 Wine。界面脚本测试的入口在 `UI/TestHook.cs`，只有编译时定义 `TESTHOOK` 才会包含，正式版本里没有。

## 目录

- `Core/` 引擎，`Layout/` 排版，`UI/` 界面
- `Assets/samples/` 内置示例文档，人名、单位、项目与金额均为虚构；`locked.docx` 的演示密码是 `2026`
- `Tools/` 生成示例文档、图标的脚本
- `prototype/` 早期的网页交互原型，界面与文案的参照

本机记录保存在 `%LocalAppData%\交稿 Proof`，只有文件名、位置、问题数量和处理状态，不含文档正文。删除 exe 和这个文件夹即可完全移除。

## 原则

- 默认保留原始文件，不会在未确认时覆盖原稿
- 金额、身份、日期、学术事实只提示核对，不自动修改
- 在线 AI 默认关闭，每次上传前显示将要发送的文字
- 辅助判断都附原文，并标注“待人工确认”
