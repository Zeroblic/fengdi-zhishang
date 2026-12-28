# 封地之上 · 河湾庄园 V0.1

**在这台电脑上，双击根目录的 [启动游戏.cmd](启动游戏.cmd) 即可试玩。** 不用打开 Unity，也不用启动 MCP。退出不存档。

三月，城门外有四名流民，金库里只有 12 金。收不收留他们？是先盖房开田，还是让老骑士去研究？把庄园经营到十二月，看看年末账本。

| 要做什么 | 在哪里找 |
| --- | --- |
| 试玩 | [Windows 程序](Fief/Builds/Win64/Fief.exe) · [操作说明](Docs/封地之上/04_游戏原型/原型范围.md) · [实机画面](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/庄园.png) |
| 拷给另一台电脑 | [完整 Win64 压缩包](Fief/Builds/封地之上_河湾庄园_中世纪配乐版_Win64.zip)，全部解压后运行 Fief.exe，不能只复制程序。 |
| 打开工程 | 用 Unity Hub 添加仓库根目录下的 [Fief](Fief/) 文件夹，版本 6000.7.1f1。若 Hub 里还保留旧路径，请选新位置。 |
| 查看进度 | [主策划目录](Docs/封地之上/项目进度.md) · [工程进度](Docs/AI工作确认/项目进度.md) · [实机核验](Docs/AI工作确认/05_测试与迭代/河湾庄园_V0.1/实机核验.md) |

**刚从 Git 检出？** 仓库保存源码、场景、资源和依赖，不保存 Unity 缓存、本机设置或生成的试玩包。打开 `Fief/`，选择 **Tools → Fief → Build Windows demo**，构建完成后再双击启动脚本。按 P 调岗、B 查账、T 研究，右键或 Esc 返回。

## 声音

标题画面和庄园菜单（Esc）都能分别调节音乐和音效。点击可在「关、低、中、高」之间循环。每次启动默认中档。
标题、庄园经营和严冬危机各有一首中世纪乐曲，切换时淡入淡出。赈济解除危机后恢复日常曲。点击、派工、建造、交易、结算等使用 16 个音效。

[曲目与许可](Fief/AudioCredits.md) · [播放逻辑](Fief/Assets/Scripts/Riverbend.Audio.cs) · [本次核验](Docs/AI工作确认/05_测试与迭代/中世纪音频接入_V0.2/实机核验.md)

## Unity 工程与运行

V0.1 用 Windows 版验证操作，最终平台尚未确定。没有购买资源或对外发布。

### 修改与重建

- 中文字体从本机加载，不分发系统字体。可在仓库根目录运行 `.\启动游戏.cmd --check` 检查程序和关键运行库是否就位，不会打开游戏窗口。
- 编辑器：用 Unity 6000.7.1f1 打开 [Fief](Fief/) 目录，双击 [Riverbend.unity](Fief/Assets/Scenes/Riverbend.unity) 再 Play。项目使用内置渲染管线与 IMGUI；推荐横屏 16:9。运行游戏不需要打开编辑器。
- 改参数：[TrialBalance.cs](Fief/Assets/Scripts/Domain/TrialBalance.cs) 管开局、住房、岗位、科研和军费，[Chapter.cs](Fief/Assets/Scripts/Domain/Chapter.cs) 管十个月的事件、费用和复盘。若改价格或产量，同时检查界面说明与固定输入用例。模型不引用 UnityEngine。
- 调整界面：[Riverbend.cs](Fief/Assets/Scripts/Riverbend.cs) 控制页面与月末；同目录 Map、Manage、Events、Ink 分别控制地图、经营面板、文书、绘制。Review 只在传入 `-fief-review` 时执行自动走查。正常双击不会自动操作或写复核截图。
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

- 底图是项目已有的[城堡与农庄 V0.3](Fief/Assets/Resources/Manor.png)与[河湾全景 V0.4](Fief/Assets/Resources/Valley.png)，按原始字节复制到 Resources。沿用两档示意图，不是同一三维场景；升级、用工与空地以标牌和状态条表达。没有新生成游戏美术或配乐。
- 以[月结规则](Docs/AI工作确认/01_策划文档/封地之上_月度结算规则草案_V0.6.md)和[建筑岗位](Docs/AI工作确认/01_策划文档/封地之上_建筑与岗位规则草案_V0.3.md)为准。采用[开局推演](Docs/AI工作确认/02_数值与配置/封地之上_建筑参数与开局推演草案_V0.1.md)的生产骨架，补入初始天文台。教学例产 2 耗 3 无法支撑连续经营，故本例改用普通田每岗 4 粮、每人耗 2 粮。只有三处新增点可选住宅或农田、拆除重建。研究只开放两个试装节点，解锁后还需付费升级。
- [局势算例](Docs/AI工作确认/02_数值与配置/封地之上_局势参数与事件推演草案_V0.3.md)改成可重复的片段。三月流民、四月渗水警告、五六月修堤、八月商队、十月初雪预警、十一十二月严冬，固定随机种子 17 便于对比。闲人修堤保留自给；未赈济时每岗少 1 粮，过期只扣一次 18 金，不接战斗。十二月复盘不是正式胜负。后续自由经营不重复这批事件。
- 首版先验证选择与反馈。无存档、阵营战争、正式三阶段结局、完整科技树或阶层转化。初始兵力与维护有成本，尚没有战斗收益；不能拿本版的裁兵倾向决定正式军费。
