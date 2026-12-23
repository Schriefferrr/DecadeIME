# 十年输入法：部署、升级与卸载

## 分发包

`scripts\publish.ps1` 生成 `artifacts\publish\DecadeIME-v<版本>` 目录和同名
ZIP。用户只需完整解压后双击两个维护入口，不需要打开 PowerShell 或命令提示符。

- `安装十年输入法.exe`：请求一次 UAC 后打开统一风格的安装进度页；
- `卸载十年输入法.exe`：打开统一风格的卸载页；
- `十年输入法.exe`：设置中心与候选外观配置器；
- `dependencies\`：Weasel 0.18.0、rime-ice、rime-wubi 与 pinyin-simp；
- `config\`：候选默认外观、图标和离线 Lua 组件；
- `translator\`：完全离线的中译英模型与最小运行时；
- `verify-deployment.ps1`、`release-manifest.json`、第三方声明和本说明。

版本固定为 Weasel `0.18.0`、rime-ice `full.zip` 构建期快照，以及下列固定
SHA-256 的五笔和反查拼音压缩包。发布脚本发现上游文件不一致时会停止。

| 文件 | SHA-256 |
| --- | --- |
| `weasel-0.18.0.0-installer.exe` | `F2EEBDC008DF4516A3392FB581885974A1AF4A66AEF8609BBDC9F7910B9943A8` |
| `rime-ice-full.zip` | `736D7EBF56D38C49C4A0A6B030AACF0358A4193178FB87896C3A18B884EB6484` |
| `rime-wubi.zip` | `8DF0F5D975AE3777C87F0FE75847EE465F39553B3C2DF67996C008D44FF385F8` |
| `rime-pinyin-simp.zip` | `2B44FF55B51F9514C3D72EA09112B8101AC40D7D08E9B921B1ABFE08C7EDFDB6` |

## 输入方案

设置中心新增“输入方案”页。它读取当前用户 Rime 目录和小狼毫自带 `data`
目录的 `*.schema.yaml`，按拼音、双拼、五笔、九宫格和小狼毫内置分组展示。
选择方案后会立即写入 `default.custom.yaml` 的 `schema_list`，把所选方案放在
首位并调用 `WeaselDeployer.exe /deploy`，无需再点保存按钮。

离线包带入以下可直接切换的方案：

- 五笔：五笔 86、五笔·拼音、五笔·繁简；
- 双拼：自然码、小鹤、微软、搜狗、ABC、紫光、拼音加加；
- 其余：雾凇拼音、九宫格、反查用简化拼音。

首次安装或升级时，安装页会扫描实际写入的方案文件，把已有选择保持在首位，
并启用所有已发现的五笔和双拼方案。用户原有的其他 `patch` 内容和自定义
方案列表会保留，原 `default.custom.yaml` 首次修改前备份为
`.before-decade-ime.bak`。候选外观和模式提示也会同步到这些方案，切换方案
后仍使用十年输入法的候选框。

## 图形化安装

1. 完整解压发布 ZIP，双击 `安装十年输入法.exe`，在 UAC 提示中确认；
2. 安装页先校验 `release-manifest.json` 中关键文件的 SHA-256；
3. 停止正在运行的 `WeaselServer`，静默运行官方 Weasel 安装器刷新程序文件；
   这会恢复被旧版本直接改写的 `WeaselServer.exe`；
4. 由官方安装器注册或刷新 Weasel 的 TSF Text Service 与语言 Profile；
5. 配置输入方案、候选外观、图标、字体、Lua 状态桥和离线翻译器；
6. 运行 `WeaselDeployer.exe /deploy`，启动服务并写入当前用户入口。

整个流程由应用内 WPF 页面显示阶段、进度和日志，不启动 `cmd.exe`、
`powershell.exe` 或控制台窗口。官方安装器和部署器以隐藏窗口方式运行。
若任务栏暂未出现输入法，注销并重新登录 Windows 后再检查。

安装入口只包含约 11 KB 的原生 .NET Framework 启动器；主程序和安装逻辑均
在 `十年输入法.exe` 内。安装和升级不会删除用户词库、剪切板记录或现有外观
设置。

## 卸载

双击 `卸载十年输入法.exe`，确认 UAC 后在统一风格的卸载页查看进度。默认
移除：

- Weasel 程序、TSF/语言 Profile 注册与开始菜单项；
- `%LOCALAPPDATA%\DecadeIME`、桌面入口和本产品的模式提示启动项；
- 随包字体及当前用户字体注册项；
- 本产品写入的 Rime 方案、Lua 脚本、图标、缓存和部署文件；
- 本产品创建的 HKCU 注册信息及通知设置。

默认保留 `%APPDATA%\Rime` 中用户自己的词库、配置和剪切板历史。若在卸载页
勾选“同时删除全部 Rime 用户词库、配置和剪切板内容”，还会删除当前用户 Rime 目录下的
`*.userdb`、用户配置、同步数据、翻译缓存，以及 `%APPDATA%\WinImeNext`
中的剪切板历史。勾选项是破坏性操作，默认不勾选。

## 签名与安全软件边界

发布包内的官方 Weasel 安装器、十年输入法主程序和启动器均没有 Authenticode
代码签名证书。新流程不再调用隐藏的编码 PowerShell 命令，不再通过脚本
修改 `WeaselServer.exe` 字节，也不再随包携带旧 `install.ps1`、
`uninstall.ps1`、`launch-install.ps1` 或 `brand-weasel-server.ps1`；这些是
容易触发安全软件拦截的行为。

但仅凭仓库改动不能保证 360 或 Windows SmartScreen 永不提示：未签名的新
可执行文件、请求管理员权限以及安装输入法本身都可能被安全软件标记。要从
根源消除“未知发布者”告警，需要购买并妥善保管代码签名证书，对主程序、
两个入口和官方安装器签名并加时间戳；不能用自签名证书冒充受信任发布者，
也不能把绕过安全软件作为安装逻辑。当前发布脚本只做固定 SHA-256 完整性
校验，并明确标注未签名状态。

## 只读核验

在解压目录运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\verify-deployment.ps1
```

此命令只读，不安装任何组件。`-IncludeRuntimeState` 会额外显示 Weasel、
TSF、方案启用状态、用户数据目录和进程状态，并报告
`weaselServerUnofficialPatched` 是否为 `true`。新安装应保持 `false`。

## 数据与边界

| 路径 | 内容 | 升级 | 默认卸载 |
| --- | --- | --- | --- |
| `C:\Program Files\Rime\weasel-0.18.0` | Weasel/librime 程序 | 由官方安装器替换 | 删除 |
| `%APPDATA%\Rime` | 方案、用户词库、配置、同步数据 | 保留 | 默认保留；勾选后删除 |
| `%APPDATA%\WinImeNext` | 剪切板历史及保存位置设置 | 保留 | 默认保留；勾选后删除 |
| `%LOCALAPPDATA%\DecadeIME` | 应用副本 | 替换 | 删除 |
| `%LOCALAPPDATA%\DecadeIME\translator` | 离线翻译运行时与模型 | 替换 | 删除 |
| `%APPDATA%\Rime\decade-en-*` | 本地翻译队列、缓存与后台状态 | 保留 | 默认保留；勾选后删除 |

设置中心只修改当前用户的 `weasel.custom.yaml`，并在检测到 WeaselDeployer 时
发布脚本使用压缩单文件并设置 `IncludeNativeLibrariesForSelfExtract=true`，
让 WPF 的本地组件在首次启动时随包自解压；未设置该项的压缩单文件会在本机
创建窗口时触发 `DllNotFoundException`。调用 `/deploy`。Weasel 安装器负责创建 TSF CLSID 与语言 Profile；十年输入法
安装脚本随后把 Weasel 已注册的各语言 Profile 的显示名改为“十年输入法”，
并把图标指向 `%ProgramData%\DecadeIME\ten-years.ico`。脚本不创建或删除
输入法 CLSID/Profile，也不修改其他输入法。Weasel 自身
的安装与注册只由官方安装器完成。

## 候选与模式显示

- `weasel.custom.yaml` 固定 `preedit_type: composition`、
  `inline_preedit: false`，候选框上方显示用户键入的拼音而不是第一个候选汉字。
- 离线中译英使用 `manancode/opus-mt-zh-en-ctranslate2-android` 的
  INT8 CTranslate2 转换模型（上游 `Helsinki-NLP/opus-mt-zh-en`），
  许可证按较保守的 CC-BY-4.0 随包保留。推理前手动追加 `</s>`，修复
  Android 仓库缺少 `add_source_eos` 造成的重复解码问题。Rime Lua 将缺失
  的候选写入本地队列，后台按需翻译并写入本地缓存；运行时不联网、无 HTTP、
  无端口监听、无云端 API，模型缺失或后台异常时不阻塞正常输入。
- `show_notifications` 只保留 `schema`：关闭 Weasel 在中英切换时绘制的
  schema 状态小图标；模式切换文字由独立提示层负责。
- `rime_ice.custom.yaml` 把 `schema/icon`、`ascii_icon`、`full_icon`、
  `half_icon` 指向 `%APPDATA%\Rime\ten-years-tray.ico`，该专用图标包含
  16/20/24/32 四个尺寸，用于 Weasel 托盘和状态区。
- 候选字体下拉固定保留前 10 款常用字体，三款开源字体随包安装到当前用户
  字体目录，同时写入当前用户字体注册表。
- 模式提示的状态文件只保存模式名、Unix 时间和随机数，不记录输入内容。
