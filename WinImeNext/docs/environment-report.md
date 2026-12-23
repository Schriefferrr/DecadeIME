# 环境检查报告

盘点日期：2026-12-19。范围仅为当前开发工作站，不能替代清洁的 Windows
10/11 虚拟机基线。

## 实测环境

| 项目 | 结果 |
| --- | --- |
| 系统 | Microsoft Windows 11 专业版，x64 桌面 |
| 版本 | 10.0.26300，UBR 10251，DisplayVersion 26H2 |
| 处理器/内存 | 16 核、24 逻辑处理器；约 15.7 GB 物理内存 |
| 当前 PowerShell | 7.7.0；盘点宿主进程运行时 .NET 11.0.0 |
| 权限 | 账户属于 Administrators；诊断进程为中度完整性、非提升 |
| .NET Framework | v4.8.10008，Release 534296；x86/x64 运行时存在 |
| .NET SDK | 初始未安装；在 `artifacts/tooling/dotnet` 安装便携 8.0.428 |
| 原始编译工具 | 初始没有可用的独立 Visual Studio、Windows SDK、CMake 工具链 |
| 虚拟机/替代桌面 | 无 Windows 10 测试环境；WSL 未安装，不能替代 Win10 原生测试 |

PowerShell 的 .NET 运行时版本、便携 SDK 版本和诊断程序自身运行时是不同
对象。此处没有把 PowerShell 的 .NET 11 当作产品依赖。

## 官方 ABI 资料与工具

下载到忽略目录的官方 NuGet 包：

- `Microsoft.Windows.SDK.Win32Metadata 71.0.52-preview`：提取 WinMD；
- `Microsoft.Windows.SDK.CPP 10.0.26100.3916`：核对 `msctf.h`；
- `Microsoft.Windows.SDK.Win32Docs 0.1.42-alpha`：辅助核对 API 说明。

Microsoft Learn 网页在此网络多次超时、GitHub raw 连接重置，故直接使用
官方包的元数据与头文件。为解码 WinMD 联合类型，建立了 C# 检查器
`tools/WinmdInspector`；它是开发资料读取工具，不进入产品、不作为自研输入
逻辑。核心 IID、方法顺序、CLSID 和注册位置证据见测试计划。

## 已安装应用清单（仅盘点）

记事本、Edge、Chrome、VS Code、WorkBuddy、QQ、微信、Office 等存在安装
迹象。该清单只用于安排后续 P0/P1 兼容性工作，不代表版本匹配、自动化
可用、TSF 容器兼容或测试通过。未在本次工作中启动这些应用进行输入测试。

## 目标环境缺口

缺少 Windows 10 x64 与另一套干净 Windows 11 x64 可回滚环境；当前账号
虽然属于管理员组，进程并未提升，而且任务书禁止在日常工作站注册。
因此未运行 `RegAsm`、TSF Profile 注册、安装、反注册或驱动其他输入法。
诊断器在 HKLM/HKCU 的 32/64 位四种视图都未发现本项目 CLSID 与 Profile。
