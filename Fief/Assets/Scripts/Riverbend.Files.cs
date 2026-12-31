using System;
using System.IO;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        SaveStore saves;
        readonly SavedGame[] slots = new SavedGame[SaveStore.Slots];
        readonly bool[] useBackup = new bool[SaveStore.Slots];
        readonly bool[] occupied = new bool[SaveStore.Slots];
        bool saving;
        int confirmSlot = -1;
        string fileMessage = "", saveWarning = "";
        float savedAt = -10;

        void Checkpoint()
        {
            if (worldPractice) return;
            try
            {
                saves.Write(0, chapter, manorName, chapter.IsReport);
                saveWarning = "";
                savedAt = Now;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Fief:save] " + e);
                saveWarning = "自动存档失败，请手动保存";
            }
        }

        void OpenFiles(bool write)
        {
            if (worldPractice) return;
            saving = write;
            confirmSlot = -1;
            fileMessage = "";
            RefreshFiles();
            Show(Page.Files);
        }

        void RefreshFiles()
        {
            for (int i=0; i<slots.Length; i++)
            {
                string path = saves.PathFor(i);
                occupied[i] = File.Exists(path) || File.Exists(path+".bak");
                slots[i] = null;
                useBackup[i] = false;
                if (!occupied[i]) continue;
                try { slots[i] = saves.Read(i); }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Fief:slot {i}] {e.Message}");
                    if (!File.Exists(path+".bak")) continue;
                    try
                    {
                        slots[i] = saves.Read(i,true);
                        useBackup[i] = true;
                    }
                    catch (Exception backup) { Debug.LogWarning($"[Fief:backup {i}] {backup.Message}"); }
                }
            }
        }

        void CommitSlot(int slot)
        {
            if (worldPractice) return;
            confirmSlot = -1;
            try
            {
                if (saving)
                {
                    saves.Write(slot,chapter,manorName);
                    Show(Page.None);
                    Note($"已保存至手动档 {slot}  ·  {manorName}  ·  {Date}");
                    return;
                }
                // Verify again at the moment of loading. Only replace the active
                // chapter after the entire snapshot has been reconstructed.
                var game = saves.Read(slot,useBackup[slot]);
                chapter = game.Chapter;
                manorName = game.Name;
                cover = naming = returningToMenu = dragging = false;
                changedSite = -1;
                raised = 0;
                openingOrder = null;
                detailOpen = false;
                saveWarning = "";
                savedAt = noteTime = seasonTime = -10;
                lesson = SpringStep.Off;
                ResetMap();
                AfterPromotion(() => Show(game.ReportPending ? Page.Report :
                    chapter.WorldAlarm || chapter.WorldDisaster || chapter.WorldIntel ? Page.World :
                    chapter.EventId != 0 ? Page.Decision :
                    slot==0 && chapter.Turn==1 && chapter.Threat ? Page.Camp :
                    chapter.Crisis!=0 ? Page.Danger : Page.None));
                Note((useBackup[slot]?"已读取备份，请重新保存":"已读取存档")+"  ·  "+manorName+"  ·  "+Date+
                    (game.Legacy?"  ·  旧档已适配，超出新岗位的领民转为闲置":""));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Fief:files] "+e);
                fileMessage = saving ? "保存失败，原档未替换。请检查磁盘空间及写入权限。" :
                    "读取失败，当前进度未替换。请检查存档或选择其他档位。";
                RefreshFiles();
            }
        }

        void Files()
        {
            if (confirmSlot >= 0)
            {
                int i=confirmSlot;
                string caption=saving?$"覆盖手动档 {i}？":useBackup[i]?"读取上一份备份？":"载入此存档？";
                Head(R(462,254,676,393),caption,"庄园档案   /   确认");
                string change=saving?"将用当前庄园的进度替换这个档位。":"当前未保存的操作将丢失。";
                Label(R(504,378,591,127),SlotTitle(i)+"\n"+change,21,ivory);
                if (Button(R(502,539,270,59),"取消")) confirmSlot=-1;
                if (Button(R(800,539,293,59),saving?"确认覆盖":"确认读取",true)) CommitSlot(i);
                return;
            }
            Head(R(295,102,1010,694),saving?"保存游戏":"读取存档","庄园档案   /   本机");
            for(int i=0;i<slots.Length;i++)
            {
                var game=slots[i];
                float y=231+i*115;
                Fill(R(335,y,930,103),C(0x203831));
                Fill(R(335,y,4,103),i==0?mint:brass);
                Label(R(361,y,144,103),i==0?"自动档":$"手动档  {i}",22,i==0?mint:gold);
                Label(R(510,y+9,529,42),SlotTitle(i),21,ivory);
                string sub=game==null?(occupied[i]?"文件损坏或版本不兼容":"尚未写入进度"):
                    $"{game.SavedAt.ToLocalTime():yyyy-MM-dd  HH:mm:ss}    人口 {game.Chapter.M.Population}    可战 {game.Chapter.M.Troops}    伤兵 {game.Chapter.M.Wounded}";
                if(useBackup[i]) sub="主档异常，显示备份   "+game.SavedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
                Label(R(510,y+50,529,39),sub,17,useBackup[i]||game==null&&occupied[i]?coral:muted);
                string action=saving?(i==0?"月末自动":occupied[i]?"覆盖":"保存"):(useBackup[i]?"读取备份":"读取");
                bool available=saving ? i!=0 : game!=null;
                if (Button(R(1053,y+23,184,56),action,available,available))
                {
                    if (saving?occupied[i]:!cover) confirmSlot=i;
                    else CommitSlot(i);
                    return;
                }
            }
            string hint=saving?"月末自动档单独保留，不占手动档位。":"读取后从保存时的月份继续，不会重复结算。";
            Label(R(337,706,720,54),fileMessage==""?hint:fileMessage,18,fileMessage==""?muted:coral);
            if(Button(R(1053,706,184,54),"返回")) Close();
        }

        string SlotTitle(int i)
        {
            var game=slots[i];
            if(game==null) return occupied[i]?"无法读取":"空档位";
            var m=game.Chapter.M;
            return $"{game.Name}   /   第 {m.Year} 年  {m.Month} 月"+$"   ·   领土 {m.LandCount}/9";
        }

        void QuitCheck()
        {
            Head(R(506,277,588,339),"退出游戏？","封地之上  /  "+manorName);
            Label(R(547,401,512,86),"未保存的操作将丢失。需要保留本月的进度，请先保存游戏。",20,ivory);
            if(Button(R(546,516,237,55),"先去保存",true)) OpenFiles(true);
            if(Button(R(798,516,250,55),"直接退出")) Quit();
        }
    }
}
