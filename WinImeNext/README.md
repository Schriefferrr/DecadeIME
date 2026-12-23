# 十年输入法 · DecadeIME

![设置中心预览](docs/images/settings-center.png)

**十年输入法**是一套面向 Windows 的中文输入体验实验：以成熟稳定的
[Weasel / Rime](https://github.com/rime/weasel) 作为输入内核，在其上提供
统一的 WPF 设置中心、可高度自定义的候选框、离线中英短译、剪切板记忆，
以及可复现的离线安装与卸载流程。

项目目标不是再手写一套输入引擎，而是把中文输入、英文表达和个性化外观
放在同一个安静、清晰、可掌控的桌面体验里。

## 特性

- **候选框外观**：背景、边框、阴影、圆角、字体、字号、候选间距、首位高光、
  普通候选颜色与透明度均可调节，设置实时写入并自动部署。
- **候选布局**：固定横排；候选数量、翻页按键、候选注释开关与实时预览。
- **输入方案**：直接读取并管理本机 Weasel 方案，按部署顺序展示雾凇拼音、
  五笔、五笔拼音、五笔繁体与双拼方案。
- **离线英文短译**：为常见单字、二字词、短语和专业词提供简洁的英语表达；
  优先使用内置短译词库，缺失时可由本地离线模型补全，不调用网络 API。
- **英文上屏**：`Ctrl+←/→` 选择候选，`Ctrl+↑` 将当前候选的英文短译直接上屏，
  不切换中英文模式。
- **剪切板记忆**：保存复制的文本，支持搜索、编辑、删除、导出和自定义保存位置。
- **设置中心**：Windows 11 风格、圆角控件、固定分组导航、实时预览；
  标题栏与导航图标全部使用程序内置矢量图形，不依赖系统可选字体。
- **完整生命周期**：统一风格的安装/卸载界面、离线安装包、部署校验和用户数据
  边界说明。

## 快速开始

发布包由 `scripts\publish.ps1` 生成，包含：

- `十年输入法.exe`：设置中心与候选外观配置器；
- `安装十年输入法.exe`：图形化安装入口；
- `卸载十年输入法.exe`：图形化卸载入口；
- `dependencies\`：Weasel、Rime 方案与固定哈希依赖；
- `translator\`：可选的完全离线中英翻译运行时与模型。

完整安装步骤、升级行为和卸载数据边界见 [DEPLOYMENT.md](DEPLOYMENT.md)。
安装包中的第三方组件及许可证见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

> 当前发布包中的 Weasel 安装器和十年输入法程序未做商业代码签名，Windows
> SmartScreen 或安全软件可能给出提示。请只从本仓库的 Release 页面下载，并核对
> 发布说明中的 SHA-256。

## 开发

需要 .NET 8 SDK。常用命令：

```powershell
dotnet test .\tests\WinImeNext.Core.Tests\WinImeNext.Core.Tests.csproj
dotnet test .\tests\WinImeNext.Settings.Core.Tests\WinImeNext.Settings.Core.Tests.csproj
dotnet test .\tests\WinImeNext.Settings.Tests\WinImeNext.Settings.Tests.csproj
dotnet build .\WinImeNext.sln
dotnet run --project .\src\WinImeNext.Settings\WinImeNext.Settings.csproj
```

生成发布包：

```powershell
.\scripts\publish.ps1 -Configuration Release -Version 63
.\scripts\verify-deployment.ps1 -PackageDirectory ..\artifacts\publish\DecadeIME-v63
```

## 项目结构

| 路径 | 作用 |
| --- | --- |
| `src/WinImeNext.Settings` | .NET 8 WPF 设置中心、预览与维护窗口 |
| `src/WinImeNext.Settings.Core` | 候选样式模型、YAML 读写、方案与剪切板存储 |
| `src/WinImeNext.Settings.Cli` | 无界面配置检查与写入工具 |
| `src/WinImeNext.Translator` | 完全离线的中英翻译后台 |
| `src/WinImeNext.Core` | 可测试的 TSF 状态与结构化日志 |
| `src/WinImeNext.Tsf*` | 阶段 1 TSF 证据原型，不代表当前产品输入链路 |
| `src/WinImeNext.Diagnostics` | 只读环境与注册状态检查 |
| `tests/` | 核心、设置与 UI 投影测试 |
| `scripts/` | 构建、发布、部署校验与离线词库生成 |
| `docs/` | 架构决策、测试计划、阶段报告与截图 |

## 当前状态

产品层基于 Weasel/Rime，已经可以本地部署并用于日常中文输入与外观定制。
自研 TSF 证据原型仍保留在仓库中用于阶段 1 研究，其门槛结论、已知限制和
验证记录以 [STATUS.md](STATUS.md) 为准。两者边界清楚：产品层不宣称自研 TSF
已经通过阶段 1。

## 许可证

本项目自研代码以 [MIT License](LICENSE) 发布。Weasel、librime、Rime 方案、
字体、CC-CEDICT 衍生短译表和离线翻译模型分别遵循其上游许可证，详见
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

## Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate
by [SignPath Foundation](https://signpath.org/). See the project's
[CODE_SIGNING.md](../CODE_SIGNING.md) and [PRIVACY.md](../PRIVACY.md).
