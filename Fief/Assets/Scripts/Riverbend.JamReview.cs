using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        bool jamReview, jamReadMail;

        // Capture assertion failures and exceptions inside nested Tap/Shot routines too.
        // Otherwise the standalone review would silently stay open at the failed step.
        IEnumerator RunBattleReview(IEnumerator campaign, string scope)
        {
            var stack=new Stack<IEnumerator>();
            stack.Push(campaign);
            while(stack.Count>0)
            {
                object next;
                try
                {
                    var active=stack.Peek();
                    if(!active.MoveNext()) { stack.Pop(); continue; }
                    next=active.Current;
                    if(next is IEnumerator nested) { stack.Push(nested); continue; }
                }
                catch(Exception e)
                {
                    Debug.LogError($"[Fief:{scope}] pass=False page={page} T={chapter.Turn} stage={chapter.WorldStage} wave={chapter.JamWavesWon} click={location} error={e}");
                    Application.Quit(32);
                    yield break;
                }
                yield return next;
            }
            Application.Quit(0);
        }

        // Only the initial army and supplies are synthetic. Issue orders through IMGUI;
        // accelerate combat beats, not the calendar. This is NOT a timed playthrough.
        IEnumerator JamCampaign()
        {
            int checks=0;
            void Check(bool pass,string step)
            {
                checks++;
                Debug.Log($"[Fief:jam-step] {step} pass={pass} page={page} T={chapter.Turn} land={M.LandCount} world={chapter.World} waves={chapter.JamWavesWon} troops={M.Troops} wounded={M.Wounded} returned={chapter.JamLastReturned} rank={chapter.Rank}");
                if(!pass) throw new InvalidOperationException(step+" "+saveWarning+" "+fileMessage);
            }
            IEnumerator Snapshot(string name)
            {
                location=new Vector2(6,92);
                noteTime=seasonTime=savedAt=-10;
                yield return Shot(name);
            }
            IEnumerator Journal(string name)
            {
                yield return Tap(180,34);
                Check(page==Page.Titles,"journal-"+name);
                yield return Snapshot(name);
                yield return Tap(1250,710);
                Check(page==Page.None,"close-"+name);
            }
            IEnumerator Mail()
            {
                Check(page==Page.None,"ready-for-G");
                jamReadMail=true;
                for(int i=0;i<60 && jamReadMail;i++) yield return null;
                Check(!jamReadMail && (chapter.WorldStage>0 ? page==Page.World :
                    page==Page.None && notice=="眼下没有新来信。"),"mail-G");
            }
            IEnumerator Tab(int stage)
            {
                var tab=JamDispatchRect(stage);
                Check(page==Page.World && tab.width>0,"received-"+stage);
                if(chapter.WorldStage!=stage) yield return Tap(tab.center.x,tab.center.y);
                Check(chapter.WorldStage==stage,"tab-"+stage);
            }
            IEnumerator NextMonth()
            {
                yield return DismissTechGifts();
                int turn=chapter.Turn;
                Check(page==Page.None,"ready-for-settlement");
                yield return Tap(1444,846);
                Check(chapter.Turn==turn+1 && saveWarning=="","settled");
            }
            IEnumerator Fight(string label,int enemy,int wave=0)
            {
                var f=chapter.Fight;
                int before=M.Troops, wounded=M.Wounded;
                Check(page==Page.Battle && f!=null && f.Result==Outcome.Preparing &&
                    f.Army==before && f.Enemy==enemy,"deploy-"+label+"-"+enemy);
                if(drillStep>=0) yield return Tap(1150,720);
                yield return Tap(360,490);
                if(!WorldBattle && M.LandCount==5) yield return Snapshot("SixthOrders");
                if(WorldBattle)
                {
                    var expected=wave==5 ? GuardTrait.Resilient : GuardTrait.None;
                    Check(chapter.JamCoalitionFight==(wave>0) && f.Trait==expected && chapter.Target.Trait==expected &&
                        (wave!=5 || chapter.Target.TraitName=="坚韧" && enemy==70),
                        $"passive-{label} trait={f.Trait}");
                    yield return Snapshot(label+"Orders");
                }
                yield return Tap(1150,720);
                if(wave==1) yield return Snapshot("CoalitionCombat");
                if(wave==5) yield return Snapshot("Wave5Combat");
                chapter.AdvanceBattle(BattleTime+10000);
                yield return null;
                int returned=wave>0 ? (f.Wounded*70+50)/100 : 0;
                Check(f.Won && M.Troops==before-f.Losses+returned && M.Wounded==wounded+f.Wounded-returned &&
                    (wave==0 || chapter.JamWavesWon==wave && chapter.JamLastReturned==returned),
                    $"victory-{label} fresh={f.Wounded} killed={f.Killed} expectedReturn={returned}");
                if(WorldBattle || M.LandCount==1 || M.LandCount==5) yield return Snapshot(label+"Report");
                if(wave==5)
                {
                    yield return Tap(500,765);
                    Check(detailOpen && f.Tick>0,"final-history");
                    yield return Snapshot("Wave5History");
                    yield return Tap(500,765);
                }
                yield return Tap(WorldBattle?1100:800,765);
                Check(page!=Page.Battle && saveWarning=="","exit-"+label);
            }
            void ReadCheckpoint(string label)
            {
                var old=chapter;
                string before=JsonUtility.ToJson(chapter.Capture());
                OpenFiles(false);
                CommitSlot(0);
                Check(page==Page.World && !useBackup[0] && chapter!=old &&
                    before==JsonUtility.ToJson(chapter.Capture()),"resume-"+label);
            }

            yield return new WaitForSecondsRealtime(1);
            holdPointer=true;
            yield return Snapshot("Cover");
            yield return Tap(245,581);
            yield return Tap(630,520);
            yield return Tap(1460,832);
            yield return Snapshot("Guide");
            yield return Tap(1064,616);
            Check(!cover && page==Page.None && chapter.IsJam && chapter.Capture().Seed==7 &&
                M.LandCount==0 && M.Troops==0,"fresh-jam-seed7");
            yield return Snapshot("Manor");
            Check(JamLetterCount==0 && JamDispatchRect(1).width==0,"no-future-tabs");
            yield return Mail();
            yield return Shot("BeforeG"); // Keep the actual no-mail notice.
            yield return Journal("BeforeJ");
            yield return Tap(180,259);
            Check(page==Page.Frontier,"no-dispatch-routes");
            yield return Snapshot("BeforeQ");
            yield return Tap(1270,742);
            yield return Tap(422,34);
            Check(page==Page.Ledger,"no-dispatch-ledger");
            yield return Snapshot("BeforeLedger");
            yield return Tap(540,729);
            yield return Tap(1458,38);
            Check(page==Page.Help,"no-dispatch-help");
            yield return Snapshot("BeforeHelp");
            yield return Tap(800,720);
            yield return NextMonth();
            Check(page==Page.Camp && campId==District.East && chapter.Turn==1,"first-april");
            yield return Tap(550,640);
            var setup=chapter.Capture();
            setup.Manor.Troops=320;
            setup.Manor.Food=500;
            setup.Manor.Gold=900;
            chapter=Chapter.Restore(setup);
            Debug.Log("[Fief:jam] synthetic troops=320 food=500 gold=900 accelerated-combat=true");

            // May, June and August starts. Both scouting reports arrive in July;
            // the three independent deadlines coincide in December.
            yield return NextMonth();
            Check(page==Page.Danger && chapter.Crisis==1 && chapter.Turn==2,"levee");
            yield return Tap(626,603);
            yield return DismissTechGifts();
            foreach(int id in new[]{3,1,2,5,8,6})
            {
                int n=M.LandCount+1, serfs=M.Count(0), free=M.Count(1);
                if(n==4)
                {
                    yield return NextMonth();
                    Check(chapter.Turn==3 && chapter.WorldSign && !chapter.WorldIntel,"june-still-sign");
                }
                if(n==6)
                {
                    yield return NextMonth();
                    Check(page==Page.World && chapter.Turn==4 && chapter.World==WorldKind.Riders &&
                        chapter.WorldFirstIntel && !chapter.WorldUrgent && chapter.WorldEnemy==38 &&
                        chapter.JamMonthsLeft(1)==5 && chapter.JamMonthsLeft(2)==5 && chapter.JamInterceptWindow,
                        "both-reports-five-months");
                    ReadCheckpoint("both-reports");
                    yield return Snapshot("FordIntel");
                    yield return Tap(1046,580);
                    yield return Snapshot("InterceptNotice");
                    yield return Journal("IntelJ");
                    yield return Mail();
                    yield return Tab(2);
                    Check(chapter.WorldFirstIntel && chapter.WorldEnemy==100 && chapter.CanWorldAct(2),"pass-intel");
                    yield return Snapshot("Pass");
                    yield return Tap(554,580);
                    yield return Fight("Intercept",36);
                    Check(chapter.WorldIntercepted && chapter.WorldEnemy==64 && !chapter.JamInterceptWindow,
                        "intercept-success");
                    yield return Tab(1);
                    yield return Tap(554,580);
                    yield return Tap(1045,508);
                    yield return Tap(1045,508);
                    Check(page==Page.Ford && M.FordWorkers==2,"two-serfs");
                    yield return Snapshot("FordStaff");
                    yield return Tap(1170,605);
                    yield return NextMonth();
                    Check(page==Page.Decision && chapter.Turn==5 && chapter.WorldEnemy==32 &&
                        M.FordWorkers==2,"august-ford");
                    yield return Tap(642,628);
                    yield return DismissTechGifts();
                }
                yield return Tap(180,259);
                Check(page==Page.Frontier,"routes-"+id);
                if(n==6) yield return Snapshot("LastExpedition");
                yield return Tap(routes[id].x,routes[id].y);
                Check(page==Page.Camp && campId==id,"target-"+id);
                if(n==1 || n==2 || n>=5) yield return Snapshot("Land"+n+"Intel");
                yield return Tap(1020,640);
                yield return Fight("Land"+n,chapter.Region(id).Defenders);
                Check(M.LandCount==n && M.Owns(id) && M.Count(0)==serfs+(id==1 || id==8?1:0)
                    && M.Count(1)==free+(n==1 || id==6?1:0),"rewards-"+id);
                if(n==1 || n==4 || n==6)
                {
                    int stage=n==1?1:n==4?2:3;
                    Check(page==Page.World && chapter.WorldStage==stage && JamActiveCount==stage && JamLetterCount==stage &&
                        chapter.World==(stage==1?WorldKind.Riders:stage==2?WorldKind.Pass:WorldKind.Siege),
                        "dispatch-"+stage);
                    yield return Snapshot("Dispatch"+stage);
                    if(n<6)
                    {
                        Check(chapter.WorldSign && !chapter.WorldIntel && !chapter.JamInterceptWindow &&
                            chapter.WorldName!=chapter.JamLabel(stage) && JamDispatchRect(stage+1).width==0,
                            "clues-only-"+stage);
                        ReadCheckpoint("sign-"+stage);
                        if(n==4)
                        {
                            yield return Tab(1);
                            Check(chapter.WorldSign,"both-signs");
                            yield return Snapshot("BothSigns");
                        }
                    }
                    else
                    {
                        Check(chapter.JamLocked && chapter.JamLaw && !chapter.CanAttack(7) &&
                            chapter.JamMonthsLeft(1)==4 && chapter.JamMonthsLeft(2)==4 && chapter.JamMonthsLeft(3)==4,
                            "lock-and-four-months");
                        yield return Tab(1);
                        Check(chapter.WorldEnemy==32 && !chapter.WorldUrgent,"one-crossing");
                        yield return Tab(2);
                        Check(chapter.WorldIntercepted && chapter.WorldEnemy==64,"intercept-kept");
                        yield return Tab(3);
                        Checkpoint();
                        ReadCheckpoint("three-letters");
                        Check(M.FordWorkers==2,"crew-kept");
                        yield return Snapshot("ReadCoalition");
                    }
                    yield return Tap(1046,580);
                }
                yield return DismissTechGifts();
                Check(page==Page.None,"return-manor-"+n);
                if(n==1 || n==4 || n==6) yield return Journal("Journal"+n);
            }
            yield return Snapshot("LockedManor");
            yield return Tap(180,259);
            yield return Tap(routes[7].x,routes[7].y);
            yield return Tap(1020,640);
            Check(page==Page.Camp && campId==7 && chapter.Fight==null,"seventh-blocked");
            yield return Snapshot("LockedCamp");
            yield return Tap(550,640);
            yield return Tap(1270,742);
            yield return NextMonth();
            yield return DismissTechGifts();
            if(page==Page.None) yield return Mail();
            yield return Tab(1);
            Check(chapter.Turn==6 && chapter.WorldEnemy==26 && M.FordWorkers==0 &&
                !chapter.WorldUrgent && !chapter.Defending && chapter.JamMonthsLeft(1)==3,
                "september-ford");
            yield return Snapshot("FordComplete");
            yield return Tap(1046,580);
            yield return NextMonth();
            yield return NextMonth();
            Check(page==Page.Danger && chapter.Crisis==2 && chapter.Turn==8,"winter");
            yield return Tap(626,603);
            yield return DismissTechGifts();
            yield return Mail();
            yield return Tab(1);
            Check(chapter.WorldUrgent && chapter.JamMonthsLeft(1)==1,"ford-last-month");
            yield return Snapshot("FordUrgent");
            yield return Tab(2);
            Check(chapter.WorldUrgent && chapter.JamMonthsLeft(2)==1,"pass-last-month");
            yield return Snapshot("PassUrgent");
            yield return Tap(1046,580);
            yield return NextMonth();
            int[] enemies={26,64,40,36,54,80,70};
            for(int i=0;i<enemies.Length;i++)
            {
                int wave=Math.Max(0,i-1);
                string label=i==0?"Riders":i==1?"PassDefense":"Wave"+wave;
                Check(page==Page.World && chapter.Defending && chapter.WorldStage==Math.Min(3,i+1) &&
                    chapter.Turn==9 && chapter.WorldEnemy==enemies[i] && M.LandCount==6,"incoming-"+label);
                yield return Snapshot(label);
                if(i==1)
                {
                    location=JamDispatchRect(1).center;
                    yield return Shot("RidersHistory");
                }
                yield return Tap(554,580);
                yield return Fight(label,enemies[i],wave);
                if(i==0 || wave==2) ReadCheckpoint(label);
            }
            Check(page==Page.Prologue && storyExit==StoryExit.JamEnding && storyIndex==0 &&
                chapter.WorldWon && borderStory.Length==6,"ending-after-report");
            string won=JsonUtility.ToJson(chapter.Capture());
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-fief-jam-skip")>=0)
            {
                yield return Tap(1460,832);
                Check(page==Page.World,"ending-skipped");
            }
            else
            {
                for(int i=0;i<borderStory.Length;i++)
                {
                    yield return new WaitForSecondsRealtime(1.1f);
                    Check(page==Page.Prologue && storyIndex==i,"border-"+(i+1));
                    yield return Snapshot("Border"+(i+1));
                    if (i+1==borderStory.Length) yield return new WaitForSecondsRealtime(borderSeconds[i]);
                    else yield return Tap(800,450);
                }
            }
            Check(won==JsonUtility.ToJson(chapter.Capture()),"ending-unchanged");
            Check(page==Page.World && chapter.WorldWon && chapter.Rank==1 && chapter.PendingRank==0 &&
                M.Unified && M.LandCount==9 && !chapter.FreePlay && chapter.Turn==9,"viscount");
            yield return Snapshot("Victory");
            string final=JsonUtility.ToJson(chapter.Capture());
            yield return Tap(984,580);
            Check(cover && page==Page.None,"return-title");
            yield return Tap(528,580);
            yield return Snapshot("LoadVictory");
            yield return Tap(1120,275);
            Check(!cover && page==Page.World && !useBackup[0] && chapter.WorldWon &&
                final==JsonUtility.ToJson(chapter.Capture()),"load-ending-from-menu");
            yield return Snapshot("ReadVictory");
            Debug.Log($"[Fief:jam] pass=True checks={checks} seed=7 land={M.LandCount} waves={chapter.JamWavesWon} rank={chapter.Rank} save={saves.PathFor(0)}");
        }
    }
}
