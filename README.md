# 封地之上 v0.3.6 · 九区合围

一款中世纪领地经营游戏。你要打理河湾庄园，安排领民生产和练兵，收复九区，守住家园。

## 启动

- **已有 Windows 试玩包**：完整解压，双击 `Fief.exe`。本机已有构建时，也可双击根目录的 [启动游戏.cmd](启动游戏.cmd)。
- **从 Git 构建**：用 Unity **6000.7.1f1** 打开 [Fief](Fief/)，执行 **Tools → Fief → Build Windows demo**。构建完成后运行 `.\启动游戏.cmd --check` 检查文件，再双击启动器。Git 不包含 Windows 程序和压缩包。

## 第一局

选「接掌庄园」→「跟着做」。春耕后点左上角定位天文台，拖入贵族，月底获得科技点。按 **T** →「科技树入门」试查跨树路线。天文台、兵营和交易所可建助手所。主岗有人时，派农奴帮工就能增产。首次派主岗时可看月产对比。选学可跳过，右上「？」可重看。

别忘了派自由民或贵族到兵营。**Q** 看路线，**G** 查来报，**B** 看收支，**T** 研究科技。布阵时看敌军特质，交锋时用 **1 / 2 / 3** 切换进攻、防守、奇袭。特质自动生效，不必抢按。仍要留意齐射和变招预告。

留意驿站捎来的消息。最初可能只有一点线索，等确报到达再安排应对。按 G 打开来报，点信签切换。切换不会暂停其他来报。15 分钟是试玩目标，不是倒计时。

沿用 v0.3.0 / v0.3.1 的 `SavesJam`（格式 12）。已经收到的来报按旧日期推进，之后收到的采用新准备期。旧版演练不写档。回退程序前请备份存档，旧版不识别新版生成的部分日期。

## 开发记录（含玩法剧透）

- [胜局尾声「界碑之外」](Docs/AI工作确认/01_策划文档/九区合围_界碑之外_V0.3.6.md)：复用五屏对白，末页加「待续」。

- [助手所增产提示](Docs/AI工作确认/03_美术与界面/助手所增产提示_V0.3.5.md)：不用先打开科技树，派工时就能看见一名助手的作用。

- [科技树与助手所教学](Docs/AI工作确认/03_美术与界面/科技树与助手所_经营教学_V0.3.4.md)：先试查研究路线、比较用工收益，再决定怎么投入。

- [事件工地完工反馈](Docs/AI工作确认/03_美术与界面/事件工地完工反馈_V0.3.3.md)：工地的锤子和人数表示在岗情况；修好后原地出现对勾和「无需派工」。

- [局势准备和来报展示](Docs/AI工作确认/01_策划文档/局势准备与分阶段来报_实装_V0.3.2.md) · [同种子模拟](Docs/AI工作确认/02_数值与配置/局势准备_同种子对照_V0.3.2.md)

- [十项敌军被动与适用范围](Docs/AI工作确认/01_策划文档/九区与中军_被动实装_V0.3.1.md) · [试配与对照](Docs/AI工作确认/02_数值与配置/九区与中军_被动试配_V0.3.1.md)
- [九区合围：兵力、奖励与结局](Docs/AI工作确认/01_策划文档/GameJam九区合围_实装确认_V0.3.0.md)
- [九区合围与前序迭代：16 篇开发日志](Docs/AI工作确认/06_作品集/开发日志_九区合围与前序迭代.md) · [历期开发日志和早期图文记录](Docs/AI工作确认/06_作品集/)
- [美术来源与 Tripo 使用说明](Fief/ArtCredits.md) · [音乐和音效署名](Fief/AudioCredits.md)

## 本地资料

本机 v0.3.6 与运行中的旧程序分开安装。先保存并退出旧窗口，再用根目录启动器打开新版。已包含 v0.3.5 助手提示，无需另装。仅当前工程版号匹配且本机有 Win64-0.3.6 时优先启动该目录；自行重建同版请直接运行 Win64/Fief.exe。

[Windows 整包](Fief/Builds/封地之上_九区合围_v0.3.6_Win64.zip) · [主策划进度](Docs/封地之上/项目进度.md) · [操作说明](Docs/封地之上/04_游戏原型/原型范围.md) · [实机验证与恢复](Docs/AI工作确认/05_测试与迭代/界碑之外_v0.3.6/核验与恢复.md) · [图文开发日志](Docs/AI工作确认/06_作品集/界碑之外_Devlog_V0.3.6.md)

## Unity 工程与运行

### 修改与重建

独立美术样区用 [RiverbendFine.unity](Fief/Assets/Manor3D/RiverbendFine.unity)，菜单 Tools → Fief → Build detailed 3D study；[历史初版](Fief/Assets/Manor3D/RiverbendStudy.unity) 对应 Build separate 3D study。构建会写入对应 Builds 子目录，请先另存现有预览。[独立构建与素材说明](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/庄园3D精制_V0.2/核验与恢复.md)。不用改经营版场景列表。

- 中文字体从本机加载，不分发系统字体。可在仓库根目录运行 `.\启动游戏.cmd --check` 检查程序和关键运行库是否就位，不会打开游戏窗口。
- 编辑器：用 Unity 6000.7.1f1 打开 [Fief](Fief/) 目录，双击 [Riverbend.unity](Fief/Assets/Scenes/Riverbend.unity) 再 Play。项目使用URP与 IMGUI；推荐横屏 16:9。运行游戏不需要打开编辑器。
- 庄园：[构建入口](Fief/Assets/Editor/FiefBuild.cs)绑定经营场景和精制资源；[镜头与地块](Fief/Assets/Scripts/Manor3D/ManorStudy.Game.cs)、[派工与建造](Fief/Assets/Scripts/Manor3D/ManorStudy.Jobs.cs)、[外围](Fief/Assets/Scripts/Manor3D/ManorStudy.Frontier.cs)根据原有经营状态显示。用 `-fief-grove-review` 单独复核模型、点选及派工，输出隔离在 `Builds/Logs/Review/Grove`。
- 改参数：[TrialBalance.cs](Fief/Assets/Scripts/Domain/TrialBalance.cs) 管开局、住房、岗位、助手造价与效率、军费及被动试配，[Manor.Aides.cs](Fief/Assets/Scripts/Domain/Manor.Aides.cs) 管助手所建设与加成，[Manor.Research.cs](Fief/Assets/Scripts/Domain/Manor.Research.cs) 管科技点数和前置，[Manor.Buildings.cs](Fief/Assets/Scripts/Domain/Manor.Buildings.cs) 管升级资格和产出，[Chapter.cs](Fief/Assets/Scripts/Domain/Chapter.cs) 管首年事件、费用和复盘，[Frontier.cs](Fief/Assets/Scripts/Domain/Frontier.cs) 管九区路线、固定守军、战法与地形、建造点和奖励。若改价格或产量，同时检查界面说明与固定输入用例。模型不引用 UnityEngine。
- 调整界面：[科技树](Fief/Assets/Scripts/Riverbend.Study.cs)复用原有 IMGUI。[Riverbend.cs](Fief/Assets/Scripts/Riverbend.cs) 控制页面与月末；同目录 Map、[Cards](Fief/Assets/Scripts/Riverbend.Cards.cs)、Manage、Events、Ink 分别控制地图、卡片派工、经营面板、文书、绘制。[Skirmish](Fief/Assets/Scripts/Domain/Skirmish.cs) 负责实时结算；Battle 负责交锋，[Engagement](Fief/Assets/Scripts/Riverbend.Engagement.cs) 绘制阵型和即时反馈，Debrief 绘制战报，Review 的 `-fief-review` 和 `-fief-load-review` 依次执行实时走查和跨进程读取，存档隔离在 `Builds/Logs/Review/Saves`。`-fief-frontier-review` 在 `Builds/Logs/Review/Frontier` 单独走查九区（部分片段实时截屏，其余加速结算）。`-fief-full-tech-review` 在 `Builds/Logs/Review/FullTech` 使用加资测试局，实点双树和[事件图鉴](Fief/Assets/Scripts/Riverbend.EventBook.cs)，检查互斥、存档和跨年商队；正常双击不会自动操作或写复核截图。
- 参赛局：`-fief-passive-review` 走查九区布阵、交锋与战报，`-fief-jam-review` 检查来报可见性、首胜、确报、同月守庄、联军五波和读档。截图与测试存档分别写入 `Builds/Logs/Review/Passives` 与 `Builds/Logs/Review/Jam`，测试资源和快进结果不用于玩家计时。
- 世界局势：用 `-world-review` 复核来信与渡口派工，接着用 `-world-review -world-readback` 验证跨进程读档。测试存档在 Builds/Logs/Review/World。自动走查会将测试进程的监听音量设为 0，不影响正常游戏。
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

试玩和常规构建都不需要 MCP。旧脚本 [Open-Unity-MCP.cmd](Open-Unity-MCP.cmd) 仍调用 FiefBuild.Connect，当前 [FiefBuild.cs](Fief/Assets/Editor/FiefBuild.cs) 未提供该方法和对应菜单，请勿用旧脚本启动。开发时请直接用 Unity Hub 打开 Fief；如需 MCP，先核对当前插件安装和连接状态。
