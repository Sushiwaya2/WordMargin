# 词书来源和许可

WordMargin 程序与词库的权利不同。下面是正式版**实际附带**的文本来源；数据存放在对应 CSV 中，只有启动小词书内嵌在 EXE，外部词库不联网更新。

| 文件 | 来源和修改 | 许可 |
| --- | --- | --- |
| `IELTS_WordAtlas/WordAtlas_IELTS_7298.csv` | Word Atlas contributors：把 [原 JSON](https://github.com/designfuchen/word-atlas/blob/main/data/word-atlas.json) 中的词头、释义、音标、例句和提示重排为软件 CSV 字段，未打包其图片或录音 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `IELTS_WordAtlas/WordAtlas_IELTS_advanced_3735.csv` | 同上，从全部词卡中筛选 B2 和 C1 两级 | CC BY 4.0 |
| `StudyRoute/Open_General_5000.csv` | 释义、例句及分级来自 Word Atlas；分级选取时，部分级别优先保留与 NGSL 1.2 匹配的词头，其余按原顺序补入。不是牛津 5000，也没有重新发布 NGSL 官方释义或频率表 | Word Atlas 原文 CC BY 4.0；本选编按 [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) 提供，保留 NGSL 署名 |
| `IELTS_Decks/IELTS_core_252.csv`、`starter.tsv`、`sample.csv` | 随本项目整理的示例词卡、原创双语例句及导入示例，不是考试主办方的教材、真题或官方词表 | 见 [NOTICE.md](NOTICE.md) |

**Word Atlas contributors — CC BY 4.0.** [原项目](https://github.com/designfuchen/word-atlas) · [原许可及说明](https://github.com/designfuchen/word-atlas/blob/main/CONTENT_LICENSE.md)。Word Atlas 的内容经自动校验但未逐条人工审核；上游不为本项目背书。
  
**New General Service List (NGSL) 1.2**：Charles Browne、Brent Culligan、Joseph Phillips。[项目与词表](https://www.newgeneralservicelist.com/new-general-service-list) · [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/)。通用词书没有复制牛津目录。

未收录 Oxford PDF、完整官方 Oxford 清单、Coxhead AWL 派生包、商业词典、第三方字体文件或音频。用户可从合法来源获取词表后自行导入。本软件调用 Windows 自带的系统字体与本地语音；这些系统组件未打包。