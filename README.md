# AutoLabRelay / 实验室科研自动回传

## English

A KSP 1.12.5 plugin for Career and Science games with Background Resource Processing (BRP, built against 0.3.4). Install BRP separately, merge the release GameData folder and restart KSP. Remove GameData/AutoLabRelay to uninstall. Back up your save before first use. Avoid running another lab auto-transmitter alongside it.

The flask and arrow button in Flight, Map, Tracking Station and Space Center shows lab stock, stopped research and transfer status. The panel is in Simplified Chinese. The left switch controls all transfers and the right switch enables unloaded vessels. Settings are shared across saves in PluginData/settings.cfg. Default threshold is 50 science. Presets range from 1 to 500. Active research still needs crew, data and power.

Every five real seconds the plugin checks stock ModuleScienceLab / ModuleScienceConverter pairs. Loaded labs use live state. Unloaded labs require BRPScience, a matching persistent module ID and a consistent snapshot. Each eligible lab transfers up to 100 whole points at once, preserving the fraction. The plugin checks the home route when CommNet is enabled, avoids busy transmitters and requires an external stock transmitter. Unloaded antenna availability uses the saved canComm flag and prefab packet costs. One science point counts as one data unit. Full packets are billed with a 10% EC reserve. Batches can shrink to fit the power budget. Science is credited via ResearchAndDevelopment with ScienceTransmission, without a timed radio queue. Mods relying on stock transmission callbacks or custom radio protocols may behave differently.

Build on Windows via Source/build.ps1 -Game <KSP directory>. Run Tests/test.ps1 for offline simulation. Compiled against KSP and BRP and tested with simulated vessels. Live flight, scene changes and high warp are pending verification.

## 简体中文

适用于 KSP 1.12.5 的生涯与科研模式，依赖单独安装的 Background Resource Processing，编译基准为 0.3.4。先备份存档，将发布包里的 GameData 合并进游戏目录，重启游戏。卸载时移除 GameData/AutoLabRelay。请勿同时启用其他实验室自动回传插件。

在飞行、地图、追踪站或航天中心点击烧瓶与上箭头图标。左侧总开关控制全部回传，右侧开关控制未加载载具。默认两项均开启，阈值 50 点，可选 1、10、50、100、250、500。阈值超过实验室容量时以容量为准。设置自动保存在 PluginData/settings.cfg，对全部存档生效。

每 5 秒检查一次，每个实验室每批最多回传 100 个整数科研点，保留小数和原始实验数据。检查外置天线、手动传输占用和可用电量，启用 CommNet 时还需连通母星。按天线整包计费，保留 10% 可用电池容量，电量紧张时缩小批次。未加载载具依赖 BRP 库存、存档天线状态和预制件参数。采用即时结算，不模拟发送时长，依赖原版发射事件的扩展可能无法感知。

支持使用原版实验室模块的 MPL-LG-2、SSPX PXL-2 和 HT-240-L。停研时可发送已有成果，插件不自动开工或添加实验数据。已通过编译及离线模拟，实际游戏中的高速时间加速和场景切换仍待验证。

## Laboratory discovery / 实验室识别

Use the 型号 button to see detected laboratory prefabs and capacities, including locked parts. The status list now identifies the part and vessel. Derived lab classes need the standard storedScience field and BRPScience records for unloaded transfers. A custom research system with its own currency or data format requires a separate adapter.

点击「型号」可查看已识别的实验室及容量，包括尚未解锁的部件。载具列表同时显示实验室型号与库存。采用派生模块的实验室在后台回传时仍需标准 storedScience 字段和 BRPScience 库存。以下为本次安装环境中的配置扫描结果，未逐一进行飞行验证。

| Example lab / 实验室 | Science cap / 科研点容量 |
| --- | ---: |
| PT-M100L 实验室模块 | 300 |
| OV-100 载荷舱A型研究模块 | 500 |
| OV-100 载荷舱B型研究模块 | 300 |
| HT-100E "埃里克森" 实验室模块 | 400 |
| HT-200L "命运号" 实验室模块 | 250 |
| HT-310-A "Tomodachi" 实验室模块 | 1000 |
| HT-240-L "汇编" 节点舱 | 500 |
| Mk2 移动处理实验室MPL-SM | 500 |
| Mk3移动处理实验室MPL-XLG | 1000 |
| 移动处理实验室MPL-LG-2 | 500 |
| SDV-X '克罗诺斯'可扩展重力环 | 500 |
| PMA-4 '自然' 空间实验舱 | 400 |
| PXL-2 '命运'号深空实验舱 | 500 |
| SDV-6 '德尔福' 科学模块 | 500 |
| MKS 'Ranger' 通信实验舱 | 250 |

## Downloads / 下载

| Version | SHA-256 |
| --- | --- |
| [v1.1.0 ZIP](https://github.com/starmatch666-droid/AutoLabRelay/releases/download/v1.1.0/AutoLabRelay-v1.1.0.zip) | 51370d046fd0a15b71ae4dcec35e409f7d9cf7027e20edf7303ebf45e4053090 |
| [v1.0.0 ZIP](https://github.com/starmatch666-droid/AutoLabRelay/releases/download/v1.0.0/AutoLabRelay-v1.0.0.zip) | 15bbfd34600d78f99b06ef3aec7a45db3a36f6555f821164e29d6ecc7d440b03 |

## License / 许可

[STARM-NC-1.0](LICENSE)

Only original code, configuration and documentation by starmatch666-droid are covered. Third-party material, including upstream text, assets and dependencies, remains subject to its original terms.

仅适用于本项目作者的原创代码、配置和文档。第三方内容沿用原许可。

### Noncommercial use / 非商业使用

[STARM-NC-1.0](LICENSE) applies only to the author’s original contributions. Free sharing and modifications require attribution. Free public videos and streams may earn platform ad revenue. Other commercial use requires written permission. Anthropic is excluded. Third-party terms remain in effect.

仅限作者原创部分。允许署名后免费转载和修改，免费公开的实况、展示、评测和教程可获得平台广告分成。其他商用须另获书面许可。禁止 Anthropic 使用。第三方内容沿用原授权。
