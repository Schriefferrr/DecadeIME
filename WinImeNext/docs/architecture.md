# 阶段 1 架构

## 范围与状态

这是最小 TSF 前端的技术验证架构，不是完整产品架构。当前阶段只观察 COM
生命周期、文档焦点与按键回调；**不调用编辑会话、不写文档、没有候选 UI**。

```text
WinImeNext.TsfHost (test-only WinForms Edit process)
    -> independently registered TSF Text Service DLL (planned gate)
         -> WinImeNext.Tsf: TextService COM entry
         -> WinImeNext.TsfInterop: COM ABI declarations and identities
         -> WinImeNext.Core: bounded structured log and pure state
WinImeNext.Tsf.SelfCheck (out-of-product diagnostic process)
WinImeNext.Diagnostics (read-only registry/log inspector)
```

`WinImeNext.Tsf.dll` 是库；控制台、窗口、测试工具都不属于它在宿主内的
代码路径。原型默认不记录字符或实际输入文本。

## Text Service 生命周期

1. COM 在宿主进程的 STA 中创建 `TextService`。
2. TSF 调用 `ITfTextInputProcessor.Activate(manager, clientId)`。
3. 服务以传入的客户端 ID 调用
   `ITfKeystrokeMgr.AdviseKeyEventSink(clientId, this, false)`。
4. 成功后经 `ITfSource.AdviseSink` 订阅线程管理器事件。
5. 任一订阅失败时撤销本次已经成功的订阅并清理引用；不接管按键。
6. `Deactivate` 对两个实际已建立的订阅分别注销，重置代次并释放引用。
7. `Dispose` 只负责关闭日志资源；不把终结器当作 TSF 生命周期替代品。

回调均不吞键，`out eaten` 固定为 `false`。尚未创建或读取文档，因此
`OnPushContext`/`OnPopContext` 也不足以证明真实编辑上下文已经验证。

## ABI 与运行时

产品前端面向 .NET Framework 4.8，输出 AnyCPU 托管 IL；真正受支持的范围
须由同位数 32/64 位宿主注册和加载实验结果决定，当前两者都未通过门槛。
所有公开回调保留原始 HRESULT（`PreserveSig`）。RCW 接口带 `ComImport`，
托管 CCW 回调接口不带，二者不能混用。

TSF 线程管理器需要 STA 消息队列；自检进程显式创建 STA、初始化 COM、在
该 STA 激活线程管理器。AppDomain、进程 PID、托管线程 ID 与服务实例 ID
用于关联日志，但它们不等价于 TSF 文档或文本范围标识。

## 数据与故障隔离

每行 JSONL 带 UTC 时间、PID、线程 ID、服务实例 ID、Profile GUID、事件、
结果及 HRESULT。日志位于用户的本地应用数据目录，按 PID 分文件，大小
受限并轮转。写入失败不会进入输入回调的异常路径。当前只有结构字段，
没有诊断原文开关。

使用中的前置组件仅 .NET Framework 与 Windows TSF。自检/诊断可由 .NET 8
构建工具生成，但不被 TSF 宿主加载。未选择第三方输入引擎、未添加本地
原生业务代码、未定义 IPC。

## 未决问题与决策点

`AdviseKeyEventSink` 在自检的直接进程内调用下返回 `E_INVALIDARG`，而
线程管理器及其他客户端 ID 查询成功。这只是一个调用路径观测，未隔离
客户端 ID 来源、COM 身份、线程状态和标准 Profile 激活等变量。不得用此
结果直接引入 C++ 桥。先在一次性环境中完成标准注册/Profile 激活实验，
再按 [ADR-0001](decisions/ADR-0001.md) 决策。
