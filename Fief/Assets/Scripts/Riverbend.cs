using System;
using UnityEngine;

namespace Fief
{
    // One controller, three partials for drawing. Only Chapter owns the calendar.
    public sealed partial class Riverbend : MonoBehaviour
    {
        enum Page { None, Site, People, Ledger, Study, Army, Decision, Danger, Confirm, Report, Help, Pause, Reset }
        Chapter chapter;
        Manor M => chapter.M;
        Page page, returnPage;
        int selected, tab, choice;
        bool cover = true, overview;
        float zoom = 1, noteTime, seasonTime;
        Vector2 pan, dragAnchor;
        bool dragging;
        string notice = "", tooltip;
        float changedAt = -10;
        int changedSite = -1;
        Texture2D valley, manor;
        const int W = 1600, H = 900;
        bool block, pointerUsed, reviewClick;
        Rect floating;
        Vector2 mouse;
        string[] jobs = { "务农", "经商", "研究", "驻营" };
        string[] ranks = { "农奴", "自由民", "贵族" };
        static string Signed(int n) => n.ToString("+0;-0;0");
        int FoodNet => chapter.ProjectedFood - M.Food;
        int GoldNet => chapter.ProjectedGold - M.Gold;
        int NextTroops => chapter.ProjectedGold < 0 ? 0 : M.Recruits;
        string Season => M.Month is 12 or 1 or 2 ? "冬" : M.Month <= 5 ? "春" : M.Month <= 8 ? "夏" : "秋";
        string Date => $"第 {M.Year} 年   ·   {M.Month} 月   /   {Season}";
        bool Modal => page != Page.None && page != Page.Site;
        float Now => Time.unscaledTime;

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            valley = Resources.Load<Texture2D>("Valley");
            manor = Resources.Load<Texture2D>("Manor");
            InitInk();
            InitAudio();
            chapter = new Chapter();
            Debug.Log($"[Fief] Riverbend ready {Screen.width}x{Screen.height} / {body.name}, {display.name}");
            StartReview();
        }
        void StartGame()
        {
            cover = overview = dragging = false;
            chapter = new Chapter();
            noteTime = seasonTime = -5;
            notice = "";
            changedSite = -1;
            choice = 0;
            ResetMap();
            introStep = 4;
            Show(Page.Decision);
        }
        void ResetMap() { pan = Vector2.zero; zoom = 1; }
        void Show(Page next, int index = 0)
        {
            dragging = false;
            if (next == Page.Help || next == Page.Reset) returnPage = page;
            if (next == Page.Site) { selected = index; choice = index == 7 ? 0 : 1; }
            if (next == Page.People) tab = index;
            if (next == Page.Army) discharge = Math.Min(5, M.Troops);
            edit = slide = -1;
            if (next == Page.Site) pending = Cue.Site;
            else if (next == Page.Ledger) pending = Cue.Ledger;
            page = next;
        }
        void Close()
        {
            if (page == Page.Report) { Show(Page.None); Note("已进入自由经营。日常收支照常，试玩事件不再重复。"); return; }
            if (page == Page.Reset || page == Page.Help) { Show(returnPage); return; }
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
            if (chapter.EventId != 0 || chapter.ProjectedFood < 0 || chapter.ProjectedGold < 0) Show(Page.Confirm);
            else Settle();
        }
        void Settle()
        {
            string old = Season;
            Note(chapter.EndMonth());
            if (Season != old) seasonTime = Now;
            if (chapter.IsReport) Show(Page.Report);
            else if (chapter.EventId > 0) Show(Page.Decision);
            else if (chapter.Crisis > 0 && chapter.Left == 2) Show(Page.Danger);
            else Show(Page.None);
            pending = chapter.IsReport ? Cue.Year : page == Page.Danger ? Cue.Urgent : Cue.Settle;
        }
        void Keys()
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 1) { pending = Cue.Click; Close(); e.Use(); return; }
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Escape) { pending = Cue.Click; if (edit >= 0) edit = -1; else Close(); e.Use(); return; }
            if (edit >= 0) { EditNumber(e); return; }
            if (cover || Modal) return;
            switch (e.keyCode)
            {
                case KeyCode.P: Show(Page.People); break;
                case KeyCode.B: Show(Page.Ledger); break;
                case KeyCode.T: Show(Page.Study); break;
                case KeyCode.Home: pending = Cue.Map; ResetMap(); overview = false; break;
                case KeyCode.Return: RequestClose(); break;
                default: return;
            }
            if (pending == Cue.None) pending = Cue.Click;
            e.Use();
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
            if (painting) ReviewInput();
            Keys();
            block = Modal;
            if (cover) Cover();
            else
            {
                floating = page == Page.Site ? SiteRect() : default;
                block |= page == Page.Site && floating.Contains(mouse);
                World();
                Header();
                Footer();
            }
            block = false;
            if (page == Page.Site) SitePanel();
            else if (Modal)
            {
                if (page == Page.Decision && (introStep == 1 || introStep == 2 || introStep == 3)) { Rect focus = IntroFocus(); float y = cover ? 0 : 78; Color mask = C(0x071613,155); Fill(R(0,y,W,focus.y-y),mask); Fill(R(0,focus.y,focus.x,focus.height),mask); Fill(R(focus.xMax,focus.y,W-focus.xMax,focus.height),mask); Fill(R(0,focus.yMax,W,H-focus.yMax),mask); } else Fill(new Rect(0,cover ? 0 : 78,W,cover ? H : H-78), C(0x071613,155));
                switch (page)
                {
                    case Page.People: People(); break;
                    case Page.Ledger: Ledger(); break;
                    case Page.Study: Study(); break;
                    case Page.Army: Army(); break;
                    case Page.Decision: Decision(); break;
                    case Page.Danger: Danger(); break;
                    case Page.Confirm: Confirm(); break;
                    case Page.Report: Report(); break;
                    case Page.Help: Help(); break;
                    case Page.Pause: Pause(); break;
                    case Page.Reset: ResetPrompt(); break;
                }
            }
            if (!cover && page != Page.Decision && page != Page.Report && page != Page.Danger) Toast();
            if (tooltip.Length > 0 && painting) Tip();
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                if (edit >= 0) edit = -1;
                if (page == Page.Site && !floating.Contains(mouse) && Event.current.clickCount > 1) Show(Page.None);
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
