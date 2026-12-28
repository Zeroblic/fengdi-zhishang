using System;
using System.IO;
using System.Collections;
using UnityEngine;

namespace Fief
{
    // Optional, local-only smoke pass. Uses the same hit targets and actions as the player.
    public sealed partial class Riverbend
    {
        bool queued;
        Vector2 location;
        string evidence;
        partial void StartReview()
        {
            if (!Application.isEditor && Array.IndexOf(Environment.GetCommandLineArgs(),"-fief-review")>=0)
            {
                evidence=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Logs/Review"));
                Directory.CreateDirectory(evidence);
                StartCoroutine(Review());
            }
        }
        partial void ReviewInput()
        {
            if (!queued) return;
            mouse=location;
            reviewClick=true;
            queued=false;
        }
        IEnumerator Tap(float x,float y)
        {
            location=new Vector2(x,y);queued=true;
            for(int frame=0; queued && frame<60; frame++) yield return null;
            yield return null;
            Debug.Log($"[Fief:tap] {x},{y} -> {page}, month {M.Month}, food {M.Food} gold {M.Gold}");
        }
        IEnumerator Shot(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            tex.ReadPixels(R(0,0,Screen.width,Screen.height),0,0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(evidence,name+".png"),tex.EncodeToPNG());
            Destroy(tex);
        }
        IEnumerator AdvanceIntro()
        {
            yield return Tap(1030,550);
            yield return Tap(1390,600);
            yield return Tap(1415,741);
            yield return Tap(505,400);
            yield return Tap(1300,522);
        }
        IEnumerator Review()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            yield return Shot("01-title");
            yield return Tap(245,581);
            yield return Tap(630,520);
            yield return AdvanceIntro();
            yield return Shot("02-letter");
            yield return Tap(337,633);
            yield return Shot("03-manor");
            yield return Tap(464,467);
            yield return Shot("04-build");
            yield return Tap(SiteRect().x+217,SiteRect().y+381);
            yield return Tap(1425,627);
            yield return Tap(SiteRect().x+217,SiteRect().y+381);
            yield return Tap(898,45);
            yield return Tap(884,732);
            yield return Shot("05-people");
            bool plan=M.Gold==0 && M.Level(7)==1 && M.Level(9)==1 && M.Workers(0)==8 && M.Tents==0;
            yield return Tap(1100,732);
            yield return Tap(445,178);
            yield return Shot("06-ledger");
            yield return Tap(1038,724);
            bool first=chapter.Turn==1 && M.Food==18 && M.Gold==7;
            yield return Tap(933,156);
            yield return Shot("07-research");
            yield return Tap(1117,203);
            yield return Tap(1258,47);
            yield return Shot("08-army");
            yield return Tap(1074,227);
            yield return Tap(1444,846);
            yield return Shot("09-river");
            yield return Tap(626,603);
            for(int i=0;i<15 && chapter.Turn<10;i++)
            {
                if(page==Page.Decision)yield return Tap(642,628);
                else if(page==Page.Confirm)yield return Tap(959,604);
                else if(page==Page.Danger)yield return Tap(626,603);
                else yield return Tap(1444,846);
            }
            yield return Shot("10-report");
            bool report=page==Page.Report && chapter.Turn==10;
            yield return Tap(972,719);
            bool free=page==Page.None && M.Year==2;
            yield return Tap(1536,39);
            yield return Tap(793,470);
            yield return Tap(903,539);
            yield return AdvanceIntro();
            bool reset=page==Page.Decision && chapter.Turn==0 && M.Food==4 && M.Gold==12;
            yield return Tap(598,631); // decline, move the knight from trade to research
            yield return Tap(915,39);
            yield return Tap(619,409);
            yield return Tap(752,494);
            yield return Tap(1100,732);
            yield return Tap(1444,846);
            yield return Tap(1444,846);
            yield return Tap(808,671);
            yield return Tap(933,156);
            yield return Tap(1009,423);
            yield return Tap(1117,203);
            yield return Tap(1255,735);
            yield return Tap(SiteRect().x+217,SiteRect().y+288);
            bool upgraded=M.Level(4)==2 && M.Researched(0) && M.Science==0;
            bool pass=plan && first && report && free && reset && upgraded;
            Debug.Log($"[Fief:review] pass={pass} built={plan} first={first} report={report} free={free} restart={reset} upgrade={upgraded}");
            Application.Quit(pass?0:3);
        }
    }
}
