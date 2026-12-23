# 阶段状态

截至 2026-12-19，当前开发宿主为 Windows 11 Pro x64，实际版本
`10.0.26300.10251`，显示版本 `26H2`。一次性 Windows 11 测试虚拟机中
已完成原型部署和标准 TSF 激活验证，但项目仍处于**阶段 1：未通过门槛**。
这一阶段 1 结论只描述自研 TSF 证据原型；用户已决定停止扩展该路线，产品
交付改由 Weasel/Rime 承担。Weasel 产品层已经能生成离线包和本机部署脚本，
但“基础输入引擎可用”不等于完整产品规格已全部完成，见下方 v24 缺口清单。

| 项目 | 状态 | 证据或限制 |
| --- | --- | --- |
| 干净的独立仓库与目录 | 已完成 | `D:\CODEX` 下新仓库；未继承旧项目代码或注册配置 |
| 环境盘点 | 已完成，仅当前宿主 | [环境报告](docs/environment-report.md) |
| C#/.NET 项目编译 | 当前宿主通过 | `dotnet build WinImeNext.sln`，7 个项目，0 警告、0 错误 |
| 不涉及 TSF 的状态与日志测试 | 通过 | Core 9/9；不证明系统输入链路 |
| 独立 COM/TSF 互操作自检 | 部分通过 | 线程管理器创建、线程 Activate/Deactivate、客户端 ID 查询成功；详见测试计划 |
| 托管 CCW 接口查询 | 隔离自检通过 | 三个回调 IID 的 `QueryInterface` 返回 `S_OK` |
| `ITfKeystrokeMgr.AdviseKeyEventSink` | 隔离直接调用失败 | 托管与原始 vtable 调用都返回 `0x80070057`；不是标准注册激活路径 |
| 标准 Edit 测试宿主启动 | 宿主自身冒烟通过 | 窗口和 Edit 创建并关闭；`productModuleLoaded=false`，未激活 TSF |
| 只读诊断命令 | 当前宿主可运行 | 日常工作站未注册；一次性虚拟机中已登记本项目 CLSID/Profile |
| 单次激活日志证据判定器 | 已实现并通过单元测试 | 只判定结构化日志的完整调用链；不是注册或真实激活证据 |
| 安装、注册、反注册、卸载 | 仅一次性虚拟机手工验证 | 已用 RegAsm 和 TSF Category 完成可回滚注册；未在日常工作站注册，无安装器 |
| 真实 TSF 激活、焦点、按键链路 | 部分通过 | 一次性虚拟机中标准宿主已成功实例化并 `Activate`、订阅 KeySink/线程事件、收到文档上下文；前台 KeySink 已收到真实 `OnKeyDown`/`OnKeyUp`（虚拟键 `S`、`eaten=false`）；尚无焦点离开、`Unadvise` 和最终 `Deactivate` 证据 |
| Windows 10 x64 门槛 | 未测试 | 当前没有 Windows 10 环境 |
| Windows 11 门槛 | 未完成 | 一次性 Windows 11 x64 虚拟机已完成标准激活和 KeySink 成功；缺少真实按键、焦点离开、完整 `Deactivate`、双位数/双版本矩阵 |
| 32 位宿主、Composition、候选 UI、引擎 | 未开始/未测试 | 阶段 1 门槛未通过，不进入后续阶段 |
| 最小汉字上屏原型 | 已实现，待真实按键复测 | 按 `s` 时前台 KeySink 接管并尝试通过 `ITfEditSession`/`ITfRange.SetText` 写入“汉”；首次实测 `RequestEditSession` 返回 `S_OK` 但会话 HRESULT 为 `0x80131513`，未上屏；已改为由 `TextService` 自身实现 `ITfEditSession`，待复测 |

## 2026-12-20 方向调整：Weasel 设置中心

用户明确决定停止扩展自研最小上屏路线，改用成熟的小狼毫/Rime。该决定只
改变后续产品层方向，不把旧阶段 1 门槛误标为通过，也不删除已有验证证据。

一次性 Windows 11 虚拟机中已安装官方 Weasel `0.18.0`，安装目录为
`C:\Program Files\Rime\weasel-0.18.0`；已确认 `WeaselServer.exe` 运行、
TSF TIP `{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}` 与 Profile
`{3D02CAB6-2B8E-4781-BA20-1C9267529467}` 已注册。

新增产品层：

- `WinImeNext.Settings.Core`：候选样式模型、校验、YAML 读写、四个主题；
- `WinImeNext.Settings`：按本地 `apple-design` skill 重做的 WPF 设置中心，
  使用系统字体、浅中性画布、半透明感侧栏、蓝色交互强调、细边框大圆角卡片
  与克制阴影；含实时预览、主题卡片、字体/布局/颜色编辑；所有可键入控件
  （含 ComboBox 下拉按钮与列表项、ScrollBar 滑块）统一使用圆角模板；左侧
  “外观 / 候选布局 / 记忆 / Rime 文件”导航会切换对应页面、标题和
  面包屑，并回到页面顶部；“外观”页统一包含预览、主题、字体和颜色四组
  控件，不再把主题与颜色拆成独立导航项；
- 剪贴板记忆：设置中心运行期间每 700 ms 检查一次剪贴板文本，新复制的文本
  自动保存到 `%APPDATA%\WinImeNext\clipboard-memory.dat`，最近记录优先，
  数量与文本长度不设上限，连续重复文本不重复保存；“剪切板”页可手动添加、
  编辑、删除、清空、更改保存位置并导出 UTF-8 文本。关闭设置中心后不常驻
  监听，也不会记录关闭期间的新复制内容；
- `WinImeNext.Settings.Cli`：无界面写入/回读和主题检查；
- `WinImeNext.Settings.Core.Tests`：10 项配置生成、回读、主题和剪贴板记忆
  测试；`WinImeNext.Core.Tests` 为 9 项。

设置中心只写当前用户 `%APPDATA%\Rime\weasel.custom.yaml`，替换旧文件时
保留 `.bak`，并在检测到已安装的 `WeaselDeployer.exe` 时调用 `/deploy`。
它不自行注册 CLSID/Profile，也不修改其他输入法。设置中心的虚拟机截图
新版视觉证据为 `artifacts\validation\vm-settings-apple-v5.png` 与
`artifacts\validation\vm-settings-apple-v5-form.png`；分组导航证据为
`vm-settings-nav-layout.png`、`vm-settings-apple-v5-colors.png` 与
`vm-settings-nav-rime.png`。

2026-12-20 v6 部署：设置中心已发布为
`artifacts\publish\WinImeNext.Settings-win-x64-v6`，并在一次性 Windows 11
虚拟机中覆盖到 `C:\WinImeNext\Settings`。UI Automation 验收确认左侧导航
顺序为“外观 / 候选布局 / 记忆 / Rime 文件”，可选中“记忆”页；来宾端写入
测试剪贴板文本后，`C:\Users\Tester\AppData\Roaming\WinImeNext\clipboard-memory.dat`
自动出现并可解码读回该文本。验收记录为
`artifacts\validation\vm-settings-v6-check.txt` 与
`artifacts\validation\vm-verify-settings-v6.log`。本次 `vmrun captureScreen`
抓取到的是未显示设置窗口的桌面，因此未把该截图作为 v6 视觉证据；功能
结论来自 UI Automation 和来宾端存储读回。

2026-12-20 v7 外观收整：移除设置中心顶部装饰线、左上角 W 图标和左下角
版本说明；“预览已更新”先显示约 1.2 秒，再在约 320 ms 内淡出，其他保存、
恢复和错误状态不自动淡出。单文件桌面入口已更新到一次性虚拟机的
`C:\Users\Tester\Desktop\WinImeNext 设置中心.exe`，并从该入口启动复核；
截图证据为 `artifacts\validation\vm-settings-v7-2.png`。

2026-12-20 v8 品牌更名：用户可见名称统一为“十年输入法”，包括窗口标题、
顶部应用名、侧栏品牌、预览方案、默认配色显示名、主题名称和桌面入口。
内部程序集、配置路径与配色方案标识 `winime_next` 保持不变。桌面入口已改为
`C:\Users\Tester\Desktop\十年输入法.exe`，从该入口启动复核的截图证据为
`artifacts\validation\vm-settings-v8-name.png`。

2026-12-20 v10 设置中心信息架构重做：按已安装的 `apple-design`、
`emil-design-eng`、`ask-emil` 与 `learn-taste` 设计规范，去掉重复的主题
下拉框，改为直接选择四张主题色卡；“文字 / 布局 / 颜色”各自只保留常用
参数，高级参数收进带旋转箭头的 `Expander`，保留实时预览和配置读写。
底部只保留唯一主操作“保存并部署”，Rime 文件操作只在“Rime 文件”页出现；
补上按钮按压、键盘焦点和展开控件的状态反馈。全量构建 0 警告、0 错误，
设置核心测试 10/10；虚拟机桌面入口 `C:\Users\Tester\Desktop\十年输入法.exe`
已更新并启动复核，截图证据为 `artifacts\validation\vm-settings-v10-final.png`。

2026-12-20 v16 外观与剪切板：设置中心新增渐变背景预设及记忆、统一的色块
调色盘与不透明度控制（仍支持 `#RRGGBB` / `#AARRGGBB` 手输），候选布局页
复用实时预览，预编辑类型删除并固定写入 `preedit_type: "preview"`。左侧
导航更名为“剪切板”，取消条目数量和文本长度上限，支持手动添加、编辑、
删除、清空、更改保存目录和导出 UTF-8 文本。应用图标改为透明背景、黑色
“十年”字形，并同时用于窗口标题栏、桌面入口与 exe 文件图标。发布改为
压缩的自包含单文件，由约 154 MiB 降至约 68 MiB；完整构建 0 警告、0 错误，
设置核心测试 13/13。虚拟机截图证据为
`artifacts\validation\vm-settings-v16-black-icon.png`；调色盘、剪切板页内
按钮的鼠标交互未在当前自动化环境中完成实点验证。

## 未决根因

隔离自检从一个已有线程管理器查询并取得服务客户端 ID，在自检进程内直接
实例化 `TextService` 并调用 `Activate`。线程 `Activate` 和客户端 ID 查询成功，
`AdviseKeyEventSink` 仍拒绝该调用组合。这个结果说明该直接调用路径不通，
**不能单独证明 TSF 永远不会用标准 Profile 激活该托管类**，也不能排除
客户端 ID 生命周期或托管对象身份相关的问题。原始 vtable 探针已移出产品
代码，保留的历史结论见 [ADR-0001](docs/decisions/ADR-0001.md)。

下一步是在同一一次性 Windows 11 x64 虚拟机中，通过真实输入事件验证
普通字符、Shift/空格等未吞键回调、焦点离开和最终 `Deactivate`/Unadvise
清理；之后再补 Windows 10、32 位宿主和真实应用矩阵。只有完整链路和
清理证据齐全后，才重新评价 C# 前端门槛。若标准路径后续失败，再按
ADR 提交方案取舍供负责人决定，不直接引入其他语言。

2026-12-20 补充：前台 KeySink（`foreground=true`）已在标准验证宿主中收到
真实按键。`tsf-1900.jsonl` 记录同一服务实例的 `Activate`、焦点进入、
`OnKeyDown`（`virtualKey=83`、`eaten=false`）和 `OnKeyUp`；`foreground=false`
时只收到焦点/上下文事件而未收到按键，这是当前已确认的差异。强制结束进程
不会产生清理事件，因此 `Unadvise`/最终 `Deactivate` 仍须正常关闭和焦点
离开后再验证。

## 一次性虚拟机部署记录

- VMX：`D:\CODEX\artifacts\vm\WinImeNext-Win11\WinImeNext-Win11.vmx`
- 虚拟机内目录：`C:\WinImeNext`
- CLSID：`D8874B2E-5B13-49B1-982F-42D8C69D73A4`
- Profile：`7A11C7E2-0B6D-4B5F-9E2E-54B1F0C4D202`，语言 ID `0x0804`
- 注册备份：`artifacts\validation\vm-backup-clsid.reg`、`vm-backup-tip.reg`
- 当前部署文件哈希记录：`artifacts\validation\vm-deployed-hashes-final.txt`
- 标准激活成功日志：`artifacts\validation\vm-final-regression-host-fixed.jsonl`
  与 `vm-final-regression-tsf-6988.jsonl`（21 行、0 行 JSON 损坏）

宿主日志记录了 `SetDefaultProfile`、`ActivateProfile`、`ActivateProfile`
读回匹配、`HostFocused`、`HostClosed`、恢复微软拼音默认 Profile 和
`ThreadMgrDeactivate` 成功；TSF 日志记录了 `AdviseKeyEventSink`、
`AdviseThreadMgrEventSink`、`Activate`、`OnInitDocumentMgr` 和
`OnPushContext` 成功。日志中的 `productModuleLoaded=false` 仅指测试宿主
自身未加载产品 DLL，服务由 TSF 标准宿主进程加载，不能据此否定激活。

本次验证还修复了同一 PID 下多个服务实例并发写 `tsf-<pid>.jsonl` 的行
拼接问题；Core 单元测试已增加并发写入回归，当前为 9/9 通过。

## 复核入口

```powershell
$dotnet = 'D:\CODEX\artifacts\tooling\dotnet\dotnet.exe'
& $dotnet test .\WinImeNext\tests\WinImeNext.Core.Tests\WinImeNext.Core.Tests.csproj
& $dotnet build .\WinImeNext\WinImeNext.sln
& .\WinImeNext\src\WinImeNext.Tsf.SelfCheck\bin\Debug\net48\WinImeNext.Tsf.SelfCheck.exe selfcheck interop
& $dotnet run --project .\WinImeNext\src\WinImeNext.Diagnostics\WinImeNext.Diagnostics.csproj -- inspect
```

实际产物保存在仓库外、被忽略的 `artifacts/validation`。报告和脚本可复跑；
其中 VM 注册步骤只允许在已备份、可回滚的一次性测试环境中执行，不写入
日常工作站。

## 2026-12-20 v19 设置中心精简与候选样式

- 设置中心固定为中性浅色界面，不再提供设置中心自身的渐变背景或主题换肤；
  左侧选中态改为黑色，顶部导航标记为黑底白字“十”，桌面应用图标保持透明底黑色字形。
- 导航仅保留“外观 / 候选布局 / 剪切板”；移除“Rime 文件”页面和右下角
  “保存并部署”按钮。外观调整在 450ms 合并后自动写入配置并通知部署。
- 候选布局页不再重复显示文字设置，所有数值改用滑块，包含候选词数量
  `menu.page_size`、边距、候选间距、圆角、边框、高光内边距、尺寸、阴影偏移、
  行间距和基线。
- 候选框背景、候选词背景（支持透明度）、候选文字、首位候选高光背景/文字、
  边框、阴影颜色、阴影半径和偏移均写入 `weasel.custom.yaml` 并实时预览。
- 全量构建 0 警告 0 错误；设置核心测试 13/13。发布为 v19，虚拟机桌面入口
  `C:\Users\Tester\Desktop\十年输入法.exe` 与发布文件 SHA-256 一致：
  `0EA04EDD5B94E2D2FA0A6A60B460EC5CFB0E4B849963FBE98F4D40D496C8F2C6`。
- 虚拟机截图证据：`artifacts\validation\vm-settings-v19-appearance.png`。

## 2026-12-20 v20 标题栏图标修正

- 依据用户箭头反馈，黑底白字“十”改到窗口左上角标题栏图标位置；
  移除侧栏“设置中心”旁多余标记。桌面应用图标继续使用透明底黑色字形资源。
- 实际窗口截图 `artifacts\validation\vm-settings-v20-titlebar2.png` 已核对：
  标题栏显示黑底白字图标，左侧导航仅保留三项，导航选中态为黑色。
- 构建 0 警告 0 错误，设置核心测试 13/13；发布文件
  `artifacts\publish\WinImeNext.Settings-win-x64-v20-compressed\WinImeNext.Settings.exe`
  SHA-256：`87A5EAF240B0E3871EE41B514A61A75D160E29D0FA82DEE8191E6551B899F3BE`。

## 2026-12-20 v21/v22 外观精简、横排锁定与输入法菜单品牌

- 设置中心删除“更多文字与显示设置”整组高级控件，包括配色标识、显示名称、
  序号格式、字体与注释字体、悬停样式、对齐方式，以及横排、竖排、行内预编辑
  和滚轮翻页勾选框。保留的“尺寸、阴影与微调”“更多状态色”只是折叠的高级
  参数组，不再包含这些用户不需要的选项。
- 候选布局锁定为横排：设置核心始终写入 `horizontal: true`，并固定
  `vertical_text: false`、`inline_preedit: false`、`paging_on_scroll: false`；
  旧竖向配置读入时也会归一化为横排。虚拟机实际
  `%APPDATA%\Rime\weasel.custom.yaml` 已从 `horizontal: false` 修正为 `true`，
  原文件保留为 `weasel.custom.yaml.before-horizontal-lock.bak`，并执行
  `WeaselDeployer.exe /deploy` 返回 `0`。
- 修正主题卡片切换逻辑：此前会重新载入整套默认样式，导致用户调好的字号、
  间距和候选数量被重置；现在 `PresetThemes.ApplyPalette` 只替换配色与显示名，
  保留字体、候选数量、间距、圆角和尺寸等布局参数。新增回归测试后设置核心
  16/16 通过，完整构建 0 警告 0 错误。
- 窗口初始尺寸由 1320x880 收至 1180x780，`MinWidth/MinHeight` 放宽到
  900x620，并在加载时按 `SystemParameters.WorkArea` 约束尺寸和居中，兼容
  1024x768 的虚拟机桌面。实际窗口矩形 `(24,24)-(1000,744)`，完整可见。
- 虚拟机 HKLM TIP Profile 的 5 个语言子键已更新并回读：`Description` 为
  “十年输入法”，`IconFile` 为 `C:\WinImeNext\ten-years.ico`，`IconIndex=0`。
  备份为 `artifacts\validation\weasel-tip-backup.reg`，更新结果见
  `artifacts\validation\apply-profile-v21.txt`。实际展开右下角输入法菜单后，
  第二项显示黑色“十”图标与“十年输入法”，不再出现“小狼毫”，证据为
  `artifacts\validation\vm-input-menu-v22.png`。
- 发布物为 `artifacts\publish\WinImeNext.Settings-win-x64-v22-compressed\WinImeNext.Settings.exe`，
  SHA-256：`DCC06060D62886D07539EBA35A88ACFCC0995B202222B45F78D143F7BF2D52D6`；
  已覆盖到虚拟机桌面 `C:\Users\Tester\Desktop\十年输入法.exe`，来宾端与发布物
  哈希一致。最终可见窗口截图：
  `artifacts\validation\vm-settings-v22-final.png`。
- 本次排查确认：`vmrun runProgramInGuest` 启动的进程位于 Session 0，因此 GUI
  进程虽然正常响应，却不会出现在资源管理器与 DWM 所在的 Session 1 桌面；
  通过 `/IT` 交互式计划任务启动后窗口才真正可见。该结论用于后续虚拟机验证，
  不代表产品自身需要计划任务运行。

## 2026-12-21 v23 候选布局滑块重绘

- 重写 `RangeField.xaml` 的 `RangeSliderStyle`：轨道改为一条连续、无分段
  填充的 6px 高圆角细横柱，使用浅灰纵向明暗渐变、顶部细高光和轻微落影
  表现圆柱；调节点改为 14px 纯黑圆点，悬停和拖动仅增加低透明度黑色光晕，
  不再使用蓝白描边圆钮。
- 滑块右侧数值去掉灰底圆角小框，只保留等宽紧凑数字；范围、吸附步进、
  拖动/点击轨道、数值更新、实时预览和自动保存逻辑均未改动。
- 完整构建 0 警告 0 错误。发布
  `artifacts\publish\WinImeNext.Settings-win-x64-v23-compressed\WinImeNext.Settings.exe`，
  SHA-256：`C0D396EEA6D2CC823ED0ADF107969067580EBA5BB22B5CC7CEA988959D80CE8D`；
  已部署到虚拟机桌面 `C:\Users\Tester\Desktop\十年输入法.exe`，来宾端哈希一致。
  实际“候选布局”页截图：
  `artifacts\validation\vm-settings-v23-layout.png`。

## 2026-12-21 v24 剪贴板管理与离线发布层

- `ClipboardMemoryStore` 增加向后兼容的 `IsPinned` 字段和 v2 存储行；旧版
  三列 `时间\tID\tBase64` 数据仍可读取，保存后迁移为 v2，不截断文本、不限制
  条数。`Capture` 的连续重复判断按最新时间而非置顶顺序，置顶不会阻断新复制
  内容。`Query` 支持多词 AND 搜索、置顶优先/时间倒序和固定页大小分页；
  `TogglePinned`、导出排序和旧格式回归测试已加入。
- 设置中心“剪切板”页增加搜索框、置顶/取消置顶、上一页/下一页、页码输入
  跳转、10 条一页和空搜索结果状态。编辑、删除改为按条目 ID 操作，避免
  排序后误改错行；删除单条和清空全部保留确认。
- `WeaselLocator` 从 64 位 HKLM 的 `InstallDir`/`WeaselRoot` 和常见
  `Program Files\Rime` 版本目录定位 `WeaselDeployer.exe`；Core、CLI 和
  设置核心测试统一为 `net8.0-windows`，避免混用 netstandard2.0 与
  .NET 8 注册表程序集。设置核心测试 23/23，完整解决方案 0 警告、0 错误。
- 新增 `scripts\publish.ps1`、`install.ps1`、`uninstall.ps1`、
  `verify-deployment.ps1`，以及 `DEPLOYMENT.md`、`THIRD-PARTY-NOTICES.md`。
  发布脚本固定校验官方 Weasel 0.18.0 安装器（未签名）和 rime-ice
  `full.zip` 的 SHA-256，生成自包含单文件 exe、默认配置和离线 ZIP。
  安装脚本的 `-WhatIf` 只读；真正安装需管理员 PowerShell，先校验哈希，再
  安装 Weasel、补齐 rime-ice、在无用户 `schema_list` 时选择 `rime_ice`、
  保留既有用户配置，最后调用官方部署器。卸载默认保留 `%APPDATA%\Rime`
  和 `%APPDATA%\WinImeNext`，只有 `-RemoveDecadeData` 才移除本产品数据。
- 发布演练产物：`artifacts\publish\DecadeIME-v24` 与
  `artifacts\publish\DecadeIME-v24-win-x64.zip`；应用 exe 大小
  67,971,283 bytes，SHA-256
  `367C9A69CFDB2175278716D6703F06CAAD4C5251B3954811647541035342FD3F`。
  `verify-deployment.ps1` 对本机只读检查通过，确认当前本机尚未安装 Weasel；
  尚未执行会改变系统的安装命令。

## 2026-12-21 本机真实部署与 Profile 验收

- 已在本机管理员会话中执行 `artifacts\publish\DecadeIME-v24\install.ps1`，不是只做
  离线演练：官方 Weasel 0.18.0 安装到
  `C:\Program Files\Rime\weasel-0.18.0`，rime-ice 已解压并选中
  `rime_ice`，`WeaselDeployer.exe /deploy` 退出码为 `0`，`WeaselServer`
  正在运行。
- 已安装到 `C:\Users\Shinian\AppData\Local\DecadeIME\十年输入法.exe`，桌面
  `十年输入法.exe` 与安装目录、发布包应用哈希一致。输入法 Profile 在
  `HKLM\SOFTWARE\Microsoft\CTF\TIP\{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}`，
  简体中文语言子键为 `0x00000804`，当前用户 `Get-WinUserLanguageList`
  已包含该输入法。
- 修正 `verify-deployment.ps1` 原先固定检查不存在的 `0x00000000` 子键导致的
  假阴性：现在遍历实际语言子键，回读 `Description`、`IconFile`、`Enable`
  和当前用户输入法列表，并区分 Profile 存在、启用与品牌完整。
- `install.ps1` 现在把 `ten-years.ico` 安装到
  `C:\ProgramData\DecadeIME\ten-years.ico`，只更新 Weasel 已注册的
  `LanguageProfile` 条目的显示名和图标；不创建或删除 CLSID/Profile，不改其他
  输入法。本机 64/32 位视图共 10 个条目均已回读为“十年输入法”，图标路径
  与图标文件存在且哈希一致。
- 发布启动实测发现：此前 `PublishSingleFile + EnableCompressionInSingleFile`
  生成的 67,971,346 bytes 版本在 WPF 创建窗口时触发
  `System.DllNotFoundException`（事件日志堆栈
  `SetWindowLongPtrWndProc` / `HwndSubclass.HookWindowProc`）。未打包的
  Release 输出和未压缩单文件均能正常创建窗口；压缩单文件加入
  `IncludeNativeLibrariesForSelfExtract=true` 后可正常创建窗口，单文件大小
  71,698,594 bytes，保留了体积优势。
- 最终离线包为 `artifacts\publish\DecadeIME-v27` 与
  `artifacts\publish\DecadeIME-v27-win-x64.zip`；应用 exe
  71,698,594 bytes，SHA-256
  `EEA38517273D5E6CF35F74BA12206D497B336EF7EA0062EC743E4F13BCCEEC33`，
  ZIP SHA-256
  `2296FF37E6BF1CC6302901BF00B3EACD0D58AAC86C326FFFB718A5FD1B55CE6D`。
  已用 v27 续跑安装层替换桌面和安装目录 exe；桌面 exe 在 `Session 1`
  实测保持运行，主窗口句柄 `460074`、标题“十年输入法”、响应正常。
  `verify-deployment.ps1 -IncludeRuntimeState` 对应用、Weasel 安装器、
  rime-ice 归档和 Profile 图标四项哈希均通过，运行态字段全部为 `true`。
- 以上证明部署、注册回读和服务状态完成；真实键盘输入的最终视觉/上屏体验仍需
  以实际输入 `s`、`ni hao` 和候选框截图为验收证据，不能仅凭注册表状态替代。

## 2026-12-21 v28 设置中心顶部黑条修复

- 真实屏幕抓图确认设置中心外沿有一圈黑色，顶部最明显。根因是自定义
  `WindowStyle=None` 窗口仍使用不透明页面背景，`AllowsTransparency=False`
  时 WPF 原生窗口矩形的黑底从圆角外侧露出。
- `MainWindow.xaml` 改为 `AllowsTransparency=True` 与 `Background=Transparent`，
  外层圆角 `Border` 继续承载浅色页面背景；未改动控件、布局和设置逻辑。
- 实际置前抓图 `artifacts\validation\settings-topbar-v28.png` 已确认顶部黑条
  和四周黑边消失。最终发布为 `artifacts\publish\DecadeIME-v28` 与
  `artifacts\publish\DecadeIME-v28-win-x64.zip`；应用 exe 71,698,591 bytes，
  SHA-256 `CE552FA74F1EE1754859A42B2BEB7FEF9D1C272BBD298A0A6826C434B0FEC561`，
  ZIP SHA-256 `2E9B1DDA31264A340A464D501AC00B578F54822761AAA05158F3FE3BD72E6448`。

## 2026-12-21 v29 调节时静默重载

- 设置中心每次滑块自动保存后都会启动 `WeaselDeployer.exe /deploy`，Weasel
  进入维护模式时按 `show_notifications` 弹出“小狼毫算法服务 维护中”。现在
  `WeaselConfigWriter` 在生成的 `patch:` 中明确写入
  `show_notifications: false`，并增加回归断言；调节时仍保存和部署，只关闭
  Weasel 的维护/状态气泡，不修改 Weasel 二进制。
- `install.ps1` 对旧版设置中心生成的文件做幂等补齐：仅在缺少
  `show_notifications` 时插入 `false`，先备份为
  `weasel.custom.yaml.before-silent-preview.bak`，不覆盖已有外观设置。
- 本机回读确认 `C:\Users\Shinian\AppData\Roaming\Rime\weasel.custom.yaml`
  与编译产物 `build\weasel.yaml` 均为 `show_notifications: false`，
  `WeaselDeployer.exe /deploy` 退出码 `0`，`WeaselServer` 运行正常。
- 最终发布为 `artifacts\publish\DecadeIME-v29` 与
  `artifacts\publish\DecadeIME-v29-win-x64.zip`；应用 exe 71,698,620 bytes，
  SHA-256 `CB9A3ED1579BC8039194D392903A8783E1410F3E17A9FCBC19D874F179DD9866`，
  ZIP SHA-256 `266D52CB6A1DF02FB5AB13159513777790CF639E26E32BFC7F7E5C7DC3BC91CE`。
  桌面版已实测在 `Session 1` 正常启动并响应。

## 2026-12-21 v30 Weasel 维护通知彻底静默

- v29 的 `show_notifications: false` 只关闭 Weasel 状态气泡，主题切换时仍会出现
  Windows 托盘通知“小狼毫算法服务 维护中”。该通知来自 WeaselServer 的动态
  AppUserModelId（本机为 `NotifyIconGeneratedAumid_14944370013921403359`），
  其 Windows 通知设置中没有 `Enabled=0`。
- 新增 `WeaselNotificationSuppressor`：只匹配显示名为“小狼毫算法服务”/
  “小狼毫算法服務”/“Weasel algorithm service”的托盘 AUMID，并把对应用户
  通知设置写为 `Enabled=0`。设置中心窗口加载时和每次 `/deploy` 前调用；
  `install.ps1` 在服务启动后也执行同样处理，不会关闭其他应用通知。
- 新增服务名识别回归测试，设置核心测试 30/30 通过；PowerShell 5.1 解析通过。
  本机回读该 AUMID 的 `Enabled=0`；v30 设置中心实际点击“暖砂”主题后完成
  “已自动保存并更新”，抓图
  `artifacts\validation\theme-change-notification-v30.png` 的右下角无维护通知，
  WeaselServer 正常运行。
- 最终发布为 `artifacts\publish\DecadeIME-v30` 与
  `artifacts\publish\DecadeIME-v30-win-x64.zip`；应用 exe 71,699,417 bytes，
  SHA-256 `96501321DC6346E5BF078F3011E73BA90755C33B3E108AD4F51768C195EB2F8B`，
  ZIP SHA-256 `C3D473A089FB2D8D6D94E80D110491CDD114DCA1C24509E3B3E38A2DB1353484`。

### 仍未完成（不能称为完全成熟）

- 输入记忆/个性化候选：目前只有剪贴板历史，尚无“以上屏词句学习、至少前
  两个字首字母触发、与 Rime 用户词典同步删除/重建”的本地记忆层。
- 设置中心尚无输入记忆、用户词库、快捷键和关于页；剪贴板监听只在设置中心
  运行期间有效，没有后台常驻面板、全局呼出或粘贴到光标处。
- Weasel/rime-ice 已完成本机安装、TSF Profile 回读和服务运行验收；真实键盘
  输入的最终视觉/上屏体验及 Windows 10、不同宿主和缩放矩阵仍需验收。
- 安装器目前是 PowerShell 脚本加官方 Weasel NSIS 安装器，不是带版本/许可/
  卸载入口的单一自研 MSI/EXE；首次真实安装后仍需按 `DEPLOYMENT.md` 验收。

## 2026-12-21 v34 候选体验与模式提示

- 候选字体下拉已内置四款 SIL Open Font License 1.1 免费字体：Ma Shan Zheng、
  ZCOOL KuaiLe、ZCOOL XiaoWei、Long Cang。字体和原始 OFL 文本分别进入发布包的
  `fonts`、`licenses\fonts`，安装脚本按哈希幂等安装并注册到当前用户字体表。
- 候选预编辑固定为 `preedit_type: composition`、`inline_preedit: false`；Rime
  构建产物回读为 `composition`，所以候选框上方显示用户键入的拼音。
- `rime_ice.custom.yaml` 和 `build\rime_ice.schema.yaml` 的四个 schema 图标字段
  均指向 `ten-years-tray.ico`；真实桌面放大抓图确认右下角两个 Weasel 图标已经
  是“十年”应用图标（16px 下呈黑字轮廓）。
- 新增被动 Lua 状态桥：`lua_processor@*decade_mode_bridge` 只监听
  `ascii_mode` 并写模式状态，`M.func` 永远返回 `kNoop`。真实 Weasel 日志确认
  处理器加载 `success=1`，状态文件生成并实际从 `chinese` 切到 `english` 再恢复
  `chinese`。
- 新增当前用户 `HKCU\...\Run\DecadeIME.ModeOverlay` 提示层入口。真实屏幕抓图确认
  切回中文时底部出现“中文”胶囊提示，约 1.18 秒后再次抓图确认已完全淡出；最终
  状态恢复为中文。WeaselServer、提示层和启动项回读均为真。
- 全量构建 0 警告 0 错误；Core 测试 9/9、Settings.Core 测试 37/37、全部
  PowerShell 脚本解析通过。最终包为 `artifacts\publish\DecadeIME-v34` 与
  `DecadeIME-v34-win-x64.zip`；exe 83,494,292 bytes，SHA-256
  `D860861E0EAB2A9659193CCEB6FB0B08CEB039E31B5221B882C3CE99769C29C4`。
- 真实 Shift 键触发的模式切换仍需要用户在一次实际输入时确认；本轮已用
  `WeaselServer /ascii`、`/nascii` 验证 Lua 状态桥和提示层，不把命令验证冒充
  真实键盘事件。

## 2026-12-21 v35 移除中英切换浮动图标

- 中英切换时出现的“十年”小图标来自 Weasel 候选窗的 schema 状态图标，不是
  独立的“中文/英文”提示层。根因是 v34 为保留模式通知把
  `show_notifications` 设为 `true`，Weasel 因而在 `ascii_mode` 选项变化时显示
  schema 图标。
- 配置生成器改为只显示方案切换通知：
  `show_notifications: [schema]`。这样 Weasel 不再显示中英切换图标，独立
  透明提示层仍由 Lua 状态桥驱动并继续显示“中文/英文”后淡出。
- `install.ps1` 的幂等迁移会把旧版 `show_notifications: true/false` 转成
  `show_notifications: - schema`，不会覆盖已存在的外观、字体或布局设置。
- 发布为 v35 并部署到当前用户；未新增或删除 CLSID/Profile，未重新注册输入法。

## 2026-12-21 v37 任务栏状态图标改为“中 / 英”

- 任务栏通知区左侧的输入状态图标改由 schema 的 `icon` 和 `ascii_icon`
  分别提供：`mode-zh.ico` 绘制黑色“中”，`mode-en.ico` 绘制黑色“英”。
  两枚 ICO 均为透明背景，包含 16/20/24/32/48px 帧。
- 右侧输入法菜单仍由 TSF Profile 的 `IconFile` 提供
  `C:\ProgramData\DecadeIME\ten-years.ico`；schema 的 `full_icon`、
  `half_icon` 也继续指向 `ten-years-tray.ico`，因此菜单图标保持“十年”，
  不会与左侧输入状态混淆。
- `RimeSchemaBranding`、运行时资源释放、发布清单、安装校验和部署校验均已
  接入两枚模式图标；回归测试断言中文、英文和全半角字段各司其职。
- 全量构建 0 警告、0 错误；Core 测试 9/9、Settings.Core 测试 37/37；
  PowerShell 脚本解析通过。发布为 `artifacts\publish\DecadeIME-v37` 与
  `DecadeIME-v37-win-x64.zip`，应用 exe 83,497,795 bytes，SHA-256
  `3001A5D7A41D240451780D8B23ABBAF48140546BA3CF79A1FB133C8E1E2F012E`。
- 已用 `install.ps1 -Resume -Force` 部署到本机，未重新安装 Weasel，也未改动
  CLSID 或 Profile。回读 `%APPDATA%\Rime\rime_ice.custom.yaml` 与
  `build\rime_ice.schema.yaml`，四个图标字段均符合上述分工；安装后的
  `mode-zh.ico`、`mode-en.ico` 与源码 SHA-256 一致，Profile 描述仍为
  “十年输入法”、图标仍为 `ten-years.ico`。
- 资源渲染核对确认两枚 ICO 分别清晰显示“中”“英”。`WeaselServer /ascii`
  与 `/nascii` 只改引擎状态，不调用 TSF 语言栏按钮的 `OnUpdate`，因此不能
  用来验收通知区图标；真实 Shift 或左键点击后的“中 / 英”视觉切换仍需在
  实际输入时确认一次。

## 2026-12-22 v38 实时预览与模式提示修正

- 实时预览与实际候选框不一致的根因是配色格式：设置中心内部使用
  `#AARRGGBB`，但生成的 Weasel YAML 没有声明 `color_format`，Weasel 默认
  按旧式 `ABGR` 解释，导致预览中的青瓷高光 `#0F766E` 在实际候选中变成
  `#6E760F`。`WeaselConfigWriter` 现在写入 `color_format: "argb"`，设置
  中心、安装脚本迁移和编译后的 `build\weasel.yaml` 三处均已回读确认。
- 候选首位序号不再与候选词共用颜色。`CandidateStyle` 新增
  `HilitedLabelColor`，生成器写入 `hilited_label_color`，读取器兼容旧配置，
  四套主题与“首位高亮序号”调色盘同步接入；本机生成的青瓷主题为
  `0xFFFFFFFF`，与 `0xFF0F766E` 高光背景和独立候选文字颜色一致。
- 预览投影按 Weasel 实际绘制规则校准：候选和序号分别使用各自的 pt 字号
  并按 96/72 换算为 WPF DIP；候选使用 `FontFace`、序号使用
  `LabelFontFace`；序号与候选间距读取 `hilite_spacing`；高光内边距计入
  候选间距归一化 `max(candidate_spacing, hilite_padding * 2)` 和窗口内缩
  `max(margin, hilite_padding)`；最后一项不附加尾部间距；首位高光阴影
  使用 `hilited_candidate_shadow_color`。预览截图
  `artifacts\validation\settings-preview-v38.png` 实际显示青色高光、白色
  首位序号与正确字号层级。
- 初次打开记事本或新建输入会话误弹“中文/英文”的根因是 Lua
  `M.init()` 每次都写入模式状态文件，提示层把它当成模式切换。模式桥改为
  在 `M.init()` 只记录 `env.last_mode`，仅在 `ascii_mode` 的通知值与该基线
  不同时写入，并在相同值重复通知时直接返回。内嵌脚本与
  `Assets\decade_mode_bridge.lua` 增加一致性测试。
- 回归验证：新增 `WinImeNext.Settings.Tests`，覆盖预览序号/候选双颜色、
  pt 到 DIP、间距归一化、尾部间距；Core 9/9、Settings.Core 38/38、
  Settings 预览投影 4/4，完整解决方案 0 警告、0 错误。
- 发布物为 `artifacts\publish\DecadeIME-v38` 与
  `DecadeIME-v38-win-x64.zip`。应用 exe 83,498,247 bytes，SHA-256
  `22717169952DEA771349C7364CE77AC6591D77F30ED966ECD38776B9413DCB8E`；
  ZIP SHA-256
  `840A07817164C036793BB64F739A9A76B85B38C135CD3DCD3452193102F2D63F`；
  Lua 桥 SHA-256
  `1D50988087FC657C7C40B3B63913B75BDD9BF4AC836FC8B7E2589E55CD7FE5DD`。
- 本次当前终端为非管理员且系统 `sudo` 已禁用，因此未运行要求提权的完整
  `install.ps1`，也未改动 CLSID、Profile、Weasel 安装或机器级注册表。
  只通过当前用户可写路径部署：部署前备份
  `weasel.custom.yaml.before-v38-20261222-112526.bak` 与
  `lua\decade_mode_bridge.lua.before-v38-20261222-112526.bak`；用 Core CLI
  `migrate` 重写用户配置、`install-bridge` 更新 Lua，再执行官方
  `WeaselDeployer.exe /deploy`（退出码 0），更新安装目录与桌面两个 exe
  并核对哈希一致。`verify-deployment.ps1 -PackageDirectory
  artifacts\publish\DecadeIME-v38 -IncludeRuntimeState` 全部通过，记录为
  `artifacts\validation\verify-deployment-v38.txt`。
- 提示层实测：新建空白记事本后模式状态文件仍为 `chinese`、时间戳保持
  11:05:04 不变，截图 `notepad-new-session-v38.png` 底部无误弹提示；
  主动切换到英文后状态才写入 `english`，截图
  `mode-overlay-en-v38.png` 显示“英文”，随后
  `mode-overlay-en-faded-v38.png` 确认完全淡出；对同一活跃会话切回中文后
  状态写入 `chinese`，`mode-overlay-zh-v38.png` 显示“中文”，
  `mode-overlay-zh-faded-v38.png` 确认淡出，最终保持中文。WeaselServer
  与模式提示进程均在运行。

## 2026-12-22 v39 设置中心与后台服务修正

- 实时预览从可滚动页面中移出，固定在右侧内容区顶部；下方页面独立滚动，
  切换外观、候选布局、快捷键和剪切板时预览保持可见。预览底部配色标识
  由 `winime_next` 改为 `DecadeIme`，读取器继续兼容旧标识并迁移。
- 设置中心颜色页把“拼音文字”和“拼音背景”提升到主颜色区。拼音文字同时
  写入 `text_color` 与 `hilited_text_color`，加载时读取
  `hilited_text_color`；拼音背景写入 `hilited_back_color`。安装脚本不再
  强制覆盖这三项，用户后续调整可保留。
- 新增“快捷键”导航与页面，可开关方向键和逗号/句号翻页；方向键默认开启。
  候选数量和翻页键改为写入 `%APPDATA%\Rime\rime_ice.custom.yaml` 的
  `menu/page_size` 与 `key_binder/bindings/+`，不再写入 Weasel 的样式补丁。
  修复旧配置混合 CRLF/LF 时遗留重复桥接条目的问题，清理逻辑幂等。
- Weasel 配置改为 `display_tray_icon: false`：后台服务静默常驻、不在托盘
  显示图标，因此不再有退出托盘图标就停掉输入引擎的问题。部署脚本确保
  `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run\WeaselServer` 启动项
  存在并启动服务；这是后台常驻进程，并非无进程实现。
- 新增 `scripts\brand-weasel-server.ps1`，仅接受原版
  `WeaselServer.exe` 哈希 `EED64F58B5D194C0154AA5D1D1F303C01B35711E7CA990FF3F64DCEC23E1DE07`，
  备份为 `.decadeime-original` 后，将偏移 `0x185B18` 的 UTF-16
  “小狼毫”原位替换为“十年”，修补后哈希
  `54DC3C61E25F801CFCAFC82AE511FAEC3B62B2C7841962F1AA43BE76840E98A9`；
  重复运行校验后跳过。本机已修补并回读字节为 `十年`。
- 回归验证：Core 9/9、Settings.Core 47/47、Settings 预览 4/4，完整解决
  方案 0 警告、0 错误，全部部署脚本解析通过。发布为
  `artifacts\publish\DecadeIME-v39` 与 `DecadeIME-v39-win-x64.zip`；
  应用 exe 83,500,357 bytes，SHA-256
  `48582EC42ED5FFE5592E40EE3257EDF0F3B2089EEB2CF97D724D290F41F7AF57`。
- 本机部署：Core CLI `migrate` 重写配置；`WeaselDeployer.exe /deploy`
  退出码 0；安装目录与桌面 exe 均与发布哈希一致。回读
  `weasel.custom.yaml` 为 `color_scheme: "DecadeIme"`、
  `display_tray_icon: false`、无旧 `menu` 块；`rime_ice.custom.yaml`
  只有一份模式桥接和一份偏好块，候选数 8；编译后的
  `build\rime_ice.schema.yaml` 为 `page_size: 8` 且包含 Up/Down 绑定，
  `build\weasel.yaml` 为 `display_tray_icon: false`。`WeaselServer` 与
  `--mode-overlay` 均在运行，`verify-deployment.ps1 -IncludeRuntimeState`
  全部通过。未改动 CLSID/Profile 或重新安装 Weasel。
- 当前会话没有可用的 GUI 自动化，未把配置回读和进程状态冒充真实悬停或
  实际按键截图验证；托盘的“十年”提示和上下键翻页仍需用户在实际输入时
  确认一次。

## 2026-12-22 v40 更多状态色实际生效

- 用户截图中“更多状态色”五项看似无效的根因分别是：预览没有注释文本和
  注释颜色投影；当前 `shadow_radius` 为 `0` 时 Weasel 按源码规则不绘制
  任何阴影；`label_color` 只作用于第 2 个起的普通序号，首位由
  `hilited_label_color` 单独控制。配置写入与 Rime 编译产物本身一直正确，
  不是 YAML 未保存。
- `CandidateStyle`、YAML 读写和主题调色补齐 Weasel 0.18 已支持的
  `candidate_shadow_color`（普通候选阴影），不再误把候选框整体
  `shadow_color` 用于普通候选。设置中心“更多状态色”现在包含：普通序号
  （第 2 个起）、普通注释、首位注释、候选框阴影、普通候选阴影、首位候选
  阴影，并把“阴影半径”移到该组顶部并写明半径大于 0 才绘制。
- 预览候选新增注释 `TextBlock`，使用 `comment_font_face` 和
  `comment_font_point`；首位显示高亮注释色，第二位显示普通注释色，其余
  无注释候选展示普通序号色。固定预览区移除横向滚动条，候选按真实横排
  宽度约束自动换行，八项示例在默认窗口下完整可读。
- 交互修正：当阴影半径为 0 且用户为候选框、普通候选或首位候选选择/输入
  非全透明阴影色时，设置中心自动把半径设为 4 以显示效果；之后仍可手动调
  回 0 关闭。该逻辑由 `ShouldEnableShadowRadius` 纯函数覆盖测试。
- 真实窗口验证：`PrintWindow` 截图
  `artifacts\validation\settings-v40-printwindow2.png` 显示首位/普通注释
  双颜色与换行预览；`settings-v40-more-colors.png` 显示新增控件完整布局；
  通过 UI Automation 在真实“普通候选阴影”输入框写入 `#80FF0000` 后，
  阴影半径从 0 自动变为 4，`settings-v40-shadow-live.png` 可见候选框整体
  与首位候选的阴影预览。测试后已恢复原粉色高光、`shadow_radius: 0` 配置，
  未把测试配色留在用户配置。
- 回归验证：Core 9/9、Settings.Core 47/47、Settings 预览投影 7/7，完整
  解决方案 0 警告、0 错误。发布物为 `artifacts\publish\DecadeIME-v40` 与
  `DecadeIME-v40-win-x64.zip`；应用 exe 83,501,543 bytes，SHA-256
  `F9030D7A37BE51E24E3C06BC2D1C221E7237D5E5AC2465D67E2B7DA6BEF53FA6`；
  ZIP SHA-256
  `4B9428D74A9AF3DFD7D72F48D5CE89867379BBD399C93E22A5D4A850C52E67C7`。
- 当前用户部署：Core CLI `migrate` 重写配置并保留备份，
  `WeaselDeployer.exe /deploy` 退出码 0；安装目录与桌面 exe 哈希均与
  发布物一致。`verify-deployment.ps1 -IncludeRuntimeState` 全部通过，记录
  为 `artifacts\validation\verify-deployment-v40.txt`；回读
  `build\weasel.yaml` 含 `candidate_shadow_color`、两种注释色、普通/高亮
  序号色、候选框阴影、普通/高亮候选阴影与 `shadow_radius: 0`。未重新安装
  Weasel，未改动 CLSID/Profile，`WeaselServer`、模式提示层和设置中心均在
  运行。

## 2026-12-22 v41 可用的英语短译与自定义英文上屏

- 用户截图确认旧版把 CC-CEDICT 原始 `comment` 原样显示，出现
  `CL:…`、`used in…`、多义项整段文本，且实时预览仍是拼音。该数据不再
  使用。离线短译表从 CC-CEDICT 重新筛选并人工补充，只保留一个可直接使用
  的短表达；最终 96,520 条、2,164,150 bytes。抽检确认没有长度超过 32
  字符的释义、分号多义项、`CL:`、`used in`、`surname`、方括号或括号说明。
  代表性结果：`等一等 → hold on`、`或者 → or`、`内容 → content`、
  `人工智能 → AI`、`量子力学 → quantum mechanics`、`心肌梗死 →
  myocardial infarction`、`尽职调查 → due diligence`、`回归测试 →
  regression testing`。CC-CEDICT 的署名、修改说明和 CC BY-SA 4.0
  许可文本已写入 `THIRD-PARTY-NOTICES.md` 与发布目录的
  `licenses\cc-cedict`。
- Lua 过滤器只附加短译；设置中心实时预览改为同一组英文短译。Weasel
  0.18 的注释只能绘制在候选词右侧，不能单独移到右下角，因此采用固定
  右侧、底部对齐的弱化样式：`Segoe UI Semilight`、10 pt、普通注释
  `#8064748B`、首位注释 `#CCFFFFFF`。实时预览同步使用该字体、字号、
  颜色与底部对齐。候选框最大宽度继续为 `max_width: 0`，随内容自动调整。
- 设置中心“快捷键”页新增可编辑的“英文注释上屏”输入框，默认
  `Control+Alt+Return`，写入 `editor/bindings/<快捷键>: commit_comment`；
  关闭“显示英语候选注释”时只把两种注释色写为全透明，短译仍保留给
  `commit_comment`，因此隐藏释义不会破坏英文上屏。rime-ice 源方案自带的
  旧 `Control+Shift+Return` 绑定会与自定义键重复，当前用户方案中已备份并
  移除该旧条目，编译后的 `build\rime_ice.schema.yaml` 只保留
  `Control+Alt+Return`。
- 安装/验证脚本补齐短译 Lua、短译表和过滤器/快捷键配置的复制与校验；
  `RimeEnglishGloss.Install` 同时安装 Lua 与 TSV。`install.ps1` 仅更新当前
  用户 Rime 文件，不注册 CLSID/Profile、不重装 Weasel。剪切板保存位置被
  旧测试临时目录污染的问题已恢复，原记录已迁移到
  `%APPDATA%\WinImeNext\clipboard-memory.dat`，位置文件指向正式目录。
- 回归验证：Core 9/9、Settings.Core 49/49、Settings 预览 7/7；完整解决
  方案 0 警告、0 错误。发布物 `artifacts\publish\DecadeIME-v41` 与
  `DecadeIME-v41-win-x64.zip`；应用 exe 85,170,357 bytes，SHA-256
  `DB7ADA0A4B9C1CBE083EBC857CDF70A62C7311DDEECF38011EC2EB7484967FB1`；
  ZIP SHA-256
  `1F858E99C7B097ABD57F834C5F591D87738B9696A512801A28E32712F926B213`；
  短译表 SHA-256
  `6A37479F29ACC3DFA0F09F03504B55298253A59D1192BDB63849651F93C6CF0A`。
- 本机当前用户部署：已更新 `%APPDATA%\Rime\lua\decade_en_gloss.lua` 与
  `.tsv`，官方 `WeaselDeployer.exe /deploy` 退出码 0；安装目录与桌面
  exe 均与发布物哈希一致，`WeaselServer` 和模式提示层在运行。
  `verify-deployment.ps1 -IncludeRuntimeState` 全部通过，记录为
  `artifacts\validation\verify-deployment-v41.txt`。本轮没有 GUI 自动化，
  未把配置回读冒充实际按键验证；英文短译视觉效果与
  `Control+Alt+Return` 上屏仍需在实际候选中确认一次。

## 2026-12-22 v42 英语短译扩词

- 用户截图中的 `地方、豆腐、对方、东方、得分、大幅、答复、对付` 已全部
  补齐，分别对应 `place`、`tofu`、`the other person`、`east`、`score`、
  `substantially`、`reply`、`handle`。旧版缺口根因是同一词的 CC-CEDICT
  多条记录被“最短片段优先”错误去重，且部分带括号的记录被整条跳过。
- 短译表从 96,520 条扩至 135,046 条：二字词 74,932 条、三字词 28,690
  条、四字及以上 31,402 条，另有 7,073 个单字。已覆盖 rime-ice 四套
  词库中的 86,695 个词头，约占 1,862,126 个不重复词头的 4.66%；剩余
  大多数是低频专名、长尾实体和没有可靠英文对照的词条，没有用猜测或
  中文解释填充。基础词库二字词覆盖约 33%，三字词约 9.5%。
- 新增可重复脚本 `scripts\build-english-gloss.ps1`，从 CC-CEDICT 与
  rime-ice 词库重建短译表，保留人工覆盖并剔除 `CL:`、`used in`、
  `variant of`、`surname`、括号说明、分号多义项与超长文本。最终质量检查：
  135,046 条中长度超过 32 字符、分号多义项、词典标签、括号说明均为 0。
  新增专业术语示例：`深度学习 → deep learning`、`自然语言处理 →
  natural language processing`、`负载均衡 → load balancing`、`物联网 →
  Internet of things`、`区块链 → blockchain`、`软件测试 → software
  testing`、`回归分析 → regression analysis`。
- 回归验证：Core 9/9、Settings.Core 49/49、Settings 预览 7/7；完整解决
  方案 0 警告、0 错误。发布物 `artifacts\publish\DecadeIME-v42` 与
  `DecadeIME-v42-win-x64.zip`；应用 exe 85,991,907 bytes，SHA-256
  `018B00B31BAA8EA9654CA3F61D1D3DBF50FC2E575DFCC8EBC81924848945641F`；
  ZIP SHA-256
  `F5A56564F75FCDCA3A4323EC2BBC6467E47F11774EFD4A4027F4028AA35F27BA`；
  短译表 SHA-256
  `57EFE01470F67E2E33A4C6656378B19BBC44B46FD42B6DCC2C7531C928260171`。
- 当前用户部署完成：`WeaselDeployer.exe /deploy` 退出码 0，Rime 中短译表
  哈希与发布物一致；安装目录与桌面 exe 哈希均与 v42 一致，`WeaselServer`
  与模式提示层在运行。`verify-deployment.ps1 -IncludeRuntimeState` 全部
  通过，记录为 `artifacts\validation\verify-deployment-v42.txt`；设置中心
  实拍为 `artifacts\validation\settings-v42-printwindow.png`。外部补充
  词频源在当前网络连接被重置，本轮未引入第三方词频数据。

## 2026-12-22 v43 设置中心窗口与单行预览

- 标题栏不再重复铺直角背景，窗口轮廓改为 `14,14,10,10` 圆角，关闭
  按钮悬停区域也沿用右上圆角；最大化时统一回到直角，避免圆角遮挡屏幕
  边缘。
- 无边框透明窗口通过 `WM_NCHITTEST` 补齐四边和四角共八个原生缩放
  命中方向，边沿命中区为 8 DIP；拖动窗口边缘可改变大小，原有标题栏
  拖动和双击最大化保留，最大化时不暴露缩放边缘。
- 实时预览改用横向 `StackPanel` 并使用 `DownOnly` 的等比 `Viewbox`：
  所有候选始终保持一行，空间不足时字号、间距、边框、高亮和注释一起
  缩小；空间充足时不会放大或改变用户设置。
- 完整解决方案 0 警告、0 错误；Core 9/9、Settings.Core 49/49、
  Settings 19/19 通过，其中新增八方向缩放命中与最大化屏蔽测试，预览
  测试改为验证横向面板。发布物为 `artifacts\publish\DecadeIME-v43`
  与 `DecadeIME-v43-win-x64.zip`；应用 exe 85,992,750 bytes，SHA-256
  `0E8AE87A37B7E62F2F4BF3B38B0825B5F7E822BFC6AA1121B7148A3C7E8D886E`；
  ZIP SHA-256
  `0872D09F99E0AE1E40C004437B42FFF011BE536340DFEC4E250F50772F3909AE`。
- 当前用户安装目录与桌面 exe 哈希均与 v43 一致；模式提示层与设置中心
  已启动，未改动 CLSID、Profile、输入法配置或英文短译表。部署复核记录
  为 `artifacts\validation\verify-deployment-v43.txt`。真实窗口实拍
  `artifacts\validation\settings-v43-printwindow.png` 确认顶部圆角与六项
  单行预览；将同一窗口缩至最小宽度后的实拍
  `artifacts\validation\settings-v43-narrow.png` 确认预览等比缩小且仍为
  单行。原生命中测试记录为
  `artifacts\validation\verify-settings-window-v43.txt`：八方向返回值全部
  正确，内部保持普通命中，真实 `SetWindowPos` 缩窄与恢复均成功。

## 2026-12-22 v48 英文上屏与短译覆盖修复

- 英文上屏的真实故障拆成两层处理。Windows CTF 用户热键表中两条
  `Ctrl+Space` 记录会抢先切到英文模式，原值已备份到
  `artifacts\validation\ctf-hotkeys-before-decadeime-20261222-182429.json`；
  随后在 Rime 处理器前确认 `Control+space` 只提交当前候选英文并清除组合，
  不修改 `ascii_mode`。真实 librime 探针输出 `commit=hello`、
  `after=composing=0 ascii=0`。
- 候选过滤器不再修改 `get_genuine().comment`，改用
  `ShadowCandidate(cand, cand.type, cand.text, gloss)` 把短译带入最终候选。
  旧实现会被后续滤镜重建候选并丢掉注释，这是“配置正确但候选没有短译”的
  直接原因。新增 `decade_en_phrases.lua` 与 110 条精确拼音短语表，解决
  `pin_cand_filter` 只能重排已有候选、不能创造 `我很累`/`洗手间在哪里`
  等真实首选的问题；旧的两条无效 pin 已从当前方案和生成配置中移除。
- 日常口语与问句人工短译覆盖新增到 491 条人工条目；重建后的短译表为
  137,360 条、3,105,283 bytes。重新跑 145 条生活输入的真实候选探针，
  首选短译缺口从 42 条降到 0 条。代表性结果：
  `wohenlei → 我很累 / I'm tired`、`nihaoma → 你好吗 / how are you?`、
  `heshui → 喝水 / drink water`、`huanyifu → 换衣服 / change clothes`、
  `kebukeyi → 可不可以 / can I?`、`nengbuneng → 能不能 / can you?`。
- 部署代码同步补齐：`RimeEnglishGloss.Install` 安装短语翻译器与短语表；
  `RimePreferences` 写入短语翻译器并保留 `Control+space` 作为英文上屏键；
  `install.ps1`、`publish.ps1`、`verify-deployment.ps1` 增加资产哈希与
  配置校验；安装脚本会保留用户自定义的英文上屏快捷键，不再强制覆盖为
  旧默认 `Control+Alt+Return`。`ShortcutCapture` 也会把旧截断值迁移到
  `Control+space`。
- 验证：Settings.Core 53/53、Core 9/9、完整解决方案构建 0 警告 0 错误；
  `RimeKeyProbe --with-modifier`、145 条 `RimeCandidateProbe` 与真实
  WinForms 文本框 `ImeTextBoxProbe` 均通过。文本框输入 `wohenlei` 后按
  `Ctrl+Space`，实际输出 `I'm tired`；另一次 `nihao` 输出 `hello`，
  两次状态均为 `activated=True foreground=True`。
- 发布物：`artifacts\publish\DecadeIME-v48` 与
  `DecadeIME-v48-win-x64.zip`。应用 exe 86,038,349 bytes，SHA-256
  `46D947AA0521853FD8932E6F1717489F3B30468232D25CA10EFC3BA829048854`；
  ZIP SHA-256
  `FC7DBEAF71D4DF9BBE7E265B6C57A989AA1A4CB5155F5C63C7582FD352D34D93`；
  短译表 SHA-256
  `B47AAF486791D7DDEBA9B7B81FDFF17885F2153C575937566C23EFEB512DBD08`。
- 当前用户部署：已同步 `%LOCALAPPDATA%\DecadeIME\十年输入法.exe`、桌面
  `十年输入法.exe` 与 `%APPDATA%\Rime\lua` 全部短译/短语资产，三者 exe
  哈希与 v48 一致；`WeaselDeployer /deploy` 退出码 0，
  `verify-deployment.ps1 -IncludeRuntimeState` 全部通过，记录为
  `artifacts\validation\verify-deployment-v48.txt`。本轮没有重新执行会
  注册 TSF/语言 Profile 的 `install.ps1` 安装段，也没有修改 CLSID；
  当前已注册的十年输入法 Profile 继续使用更新后的 Rime 资产。

## 2026-12-22 v49 短译质量与常见词补全

- 修复 `时代 → Time, US weekly news magazine` 的根因：CC-CEDICT 先给出
  专名 `Time` 杂志，旧生成器直接取第一条；同时修复 `速度` 因首条释义含
  分号被整条丢弃的问题。生成器现在优先选择无分号、无逗号、长度不超过
  24 字符的普通词义，并明确排除百科式专名描述。全表最终质量检查：
  含逗号/分号或超过 24 字符的条目为 0。
- 增加并固化常见生活、工作、医疗、交通、家庭、科技词的人工覆盖；
  当前短译表 135,374 条、2,914,768 bytes。关键结果：
  `速度 → speed`、`时代 → era`、`随便 → casual`、`随意 → casual`、
  `手段 → method`、`深度 → depth`、`测试 → test`、`健康 → health`、
  `药品 → medicine`、`药店 → pharmacy`、`症状 → symptom`。
- 真实候选探针重新覆盖 167 个常见输入：首选候选缺失短译为 0，
  含逗号/分号或超过 24 字符的首选短译为 0。真实 WinForms 文本框
  `sudu` + `Ctrl+Space` 输出 `speed`；`shidai` + `Ctrl+Space` 输出
  `era`；两次均 `activated=True foreground=True`。
- 新增 Settings.Core 回归测试 `CommonWordGlossesAreConciseAndAvoidEncyclopediaDescriptions`；
  Settings.Core 54/54、Core 9/9、完整解决方案构建 0 警告 0 错误。
  发布物为 `artifacts\publish\DecadeIME-v49` 与
  `DecadeIME-v49-win-x64.zip`；应用 exe 85,905,804 bytes，SHA-256
  `40226D03F5E4933A7ACF1B117BA09F8E563495857255F6CE9CA4D44173F7D299`；
  ZIP SHA-256
  `C28E5782ECEB0EEAAD5137160B3B981260443947763E34AFAB2FC154D641ED10`；
  短译表 SHA-256
  `0796E9BA41E30098D35DB4D87CB4058A17A970EF1D10C74213D5F28D0A71A3A1`。
- 当前用户已同步 `%LOCALAPPDATA%\DecadeIME\十年输入法.exe`、桌面 exe
  与 Rime Lua/TSV 资产，哈希均与 v49 发布物一致；
  `verify-deployment.ps1 -IncludeRuntimeState` 全部通过，记录为
  `artifacts\validation\verify-deployment-v49.txt`。探针与文本框记录：
  `artifacts\validation\candidate-probe-v49-common-167.tsv`、
  `artifacts\validation\textbox-probe-v49-sudu.txt`、
  `artifacts\validation\textbox-probe-v49-shidai.txt`。

## 2026-12-22 v50 固定候选高亮与英文上屏快捷键

- 候选导航固定为 `Ctrl+←/→`：Rime 配置写入
  `selector/bindings/Control+Left: previous_candidate` 和
  `selector/bindings/Control+Right: next_candidate`。librime 默认会让
  navigator 处理 `Ctrl+←/→`，因此已验证编译后的方案把 selector 放在
  navigator 前，且实际按键只改变高亮候选，不改变拼音光标位置。
- 英文上屏固定为 `Ctrl+Space`，写入
  `editor/bindings/Control+space: commit_comment`、短译过滤器和
  `decade_en_gloss/commit_shortcut: "Control+space"`。旧版 `Alt+←/→`
  光标映射、`Alt+Return` 自定义英文上屏、`Ctrl+Space` 模式切换均被迁移
  删除；`Control_L/R` 固定写为 `unset_ascii_mode`，旧配置中的
  `ControlModeSwitch` 读取后强制为 `false`。
- 设置中心“快捷键”页移除了可编辑英文快捷键和模式切换冲突项，新增
  “固定快捷键”说明，文案使用 `Ctrl`，明确普通 `←/→` 与小键盘方向键仍
  移动拼音光标；窗口外轮廓圆角统一收紧为 10px。
- 回归验证：Core 9/9、Settings.Core 54/54、Settings 22/22，完整解决方案
  0 警告 0 错误。真实 librime 探针
  `tools/RimeKeyProbe --candidate-navigation --input shihou --expect "after the event"`
  确认高亮 0→1→0、拼音光标保持 7，随后提交 `after the event` 且
  `ascii=0`；`--plain-caret` 确认普通 `←` 把光标从 7 移到 6，普通 `→`
  恢复 7，高亮始终为 0。真实 WinForms 文本框输入 `shihou`、按
  `Ctrl+→` 再按 `Ctrl+Space`，实际写入 `after the event`，状态为
  `activated=True foreground=True`。
- 发布物为 `artifacts\publish\DecadeIME-v50` 与
  `DecadeIME-v50-win-x64.zip`；应用 exe 85,905,174 bytes，SHA-256
  `9D740C289BA91DE88614C13A3AF1ED3F4430677269DECF1F213BA935A052388A`；
  ZIP SHA-256
  `82016F2DE4F7B80D2036DCB19074E05B914F2902DBB392E7E9E20A012430091C`。
  当前用户已同步 `%LOCALAPPDATA%\DecadeIME\十年输入法.exe` 与桌面 exe，
  两者哈希与 v50 一致；当前用户 Rime 配置已迁移并由
  `WeaselDeployer.exe /deploy` 编译，`verify-deployment.ps1 -IncludeRuntimeState`
  全部通过，记录为 `artifacts\validation\verify-deployment-v50.txt`。
  设置中心实拍为 `artifacts\validation\settings-v50-shortcuts.png`。

## 2026-12-22 v51 设置中心预览与导航收尾

- 设置中心移除快捷键页标题下方的重复说明，以及“固定快捷键”卡片
  底部的普通方向键和小键盘方向键说明；固定快捷键表格本身保留。
- 实时预览只在“外观”和“候选布局”页显示；“快捷键”和“剪切板”页
  使用 `Collapsed` 完全收起，不保留空白占位。页面显示规则提取为
  `MainWindow.PageShowsPreview`，并新增 5 条回归数据行覆盖四个导航页
  与空标题。
- 外观与候选布局页的实时预览改为 180ms 淡入与 220ms 上移 8px 的
  组合过渡；下方滚动区顶部增加 64px 多段透明渐隐，滚动内容从预览
  下缘柔和显现。预览卡片内删除重复的“始终跟随下方设置”和方案名。
- 验证：Core 9/9、Settings.Core 54/54、Settings 27/27，完整构建
  0 警告 0 错误。UI Automation 与实际截屏确认外观、候选布局页
  `preview=True`，快捷键、剪切板页 `preview=False`，两处旧文案均不存在；
  截图为 `artifacts\validation\settings-v51-appearance-top.png`、
  `settings-v51-appearance-scrolled.png`、`settings-v51-layout.png`、
  `settings-v51-shortcuts.png`、`settings-v51-clipboard.png`。
- 发布物为 `artifacts\publish\DecadeIME-v51` 与
  `DecadeIME-v51-win-x64.zip`；应用 exe 85,905,239 bytes，SHA-256
  `10EB6410E1DF6D66AF98C2178907FAB1638FE3B18804256F70A9B59790BF5A07`；
  ZIP SHA-256
  `F5276001893B6599039C6D817E4B2CF29A49F11FFCD7773A51B4EB20D6C5A1C1`。
  已同步 `%LOCALAPPDATA%\DecadeIME\十年输入法.exe` 与桌面 exe，两者
  哈希与 v51 发布物一致；`verify-deployment.ps1 -IncludeRuntimeState`
  全部通过，记录为 `artifacts\validation\verify-deployment-v51.txt`。
  本轮未重新注册 CLSID/Profile，也未执行输入法安装或更改系统语言状态。

## 2026-12-22 v52 实时预览清晰度修复

- 修复实时预览候选词发虚：移除会整体缩放文字的 `Viewbox`，预览现在按
  可用宽度直接重新排版，并按同一比例调整字号、间距、圆角和阴影；默认
  宽度下保持 14pt 原字号，不把文字缩成位图。
- 外框阴影与候选背景阴影移到不含文字的独立绘制层；文字保留原生 WPF
  排版与显示模式，不再随阴影进入离屏栅格化。候选背景、外框、高亮与
  注释仍按用户设置实时呈现。
- 验证：Core 9/9、Settings.Core 54/54、Settings 28/28，完整构建
  0 警告 0 错误。实际运行截屏确认默认预览字号、宽度与笔画清晰度恢复，
  展开外观页时预览保持清晰；对照记录为
  `artifacts\validation\settings-v52-default-preview.png`、
  `settings-v52-expanded-appearance.png`、`settings-v52-final-preview.png`。
- 发布物为 `artifacts\publish\DecadeIME-v52` 与
  `DecadeIME-v52-win-x64.zip`；应用 exe 85,905,909 bytes，SHA-256
  `C484DFE16D0F971496D738EAF9DE48556470EF759E36AAE2A5923472A9CA546B`；
  ZIP SHA-256
  `08206CA6297A17C06E5C1AD02D2C675853D50F5C5C74BF459EBDDA90B434343E`。
  已同步 `%LOCALAPPDATA%\DecadeIME\十年输入法.exe` 与桌面 exe，两者
  哈希与 v52 发布物一致；`verify-deployment.ps1 -IncludeRuntimeState`
  全部通过，记录为 `artifacts\validation\verify-deployment-v52.txt`。
  本轮未重新注册 CLSID/Profile，也未执行输入法安装或更改系统语言状态。

## 2026-12-22 v53 英文上屏快捷键迁移为 Ctrl+↑

- Windows 的 `Ctrl+Space` 输入语言/输入法切换会与英文上屏争抢按键。
  将固定英文上屏快捷键从 `Control+space` 迁移为 `Control+Up`：
  `RimePreferences.EnglishCommitShortcut`、生成的
  `editor/bindings/Control+Up: commit_comment` 与
  `decade_en_gloss/commit_shortcut: "Control+Up"`、安装脚本、
  部署校验和设置中心“固定快捷键”说明同步更新；旧
  `Control+space` 绑定会被迁移移除。
- 验证：Core 9/9、Settings.Core 55/55、Settings 28/28，完整解决方案
  0 警告 0 错误。真实 librime 探针
  `RimeKeyProbe --input nihao --expect hello --commit-key Up --with-modifier`
  输出 `commit=hello`、`after=composing=0 ascii=0`；
  `--candidate-navigation` 确认 `Ctrl+→/←` 只移动高亮候选且光标保持
  7，随后 `Ctrl+↑` 提交 `after the event` 并保持 `ascii=0`。真实
  WinForms 文本框探针 `ImeTextBoxProbe ... nihao --commit-up` 实际得到
  `hello`，状态为 `activated=True foreground=True`。
- 发布物为 `artifacts\publish\DecadeIME-v53` 与
  `DecadeIME-v53-win-x64.zip`；应用 exe 85,905,904 bytes，SHA-256
  `E1820A63E951D97B38EE5AE164F1046533F38F30010714D13610248268181B91`；
  ZIP SHA-256
  `89FFA51A72D9B49CA121C879A8E1C9EBCD049F24DF5A1436891654403D5D0A62`。
  当前用户 Rime 配置已备份并迁移，`WeaselDeployer /deploy` 退出码 0，
  编译方案包含 `Control+Up`；`%LOCALAPPDATA%\DecadeIME\十年输入法.exe`
  与桌面 exe 哈希均与 v53 一致，`verify-deployment.ps1 -IncludeRuntimeState`
  全部通过，记录为 `artifacts\validation\verify-deployment-v53.txt`。
  本轮未重新注册 CLSID/Profile，也未修改 Windows 热键或输入语言状态。

## 2026-12-22 v55 纯离线中译英运行时与发布物

- 接入用户下载的 `D:\Treasure\models` 模型：来源
  `manancode/opus-mt-zh-en-ctranslate2-android`，INT8 CTranslate2 转换
  自 `Helsinki-NLP/opus-mt-zh-en`，许可证按较保守的 CC-BY-4.0 随包保留。
  `model.bin`、`source.spm`、`target.spm`、`config.json`、
  `shared_vocabulary.json`、`tokenizer_config.json`、`vocab.json` 七个
  关键文件与已验证副本的 SHA-256 全部一致。
- 推理前手动追加 `</s>`，修复 Android 仓库缺少 `add_source_eos` 导致的
  重复解码问题。精简翻译器载荷为
  `artifacts\downloads\translator-payload-v55`，255 个文件、
  157,368,629 bytes，其中模型相关 82,484,316 bytes、Python/
  CTranslate2/SentencePiece 运行时 74,872,777 bytes；没有 `.pyc` 或
  `__pycache__`。运行时完全离线，无 HTTP、无端口监听、无云端 API。
- 隔离推理与队列验证通过：`等一等 → wait a minute`、`或者 → or`、
  `速度 → speed`、`时代 → times`、`内容 → contents`、
  `我马上回来 → I'll be right back`、`云计算 → cloud computing`、
  `心肌梗死 → myocardial infarction`、`山东科技大学 → Shandong University of Technology`；
  最终发布目录 `translator\` 的 `--once` 队列测试退出码 0，状态为
  `ready`，缓存成功写入。
- 完整构建 0 警告 0 错误；Core 9/9、Settings.Core 55/55、Settings
  28/28。隔离 librime 探针在恢复隔离目录的 `build` 缓存后通过：
  `nihao` 经 `Ctrl+↑` 提交 `hello`，`after=composing=0 ascii=0`。
- 修复发布与安装脚本的 Windows PowerShell 5.1 编码兼容性：给
  `publish.ps1` 和 `install.ps1` 补回 UTF-8 BOM，两个脚本均通过
  Windows PowerShell 5.1 语法解析；翻译器单项保护阈值为
  170,000,000 bytes，整包硬限制为 300,000,000 bytes。
- 发布物为 `artifacts\publish\DecadeIME-v55` 与
  `DecadeIME-v55-win-x64.zip`。发布目录 294,587,416 bytes（295 个文件，
  其中 translator 255 个文件），ZIP 217,556,354 bytes；应用 exe
  85,908,411 bytes，SHA-256
  `43211A62A7E812261B09B4121B4DD56DAF1B3E67193AC8A5EF998B3B15118BC1`；
  ZIP SHA-256
  `899C8270E55874E5ACAD904C8ED03C25138FE74B1D7C6F14B2278BA68C44EC71`；
  `release-manifest.json` SHA-256
  `8D27964EB01623B977C5B6454B50AFB79A34D9D5D75E4EE9D7AD7C45A43E6D8A`。
  `verify-deployment.ps1` 对发布目录全部通过，记录为
  `artifacts\validation\verify-deployment-v55.txt`。
- **尚未部署到当前系统**：未执行 `install.ps1`，未复制翻译器到
  `%LOCALAPPDATA%\DecadeIME`，未注册 CLSID/Profile，未安装输入法，也未
  修改系统语言或热键状态。

## 2026-12-22 v56 候选字体下拉精简为前 10 款

- 设置中心字体下拉不再枚举 Windows 全部系统字体；`FontCatalog` 现在固定
  保留前 10 款：微软雅黑、思源黑体、思源宋体、楷体、仿宋、宋体、等线、
  马善政毛笔楷书、站酷快乐体、站酷小薇体。
- 随包字体由 4 款精简为 3 款，移除 Long Cang/龙藏体及其随包许可证；
  安装脚本、发布脚本、第三方声明和部署说明同步更新。已保存但不在前 10
  款的旧字体仍通过 `FontCatalog.Ensure` 插入当前选择，不会被静默替换。
- 同时修复随包字体预览 `pack://` URI 在非 WPF Application 进程中构造失败
  的问题，改用已安装字体族名称解析。
- 验证：完整构建 0 警告 0 错误；Core 9/9、Settings.Core 55/55、
  Settings 30/30（新增字体目录排序与前 10 款约束回归测试）。
- 发布物为 `artifacts\publish\DecadeIME-v56` 与
  `DecadeIME-v56-win-x64.zip`。发布目录 285,973,769 bytes（293 个文件），
  ZIP 210,619,880 bytes；应用 exe 82,448,945 bytes，SHA-256
  `49EC64A23D21EB369424A5CD47C25A585E5BBECD64C176B3CD085141EBE95C0C`；
  ZIP SHA-256
  `EBFBC20E37A73B0D2B9E09E0D1E1337637E69871DDD2D9679054709D83A0BA6F`；
  `release-manifest.json` SHA-256
  `70E44BF160BCDCDD5D8C150BD690E7758872BD198ED12D1C2D782C73D0DA6E5D`。
  `verify-deployment.ps1` 对发布目录全部通过，记录为
  `artifacts\validation\verify-deployment-v56.txt`。
- 本轮已按用户要求对当前系统执行管理员覆盖安装（`install.ps1 -Force`，
  因首次 Weasel 安装器已完成而以 `-Resume` 续装）。本机
  `%LOCALAPPDATA%\DecadeIME\十年输入法.exe` 与桌面 exe 哈希均为
  `49EC64A2...C0C`，WeaselServer 品牌哈希为 `54DC3C61...A9`，Profile
  仍已注册并显示“十年输入法”；Long Cang 字体文件与注册项已从本机移除，
  翻译器 255 个文件、157,368,629 bytes、0 个 `.pyc`，后台以
  `pythonw.exe -B -S` 运行且状态为 `ready`。`verify-deployment.ps1
  -IncludeRuntimeState` 全部通过，记录为
  `artifacts\validation\verify-deployment-v56-runtime.txt`。本次覆盖安装没有
  更改用户词库、现有外观配置或系统输入语言设置。

## 2026-12-23 v59 图形化维护流程与本机覆盖部署

- 设置中心新增“输入方案”页：扫描用户 Rime 目录与小狼毫自带 data 目录中的 `*.schema.yaml`，按拼音、双拼、五笔、九宫格等分组展示并支持切换；当前方案置顶，保存 `default.custom.yaml` 后调用 `WeaselDeployer.exe /deploy`。`RimeSchemaPreferences` 负责读取、排序和写入 `schema_list`，外观保存同步所有已启用五笔/双拼方案的 `*.custom.yaml`。
- 安装与卸载改为统一风格的图形化维护窗口；`安装十年输入法.exe`、`卸载十年输入法.exe` 是 WinExe 启动器，通过 UAC 提权后打开维护界面，不再携带旧 `install.ps1`、`uninstall.ps1`、`launch-install.ps1`、`brand-weasel-server.ps1`，也不再改写 `WeaselServer.exe`。安装前校验发布清单哈希，卸载清理程序、字体、自有注册表项、Rime 数据，并可清除自定义剪切板保存目录中的 `clipboard-memory.dat`（不删除同目录其他文件）。
- 修复旧包将 `rime-wubi-master/`、`rime-pinyin-simp-master/` 目录型条目误判为无单一根目录的问题；安装前移除这两个旧误留目录，使五笔、五笔拼音、五笔繁体、反拼音方案落到 Rime 根目录。另修复覆盖程序时旧进程仍占用文件导致 80% 失败的问题：终止后等待进程退出，复制文件遇到短暂占用时重试。
- 验证：Core 9/9、Settings.Core 61/61、Settings 33/33；发布目录 v59 287,583,026 bytes，ZIP 212,909,033 bytes；应用 exe 82,469,354 bytes，SHA-256 `0F04C8B47AF4F65B2B4E1C483A4719242F3E70EB72A3B60539A232D913EA7FB7`；ZIP SHA-256 `DE0EF8D53058832F1FBADA5B16C8E991333D63B5322CEC81F3891E7D92641ABD`。
- 已按用户确认执行本机覆盖安装：`%LOCALAPPDATA%\DecadeIME\十年输入法.exe` 与桌面入口哈希均与 v59 一致；安装窗口实际显示“安装完成 100%”。运行状态确认 `weaselServerUnofficialPatched=false`、`weaselServerRunning=true`、`modeOverlayStartupRegistered=true`、`translatorWorkerReady=true`，模式提示进程 PID 17376、离线翻译器 PID 2180（状态文件 `ready pid=2180 threads=4`）、`WeaselServer` PID 6396；五笔/五笔拼音/五笔繁体/反拼音方案均已安装且 `wubiSchemasEnabled=true`、`shuangpinSchemasEnabled=true`。最终验证记录为 `artifacts\validation\verify-deployment-v59.txt`，安装完成截图 `artifacts\validation\installer-v59-complete.png`。

## 2026-12-23 v60 输入方案默认顺序调整

- 设置中心与安装器的方案顺序统一为：当前选中项置顶，其后固定为 `rime_ice`（拼音）、`wubi86`（五笔86）、`wubi_pinyin`、`wubi_trad`、`double_pinyin` 系列、`t9` 等。新增 `RimeSchemaPreferences.PreferredOrder`，`BuildInstallList`、`Save`、`SaveInstallList` 与 `MaintenanceService` 共用该顺序；设置中心保存和覆盖安装不再把五笔排回后面。
- 已按用户确认将本机 `%APPDATA%\Rime\default.custom.yaml` 改为 `rime_ice` 第 1、`wubi86` 第 2，随后执行 `WeaselDeployer.exe /deploy`（退出码 0）；`%APPDATA%\Rime\build\default.yaml` 的 `schema_list` 已核对为 `rime_ice, wubi86, wubi_pinyin, wubi_trad, double_pinyin...`。
- 验证：Core 9/9、Settings.Core 64/64、Settings 33/33；发布物 `artifacts\publish\DecadeIME-v60`，应用 exe SHA-256 `1B426E3AD2FDFBAA90339463A85F195E9D358EEE830FC360429F788E14A54C5A`；本机 `%LOCALAPPDATA%\DecadeIME\十年输入法.exe` 与桌面入口均同步为同一哈希，模式提示进程已用 v60 重启；`verify-deployment.ps1 -IncludeRuntimeState` 全部通过，记录 `artifacts\validation\verify-deployment-v60.txt`。本轮未重新注册 CLSID/Profile、未重新安装系统输入法。

## 2026-12-23 v61 设置中心输入方案页按部署顺序显示

- 修复 v60 仅修改 Rime `schema_list` 顺序、设置中心仍按分类展示导致五笔86被排到可见区域之外的问题。新增 `RimeSchemaPreferences.OrderForDisplay`，设置中心先读取 `default.custom.yaml` 的已部署顺序，再按该顺序展示方案，未列出的方案追加在后；说明文字同步改为“按当前部署顺序显示本机方案”。
- 已实际打开新版设置中心并核对“输入方案”页顶部顺序：雾凇拼音（当前）、五笔86、五笔拼音、五笔繁体、自然码双拼；截图记录 `artifacts\validation\settings-v61-schema-order.png`。本机 `default.custom.yaml` 与 `build/default.yaml` 均为 `rime_ice` 第 1、`wubi86` 第 2，`WeaselDeployer.exe /deploy` 退出码 0。
- 验证：Core 9/9、Settings.Core 65/65、Settings 33/33；发布物 `artifacts\publish\DecadeIME-v61`，应用 exe 82,470,524 bytes，SHA-256 `E5AB4F64DF5609C38744C2CF9ABA7F5FAC30D5D50AB7A09AFDD8FE5908BCC61A`；本机 `%LOCALAPPDATA%\DecadeIME\十年输入法.exe` 与桌面入口哈希一致，模式提示进程已用 v61 重启；`verify-deployment.ps1 -IncludeRuntimeState` 通过，记录 `artifacts\validation\verify-deployment-v61.txt`。

## 2026-12-23 v62 修复切换方案后候选数量回退为 8

- 现象：设置中心候选数量为 5，但切换到五笔再切回雾凇拼音后候选数变为 8。根因是 `rime_ice.custom.yaml` 增量更新时残留一个无起始标记的旧偏好块，其中末尾 `menu/page_size: 8` 覆盖了新写入的 5；`wubi86.custom.yaml` 等其他方案均为单一 5，故问题只在切回拼音时出现。
- 修复 `RimePreferences.Upsert`：在写入新块前循环清除完整重复块与无起始标记的孤立尾块（`RemoveOrphanedBlockTail` / `FindOwnedBlockStart`），并增加回归测试 `UpsertRemovesOrphanedPreferenceTailSoOldPageSizeCannotWin`，确保旧值不能覆盖当前候选数。测试：Core 9/9、Settings.Core 66/66、Settings 33/33。
- 已修复本机所有 `*.custom.yaml`：每个方案只有 1 个偏好块，`menu/page_size` 全为 5；执行 `WeaselDeployer.exe /deploy` 退出码 0，编译后的 `build/rime_ice.schema.yaml`、`build/wubi86.schema.yaml`、`build/wubi_pinyin.schema.yaml`、`build/wubi_trad.schema.yaml`、`build/double_pinyin.schema.yaml`、`build/double_pinyin_flypy.schema.yaml` 均为 `page_size: 5`。
- 发布物 `artifacts\publish\DecadeIME-v62` 与 `DecadeIME-v62-win-x64.zip`；应用 exe 82,470,818 bytes，SHA-256 `02DA5F7D4616D53F7E60C80BCE5443D40D1FA12A827F71C21EA529496D6E4CA0`；本机 `%LOCALAPPDATA%\DecadeIME\十年输入法.exe` 与桌面入口哈希一致，模式提示进程已用 v62 重启；`verify-deployment.ps1 -IncludeRuntimeState` 全部通过，记录 `artifacts\validation\verify-deployment-v62.txt`。

## 2026-12-23 v63 修复新机器设置中心图标空白

- 现象：新机器安装后，设置中心右上角最小化、最大化、关闭按钮和左侧导航图标消失。根因是这些图标使用 Unicode 私有码位并依赖 Windows 11 可选字体 `Segoe Fluent Icons`，目标机器未安装该字体时 WPF 只能渲染空白字形。
- 修复：在 `App.xaml` 中定义 8 个内置 `Geometry` 矢量图标，标题栏按钮、左侧五个导航项和维护窗口关闭按钮统一改用 `Path` 绘制；图标随程序本体加载，不再依赖任何图标字体或私有码位。`TitleBarIconStyle` 绑定按钮 `Foreground`，导航图标绑定模板 `Foreground`，保留悬停、选中及关闭按钮悬停反白效果。
- 已实际打开本机新版设置中心并截图核对：右上角三个按钮、左侧“外观 / 候选布局 / 快捷键 / 剪切板 / 输入方案”五个图标均清晰可见，当前选中项图标颜色与文字一致；证据 `artifacts\validation\settings-v63-icons.png`。
- 验证：Core 9/9、Settings.Core 66/66、Settings 33/33，共 108/108；发布物 `artifacts\publish\DecadeIME-v63`（287,585,400 bytes）与 `DecadeIME-v63-win-x64.zip`（212,911,822 bytes）；应用 exe 82,471,728 bytes，SHA-256 `87F83DC8BD2EAFE4634D12A65535AA4676FD99040F1C72CA0962B443B5CE87E3`；本机 `%LOCALAPPDATA%\DecadeIME\十年输入法.exe` 与桌面入口均同步为同一哈希；`verify-deployment.ps1 -IncludeRuntimeState` 通过，记录 `artifacts\validation\verify-deployment-v63.txt`。本轮未重新注册 CLSID/Profile、未重新安装系统输入法、未改动用户词库和配置。
