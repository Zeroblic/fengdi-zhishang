# 封地之上 · 战斗与威胁音效选材草案 V0.3
2026-12-29 ｜ 河湾庄园 · 首战演练版 ｜ 待主策划试听，未接入 Unity

[打开离线试听](东岸战报_离线试听.html) · [约 19 秒串听](战斗与威胁_试听.mp3) · [12 个 WAV](WAV/) · [取样文件](Sources/)

**先听「新方案 · 盾挡」，再听现有对照。** 建议优先选短战号、警鼓、张弓。首战只给玩家 4 秒：能否在不看倒计时的情况下，听到拉弦就想起切防守？长号保留给不赶时间的场合，避免跟第一声警鼓争位置。试听串从 0 秒起是短战号与第一轮盾挡，5.48 秒长号，8.95 秒远号，12.10 秒劫粮，14.80 秒起依次为胜、撤、败。

## 对照依据
工程资源目录有 16 个 WAV，Riverbend.Audio.cs 显式加载 15 个。Riverbend.Battle.cs 的开始交锋与两次倒计时均复用急报 urgent；齐射后复用增派 staff_plus；结束时胜利复用岁末，其他结果复用减派。试听页原版对照用工程现有的两个音效按时点重排，不是实机录音，不含点击或配乐。制作这一批是为了让玩家区分事件，不是给每半秒的伤害都加声音。

Skirmish.cs 每 0.5 秒一步，第一轮第 8 步齐射，之后 2 秒可抓破绽。建议开战只在 StartBattle 成功后触发，演练、重温不鸣号。若当步已经分出胜负，只播结算。破绽的 0.24 秒错位仅为试听建议，**不推迟游戏判定**。四月劫粮和三月首次发现要分开，不让普通月结听起来也像开战。

| 场景 / WAV | 秒 | 素材代号 | 触发建议 |
|---|---:|---|---|
| [开战 · 短战号](WAV/start_horn.wav) | 0.96 | H + D | 实战开始吹一次。0.96 秒收住，给第一次预警留空。 |
| [开战 · 山谷长号](WAV/start_long.wav) | 2.99 | H + F | 备选。适合战前展示，不与短战号连播。 |
| [三月 · 林外远号](WAV/camp_distant.wav) | 2.66 | F | 首次发现东岸营地。只传来远号，不敲鼓。 |
| [四月 · 劫粮警报](WAV/raid_alarm.wav) | 1.86 | W + D + T | 首次实际劫粮。两记闷鼓压着低号，重开面板不重复。 |
| [齐射前 3 秒 · 警鼓](WAV/warn_drum.wav) | 0.69 | D + T | 一次重拍。对应现有 VolleyIn == 6。 |
| [齐射前 1.5 秒 · 张弓](WAV/warn_bow.wav) | 0.87 | B + D | 先轻击，再拉弦。听到这一声就该切防守。 |
| [齐射 · 盾挡](WAV/volley_guard.wav) | 0.53 | A + S + M + T | 防守接住齐射。短促金属碰撞后迅速收声。 |
| [齐射 · 箭入木](WAV/volley_hit.wav) | 0.84 | A + T + D | 没切防守。散落的箭声和更长的低频，与盾挡二选一。 |
| [破绽 · 拔锋](WAV/opening.wav) | 0.49 | K + M | 两秒反击窗口开始时提示一次。若已有齐射声，延后约 0.24 秒。 |
| [胜利 · 盾阵应和](WAV/victory.wav) | 1.28 | M + D + H | 胜利结算。两声金属碰击，短号作答，不再借用岁末钟。 |
| [撤退 · 远号消退](WAV/withdraw.wav) | 1.57 | F + D | 长按撤退成功后再响；中途松开不播。 |
| [败退 · 沉盾落地](WAV/defeat.wav) | 0.98 | S + T + D | 失败结算。盾落地后只留一记低鼓，不与撤退号混用。 |

## 来源和使用条件
以下 10 份音源的作者页或包内许可均标注 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)，允许商用、修改、再分发，不强制署名。保留作者供追溯。9 份 Freesound 均为作者页公开的 HQ MP3 预览，不是上传的无损原件；木击来自 Kenney Impact Sounds 1.0 的固定版本镜像（核对 Git blob 与项目既有许可）。输出 44.1 kHz、16 bit、单声道 PCM WAV，经裁切、变速降调、滤波、叠层与淡入淡出处理；转成 WAV 不会恢复有损细节。并非历史乐器原声：H 为塑料管拟音，W 为处理过的吹瓶声，K 为厨具相击。
 
- **H** · adharca — [war horn.wav](https://freesound.org/people/adharca/sounds/539956/) · [取样文件](https://cdn.freesound.org/previews/539/539956_4366671-hq.mp3) · 本地 `Sources/539956.mp3`
- **F** · DeVern — [Distant War Horn.wav](https://freesound.org/people/DeVern/sounds/512490/) · [取样文件](https://cdn.freesound.org/previews/512/512490_2866779-hq.mp3) · 本地 `Sources/512490.mp3`
- **W** · MalikArsYasakani — [Stylized Medieval Battle Horn Sounds 01](https://freesound.org/people/MalikArsYasakani/sounds/886007/) · [取样文件](https://cdn.freesound.org/previews/886/886007_16860678-hq.mp3) · 本地 `Sources/886007.mp3`
- **D** · cabled_mess — [Frame drum_oneshot_RAW_15.wav](https://freesound.org/people/cabled_mess/sounds/345635/) · [取样文件](https://cdn.freesound.org/previews/345/345635_5450487-hq.mp3) · 本地 `Sources/345635.mp3`
- **B** · Paveroux — [Bow Drawn](https://freesound.org/people/Paveroux/sounds/490556/) · [取样文件](https://cdn.freesound.org/previews/490/490556_992525-hq.mp3) · 本地 `Sources/490556.mp3`
- **A** · mcaseydesign — [volley of arrows01.wav](https://freesound.org/people/mcaseydesign/sounds/474121/) · [取样文件](https://cdn.freesound.org/previews/474/474121_9264063-hq.mp3) · 本地 `Sources/474121.mp3`
- **S** · nekoninja — [shield guard](https://freesound.org/people/nekoninja/sounds/370203/) · [取样文件](https://cdn.freesound.org/previews/370/370203_4682356-hq.mp3) · 本地 `Sources/370203.mp3`
- **M** · marchelonia — [Sword hitting a shield](https://freesound.org/people/marchelonia/sounds/588277/) · [取样文件](https://cdn.freesound.org/previews/588/588277_6461270-hq.mp3) · 本地 `Sources/588277.mp3`
- **K** · JohnBuhr — [Sword_Clash (7).wav](https://freesound.org/people/JohnBuhr/sounds/326868/) · [取样文件](https://cdn.freesound.org/previews/326/326868_4077311-hq.mp3) · 本地 `Sources/326868.mp3`
- **T** · Kenney — [impactWood_heavy_002.ogg](https://kenney.nl/assets/impact-sounds) · [取样文件](https://raw.githubusercontent.com/GeorgeQLe/assets-sfx-combat/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/impact-sounds/Audio/impactWood_heavy_002.ogg) · 本地 `Sources/impactWood_heavy_002.ogg`

对照额外使用工程中已有的 Kenney [RPG Audio](https://kenney.nl/assets/rpg-audio) 的 dropLeather 与 [Interface Sounds](https://kenney.nl/assets/interface-sounds) 的 click_003，均 CC0。仅用于比较，不算新增素材。

## 验证与恢复
见 [核验](核验/核验.md)、[取样文件和成品 SHA-256](SHA256.txt)。未修改游戏、配乐或保存数据。若不采用，删除本草案目录即可；另有项目进度的相应选材条目可移除。不必还原游戏构建。
