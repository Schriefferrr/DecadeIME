# TSF API 验证与阶段 1 门槛

最后更新：2026-12-19。以下是技术验证计划和当前结果，不是自动安装器。
当前已在一次性 Windows 11 x64 虚拟机完成标准注册与激活验证；日常工作站
仍无注册，阶段 1 完整门槛仍未通过。

## 官方接口依据

用官方 WinMD 与 `msctf.h` 交叉核对，并由 `tools/WinmdInspector` 解码联合
类型。IID 使用连字符形式：

| 接口/对象 | IID/CLSID | 用途 |
| --- | --- | --- |
| `ITfTextInputProcessor` | `AA80E7F7-2021-11D2-93E0-0060B067B86E` | `Activate`、`Deactivate` |
| `ITfKeyEventSink` | `AA80E7F5-2021-11D2-93E0-0060B067B86E` | 焦点与按键回调 |
| `ITfThreadMgrEventSink` | `AA80E80E-2021-11D2-93E0-0060B067B86E` | 文档管理器/上下文事件 |
| `ITfSource` | `4EA48A35-60AE-446F-8FD6-E6A8D82459F7` | 线程事件订阅 |
| `ITfKeystrokeMgr` | `AA80E7F0-2021-11D2-93E0-0060B067B86E` | Key Event Sink 入口 |
| `ITfClientId` | `D60A7B49-1B9F-4BE2-B702-47E9DC05DEC3` | 从 CLSID 获取客户端 ID |
| TSF Thread Manager CLSID | `529A9E6B-6587-4F23-AB9E-9C7D683E3C50` | 系统实现，注册指向 `msctf.dll` |

`ITfKeystrokeMgr` 的校验方法序号：Advise=0、Unadvise=1，原始 vtable 表中
对应地址为 `3*IntPtr.Size`、`4*IntPtr.Size`。**产品仅调用强类型 RCW，
不保留诊断原始 vtable 路径。**

## 当前已运行的结果

在 `D:\CODEX\artifacts\validation` 保存构建、互操作输出和宿主冒烟记录。

| 检查 | 结果 | 证据边界 |
| --- | --- | --- |
| 解决方案构建 | 通过；7 个项目、0 警告、0 错误 | 不证明系统激活 |
| Core 单元测试 | 9 通过、0 失败 | 纯状态/日志，不是 TSF 输入测试 |
| `CoCreateInstance(ITfThreadMgr)` | `0x00000000` | 只确认线程管理器创建 |
| `ITfThreadMgr.Activate` | `0x00000000`；线程客户端 ID `0x20` | 不证明本项目服务已激活 |
| `ITfClientId.GetClientId` | `0x00000000`；服务客户端 ID `0x2` | 不证明 Profile 已注册 |
| 托管 CCW `QueryInterface` | 三个回调 IID 均 `0x00000000` | 不证明 TSF 中的对象身份与生命周期 |
| `AdviseKeyEventSink` | `E_INVALIDARG 0x80070057` | 隔离直接调用路径；没有成功订阅 |
| `ITfThreadMgr.Deactivate` | `0x00000000` | 自检线程生命周期正常结束 |
| 测试宿主启动/关闭 | 进程退出 0，窗口和 EDIT 句柄记录；`productModuleLoaded=false` | 只说明宿主自身可用；标准服务由独立 TSF 宿主加载 |
| 一次性 VM 注册/Profile 查询 | 本产品 CLSID/Profile/Category 已登记，备份可回滚 | 注册成功不等于输入链路通过 |
| 标准 TSF 激活 | 成功；`AdviseKeyEventSink`、`AdviseThreadMgrEventSink`、`Activate` 均 `S_OK` | 当前证据来自一次性 Windows 11 x64 VM |
| 文档上下文 | `OnInitDocumentMgr`、`OnPushContext` 成功 | 尚未覆盖真实按键、焦点离开和完整停用 |
| VM 日志可靠性 | 最新 TSF 日志 21 行、0 行 JSON 损坏 | 同 PID 多实例并发写入问题已修复并加入测试 |

复跑不修改系统注册：

```powershell
$dotnet = 'D:\CODEX\artifacts\tooling\dotnet\dotnet.exe'
& $dotnet test .\WinImeNext\tests\WinImeNext.Core.Tests\WinImeNext.Core.Tests.csproj
& $dotnet build .\WinImeNext\WinImeNext.sln
& .\WinImeNext\src\WinImeNext.Tsf.SelfCheck\bin\Debug\net48\WinImeNext.Tsf.SelfCheck.exe selfcheck interop
& $dotnet run --project .\WinImeNext\src\WinImeNext.Diagnostics\WinImeNext.Diagnostics.csproj -- inspect
```

对获批的一次性环境日志执行离线证据判定：

```powershell
& $dotnet run --project .\WinImeNext\src\WinImeNext.Diagnostics\WinImeNext.Diagnostics.csproj -- verify-stage1 <tsf-pid.jsonl>
```

该命令只读取本项目结构日志。它要求同一 PID 的同一服务实例按顺序具备：
带客户端 ID 的 `Activate` 成功、两个订阅成功、激活后的焦点进入、未被吞的
活动按键回调、按键后的焦点离开、两个 Unadvise 成功以及最终 Deactivate
成功。命令返回 0 只表示这条日志证据完整；仍须另附宿主 PID/TID/位数、
模块与实例证据，并完成 Windows 10/11、32/64 位和真实宿主矩阵，不能由
该命令单独标记阶段 1 通过。测试宿主的 `HostShown` 与 `HostClosed` 记录已
包含 PID、托管线程 ID、进程位数、窗口/EDIT 句柄及产品模块装载状态。

可选 `isolated-service` 自检需只在测试子进程设置
`WINIMENEXT_ISOLATED_TEST=1`。它仅重复进程内尝试，不是标准激活门槛。

## 已执行的一次性 Windows 11 环境步骤

以下步骤只在快照可回滚、已备份注册项、独立测试账户的一次性虚拟机中执行；
不是日常工作站安装流程。已完成的实际记录如下：

1. 记录原微软拼音默认 Profile，备份本项目目标 CLSID/TIP 项；
2. 用 64 位 RegAsm 登记 `D8874B2E-5B13-49B1-982F-42D8C69D73A4`，并登记
   `7A11C7E2-0B6D-4B5F-9E2E-54B1F0C4D202`、语言 `0x0804` 与 TSF 键盘 TIP
   Category；
3. 将当前 `WinImeNext.Tsf.dll`、依赖、测试宿主复制到 `C:\WinImeNext`，
   记录 SHA-256；
4. 以交互式桌面会话运行测试宿主，标准 Profile 激活成功，TSF 服务记录
   KeySink、线程事件订阅、`Activate`、`OnInitDocumentMgr` 和
   `OnPushContext` 成功；
5. 宿主退出后恢复微软拼音默认 Profile，记录 `ThreadMgrDeactivate` 成功；
6. 修复同一 PID 多实例并发写 JSONL 的行拼接缺陷，重跑回归并确认最新
   TSF 日志每行均可解析。

下一步仍需在同一类环境中完成真实按键、焦点离开和完整停用清理。当前
没有把“Activate 成功”或“列表中出现”误报成阶段 1 通过。

## 下一轮：真实输入与完整停用门槛

前置条件：独立的提升权限测试账户、VM 快照、确认当前输入法是已知可恢复
的测试配置、确认测试 CLSID/Profile 属本项目、确认 32/64 位 RegAsm 与宿主
位数。禁止在日常工作站执行。当前原型没有安装器；下面的注册属于待批的
手工实验，须先由测试环境负责人确认路径，不把这些命令当成可立即执行的安装
流程。若使用 RegAsm，需要把 `WinImeNext.Tsf.dll` 放至最终位置，并使其
依赖可由 CLR 解析；不建议用临时 `CodeBase` 掩盖部署问题。

1. 在现有已部署、已备份的虚拟机中启动 `WinImeNext.TsfHost.exe` 标准 EDIT，
   确认 TSF 宿主实际调用 COM 创建；记录 PID、x64 或 x86、模块精确名
   `WinImeNext.Tsf.dll`、实例日志。
2. 经系统输入法 UI 选用测试 Profile，分别执行“无输入”、普通字符、
   Shift/空格等只观察，不要求服务吞键。核对 Activate、客户端 ID、
   AdviseKeyEventSink、线程事件订阅及焦点 HRESULT 和调用顺序。
3. 切回原输入法、失焦、销毁窗口/进程，核对回调顺序、Unadvise 与资源
   清理，确认后续按键不再进入测试服务，不出现拦截或残留。
4. 按相同脚本验证记事本，以及 Windows 10/11 两套环境。另开真正的 32 位
   宿主测试 x86 注册视图。异常时只撤销本产品自己的测试项并恢复快照，
   不删除或修改其他输入法。

**通过条件：** 两个系统版本都获得实例创建、`Activate`、Key Event Sink
成功、真实焦点生命周期、未吞键与干净停用证据；这是一条独立门。只有该
门槛通过后才考虑编辑会话、Composition 和提交。当前没有满足该门槛，
因此此计划没有提前声称任何 TSF 输入闭环。
