# 封地之上｜河灣莊園音訊選材草案 V0.1

2026-12-28 · 依 Unity 版河灣莊園 V0.1 選材。這是可試聽的候選庫，沒有修改遊戲、設定採購或加入播放邏輯。

**先開啟[離線試聽頁](河灣莊園_音效試聽與配樂選單.html)**，點「試聽一個經營月」。依序是選址、建屋、增派、查帳、結算。要聽一般按鍵，點第 01 項。頁面可另存個別 WAV；不需安裝或登入。原音效與授權證明都在本包，配樂及自然環境聲僅提供作者頁。

## 先聽哪一組

- **莊園常駐**：從下表的 At Water’s Edge 開始，打開帳本時不換曲。若要讓整個公開專案都使用 CC0，改用 Moonwell Glade 作短開場，日常改聽水流和鳥聲，避免每 25 秒重複同一段。
- **點擊與成交**：按鈕只響一次。查看本月預計用開書聲，實際成交才響錢幣，避免玩家誤以為收入已經進帳。
- **月結與歲末**：確認面板不是結算成功。普通月結翻頁，首次進入危機頁改用急報，十二月回顧則改敲一次鐘。不要把三個聲音疊在一起。
- **待實機試聽**：連按派工 10 次，確認不刺耳；點不足人手的「＋」應與成功派工有別；按 Enter 和滑鼠結算各測一次；試聽兩個完整配樂循環。月結和配樂使用建議不是已確認規則。

## 背景音樂｜僅列作者來源

| 使用時機 | 曲名與作者頁 | 長度 | 來源及授權 |
|---|---|---:|---|
| 莊園日常 | [At Water’s Edge](https://cinnamonshops.itch.io/cozy-free-sample-pack-life-sim-farming-rpg-music-pack-royalty-free) | 3:02 | Cinnamon Shops · 作者的免費樣包條款 |
| 八月商隊 | [Market Morning](https://cinnamonshops.itch.io/cozy-free-sample-pack-life-sim-farming-rpg-music-pack-royalty-free) | 2:27 | Cinnamon Shops · 作者的免費樣包條款 |
| 秋末預警 | [Lanterns in the Hollow](https://cinnamonshops.itch.io/cozy-free-sample-pack-life-sim-farming-rpg-music-pack-royalty-free) | 2:22 | Cinnamon Shops · 作者的免費樣包條款 |
| 接掌莊園 | [Moonwell Glade](https://sheetwise.itch.io/rune-halls-bgm-loops) | 25.3 秒 | Sheetwise Studio · CC0 |
| 天文台 | [Rune Library](https://sheetwise.itch.io/rune-halls-bgm-loops) | 24.0 秒 | Sheetwise Studio · CC0 |
| 歲末回顧 | [Last Campfire](https://sheetwise.itch.io/rune-halls-bgm-loops) | 27.4 秒 | Sheetwise Studio · CC0 |

[Free Sample Pack](https://cinnamonshops.itch.io/cozy-free-sample-pack-life-sim-farming-rpg-music-pack-royalty-free)：下載的是免費樣包而非完整版。僅以作者明示的商業遊戲、互動及影音用途使用，署名自選。不要將原曲放在可單獨下載的公開素材庫或發行原聲帶。  
[Rune Halls](https://sheetwise.itch.io/rune-halls-bgm-loops)：07、03、08 為 CC0，提供 OGG / WAV。作者揭露 AI 輔助編碼，以程式合成聲音。[分曲說明](https://sheetwise.itch.io/rune-halls-bgm-loops/devlog/1917828/calm-town-and-inn-music-for-fantasy-rpgs-3-free-loops-cc0)。  
兩頁均標示可無縫循環。僅核對作者頁，未下載或試聽配樂，未測試循環接縫。

## 河灣與天氣｜僅列作者來源

- [river_birds.wav · DarkShroom](https://freesound.org/people/DarkShroom/sounds/645326/) · 1:05.015 · CC0。河岸鳥鳴與水聲，作者標可循環，鏡頭靠近農田時可小聲播放。
- [Winter wind.wav · Elanor1995](https://freesound.org/people/Elanor1995/sounds/688841/) · 2:17.370 · CC0。戶外強風，未標無縫，建議只截取片段用於嚴冬封路。兩個原檔須登入 Freesound 下載，未下載與試聽。

## 離線音效｜16 個，全部 Kenney、CC0 1.0

| 場景 | 試聽檔 | 來源檔案（固定版本） | 建議觸發 |
|---|---|---|---|
| 一般點擊 | [可聽 WAV](WAV/ui_click.wav) · 19 ms | [click_005.wav](https://github.com/Calinou/kenney-interface-sounds/blob/4596a49eaf5a533948d49a47467f606bcdea70ff/addons/kenney_interface_sounds/click_005.wav) | 只在有效按下時響。若操作已有專屬音效，就略過這一聲。 |
| 選中地塊 | [可聽 WAV](WAV/site_select.wav) · 168 ms | [impactWood_light_000.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/impact-sounds/Audio/impactWood_light_000.ogg) | 點進建造點時輕敲一下；移動鏡頭、滑過地標時保持安靜。 |
| 增派人手 | [可聽 WAV](WAV/staff_plus.wav) · 19 ms | [click_003.wav](https://github.com/Calinou/kenney-interface-sounds/blob/4596a49eaf5a533948d49a47467f606bcdea70ff/addons/kenney_interface_sounds/click_003.wav) | 實際在崗人數上升才響。一次派多人仍只響一聲。 |
| 撤下一人 | [可聽 WAV](WAV/staff_minus.wav) · 84 ms | [click_001.wav](https://github.com/Calinou/kenney-interface-sounds/blob/4596a49eaf5a533948d49a47467f606bcdea70ff/addons/kenney_interface_sounds/click_001.wav) | 人數減少時用另一個短點聲。系統自動換崗不逐人播放。 |
| 建成住宅或農田 | [可聽 WAV](WAV/build.wav) · 454 ms | [impactPlank_medium_001.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/impact-sounds/Audio/impactPlank_medium_001.ogg) | 木板落下。建造成功後才播，不再疊加扣款聲。 |
| 升級建築 | [可聽 WAV](WAV/upgrade.wav) · 330 ms | [impactWood_medium_002.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/impact-sounds/Audio/impactWood_medium_002.ogg) | 確認付費且等級提高才敲一下。點進科技頁不算升級。 |
| 切換自動填崗 | [可聽 WAV](WAV/auto_jobs.wav) · 418 ms | [metalClick.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/rpg-audio/Audio/metalClick.ogg) | 開關狀態改變時用一聲金屬扣響，與人數增減分開。 |
| 無人可派 | [可聽 WAV](WAV/unavailable.wav) · 310 ms | [impactWood_heavy_003.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/impact-sounds/Audio/impactWood_heavy_003.ogg) | 玩家嘗試增派但完全沒有空位或人手時輕敲；配合文字說明。 |
| 查看月度帳本 | [可聽 WAV](WAV/ledger_open.wav) · 151 ms | [bookOpen.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/rpg-audio/Audio/bookOpen.ogg) | 只在展開預估收支時開書，不讓玩家以為錢已入庫。 |
| 完成研究 | [可聽 WAV](WAV/research.wav) · 430 ms | [bookFlip2.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/rpg-audio/Audio/bookFlip2.ogg) | 科技點扣除且技術解鎖後，翻過一頁。查看前置條件不響。 |
| 賣糧收款 | [可聽 WAV](WAV/trade_in.wav) · 338 ms | [handleCoins2.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/rpg-audio/Audio/handleCoins2.ogg) | 八月商隊成交，賣出 12 糧、收到 5 金後響。 |
| 買糧付款 | [可聽 WAV](WAV/trade_out.wav) · 800 ms | [handleCoins.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/rpg-audio/Audio/handleCoins.ogg) | 付 6 金買糧、出錢修堤或外購賑糧成功時響。拒絕交易不響。 |
| 本月結算 | [可聽 WAV](WAV/settle.wav) · 231 ms | [bookFlip3.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/rpg-audio/Audio/bookFlip3.ogg) | 結算真的完成才翻頁。點「結束本月」若只打開確認框，不播。 |
| 領地急報 | [可聽 WAV](WAV/urgent.wav) · 351 ms | [dropLeather.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/rpg-audio/Audio/dropLeather.ogg) | 河堤決口或嚴冬封路首次彈出時，像公文落在案上。重開不響。 |
| 展開封地全景 | [可聽 WAV](WAV/map.wav) · 415 ms | [cloth2.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/rpg-audio/Audio/cloth2.ogg) | 從莊園切到遠景時輕展布面。滾輪縮放或拖動不觸發。 |
| 歲末回顧 | [可聽 WAV](WAV/year_review.wav) · 1321 ms | [impactBell_heavy_000.ogg](https://github.com/GeorgeQLe/assets-sfx-combat/blob/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/impact-sounds/Audio/impactBell_heavy_000.ogg) | 十二月結算後單敲一次，取代普通月結聲。這裡是回顧，不是獲勝。 |

### 原型對照

- `Riverbend.Ink.cs` 的 Button 最終呼叫 Hit。僅在有效操作觸發，不能讓畫面重繪、懸停或按鈕禁用狀態發聲。有效點擊已有專屬反饋時，略過通用點擊。
- `Riverbend.Manage.cs` 的 SetJob 會呼叫 Assign。用前後實際人數決定加減；Assign 可能只派出部分人數。Build 和 Research 在成功後分別用建造與研究提示。
- `Domain/Chapter.cs` 的 Choose 會清除 EventId，應先確認是商隊以及買賣方向。只在成功交易時播放；選擇不交易、代辦結算或只看預估時，不另播錢聲。
- `Riverbend.cs` 的 RequestClose 可能只是打開確認頁。Settle 內 EndMonth 後再按下一頁分為歲末報告、危機或普通月結。歲末報告不是整局勝利。

### 來源與規格

- [授權核對與來源證據](Licenses/授權核對.md) · [逐檔對照與 SHA-256](manifest.json) · [全包檔案校驗表](SHA256.txt)。
- `WAV/` 是試聽用 44.1 kHz、16-bit 單聲道 PCM。每檔由鏡像版本解碼，按用途調整峰值，略去部分尾部靜音並在末端淡出約 2 毫秒。不改變原始檔。試聽頁下載的檔案與此目錄相同。
- `Sources/` 是所選 16 份鏡像檔的原始位元組，不是另一組 16 個音效。介面音效是 Calinou 從 OGG 轉出的 WAV，另兩組是 OGG。實際採用時只需挑選一套，不要重複匯入。
- 需要撤回時，僅移除解壓的候選庫，無需修改 Unity。授權範圍以實際採用版本為準。
