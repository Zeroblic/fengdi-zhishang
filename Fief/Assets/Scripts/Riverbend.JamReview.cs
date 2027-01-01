using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        bool jamReview;

        // Capture assertion failures and exceptions inside nested Tap/Shot routines too.
        // Otherwise the standalone review would silently stay open at the failed step.
        IEnumerator JamReview()
        {
            var stack=new Stack<IEnumerator>();
            stack.Push(JamCampaign());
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
                    Debug.LogError($"[Fief:jam] pass=False page={page} T={chapter.Turn} stage={chapter.WorldStage} wave={chapter.JamWavesWon} click={location} error={e}");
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
                yield return Tap(1150,720);
                if(wave==1) yield return Snapshot("CoalitionCombat");
                chapter.AdvanceBattle(BattleTime+10000);
                yield return null;
                int returned=wave>0 ? (f.Wounded*70+50)/100 : 0;
                Check(f.Won && M.Troops==before-f.Losses+returned && M.Wounded==wounded+f.Wounded-returned &&
                    (wave==0 || chapter.JamWavesWon==wave && chapter.JamLastReturned==returned),
                    $"victory-{label} fresh={f.Wounded} killed={f.Killed} expectedReturn={returned}");
                if(WorldBattle || M.LandCount==1 || M.LandCount==5) yield return Snapshot(label+"Report");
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
            yield return NextMonth();
            Check(page==Page.Camp && campId==District.East && chapter.Turn==1,"first-april");
            var setup=chapter.Capture();
            setup.Manor.Troops=320;
            setup.Manor.Food=500;
            setup.Manor.Gold=900;
            chapter=Chapter.Restore(setup);
            Debug.Log("[Fief:jam] synthetic troops=320 food=500 gold=900 accelerated-combat=true");

            // Land four and land six in May: all three independent deadlines fall in September.
            foreach(int id in new[]{3,1,2,5,8,6})
            {
                int n=M.LandCount+1, serfs=M.Count(0), free=M.Count(1);
                if(n==4)
                {
                    yield return NextMonth();
                    Check(page==Page.Danger && chapter.Crisis==1,"levee");
                    yield return Tap(626,603);
                    yield return DismissTechGifts();
                }
                if(n!=1)
                {
                    yield return Tap(180,259);
                    Check(page==Page.Frontier,"routes-"+id);
                    if(n==6) yield return Snapshot("LastExpedition");
                    yield return Tap(routes[id].x,routes[id].y);
                }
                Check(page==Page.Camp && campId==id,"target-"+id);
                if(n==1 || n==2 || n>=5) yield return Snapshot("Land"+n+"Intel");
                yield return Tap(1020,640);
                yield return Fight("Land"+n,chapter.Region(id).Defenders);
                Check(M.LandCount==n && M.Owns(id) && M.Count(0)==serfs+(id==1 || id==8?1:0)
                    && M.Count(1)==free+(n==1 || id==6?1:0),"rewards-"+id);
                if(n==1 || n==4 || n==6)
                {
                    int stage=n==1?1:n==4?2:3;
                    Check(page==Page.World && chapter.WorldStage==stage && JamActiveCount==stage &&
                        chapter.World==(stage==1?WorldKind.Riders:stage==2?WorldKind.Pass:WorldKind.Siege),
                        "dispatch-"+stage);
                    yield return Snapshot("Dispatch"+stage);
                    if(n==6)
                    {
                        Check(chapter.JamLocked && chapter.JamLaw && !chapter.CanAttack(7) &&
                            chapter.JamMonthsLeft(1)==4 && chapter.JamMonthsLeft(2)==4 && chapter.JamMonthsLeft(3)==4,
                            "lock-and-four-months");
                        yield return Tap(554,227);
                        Check(chapter.World==WorldKind.Riders,"tab-riders");
                        yield return Tap(800,227);
                        Check(chapter.World==WorldKind.Pass,"tab-pass");
                        yield return Tap(1046,227);
                        Check(chapter.World==WorldKind.Siege,"tab-coalition");
                        Checkpoint();
                        ReadCheckpoint("three-letters");
                    }
                    yield return Tap(1046,580);
                }
                yield return DismissTechGifts();
                Check(page==Page.None,"return-manor-"+n);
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
            Check(page==Page.World && chapter.World==WorldKind.Pass && chapter.WorldEnemy==100,"pass-intel");
            yield return Snapshot("Pass");
            yield return Tap(554,580);
            yield return Fight("Intercept",36);
            Check(chapter.WorldIntercepted && chapter.WorldEnemy==64,"intercept-success");
            yield return Tap(1046,580);
            yield return NextMonth();
            Check(page==Page.World && chapter.World==WorldKind.Riders && chapter.WorldEnemy==38,"ford-intel");
            yield return Snapshot("FordIntel");
            yield return Tap(554,580);
            yield return Tap(1045,508);
            yield return Tap(1045,508);
            Check(page==Page.Ford && M.FordWorkers==2,"two-serfs");
            yield return Snapshot("FordStaff");
            yield return Tap(1170,605);
            yield return NextMonth();
            Check(page==Page.Decision && chapter.WorldEnemy==32 && M.FordWorkers==2,"august-ford");
            yield return Tap(642,628);
            yield return NextMonth();
            Check(page==Page.World && chapter.Turn==6 && chapter.WorldEnemy==26 && M.FordWorkers==0,
                "september-ford");
            int[] enemies={26,64,40,36,54,80,70};
            for(int i=0;i<enemies.Length;i++)
            {
                int wave=Math.Max(0,i-1);
                string label=i==0?"Riders":i==1?"PassDefense":"Wave"+wave;
                Check(page==Page.World && chapter.Defending && chapter.WorldStage==Math.Min(3,i+1) &&
                    chapter.Turn==6 && chapter.WorldEnemy==enemies[i] && M.LandCount==6,"incoming-"+label);
                yield return Snapshot(label);
                yield return Tap(554,580);
                yield return Fight(label,enemies[i],wave);
                if(i==0 || wave==2) ReadCheckpoint(label);
            }
            Check(page==Page.World && chapter.WorldWon && chapter.Rank==1 && chapter.PendingRank==0 &&
                M.Unified && M.LandCount==9 && !chapter.FreePlay && chapter.Turn==6,"viscount");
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
