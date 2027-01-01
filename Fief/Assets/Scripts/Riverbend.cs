using System;
using UnityEngine;

namespace Fief
{
    // One controller, three partials for drawing. Only Chapter owns the calendar.
    public sealed partial class Riverbend : MonoBehaviour
    {
        enum Page { None, Site, People, Ledger, Prelude, Study, Army, Camp, Frontier, Battle, Guide, Decision, Danger, Confirm, TechGift, Help, Pause, Reset, Files, QuitCheck, Prologue, Atlas, Titles, World, WorldMenu, Ford }
        Chapter chapter;
        Manor M => chapter.M;
        Page page, returnPage;
        int selected, tab, choice;
        bool cover = true;
        float zoom = 1, noteTime, seasonTime;
        Vector2 pan, dragAnchor;
        bool dragging;
        string notice = "", tooltip;
        float changedAt = -10;
        int changedSite = -1;
        Texture2D valley;
        const int W = 1600, H = 900;
        bool block, pointerUsed, reviewClick;
        Rect floating;
        Vector2 mouse;
        string[] ranks = { "农奴", "自由民", "贵族" };
        static string Signed(int n) => n.ToString("+0;-0;0");
        int FoodNet => chapter.ProjectedFood - M.Food;
        int GoldNet => chapter.ProjectedGold - M.Gold;
        int ExpectedRecruits => chapter.ProjectedGold < 0 ? 0 : M.Recruits;
        string ReinforcementForecast => (M.Wounded>0 ? $"下月归队 {M.Wounded} 人    /    " : "")+$"预计新兵 {ExpectedRecruits} 人";
        // 只看本栋生产，满岗预览不含未建的助手所，也不混入全庄收支和征兵修正。
        int FieldPenalty => chapter.WorldDisaster && chapter.World==WorldKind.Famine ? 2 : chapter.WinterLossPerWorker;
        int SiteIncome(int id,int addMain=0,int addAides=0)
        {
            int n=M.FacilityOutput(id,addMain,addAides);
            return id==3 && chapter.TradeInterrupted ? n/3 : n;
        }
        int SiteOutput(int id, bool full=false)
        {
            if (M.Level(id)==0 || M.JobOf(id)<0) return 0;
            if (Manor.HasAideWing(id))
                return full ? SiteIncome(id,M.Capacity(id)-M.MainWorkers(id),M.AideLevel(id)-M.Aides(id))
                            : SiteIncome(id);
            int hands=full ? M.Capacity(id) : M.MainWorkers(id);
            return hands*(M.Yield(id)-FieldPenalty);
        }
        string Season => M.Month is 12 or 1 or 2 ? "冬" : M.Month <= 5 ? "春" : M.Month <= 8 ? "夏" : "秋";
        string Date => $"第 {M.Year} 年   ·   {M.Month} 月   /   {Season}";
        bool Modal => page != Page.None && page != Page.Site && page != Page.Ford;
        float Now => Time.unscaledTime;

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            valley = Resources.Load<Texture2D>("Valley");
            InitInk();
            InitAudio();
            chapter = new Chapter();
            Debug.Log($"[Fief] Riverbend ready {Screen.width}x{Screen.height} / {body.name}, {display.name}");
            StartReview();
            // Never write the player's saves from a review run.
            saves = new SaveStore(System.IO.Path.Combine(evidence ?? Application.persistentDataPath, evidence == null ? "SavesJam" : "Saves"));
        }
        void StartGame(bool withStory = false)
        {
            saveWarning = "";
            cover = dragging = false;
            // New campaigns vary. Saved chapters restore their own seed and draw counts.
            chapter = evidence == null ? Chapter.NewJam(Guid.NewGuid().GetHashCode()) :
                jamReview ? Chapter.NewJam(7) : new Chapter();
            noteTime = seasonTime = -5;
            notice = "";
            changedSite = -1;
            raised = 0;
            choice = 0;
            lesson = SpringStep.Off;
            ResetMap();
            if (withStory) BeginStory(StoryExit.Guide);
            else Show(Page.Guide);
        }
        readonly string[][] story = {
            new[] { "老国王去世了。", "为了争夺王位，诸侯们发动了一场旷日持久的战争。", "多年以后，他们所争夺的王国，已不复存在。" },
            new[] { "我的父亲曾是河湾庄园的主人。", "在那场战争中，他遭到了盟友的背叛。", "他的军队在行军途中遇伏，昔日的盟友趁机侵占了我们家族的土地。" },
            new[] { "如今，我继承了父亲的爵位。", "一座破败的城堡，几名不愿离去的领民。", "这便是我的全部家业。" },
            new[] { "但总有一天，", "我会让家族的旗帜，", "再次飘扬在这片土地之上。" },
            new[] { "封地之上" }
        };
        readonly float[] storySeconds = { 8, 10, 7, 6, 3.5f };
        readonly string[][] borderStory = {
            new[] { "老骑士", "“大人，最后一面旗也升起来了。", "从这里一直到界碑，都是咱们家的旗。”" },
            new[] { "我", "“父亲若是能亲眼看见这一切，该有多好。”" },
            new[] { "老骑士", "“他一定会为您感到骄傲的，大人。", "只是……当年背叛您父亲的人，如今仍在这片大陆上享受着他的荣华富贵。”" },
            new[] { "我", "“这些年，我们一直忙着夺回失去的东西。", "也是时候看看，外面的世界变成什么模样了。”" },
            new[] { "我", "“去吧，把王国的地图拿来。”" },
            new[] { "界碑之外" }
        };
        readonly float[] borderSeconds = { 6, 5, 10, 8, 4, 3.5f };
        enum StoryExit { Guide, Routes, Plot, JamEnding }
        // Only enter from a live victory, never from the result screen or a restored save.
        bool JamVictory => chapter.IsJam && chapter.WorldWon;
        StoryExit storyExit;
        void BeginStory(StoryExit destination)
        {
            storyExit = destination;
            storyIndex = 0;
            storySince = Now;
            Show(Page.Prologue);
        }
        int storyIndex;
        float storySince;
        void Prologue()
        {
            bool border = storyExit != StoryExit.Guide;
            var pages = border ? borderStory : story;
            var durations = border ? borderSeconds : storySeconds;
            var e = Event.current;
            var skipArea = R(1370,799,186,64);
            bool click = reviewClick || (e.type == EventType.MouseDown && e.button == 0);
            bool key = e.type == EventType.KeyDown;
            bool skip = (click && skipArea.Contains(mouse)) || (key && e.keyCode == KeyCode.Escape);
            bool next = click || (key && e.keyCode == KeyCode.Space);
            if ((click && !reviewClick) || key) e.Use();
            float elapsed = Now - storySince;
            if (skip || next || elapsed >= durations[storyIndex])
            {
                if (skip || ++storyIndex == pages.Length)
                {
                    if (storyExit == StoryExit.JamEnding) Show(Page.World);
                    else if (border) AfterPromotion(() => ShowVictoryDestination(storyExit == StoryExit.Plot));
                    else Show(Page.Guide);
                    return;
                }
                storySince = Now;
                elapsed = 0;
            }
            if (e.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Fill(R(0,0,Screen.width,Screen.height), Color.black);
            GUI.matrix = matrix;
            float edge = Mathf.Min(elapsed, durations[storyIndex]-elapsed);
            var white = new Color(1,1,1,Mathf.SmoothStep(0,1,edge/.8f));
            var lines = pages[storyIndex];
            if (lines.Length == 1)
            {
                bool ending = storyExit == StoryExit.JamEnding;
                Label(R(0,ending ? 303 : 350,W,200),lines[0],112,white,Center,true);
                if (ending) Label(R(0,498,W,76),"待续",40,white,Center,true);
            }
            else
            {
                float offsetY = border ? (3-lines.Length)*40 : 0;
                if (border)
                    Label(R(0,306+offsetY,W,68),lines[0],28,new Color(.75f,.75f,.75f,white.a),Center,true);
                for (int i=border?1:0;i<lines.Length;i++)
                    Label(R(60,326+offsetY+i*80,W-120,80),lines[i],37,white,Center,true);
                Label(R(0,799,W,64),"点击或按空格继续",20,C(0x999999),Center);
                Label(skipArea,"跳过   Esc",21,skipArea.Contains(mouse)?Color.white:C(0xaaaaaa),Center);
            }
        }
        public ManorStudy grove;
        bool InGrove => grove && grove.integrated;
        void AlignMap() { if(InGrove) grove.Survey(mapArea,zoom,pan); }
        void ResetMap()
        {
            dragging=false; pan=Vector2.zero; zoom=1; AlignMap();
            if(lesson==SpringStep.Pan) lesson=SpringStep.Zoom;
        }
        void Show(Page next, int index = 0)
        {
            if (next == Page.Atlas)
            {
                if (chapter.IsJam) { Note("按 Q 查看河湾九区，按 G 查看局势。"); return; }
                if (!M.Unified) { Note("收复全部九片领土后解锁大地图。"); return; }
                atlasSelection = 0;
                pending = Cue.Map;
            }
            dragging = false;
            if (next == Page.Help || next == Page.Reset) returnPage = page;
            if (next == Page.Help) SelectHelp((HelpTopic)index);
            if (next == Page.Study) BeginStudy(index);
            if (next == Page.Site) { selected = index; choice = index == 7 ? 0 : 1; }
            if (next == Page.Camp)
            {
                campId = index==0 ? District.East : index;
                if (campId == District.East && chapter.Turn == 0 && !M.Reclaimed && campHeard != chapter)
                {
                    campHeard = chapter;
                    pending = Cue.CampHorn;
                }
            }
            if (next == Page.People) { tab = index; housePage=0; }
            if (next == Page.Frontier) pending=Cue.Map;
            if (next == Page.Army)
            {
                returnPage = page==Page.Site ? Page.Site : Page.None;
                discharge = Math.Min(5, M.Roster);
            }
            CancelCard();
            if (next == Page.Site) pending = Cue.Site;
            else if (next == Page.Ledger) pending = Cue.Ledger;
            page = next;
        }
        // Give the story, settlement and restored saves a single continuation.
        // A pending award cannot be dismissed to play, attack or settle first.
        Action afterPromotion;
        Chapter prePractice;
        bool titlePractice => prePractice != null;
        void AfterPromotion(Action resume)
        {
            if (chapter.PendingRank == 0) { resume(); return; }
            afterPromotion = resume;
            Show(Page.Titles);
        }
        void Close()
        {
            if (page == Page.TechGift) { CloseTechGift(); return; }
            if (page == Page.Ford && fordTransfers) { fordTransfers=false; return; }
            if (page == Page.Study && studyConfirm) { studyConfirm=false; return; }
            if (page == Page.Titles)
            {
                if (titlePractice)
                {
                    chapter = prePractice;
                    prePractice = null;
                    cover = true;
                    Show(Page.None);
                    return;
                }
                if (chapter.PendingRank != 0) return;
                var resume = afterPromotion;
                afterPromotion = null;
                if (resume != null) resume();
                else Show(Page.None);
                return;
            }
            if (page == Page.Study && studySite >= 0) { Show(studySite==0?Page.Ledger:Page.Site,studySite); return; }
            if (page == Page.Army && returnPage==Page.Site) { Show(Page.Site,2); return; }
            if (page == Page.Files)
            {
                if (confirmSlot >= 0) confirmSlot = -1;
                else Show(cover ? Page.None : Page.Pause);
                return;
            }
            if (page == Page.QuitCheck) { Show(Page.Pause); return; }
            if (page == Page.Battle) { BattleBack(); return; }
            if (page == Page.World && WorldMustStay) return;
            // 手册只盖在原页上。重新 Show 会把建筑切回主堡，或重置研究路线。
            if (page == Page.Help) { page=returnPage; return; }
            if (page == Page.Reset) { Show(returnPage); return; }
            if (page == Page.None && !cover) { Show(Page.Pause); return; }
            Show(Page.None);
        }
        void Note(string s) { notice = s; noteTime = Now; }
        void Feedback() => Note(M.Message);
        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        void RequestClose()
        {
            if (WorldMustStay) { Show(Page.World); return; }
            if (WorldPending || chapter.EventId != 0 || chapter.ProjectedFood < 0 || chapter.ProjectedGold < 0) Show(Page.Confirm);
            else Settle();
        }
        void Settle()
        {
            lesson = SpringStep.Off;
            string old = Season;
            Note(chapter.EndMonth());
            Checkpoint();
            if (Season != old) seasonTime = Now;
            if (JamVictory) { BeginStory(StoryExit.JamEnding); return; }
            AfterPromotion(() => Show(chapter.WorldAlarm || chapter.WorldDisaster ? Page.World :
                chapter.Turn == 1 ? Page.Camp : chapter.EventId > 0 ? Page.Decision :
                chapter.Crisis > 0 && chapter.Left == 2 ? Page.Danger : Page.None));
            pending = chapter.FirstNewYear ? Cue.Year :
                chapter.Turn == 1 && chapter.Threat ? Cue.Raid :
                page == Page.Danger || page == Page.World ? Cue.Urgent : Cue.Settle;
        }
        void Keys()
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 1) { pending = Cue.Click; Close(); e.Use(); return; }
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Escape) { pending = Cue.Click; Close(); e.Use(); return; }
            if (page == Page.Battle) { BattleKeys(e); return; }
            if (e.keyCode == KeyCode.M && (page == Page.Atlas || page == Page.Frontier))
            {
                if (page == Page.Atlas) Close(); else Show(Page.Atlas);
                e.Use();
                return;
            }
            if (page == Page.Titles && e.keyCode == KeyCode.J && !titlePractice)
            {
                Close(); e.Use(); return;
            }
            if (cover || Modal) return;
            switch (e.keyCode)
            {
                case KeyCode.G:
                    if (chapter.WorldStage>0) Show(Page.World);
                    else Note("眼下没有新来信。");
                    break;
                case KeyCode.J: Show(Page.Titles); break;
                case KeyCode.Q: Show(Page.Frontier); break;
                case KeyCode.M: Show(Page.Atlas); break;
                case KeyCode.P: Show(Page.People); break;
                case KeyCode.B: Show(Page.Ledger); break;
                case KeyCode.T: Show(Page.Study); break;
                case KeyCode.Home: pending = Cue.Map; ResetMap(); Show(Page.None); break;
                case KeyCode.Return: RequestClose(); break;
                default: return;
            }
            if (pending == Cue.None) pending = Cue.Click;
            e.Use();
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            CancelCard();
            dragging = false;
            if (page == Page.Battle) chapter.HoldRetreat(false, BattleTime);
        }

        void OnGUI()
        {
            if (Event.current.type == EventType.Layout) return;
            float factor = Mathf.Min(Screen.width/(float)W, Screen.height/(float)H);
            if (factor < 0.1f) return;
            var before = GUI.matrix;
            var offset = new Vector3((Screen.width-W*factor)/2,(Screen.height-H*factor)/2,0);
            mouse = (Event.current.mousePosition-(Vector2)offset)/factor;
            GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, Vector3.one*factor);
            pointerUsed = false; tooltip = "";
            bool painting = Event.current.type == EventType.Repaint;
            reviewClick = false;
            if (painting && InGrove)
            {
                // A partial camera viewport must not leave uncleared pixels on
                // ultrawide or tall displays outside the 16:9 interface.
                float dx=offset.x/factor,dy=offset.y/factor;
                if(dx>0){Fill(R(-dx,0,dx,H),deep); Fill(R(W,0,dx,H),deep);}
                if(dy>0){Fill(R(0,-dy,W,dy),deep); Fill(R(0,H,W,dy),deep);}
            }
            if (painting) ReviewInput();
            if (page == Page.Prologue)
            {
                Prologue();
                GUI.matrix = before;
                return;
            }
            PromptTechGift();
            StaffInput();
            Keys();
            block = Holding || (Modal && page != Page.Battle);
            if (page == Page.Battle) Battlefield();
            else if (cover) Cover();
            else if (page == Page.Atlas) { block = false; DrawAtlas(); }
            else if (page == Page.Study)
            {
                // 3D 相机不覆盖顶栏，不能让上一帧的资源数字透出来。
                Fill(R(0,0,W,78),deep);
                Fill(R(0,78,W,H-78),C(0x071613,114));
            }
            else
            {
                floating = page == Page.Site ? SiteRect() : page == Page.Ford ? FordPanelRect : default;
                block |= (page == Page.Site || page == Page.Ford) && floating.Contains(mouse);
                World();
                Header();
                Footer();
                Cards();
                if (Placing) WorkTargets();
            }
            block = false;
            if (page == Page.Site) SitePanel();
            else if (page == Page.Ford) FordPanel();
            else if (Modal && page != Page.Battle && page != Page.Atlas)
            {
                float top = cover || page == Page.Study ? 0 : 78;
                float end = page == Page.Guide ? 772 : H;
                Fill(R(0,top,W,end-top), C(0x071613,155));
                switch (page)
                {
                    case Page.Titles:
                        DrawTitles();
                        if (titlePractice) PracticeHeader();
                        break;
                    case Page.World: WorldPanel(); break;
                    case Page.WorldMenu: WorldMenu(); break;
                    case Page.Guide: Introduction(); break;
                    case Page.People: People(); break;
                    case Page.Ledger: Ledger(); break;
                    case Page.Prelude: Prelude(); break;
                    case Page.Study: Study(); break;
                    case Page.Camp: Camp(); break;
                    case Page.Frontier: Campaign(); break;
                    case Page.Army: Army(); break;
                    case Page.Decision: Decision(); break;
                    case Page.Danger: Danger(); break;
                    case Page.Confirm: Confirm(); break;
                    case Page.TechGift: TechGift(); break;
                    case Page.Help: Help(); break;
                    case Page.Pause: Pause(); break;
                    case Page.Files: Files(); break;
                    case Page.QuitCheck: QuitCheck(); break;
                    case Page.Reset: ResetPrompt(); break;
                }
            }
            if (!cover && !Holding && (!Modal || page == Page.Army || page == Page.Study)) Toast();
            if (tooltip.Length > 0 && painting) Tip();
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                if ((page == Page.Site || page == Page.Ford) && !floating.Contains(mouse) && Event.current.clickCount > 1) Show(Page.None);
            }
            PlayFeedback();
            GUI.matrix = before;
            GUI.color = Color.white;
        }
        // Local visual verification driver: no automation unless explicitly requested.
        partial void StartReview();
        partial void ReviewInput();
    }
}
