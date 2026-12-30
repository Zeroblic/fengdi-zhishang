# 封地之上 · 河湾庄园 · 助手所版

**在这台电脑上，双击根目录的 [启动游戏.cmd](启动游戏.cmd) 即可试玩。** 不用打开 Unity，也不用启动 MCP。每月结算后自动存档。本月有新操作，退出前请按 Esc → 保存游戏。

开局 1 农奴、2 自由民、1 贵族，已入住但无人上岗。把[底部人口卡拖到建筑](Fief/Builds/Logs/Review/StaffDrag.png)，按住 Shift 可用同一阶层填满这一栋。直接从建筑拖到另一栋换岗，右键建筑或拖回底部撤人。混合用工时点击建筑选择阶层。开局兵力为 0，可派自由民或贵族到兵营练兵。三月起就能点地图东侧的红盾查看敌情、自由出征，四月才开始劫粮，每月 10 粮，收复当月停止。

**助手所**：点[交易所](Fief/Builds/Logs/Review/AideBuild.png)，或从科技树进「天文台与助手所」、从常规军进「兵营与助手所」。在建筑里另付 6 金建Ⅰ级，拖入农奴或点「派入」。同一名农奴可以种粮，也可以帮商人赚金、帮贵族研究或帮驻军练兵，但月底只算最后一岗。[换岗前的预览](Fief/Builds/Logs/Review/AideSwitch.png)同时显示原岗损失和新岗收益。只有助手、[主岗空着](Fief/Builds/Logs/Review/AideWaiting.png)时不增产。每人 +40%、逐级费用 6 / 10 / 16 金均为[试玩参数](Docs/封地之上/02_数值与配置/关键数值.md#助手所)。

**科技树**：将贵族拖到天文台，初始每月产 3 点。按 T 或点顶栏科技，打开[经济树](Fief/Builds/Logs/Review/Economy.png)与[军事树](Fief/Builds/Logs/Review/Military.png)。点卡片只查看，右侧研究按钮才扣点。还缺[跨树前置](Fief/Builds/Logs/Review/CrossTree.png)时，点右侧前置查看，学完点「返回目标」。研究不扣金，不自动施工；到对应建筑逐级付费。

**主线「统一完整领土」**：点击左上角任务或按 Q 打开[行军图](Fief/Builds/Logs/Review/Frontier/Routes.png)。西、南、东三路都能起兵。接壤后可查守军约数与建造点，不限月份、兵力或挑战次数。东岸最弱，也可[从南路绕到河岸](Fief/Builds/Logs/Review/Frontier/Detour.png)。每次胜利永久收复一片，拿到资源和威望；[集齐 9/9](Fief/Builds/Logs/Review/Frontier/UnifiedMap.png) 后可继续经营。

地图默认显示[整座河湾](Fief/Builds/Logs/Review/03-manor.png)。滚轮围绕指针缩放，也可点右上角 − / +。放大至 [2 倍](Fief/Builds/Logs/Review/BuildingNames.png)出现建筑名称和岗位条，拖动空白处平移，Home 或「复位」回到全图。

四月和十月点击左上角的[暴雨](Fief/Builds/Logs/Review/RainPrelude.png)或[初雪](Fief/Builds/Logs/Review/SnowPrelude.png)消息可读来报。点主堡或按 B 查看[月度账本](Fief/Builds/Logs/Review/AprilLedger.png)，本月净收入下方列出来源和开销。

首次有兵出征可先演练，布阵时可重温。战前选一招，点「开始交锋」。用鼠标或 1 / 2 / 3 换招；每半秒结算，不暂停、不跳过。长按撤退一秒，松开取消。战后可查看[军力曲线与逐次记录](Fief/Builds/Logs/Review/History.png)。

三月有 12 粮、12 金。点地图底部「买农奴」即时花粮买一人，价格为购买前总人口 × 3 粮。新来者当月就计口粮。缺房的人在灰色帐篷卡上，不可上岗。人口不会自然增长，也不自动填岗。把庄园经营到十二月，看看年末账本。

| 要做什么 | 在哪里找 |
| --- | --- |
| 试玩 | [Windows 程序](Fief/Builds/Win64/Fief.exe) · [操作说明](Docs/封地之上/04_游戏原型/原型范围.md) · [实机画面](Fief/Builds/Logs/Review/Clash.png) |
| 拷给另一台电脑 | [完整 Win64 压缩包](Fief/Builds/封地之上_河湾庄园_助手所版_Win64.zip)，全部解压后运行 Fief.exe，不能只复制程序。 |
| 打开工程 | 用 Unity Hub 添加仓库根目录下的 [Fief](Fief/) 文件夹，版本 6000.7.1f1。若 Hub 里还保留旧路径，请选新位置。 |
| 查看进度 | [主策划目录](Docs/封地之上/项目进度.md) · [工程进度](Docs/AI工作确认/项目进度.md) · [实机核验](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/助手所版核验.md) |

**刚从 Git 检出？** 仓库保存源码、场景、资源和依赖，不保存 Unity 缓存、本机设置或生成的试玩包。打开 `Fief/`，选择 **Tools → Fief → Build Windows demo**，构建完成后再双击启动脚本。按 P 查看名册、B 查账、T 研究，Esc 取消派工或返回。

## 保存与继续游戏

- 庄园地图按 Esc 或点右上角菜单，选择「保存游戏」或「读取存档」。有 3 个手动档和独立的月末自动档。标题页可直接[读取存档](Fief/Builds/Logs/Review/LoadSlots.png)。覆盖手动档和在局内读档前会提示确认。
- 自动档为所有新开局共用，下次月结会替换。布阵或交锋中不能存读档，请先回到庄园。记录战后存活兵力与土地、建设、资源、居民岗位、科技、局势、随机进度等，不保存战报画面和镜头。
- Windows 存档目录：在资源管理器输入 `%USERPROFILE%\AppData\LocalLow\Riverbend\封地之上\Saves`。移机前先关游戏，再复制整个目录；备份后再替换目标机原文件。存档不在游戏压缩包中。覆盖时保留上份有效文件的 .bak，主档不可读且备份可用时可点「读取备份」。
- 本版写 v5，记录助手所等级及人员，可读 v1～v4。保留原研究与点数，旧档三处助手所均未建，不补发科技、不扣建造费。v1、v2 旧档若已收复东岸，保留原有地块和 1/9 进度，不重发奖励。不会扣减旧人口或资源，原栋超出新容量的人员按入庄顺序保留靠前者，其余回到闲置。旧三月未答复的流民事件取消。旧程序不能读取 v5，回退前另存档位并备份整个 Saves 文件夹。
- 实现：[章节快照](Fief/Assets/Scripts/Domain/ChapterState.cs) · [存档文件](Fief/Assets/Scripts/SaveStore.cs) · [菜单](Fief/Assets/Scripts/Riverbend.Files.cs) · [回归检查](Fief/Assets/Editor/SaveChecks.cs)。

## 声音

标题画面和庄园菜单（Esc）都能分别调节音乐和音效。点击可在「关、低、中、高」之间循环。每次启动默认中档。
标题、庄园经营和严冬危机各有一首中世纪乐曲，切换时淡入淡出。赈济解除危机后恢复日常曲。点击、派工、建造、交易、结算等使用原有音效，已停用自动派工音效。

三月首次查看东岸营地会听到远号，四月贼寇开始劫粮时响警报。短号表示开战。听到拉弓声，距齐射还有约 1.5 秒，按 2 防守；箭落后听到短刃声，可按 3 尝试奇袭。 普通胜利、撤退、战败和九境统一各有独立音效。

[曲目与许可](Fief/AudioCredits.md) · [播放逻辑](Fief/Assets/Scripts/Riverbend.Audio.cs) · [战斗音效核验](Docs/AI工作确认/05_测试与迭代/战斗音效接入_V0.3.md) · [配乐核验](Docs/AI工作确认/05_测试与迭代/中世纪音频接入_V0.2/实机核验.md)

## Unity 工程与运行

V0.1 用 Windows 版验证操作，最终平台尚未确定。没有购买资源或对外发布。

### 修改与重建

- 中文字体从本机加载，不分发系统字体。可在仓库根目录运行 `.\启动游戏.cmd --check` 检查程序和关键运行库是否就位，不会打开游戏窗口。
- 编辑器：用 Unity 6000.7.1f1 打开 [Fief](Fief/) 目录，双击 [Riverbend.unity](Fief/Assets/Scenes/Riverbend.unity) 再 Play。项目使用内置渲染管线与 IMGUI；推荐横屏 16:9。运行游戏不需要打开编辑器。
- 改参数：[TrialBalance.cs](Fief/Assets/Scripts/Domain/TrialBalance.cs) 管开局、住房、岗位、助手造价与效率、军费，[Manor.Aides.cs](Fief/Assets/Scripts/Domain/Manor.Aides.cs) 管助手所建设与加成，[Manor.Research.cs](Fief/Assets/Scripts/Domain/Manor.Research.cs) 管科技点数和前置，[Manor.Buildings.cs](Fief/Assets/Scripts/Domain/Manor.Buildings.cs) 管升级资格和产出，[Chapter.cs](Fief/Assets/Scripts/Domain/Chapter.cs) 管首年事件、费用和复盘，[Frontier.cs](Fief/Assets/Scripts/Domain/Frontier.cs) 管九区路线、固定守军、建造点与奖励。若改价格或产量，同时检查界面说明与固定输入用例。模型不引用 UnityEngine。
- 调整界面：[科技树](Fief/Assets/Scripts/Riverbend.Study.cs)复用原有 IMGUI。[Riverbend.cs](Fief/Assets/Scripts/Riverbend.cs) 控制页面与月末；同目录 Map、[Cards](Fief/Assets/Scripts/Riverbend.Cards.cs)、Manage、Events、Ink 分别控制地图、卡片派工、经营面板、文书、绘制。[Skirmish](Fief/Assets/Scripts/Domain/Skirmish.cs) 负责实时结算；Battle 和 Debrief 分别绘制交锋及战报，Review 的 `-fief-review` 和 `-fief-load-review` 依次执行实时走查和跨进程读取，存档隔离在 `Builds/Logs/Review/Saves`。`-fief-frontier-review` 在 `Builds/Logs/Review/Frontier` 单独走查九区（加速战斗时钟）。正常双击不会自动操作或写复核截图。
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

- 底图是项目已有的[城堡与农庄 V0.3](Fief/Assets/Resources/Manor.png)与[河湾全景 V0.4](Fief/Assets/Resources/Valley.png)，按原始字节复制到 Resources。经营地图仅使用河湾全景，所有倍率共用同一套坐标；城堡与农庄保留为旧素材。升级、用工与空地以标牌和状态条表达。没有新生成游戏美术或配乐。
- [人口卡片修订](Docs/AI工作确认/01_策划文档/人口卡片与购入修订_V0.1.md)优先于旧版月结与岗位草案。试玩每人耗 2 粮；普通田Ⅰ级 1 岗产 10 粮，Ⅱ级 2 岗每人 11 粮，升级不自动派人。开局有三处空地，九片外围合计再开 13 处建造点，都可选住宅或农田、拆除重建。[试玩科技](Docs/封地之上/02_数值与配置/关键数值.md#河湾科技树)含经济 8 项、军事 9 项；农田、住宅、交易所、天文台、兵营可升至Ⅲ级。
- [局势算例](Docs/AI工作确认/02_数值与配置/封地之上_局势参数与事件推演草案_V0.3.md)改成可重复的片段。三月派工与购人教学、四月渗水警告、五六月修堤、八月商队、十月初雪预警、十一十二月严冬，固定随机种子 17 便于对比。闲人修堤保留自给；未赈济时每岗少 1 粮，过期只扣一次 18 金，不触发额外战斗。十二月复盘不是正式胜负。后续自由经营不重复这批事件。
- 首版先验证选择与反馈。无阵营战争、正式三阶段结局、制度分叉、事件授予科技或阶层转化。外围战损只扣常规兵，不扣领民；每片只计一次规模和威望，主线完成不直接授爵；不能拿本版的裁兵倾向决定正式军费。
