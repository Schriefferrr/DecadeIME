# 十年输入法 · DecadeIME

![十年输入法设置中心](WinImeNext/docs/images/settings-center.png)

[![Latest release](https://img.shields.io/github/v/release/Schriefferrr/DecadeIME?style=flat-square&label=Release)](https://github.com/Schriefferrr/DecadeIME/releases/latest)
[![License](https://img.shields.io/github/license/Schriefferrr/DecadeIME?style=flat-square)](LICENSE)

**十年输入法**是一套面向 Windows 的中文输入体验：以成熟稳定的
[Weasel / Rime](https://github.com/rime/weasel) 为输入内核，提供统一的 WPF
设置中心、可高度自定义的候选框、离线中英短译、剪切板记忆，以及可复现的
离线安装与卸载流程。

## 下载

[下载十年输入法 v63 离线安装包](https://github.com/Schriefferrr/DecadeIME/releases/download/v63/DecadeIME-v63-win-x64.zip)
（约 212.9 MB），完整解压后双击 `安装十年输入法.exe`。

## 特性

- 候选框外观：背景、边框、阴影、圆角、字体、字号、候选间距、首位高光与透明度
- 候选布局：固定横排、候选数量、翻页按键、候选注释与实时预览
- 输入方案：雾凇拼音、五笔、五笔拼音、五笔繁体与双拼方案统一管理
- 离线英文短译：常见单字、二字词、短语与专业词汇的简洁英语表达
- 英文上屏：`Ctrl+←/→` 选择候选，`Ctrl+↑` 直接上屏当前候选的英文短译
- 剪切板记忆：搜索、编辑、删除、导出以及自定义保存位置
- 完整生命周期：统一风格的安装/卸载界面、离线安装包与部署校验

## 项目结构

| 路径 | 作用 |
| --- | --- |
| [`WinImeNext/src/WinImeNext.Settings`](WinImeNext/src/WinImeNext.Settings) | .NET 8 WPF 设置中心、实时预览与维护窗口 |
| [`WinImeNext/src/WinImeNext.Settings.Core`](WinImeNext/src/WinImeNext.Settings.Core) | 样式模型、YAML 读写、方案与剪切板存储 |
| [`WinImeNext/src/WinImeNext.Translator`](WinImeNext/src/WinImeNext.Translator) | 完全离线的中英翻译后台 |
| [`WinImeNext/src/WinImeNext.Core`](WinImeNext/src/WinImeNext.Core) | 可测试的 TSF 状态与结构化日志 |
| [`WinImeNext/src/WinImeNext.Tsf`](WinImeNext/src/WinImeNext.Tsf) | 阶段 1 TSF 证据原型 |
| [`WinImeNext/scripts`](WinImeNext/scripts) | 发布、部署校验与离线词库生成 |
| [`WinImeNext/docs`](WinImeNext/docs) | 架构决策、测试计划与阶段报告 |
| [`WinImeNext/tests`](WinImeNext/tests) | 核心、设置与 UI 投影测试 |

## 构建与测试

需要 .NET 8 SDK：

```powershell
dotnet test .\WinImeNext\tests\WinImeNext.Core.Tests\WinImeNext.Core.Tests.csproj
dotnet test .\WinImeNext\tests\WinImeNext.Settings.Core.Tests\WinImeNext.Settings.Core.Tests.csproj
dotnet test .\WinImeNext\tests\WinImeNext.Settings.Tests\WinImeNext.Settings.Tests.csproj
dotnet build .\WinImeNext\WinImeNext.sln
dotnet run --project .\WinImeNext\src\WinImeNext.Settings\WinImeNext.Settings.csproj
```

完整产品说明见 [WinImeNext/README.md](WinImeNext/README.md)，部署与数据边界见
[WinImeNext/DEPLOYMENT.md](WinImeNext/DEPLOYMENT.md)，当前验证状态见
[WinImeNext/STATUS.md](WinImeNext/STATUS.md)。

## 许可证

本项目自研代码以 [MIT License](LICENSE) 发布。Weasel、librime、Rime 方案、
字体、CC-CEDICT 衍生短译表和离线翻译模型分别遵循其上游许可证，详见
[WinImeNext/THIRD-PARTY-NOTICES.md](WinImeNext/THIRD-PARTY-NOTICES.md)。

## Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate
by [SignPath Foundation](https://signpath.org/). See [CODE_SIGNING.md](CODE_SIGNING.md)
for the signing scope, team roles and release verification policy.
