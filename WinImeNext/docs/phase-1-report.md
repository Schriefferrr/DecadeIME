# 阶段 1 首轮报告

日期：2026-12-19。结论：**阶段 0 的当前宿主盘点与资料决策已交付；
一次性 Windows 11 测试虚拟机中的部署和标准激活验证已完成；阶段 1
仍未通过门槛，未开始下一阶段。**

## 已交付

- 独立仓库骨架、语言约束和阶段门说明；
- 仅负责 `Activate`、`Deactivate`、焦点与按键事件日志的 C# TSF DLL；
- 独立 .NET Framework 自检程序、WinForms 标准 EDIT 宿主、只读诊断器；
- 无系统依赖的 Core 单元测试和有界轮转 JSONL；
- 官方 WinMD/头文件证据、接口生命周期、架构、环境与兼容矩阵；
- 当前代码的构建、测试、局部进程内 COM 互操作和空宿主冒烟证据；
- 一次性 Windows 11 x64 虚拟机中的可回滚 CLSID/Profile 注册、文件部署、
  标准 TSF 激活、Key Event Sink、文档上下文和退出恢复证据。

## 已证实的通过与未通过

构建与 Core 测试通过；线程管理器创建、线程 Activate/Deactivate 和
客户端 ID 查询返回 `S_OK`。隔离路径中托管 CCW 的三个接口可查询，但
`AdviseKeyEventSink` 返回 `E_INVALIDARG`；该结果只属于直接调用路径，
不能代表标准注册激活路径。

一次性 Windows 11 x64 虚拟机中已用 RegAsm 登记本项目 CLSID，并写入本项目
Profile/Category；标准 TSF 宿主成功加载服务，记录 `AdviseKeyEventSink`、
`AdviseThreadMgrEventSink`、`Activate`、`OnInitDocumentMgr` 和
`OnPushContext` 成功。测试宿主退出后恢复了微软拼音默认 Profile，并记录
`ThreadMgrDeactivate` 成功。最新日志为 21 行、0 行 JSON 损坏；同一 PID
下多实例并发写日志的行拼接问题已修复，Core 测试现为 9/9。

仍未通过阶段 1 的原因是没有真实按键回调（未吞键）、真实焦点离开后的
回调顺序、每个服务实例的 `Unadvise`/最终 `Deactivate` 完整证据；Windows
10 x64、32 位宿主、记事本真实输入、浏览器及其他应用矩阵也未测试。未写
Composition、引擎、候选 UI、安装器或日常宿主注册。

2026-12-20 增量证据：把 KeySink 订阅改为 `foreground=true` 后，标准验证
宿主 `tsf-1900.jsonl` 在同一服务实例中记录到真实 `OnKeyDown`（虚拟键
`83`，即 `s`）、`OnKeyUp`，且 `eaten=false`；`foreground=false` 的同类
会话只收到上下文和焦点事件。该证据补齐了真实按键回调，但强制结束进程
不会执行清理路径，焦点离开、两个 `Unadvise` 和最终 `Deactivate` 仍未
取得，因此阶段 1 仍未通过。

为尽快验证汉字上屏，代码中增加了仅用于当前 Windows 11 x64 一次性测试
环境的最小原型：前台 KeySink 捕获 `s`，尝试在 `ITfEditSession` 中通过
`ITfContext.GetEnd` 和 `ITfRange.SetText` 写入“汉”。首次实测
`RequestEditSession` 返回 `S_OK` 但会话 HRESULT 为 `0x80131513`
（`MissingMethodException`），未发生上屏；随后改为由 `TextService`
自身实现 `ITfEditSession`，待再次取得真实按键复测。该原型不代表阶段 1
门槛通过，也不扩大兼容性声明。

## 最小下一步与停止条件

在同一可回滚虚拟机中继续按 [测试计划](test-plans/tsf-api-verification.md)
采集真实按键、焦点离开、未吞键和完整停用清理；再补 Windows 10 x64、
32 位宿主及真实应用矩阵。结合 [ADR-0001](decisions/ADR-0001.md)，在标准
路径结果未知或后续失败前不直接改语言或新增外壳；若后续失败，保留同一
日志与最小复现，由负责人选择成熟外壳或最小桥接。当前不扩展功能。

本地复核产物：`D:\CODEX\artifacts\validation`（构建/测试输出、自检输出、
VM 注册备份、标准激活 host/TSF JSONL 和部署哈希）；这些文件被 Git 忽略
且不是用户输入内容。运行日志默认在用户本地应用数据目录
`WinImeNext\Logs`。
