# 第三方组件

本产品把下列上游组件原样随离线包分发。十年输入法的自研代码不修改这些
组件，也不改变它们各自的许可证。

| 组件 | 版本/来源 | 用途 | 许可证 |
| --- | --- | --- | --- |
| Weasel / 小狼毫 | 0.18.0，https://github.com/rime/weasel | Windows TSF 输入法宿主、部署器、librime 运行时 | GPL-3.0 |
| librime | 随 Weasel 0.18.0 分发 | Rime 输入引擎 | LGPL-3.0 |
| rime-ice / 雾凇拼音 | 夜间版快照，https://github.com/iDvel/rime-ice | 简体中文拼音方案与词典 | GPL-3.0 |
| rime-wubi | https://github.com/rime/rime-wubi | 五笔 86、五笔·拼音、五笔·繁简及词库 | LGPL-3.0 |
| rime-pinyin-simp | https://github.com/rime/rime-pinyin-simp | 简化拼音与五笔反查词库 | LGPL-3.0 |
| CC-CEDICT | 2026-12-22 快照，https://cc-cedict.org/ | 离线英语短译基础数据 | CC BY-SA 4.0 |
| OpenCC 数据 | 随 rime-ice 分发 | 繁简/地区异体转换 | Apache-2.0 |
| .NET 8 | 8.0.34，https://github.com/dotnet/runtime | 设置中心自包含运行时 | MIT |
| Ma Shan Zheng / 马善政毛笔楷书 | https://fonts.google.com/specimen/Ma+Shan+Zheng | 可选候选字体 | SIL Open Font License 1.1 |
| ZCOOL KuaiLe / 站酷快乐体 | https://fonts.google.com/specimen/ZCOOL+KuaiLe | 可选候选字体 | SIL Open Font License 1.1 |
| ZCOOL XiaoWei / 站酷小薇体 | https://fonts.google.com/specimen/ZCOOL+XiaoWei | 可选候选字体 | SIL Open Font License 1.1 |
| Python embedded runtime | 3.13.9，Python Software Foundation，https://www.python.org/ | 本地翻译后台的最小运行环境 | PSF License 2.0 |
| CTranslate2 | 4.8.1，https://github.com/OpenNMT/CTranslate2 | CPU INT8 神经网络推理运行时 | MIT |
| SentencePiece | 0.2.1，https://github.com/google/sentencepiece | 中英模型分词 | Apache-2.0 |
| OPUS-MT zh-en | `Helsinki-NLP/opus-mt-zh-en`，经 `manancode/opus-mt-zh-en-ctranslate2-android` INT8 转换 | 完全离线的中译英补全 | CC BY 4.0；转换仓库标注 Apache-2.0 |

发布目录内的 `dependencies\rime-ice-full.zip` 原样保留了上游的 `LICENSE`。
五笔和反查拼音的许可证及作者信息分别位于 `licenses\rime-wubi` 与
`licenses\rime-pinyin-simp`。
Weasel 安装器内部包含其自己的许可证文本，安装时会显示并可查阅。完整
许可文本应以各上游仓库和安装目录中的原始文件为准。
三款字体随包放在 `fonts`，原始 OFL 许可证放在 `licenses\fonts`。

英语短译表以 CC-CEDICT 为基础数据，经过自动筛选、人工修订和补充，移除
词典标签、多义项长文本及例句，并加入面向日常对话与专业领域的精简译法。
短译表及其修改遵循 CC BY-SA 4.0；许可文本位于
`licenses\cc-cedict\CC-BY-SA-4.0.txt`，上游署名见 https://cc-cedict.org/ 。

离线翻译模型以 Helsinki-NLP 的 OPUS-MT 中英模型为基础，许可证按更保守的
CC BY 4.0 保留署名；模型来源、原始模型卡和转换仓库说明随 `translator\model`
分发。CTranslate2、SentencePiece、Python 的许可文本分别位于
`licenses\offline-translator`。翻译进程只监听本机安装目录内的文件队列，
不发起网络请求，不使用 API Key；模型缺失或启动失败时，输入法回退到内置
短译词库，不影响基本输入。

构建时可核验的固定哈希：

- `weasel-0.18.0.0-installer.exe`：
  `F2EEBDC008DF4516A3392FB581885974A1AF4A66AEF8609BBDC9F7910B9943A8`
- `rime-ice-full.zip`：
  `736D7EBF56D38C49C4A0A6B030AACF0358A4193178FB87896C3A18B884EB6484`
- `rime-wubi.zip`：
  `8DF0F5D975AE3777C87F0FE75847EE465F39553B3C2DF67996C008D44FF385F8`
- `rime-pinyin-simp.zip`：
  `2B44FF55B51F9514C3D72EA09112B8101AC40D7D08E9B921B1ABFE08C7EDFDB6`

Weasel 官方 0.18.0 安装器未带 Authenticode 签名；发布脚本只按上述固定
SHA-256 验证，不把“无签名”描述成“已签名”。
