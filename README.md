# 封地之上 · 河湾庄园 · 九区合围 v0.3.0

**Game Jam 小地图试玩。** 用 Unity 6000.7.1f1 打开 [Fief](Fief/)，执行 **Tools → Fief → Build Windows demo**。完成后双击 [启动游戏.cmd](启动游戏.cmd)。仓库不包含生成的 Windows 程序。运行 `启动游戏.cmd --check` 可检查运行文件是否就位。

「接掌庄园」进入新局。派自由民或贵族到兵营，按 Q 查行军图，战斗用 1 进攻、2 防守、3 奇袭。按 G 切换局势，B 看收支。首胜得自由民，第 1、4 地各来一封信。收复第 6 地后停止出征，四个月后联军轮攻。连胜五波且解决全部来报，九区归一，晋升子爵。[本版兵力、奖励和结算](Docs/AI工作确认/01_策划文档/GameJam九区合围_实装确认_V0.3.0.md)

目标 15 分钟内通关，不设超时失败。新版使用 SavesJam（格式 12），不自动导入或改写九区应变 v0.2.2 的 SavesSignals（格式 11）。旧版演练保留旧规则且不写档。

## 早期版本与开发参考（以下为历史记录）

### 自由民归附版

**[启动正式试玩](启动游戏.cmd) · [完整包](Fief/Builds/封地之上_河湾庄园_自由民归附版_Win64.zip)**。首次收复[白渡河口](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/自由民归附版/ArrivalReport8.png)得 7 粮、[麦湾浅滩](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/自由民归附版/ArrivalReport6.png)得 8 粮，各有 1 名当地自由民加入。战前可看[住房是否够用](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/自由民归附版/Orders6.png)。每人需 2 单位住房，入住后可手动派去交易所、兵营或农田；住帐篷时照吃口粮，不能工作。旧档已收复的地区不补发。[实机、收支与核验](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/自由民归附版/核验与恢复.md)

保留[战场风云版](Fief/Builds/战场风云版/Fief.exe) · [独立压缩包](Fief/Builds/封地之上_河湾庄园_战场风云版_Win64.zip) · [随机事件核验](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/核验与恢复.md)。该旧版不含后续地图缩放标记和自由民奖励。

**挡箭后先看战况。** 见到[敌军指挥官阵亡](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/BlockedEnemyLeaderLost.png)可趁机进攻；[我军指挥官阵亡](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/BlockedOurLeaderLost.png)可先稳住阵脚。双方各自每战最多一次，不会移除领主或直接判负。[敌军佯退](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/BlockedFeint.png)时小心中伏，[浓雾骤起](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/BlockedFog.png)或侧翼空虚时可试着奇袭。双方援兵来自后队，只影响当前交锋，不增加在册人数。

新游戏确认庄园名后播放四幕序章。点击或空格翻页，Esc 跳过；读档和局内重开不重播。

收复九区后离开战报，播放「界碑之外」，操作同序章。演出后仍可查看统一全图或新地块，大地图尚未开放。

**在这台电脑上，双击根目录的 [启动游戏.cmd](启动游戏.cmd) 即可试玩。** 不用打开 Unity，也不用启动 MCP。每月结算后自动存档。本月有新操作，退出前请按 Esc → 保存游戏。

**从河湾全境拉近到井院。** [开局全图](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/Initial.png)只留小纹章和定位点，鼠标指向东岸纹章即可[查看军情](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/EastTip.png)。试着把底部农奴卡拖到[普通田](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/WorkedField.png)，再右键撤回。[标记改版前后](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/缩放对照.html) · [九区收复](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/UnifiedMap.png) · [测试记录](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/核验与恢复.md) · [早期地图构图对比](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/河湾全境3D_V0.3/全图对照.html)

**留意敌军下一招。** 每轮最后 2 秒，[金色预告条](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/EventPursuit.png)显示敌军打算。等预告生效再换招：冲锋时防守迎击，[列盾时奇袭侧翼](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/Counter.png)，分兵时正面进攻。敌军看的是已经交锋时用过的战术，不看连点。

**兵力悬殊时，双方都可能溃败。** [敌军溃败](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/EnemyCollapse.png)时可趁势追击；[我军溃败](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/OurCollapse.png)时暂时无法还击，按 2 防守减损或长按撤退。溃败会打断预告，但不会直接判负。齐射后的「局部溃逃」只会削弱敌方反击。

**仅用于看景的独立样区：** [3D 精制预览](Fief/Builds/ManorFine/RiverbendFine.exe) · [样区包](Fief/Builds/河湾庄园_3D精制_V0.2_Win64.zip) · [初版与精制版同机位对比](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/庄园3D精制_V0.2/实机对比.html)。完整解压后运行 RiverbendFine.exe，1–6 选景，7–9 细看，滚轮 1–7 倍，左键拖动，H 隐藏界面，Esc 退出。只有看景，不含下述经营玩法，不读写存档。

**先看谁还能打。** 双方各按军力损耗比例结算伤亡，损失一半军力，约一半士兵就不能再战。[军力耗尽](Fief/Builds/Logs/Review/Defeat.png)时，本月无人可战，但不一定全部阵亡。[战报](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/Victory.png)分列受伤与阵亡。赢下战斗，伤亡中受伤的比例更高。出征不限次，伤兵当月不能再战，下月全部归队。点顶栏「可战」看[在册与军费](Fief/Builds/Logs/Review/WoundedArmy.png)。伤兵照付军费、占容量，缺金停招也能归队。只有阵亡和裁军会减少在册人数。裁军先裁伤兵，确认前请看剩余人数。

**试试何时出手。** 遇到[两军对峙](Fief/Builds/Logs/Review/StandoffRaid.png)或[敌军包抄](Fief/Builds/Logs/Review/Frontier/PlainEncircle.png)，奇袭得手也很难重创对方。试试正面压制、挡箭，再趁破绽奇袭。[对照测试与已知风险](Docs/封地之上/05_测试与迭代/问题与验证.md#齐射前要不要提前防守)

**先看金底特质。** 西林「善于偷袭」，东岸「部队松散」。 按 Q，点开[西林军情](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/WestIntel.png)，再与[东岸布阵](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/战场风云版/Orders.png)对照。齐射前，东岸会短暂对峙，西林则会[设伏](Fief/Builds/Logs/Review/Frontier/WestAmbush.png)，此时强攻更容易受创，林木也能掩护奇袭。各地齐射时间不变，双方攻击仍随实时兵力变化。

**经营地图。** [1.5 倍](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/Tier15.png)看短地名和可攻方向，[2 倍](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/Tier2.png)显示建筑名称和岗位条，[4 倍](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/Tier4.png)起收起常驻名牌，[8 倍](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/Tier8Hover.png)悬停看详情。拖卡时各档都临时显示派工目标。点[城堡](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/Keep9.png)查领地，点收复后的地块建造。

开局 1 农奴、2 自由民、1 贵族，已入住但无人上岗。把[底部人口卡拖到建筑](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/StaffDrag.png)，按住 Shift 可用同一阶层填满这一栋。直接从建筑拖到另一栋换岗，右键建筑或拖回底部撤人。混合用工时点击建筑选择阶层。开局兵力为 0，可派自由民或贵族到兵营练兵。三月起就能点东岸纹章或短牌查看敌情、自由出征，四月才开始劫粮，每月 10 粮，收复当月停止。

**助手所**：点[交易所](Fief/Builds/Logs/Review/AideBuild.png)，或从科技树进「天文台与助手所」、从常规军进「兵营与助手所」。在建筑里另付 6 金建Ⅰ级，拖入农奴或点「派入」。同一名农奴可以种粮，也可以帮商人赚金、帮贵族研究或帮驻军练兵，但月底只算最后一岗。[换岗前的预览](Fief/Builds/Logs/Review/AideSwitch.png)同时显示原岗损失和新岗收益。只有助手、[主岗空着](Fief/Builds/Logs/Review/AideWaiting.png)时不增产。每人 +40%、逐级费用 6 / 10 / 16 金均为[试玩参数](Docs/封地之上/02_数值与配置/关键数值.md#助手所)。

**科技树已并入[正式试玩](启动游戏.cmd)。** 按 T 或点顶栏科技，先看[标有「可学」的卡片](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/科技精简版/正式版总览.png)。点选只看效果，点「研究」才扣点，建筑升级另付金币。选军事树的[领界测绘](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/科技精简版/正式版测绘.png)，点「查看研究路线」再查[跨树步骤和助手能省的月份](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/科技精简版/正式版路线.png)。点「返回目标」回到测绘，点「返回科技树」收起路线。

**主线「统一完整领土」**：点击左上角任务或按 Q 打开[行军图](Fief/Builds/Logs/Review/Frontier/Routes.png)。西、南、东三路都能起兵。接壤后可查守军约数、战法、战场地形和建造点数量，农田地力要等收复后才能知道，不限月份、兵力或挑战次数。东岸最弱，也可[从南路绕到河岸](Fief/Builds/Logs/Review/Frontier/Detour.png)。每次胜利永久收复一片，拿到资源和威望；[集齐 9/9](Fief/Builds/Logs/Review/Frontier/UnifiedMap.png) 后可继续经营。

地图默认显示[整座河湾](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/缩放标记版/FullHD.png)。滚轮围绕指针在 1–8 倍之间缩放，也可点右上角 − / +。拖动空白处平移，Home 或「复位」回到全图。

四月和十月点击左上角的[暴雨](Fief/Builds/Logs/Review/RainPrelude.png)或[初雪](Fief/Builds/Logs/Review/SnowPrelude.png)消息可读来报。点主堡或按 B 查看[月度账本](Fief/Builds/Logs/Review/AprilLedger.png)，本月净收入下方列出来源和开销。

双方每半秒按各自剩余的有效兵力同时出手。先压低对方军力，就能削弱下一次反击。齐射的时间不变。挡箭能减伤，也影响随后两秒抽到的战况。同一场不会连续两轮抽到同一件事。首次有兵出征可先演练，布阵时可重温。战前选一招，点「开始交锋」。用鼠标或 1 / 2 / 3 换招；每半秒结算，不暂停、不跳过。长按撤退一秒，松开取消。战后可查看[军力曲线与逐次记录](Fief/Builds/Logs/Review/History.png)。

三月有 12 粮、12 金。点地图底部「买农奴」即时花粮买一人，价格为购买前总人口 × 3 粮。新来者当月就计口粮。缺房的人在灰色帐篷卡上，不可上岗。人口不会自然增长，也不自动填岗。把庄园经营到十二月，看看年末账本。

| 要做什么 | 在哪里找 |
| --- | --- |
| 试玩 | [Windows 程序](Fief/Builds/Win64/Fief.exe) · [操作说明](Docs/封地之上/04_游戏原型/原型范围.md) · [实机画面](Fief/Builds/Logs/Review/Clash.png) |
| 拷给另一台电脑 | [完整 Win64 压缩包](Fief/Builds/封地之上_河湾庄园_自由民归附版_Win64.zip)，全部解压后运行 Fief.exe，不能只复制程序。 |
| 看地图制作过程 | [缩放标记 Devlog](Docs/AI工作确认/06_作品集/缩放标记_Devlog_V0.1.md) · [全境版 Devlog 与三批 Tripo 凭证](Docs/AI工作确认/06_作品集/河湾全境3D_Devlog_V0.3.md) · [早期分层版图文日志](Docs/AI工作确认/06_作品集/河湾庄园_Tripo开发日志_V0.1.html) |
| 打开工程 | 用 Unity Hub 添加仓库根目录下的 [Fief](Fief/) 文件夹，版本 6000.7.1f1。若 Hub 里还保留旧路径，请选新位置。 |
| 查看进度 | [主策划目录](Docs/封地之上/项目进度.md) · [工程进度](Docs/AI工作确认/项目进度.md) · [科技树实机与核验](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/科技精简版/正式版并入核验.md) · [助手所专项核验](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/助手所版核验.md) |

**刚从 Git 检出？** 仓库保存源码、场景、资源和依赖，不保存 Unity 缓存、本机设置或生成的试玩包。打开 `Fief/`，选择 **Tools → Fief → Build Windows demo**，构建完成后再双击启动脚本。按 P 查看名册、B 查账、T 研究，Esc 取消派工或返回。

## 保存与继续游戏

- 庄园地图按 Esc 或点右上角菜单，选择「保存游戏」或「读取存档」。有 3 个手动档和独立的月末自动档。标题页可直接[读取存档](Fief/Builds/Logs/Review/LoadSlots.png)。覆盖手动档和在局内读档前会提示确认。
- 自动档为所有新开局共用，下次月结会替换。布阵或交锋中不能存读档，请先回到庄园。记录战后存活兵力与土地、建设、资源、居民岗位、科技、局势、随机进度等，不保存战报画面和镜头。
- Windows 存档目录：在资源管理器输入 `%USERPROFILE%\AppData\LocalLow\Riverbend\封地之上\Saves`。移机前先关游戏，再复制整个目录；备份后再替换目标机原文件。存档不在游戏压缩包中。覆盖时保留上份有效文件的 .bak，主档不可读且备份可用时可点「读取备份」。
- 本版沿用 v6，保留已经记录的可战人数和伤兵，不重算旧战损。可读 v1～v5，旧档剩余兵力全部可战，伤兵从 0 起算，不追补旧战损。保留研究与点数，v1～v4 不补建助手所。v1、v2 已收复东岸则保留地块和 1/9 进度，不重发奖励。不会扣减旧人口或资源，原栋超出新容量的人员按入庄顺序保留靠前者，其余回到闲置。旧三月未答复的流民事件取消。v5 及更早的程序不能读取 v6，请在升级前另存档位并备份整个 Saves 文件夹。
- 实现：[章节快照](Fief/Assets/Scripts/Domain/ChapterState.cs) · [存档文件](Fief/Assets/Scripts/SaveStore.cs) · [菜单](Fief/Assets/Scripts/Riverbend.Files.cs) · [回归检查](Fief/Assets/Editor/SaveChecks.cs)。

## 声音

标题画面和庄园菜单（Esc）都能分别调节音乐和音效。点击可在「关、低、中、高」之间循环。每次启动默认中档。
标题、庄园经营和严冬危机各有一首中世纪乐曲，切换时淡入淡出。赈济解除危机后恢复日常曲。点击、派工、建造、交易、结算等使用原有音效，已停用自动派工音效。

三月首次查看东岸营地会听到远号，四月贼寇开始劫粮时响警报。短号表示开战。听到拉弓声，距齐射还有约 1.5 秒，按 2 防守；只有「敌方阵脚不稳」才另响破绽提示音。普通胜利、撤退、战败和九境统一各有独立音效。

[曲目与许可](Fief/AudioCredits.md) · [播放逻辑](Fief/Assets/Scripts/Riverbend.Audio.cs) · [战斗音效核验](Docs/AI工作确认/05_测试与迭代/战斗音效接入_V0.3.md) · [配乐核验](Docs/AI工作确认/05_测试与迭代/中世纪音频接入_V0.2/实机核验.md)

## Unity 工程与运行

V0.1 用 Windows 版验证操作，最终平台尚未确定。本次为本地试玩，未对外发布。

### 修改与重建

独立美术样区用 [RiverbendFine.unity](Fief/Assets/Manor3D/RiverbendFine.unity)，菜单 Tools → Fief → Build detailed 3D study；[历史初版](Fief/Assets/Manor3D/RiverbendStudy.unity) 对应 Build separate 3D study。构建会写入对应 Builds 子目录，请先另存现有预览。[独立构建与素材说明](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/庄园3D精制_V0.2/核验与恢复.md)。不用改经营版场景列表。

- 中文字体从本机加载，不分发系统字体。可在仓库根目录运行 `.\启动游戏.cmd --check` 检查程序和关键运行库是否就位，不会打开游戏窗口。
- 编辑器：用 Unity 6000.7.1f1 打开 [Fief](Fief/) 目录，双击 [Riverbend.unity](Fief/Assets/Scenes/Riverbend.unity) 再 Play。项目使用URP与 IMGUI；推荐横屏 16:9。运行游戏不需要打开编辑器。
- 庄园：[构建入口](Fief/Assets/Editor/FiefBuild.cs)绑定经营场景和精制资源；[镜头与地块](Fief/Assets/Scripts/Manor3D/ManorStudy.Game.cs)、[派工与建造](Fief/Assets/Scripts/Manor3D/ManorStudy.Jobs.cs)、[外围](Fief/Assets/Scripts/Manor3D/ManorStudy.Frontier.cs)根据原有经营状态显示。用 `-fief-grove-review` 单独复核模型、点选及派工，输出隔离在 `Builds/Logs/Review/Grove`。
- 改参数：[TrialBalance.cs](Fief/Assets/Scripts/Domain/TrialBalance.cs) 管开局、住房、岗位、助手造价与效率、军费，[Manor.Aides.cs](Fief/Assets/Scripts/Domain/Manor.Aides.cs) 管助手所建设与加成，[Manor.Research.cs](Fief/Assets/Scripts/Domain/Manor.Research.cs) 管科技点数和前置，[Manor.Buildings.cs](Fief/Assets/Scripts/Domain/Manor.Buildings.cs) 管升级资格和产出，[Chapter.cs](Fief/Assets/Scripts/Domain/Chapter.cs) 管首年事件、费用和复盘，[Frontier.cs](Fief/Assets/Scripts/Domain/Frontier.cs) 管九区路线、固定守军、战法与地形、建造点和奖励。若改价格或产量，同时检查界面说明与固定输入用例。模型不引用 UnityEngine。
- 调整界面：[科技树](Fief/Assets/Scripts/Riverbend.Study.cs)复用原有 IMGUI。[Riverbend.cs](Fief/Assets/Scripts/Riverbend.cs) 控制页面与月末；同目录 Map、[Cards](Fief/Assets/Scripts/Riverbend.Cards.cs)、Manage、Events、Ink 分别控制地图、卡片派工、经营面板、文书、绘制。[Skirmish](Fief/Assets/Scripts/Domain/Skirmish.cs) 负责实时结算；Battle 负责交锋，[Engagement](Fief/Assets/Scripts/Riverbend.Engagement.cs) 绘制阵型和即时反馈，Debrief 绘制战报，Review 的 `-fief-review` 和 `-fief-load-review` 依次执行实时走查和跨进程读取，存档隔离在 `Builds/Logs/Review/Saves`。`-fief-frontier-review` 在 `Builds/Logs/Review/Frontier` 单独走查九区（部分片段实时截屏，其余加速结算）。正常双击不会自动操作或写复核截图。
- 重建：在 Unity 的 **Tools → Fief → Build Windows demo** 运行；或在本目录下用 PowerShell 执行下列命令。先备份已有包和走查截图；构建会替换 Win64 目录中的程序，不自动更新 ZIP。以下命令的最后一步执行自动走查，截图写入 `Fief/Builds/Logs/Review/`。

```powershell
$u = "$env:ProgramFiles\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
$p = (Resolve-Path '.\Fief').Path
New-Item -ItemType Directory -Force -Path "$p\Builds\Logs" | Out-Null
& $u -batchmode -nographics -quit -projectPath $p -executeMethod FiefBuild.Windows -logFile "$p\Builds\Logs\rebuild.log" | Out-Null
if ($LASTEXITCODE -ne 0) { throw '请检查 rebuild.log' }
& "$p\Builds\Win64\Fief.exe" -fief-review -screen-fullscreen 0 -screen-width 1366 -screen-height 768 -logFile "$p\Builds\Logs\review.log" | Out-Null
```

## 本机 MCP（可选，仅开发用）

1. 在受信任的仓库根目录启动新的 Codex 会话；若客户端没有重新加载项目级配置 `.codex/config.toml`（本机文件，不随 Git 检出），完全退出再打开。终端用 `codex mcp get unityMCP` 检查。只见 enabled 不能证明 Unity 在线。
2. 工程关闭时可用 [Open-Unity-MCP.cmd](Open-Unity-MCP.cmd) 打开本机指定版本并调用 `FiefBuild.Connect`。若工程已经打开，选择 **Tools → Fief → Connect local Codex (stdio)**。使用本会话的 stdio 桥，不必在插件里点 Configure All 或另起 HTTP 服务器。若 Unity 出现首次设置向导，可先关闭，勿覆盖其他客户端。
3. Codex 通过 uvx 拉起固定版本服务。先读 `mcpforunity://instances` 和 `mcpforunity://project/info`，确认路径为本仓库根目录下的 `Fief/`。若有重名实例，按当次返回的完整实例 ID 明确选取，不依赖旧端口或旧哈希。关闭编辑器即停止此次桥接。试玩包中没有编辑器桥接工具。

## 取材与边界

- 经营地图实时渲染 [27 种 Tripo 模型](Docs/AI工作确认/03_美术与界面/河湾全境3D_V0.3/模型与地貌.md)和项目生成的景物，地表等原料来自 Poly Haven（CC0）。原先的[分层逻辑](Fief/Assets/Scripts/Riverbend.Tripo.cs)仅供未绑定 3D 的旧场景使用。标题、商队与战场仍用原图，音频不变。见[美术来源与制作说明](Fief/ArtCredits.md)。
- [人口卡片修订](Docs/AI工作确认/01_策划文档/人口卡片与购入修订_V0.1.md)优先于旧版月结与岗位草案。试玩每人耗 2 粮；普通田Ⅰ级 1 岗产 10 粮，Ⅱ级 2 岗每人 11 粮，升级不自动派人。开局有三处空地，九片外围合计再开 13 处建造点，都可选住宅或农田、拆除重建。[试玩科技](Docs/封地之上/02_数值与配置/关键数值.md#河湾科技树)含经济 8 项、军事 9 项；农田、住宅、交易所、天文台、兵营可升至Ⅲ级。
- [局势算例](Docs/AI工作确认/02_数值与配置/封地之上_局势参数与事件推演草案_V0.3.md)改成可重复的片段。三月派工与购人教学、四月渗水警告、五六月修堤、八月商队、十月初雪预警、十一十二月严冬，自动走查默认种子 17，战场风云版普通新游戏不再固定种子，读档沿用原种子和随机进度。闲人修堤保留自给；未赈济时每岗少 1 粮，过期只扣一次 18 金，不触发额外战斗。十二月复盘不是正式胜负。后续自由经营不重复这批事件。
- 首版先验证选择与反馈。无阵营战争、正式三阶段结局、制度分叉、事件授予科技或阶层转化。外围战损只扣常规兵，不扣领民；每片只计一次规模和威望，主线完成不直接授爵；不能拿本版的裁兵倾向决定正式军费。
