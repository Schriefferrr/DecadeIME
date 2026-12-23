# ADR-0002：采用 Weasel/Rime 作为产品引擎与候选 UI

- 状态：已采纳，依据项目负责人 2026-12-20 的明确决定
- 适用范围：产品层设置中心、候选框外观和后续 Weasel 配置定制
- 不改变：阶段 1 自研 TSF 原型的既有证据结论

## 背景

阶段 1 自研托管 TSF 原型已经证明标准 Profile 激活、KeySink 订阅、真实
按键回调和编辑会话调用，但尚未形成稳定的应用可见上屏闭环。继续扩展
自研候选窗口会同时承担 COM/TSF 生命周期、Rime 引擎接入、候选 UI 和
安装维护，风险与验证成本过高。

项目负责人明确要求改用成熟的小狼毫/Rime，并在此基础上构建设置中心和
可高度自定义的候选框 UI。

## 决策

产品层采用官方 Weasel `0.18.0` 作为 TSF 外壳、`librime` 引擎和原生
候选窗口；WinImeNext 自研部分改为 C# 设置中心和配置生成层。设置中心
不复制一套候选渲染器，而是编辑 Weasel 官方支持的 `weasel.custom.yaml`
字段，由 WeaselUI 负责实际渲染。

旧 `WinImeNext.Tsf` 代码保留为阶段 1 实验证据，不继续扩展 Composition
或候选 UI，也不在日常工作站注册。

## 边界与许可

- Weasel `0.18.0` 使用 GPLv3；本仓库当前只把它作为测试虚拟机中的外部
  输入法部署，不把其二进制重新分发为 WinImeNext 自有文件。
- 设置中心输出仅包含 Weasel 公共配置字段；不修改系统 CLSID/Profile。
- 保存配置前校验字号、颜色、间距、圆角和宽高；替换已有配置时保留
  `weasel.custom.yaml.bak`。
- 候选框的实际视觉和兼容性仍需在目标 Windows/应用矩阵中实测；预览不是
  兼容性证明。

## 验证与回退

设置核心测试覆盖 YAML 生成、非法输入、回读和主题；WPF 设置中心在
一次性 Windows 11 虚拟机中启动并截图验证。回退方式是删除或恢复
`%APPDATA%\Rime\weasel.custom.yaml` 的备份，再运行 `WeaselDeployer
/deploy`；不触碰 Weasel 安装目录和其他输入法。
