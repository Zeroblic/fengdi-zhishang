using System;
using System.IO;
using System.Collections;
using UnityEngine;

namespace Fief
{
    // Optional, local-only smoke pass. Uses the same hit targets and actions as the player.
    public sealed partial class Riverbend
    {
        bool queued, holdPointer;
        EventType? staffEvent;
        bool shiftDrag;
        int dragButton;
        Vector2 location;
        string evidence;
        partial void StartReview()
        {
            var args=Environment.GetCommandLineArgs();
            // Mute only an automated player, never the desktop or a normal play session.
            if (!Application.isEditor && Array.Exists(args, a => a=="-world-review" ||
                (a.StartsWith("-fief-",StringComparison.Ordinal) && a.EndsWith("-review",StringComparison.Ordinal))))
            {
                AudioListener.volume=0f;
                Application.targetFrameRate=30;
                Debug.Log($"[Fief:review] listener={AudioListener.volume} batch={Application.isBatchMode} display={Screen.mainWindowDisplayInfo.name}");
            }
            if (!Application.isEditor && Array.IndexOf(args,"-world-review")>=0)
            {
                evidence=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Logs/Review/World"));
                Directory.CreateDirectory(evidence);
                StartCoroutine(WorldReview(Array.IndexOf(args,"-world-readback")>=0));
                return;
            }
            if (!Application.isEditor && Array.IndexOf(args,"-fief-title-review")>=0)
            {
                evidence=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Logs/Review/Titles"));
                Directory.CreateDirectory(evidence);
                StartCoroutine(TitleReview(Array.IndexOf(args,"-fief-title-readback")>=0));
                return;
            }
            bool readback=Array.IndexOf(args,"-fief-load-review")>=0;
            bool frontier=Array.IndexOf(args,"-fief-frontier-review")>=0;
            bool audioOnly=Array.IndexOf(args,"-fief-audio-review")>=0;
            bool intro=Array.IndexOf(args,"-fief-story-review")>=0;
            bool tiers=Array.IndexOf(args,"-fief-tiers-review")>=0;
            bool groveOnly=Array.IndexOf(args,"-fief-grove-review")>=0;
            bool fullTech=Array.IndexOf(args,"-fief-full-tech-review")>=0;
            if (!Application.isEditor && (fullTech || tiers || groveOnly || intro || audioOnly || frontier || readback || Array.IndexOf(args,"-fief-review")>=0))
            {
                evidence=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Logs/Review"));
                if (fullTech)
                {
                    evidence=Path.Combine(evidence,"FullTech");
                    Directory.CreateDirectory(evidence);
                    StartCoroutine(FullTechReview());
                    return;
                }
                if (tiers)
                {
                    evidence=Path.Combine(evidence,"Tiers");
                    Directory.CreateDirectory(evidence);
                    StartCoroutine(TiersReview());
                    return;
                }
                if (groveOnly)
                {
                    evidence=Path.Combine(evidence,"Grove");
                    Directory.CreateDirectory(evidence);
                    StartCoroutine(GroveReview());
                    return;
                }
                if (frontier) evidence=Path.Combine(evidence,"Frontier");
                if (audioOnly) evidence=Path.Combine(evidence,"Audio");
                if (intro) evidence=Path.Combine(evidence,"Story");
                Directory.CreateDirectory(evidence);
                StartCoroutine(intro ? StoryReview() : audioOnly ? AudioReview() : frontier ? FrontierReview() : readback ? LoadReview() : Review());
            }
        }
        partial void ReviewInput()
        {
            if (holdPointer) mouse=location;
            if (staffEvent.HasValue)
            {
                mouse=location;
                bool staff=StaffPointer(staffEvent.Value,dragButton,shiftDrag);
                pointerUsed=staff && staffEvent.Value==EventType.MouseDown;
                if(!staff && !cover && page==Page.None)
                    MapGesture(staffEvent.Value,dragButton,-12);
                staffEvent=null;
                return;
            }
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
        IEnumerator Point(EventType type, Vector2 at, bool shift=false, int button=0)
        {
            location=at;
            staffEvent=type;
            shiftDrag=shift;
            dragButton=button;
            for(int i=0;staffEvent.HasValue && i<60;i++) yield return null;
            Debug.Log($"[Fief:point] {type} button={button} shift={shift} at={at} held={heldRank} idle={M.Idle} farm={M.Workers(0)}");
        }
        IEnumerator DragCard(Vector2 from, Vector2 to, bool shift=false, string shot=null)
        {
            holdPointer=true;
            yield return Point(EventType.MouseDown,from,shift);
            yield return Point(EventType.MouseDrag,(from+to)*.5f,shift);
            if (shot!=null) yield return Shot(shot);
            yield return Point(EventType.MouseDrag,to,shift);
            yield return Point(EventType.MouseUp,to,shift);
            holdPointer=false;
        }
        // Independent fixture: fund the trial and advance its calendar directly.
        // All paid research, event grants and policy decisions use actual hit targets.
        IEnumerator FullTechReview()
        {
            bool ok=true;
            void Check(bool pass,string step)
            {
                ok &= pass;
                Debug.Log($"[Fief:full-tech-step] {step} pass={pass} id={studyId} plan={studyPlan} confirm={studyConfirm} science={M.Science} events={M.EventTechMask}");
            }
            IEnumerator Snapshot(string name)
            {
                location=new Vector2(8,95);
                noteTime=-10;
                yield return Shot(name);
            }
            IEnumerator SelectNode(int pos,int id)
            {
                var center=NodeRect(pos).center;
                yield return Tap(center.x,center.y);
                Check(page==Page.Study && !studyEvents && !studyPlan && !studyConfirm && studyId==id,"select-"+Tech.At(id).Code);
            }
            IEnumerator Learn(int pos,int id)
            {
                yield return SelectNode(pos,id);
                int before=M.Science;
                bool available=M.CanResearch(id);
                yield return Tap(1240,606);
                Check(available && M.Researched(id) && M.Science==before-M.TechCost(id),"learn-"+Tech.At(id).Code);
            }
            IEnumerator Claim(int id)
            {
                int before=M.Science;
                bool available=chapter.CanClaimEventTech(id);
                yield return Tap(267+(id-1)%3*292,336+(id-1)/3*194);
                yield return Tap(1240,606);
                Check(studyEvents && available && M.HasEventTech(id) && !chapter.CanClaimEventTech(id) && M.Science==before,"claim-S"+id);
                yield return Snapshot("S"+id);
            }

            yield return new WaitForSecondsRealtime(1);
            yield return Tap(245,581);
            yield return Tap(630,520);
            yield return Tap(1460,832);
            yield return Tap(1064,616);
            holdPointer=true;
            Check(!cover && page==Page.None && chapter.Turn==0 && Tech.Count==40 && EventTech.Count==6,"start");
            chapter=new Chapter(93); // 拒单后进入洪峰，二年八月不会被守庄拦住。
            M.Reward(160,75,280);
            Check(M.Move(-1,0,4) && M.Move(-1,2,1),"staff");
            yield return Tap(762,42);
            yield return Tap(440,140);
            yield return Tap(267,220);
            yield return Learn(1,Tech.Market);
            yield return Snapshot("Economy");
            yield return Learn(2,Tech.Timber);
            yield return Tap(559,220);
            yield return Learn(0,Tech.Lime);
            Check(M.Cost(7,false)==5 && M.Cost(7,true)==6,"new-house");
            yield return Snapshot("EconomyPlus");
            yield return SelectNode(4,Tech.Taxes);
            yield return Tap(851,220);
            int points=M.Science;
            yield return SelectNode(0,Tech.Despot);
            Check(Tech.At(studyId).AnyTwo && !M.CanResearch(studyId),"economic-policy");
            yield return Snapshot("Institutions");
            yield return Tap(1240,606);
            Check(studyPlan && studyGoal==Tech.Despot && !M.Researched(studyGoal) && M.Science==points,"preview-only");
            yield return Tap(867,231);
            yield return SelectNode(2,Tech.Reform);
            Check(M.HasPrerequisites(Tech.Reform) && !M.CanResearch(Tech.Reform),"conversion-disabled");
            yield return Snapshot("Reform");
            yield return SelectNode(1,Tech.Freemen);
            yield return SelectNode(3,Tech.Demesne);
            yield return SelectNode(4,Tech.Abolition);
            yield return SelectNode(5,Tech.Charter);
            yield return SelectNode(7,Tech.Academy);
            yield return Tap(640,140);
            yield return Tap(851,220);
            yield return SelectNode(4,Tech.Recovery);
            yield return Tap(1240,606);
            Check(studyPlan && studyGoal==Tech.Recovery && M.ResearchRoute(Tech.Recovery).Count==8 &&
                M.PathCost(Tech.Recovery)==99 && M.Science==points,"eight-step-route");
            yield return Snapshot("LongRoute");
            yield return Tap(867,231);
            yield return Tap(870,140);
            Check(studyEvents && chapter.AvailableEvents==0,"events-locked");
            yield return Snapshot("BeforeHarvest");
            yield return Tap(1450,148);

            Check(page==Page.None && M.Build(0) && M.Level(0)==2,"keep-II");
            chapter.EndMonth();
            Check(chapter.CanClaimEventTech(1) && !chapter.CanClaimEventTech(2),"first-harvest");
            chapter.EndMonth();
            Check(chapter.Pay(0) && chapter.CanClaimEventTech(2),"levee");
            for(int turn=2;turn<7;turn++)
            {
                if(chapter.EventId==2) Check(chapter.Choose(2),"caravan");
                Check(!chapter.CanClaimEventTech(4),"before-snow");
                chapter.EndMonth();
            }
            yield return Tap(762,42);
            yield return Tap(870,140);
            Check(studyEvents && chapter.Turn==7 && chapter.AvailableEvents==4,"first-snow");
            yield return Snapshot("Events");
            yield return Claim(2);
            Check(M.Researched(Tech.Irrigation) && !M.Researched(Tech.Fields) && !M.CanBuild(4),"skip-not-backfill");
            yield return Claim(1);
            Check(M.Researched(Tech.Fields) && M.CanBuild(4),"field-II");
            yield return Claim(4);
            yield return Claim(5);
            Check(M.Cost(5)==5 && M.Cost(3)==8 && chapter.AvailableEvents==0 && M.EventTechMask==27,"event-discounts");
            yield return Tap(851,336);
            Check(studyEvents && eventId==3 && !chapter.CanClaimEventTech(3),"raid-preview");
            yield return Snapshot("RaidPreview");
            yield return Tap(851,530);
            Check(studyEvents && eventId==6 && !chapter.CanClaimEventTech(6),"siege-preview");
            yield return Snapshot("SiegePreview");

            points=M.Science;
            yield return Tap(640,140);
            yield return Tap(267,220);
            yield return Learn(0,Tech.Camp);
            yield return Learn(3,Tech.Supply);
            yield return Tap(851,220);
            yield return SelectNode(1,Tech.Medicine);
            Check(!M.HasPrerequisites(Tech.Medicine) && !M.CanResearch(Tech.Medicine),"one-of-three");
            yield return Snapshot("Doctrine");
            yield return Tap(267,220);
            yield return Learn(2,Tech.Shields);
            yield return Learn(5,Tech.Assault);
            yield return Learn(6,Tech.Muster);
            yield return Learn(1,Tech.Scouts);
            yield return Learn(4,Tech.Guides);
            yield return Learn(7,Tech.Survey);
            yield return Snapshot("Military");
            yield return Tap(851,220);
            yield return SelectNode(2,Tech.Knights);
            yield return SelectNode(5,Tech.Tutors);
            yield return SelectNode(1,Tech.Medicine);
            int ready=M.Science;
            Check(!M.Researched(Tech.Guild) && M.CanResearch(Tech.Medicine),"two-of-three");
            yield return Tap(1240,606);
            Check(studyConfirm && M.Science==ready && !M.Researched(Tech.Medicine),"confirm-request");
            yield return Snapshot("Confirm");
            yield return Tap(670,535);
            Check(!studyConfirm && !M.Researched(Tech.Medicine) && !M.IsExcluded(Tech.Fortify) &&
                !M.IsExcluded(Tech.Rotation) && M.Science==ready,"cancel");
            yield return Snapshot("Cancelled");
            yield return Tap(1240,606);
            yield return Tap(925,535);
            Check(!studyConfirm && M.Researched(Tech.Medicine) && M.IsExcluded(Tech.Fortify) &&
                M.IsExcluded(Tech.Rotation) && M.Science==ready-24,"commit-locks");
            yield return SelectNode(0,Tech.Fortify);
            yield return Snapshot("Locked");
            yield return SelectNode(3,Tech.Rotation);
            yield return Learn(4,Tech.Recovery);
            yield return Snapshot("Recovery");

            yield return Tap(267,220);
            yield return Learn(8,Tech.Screen);
            yield return Tap(559,220);
            yield return SelectNode(0,Tech.Guild);
            yield return SelectNode(3,Tech.Contract);
            yield return SelectNode(4,Tech.Train);
            yield return Learn(1,Tech.Audit);
            yield return Learn(2,Tech.Wedge);
            yield return Snapshot("MilitaryPlus");
            yield return Tap(440,140);
            yield return Tap(267,220);
            yield return SelectNode(0,Tech.Fields);
            yield return SelectNode(3,Tech.Irrigation);
            yield return Learn(4,Tech.Escort);
            yield return Snapshot("CrossTree");
            yield return Learn(5,Tech.Stone);
            yield return Learn(6,Tech.Granary);
            yield return Learn(7,Tech.Weights);
            yield return Tap(559,220);
            yield return Learn(1,Tech.WinterSeed);
            yield return Learn(2,Tech.Caravan);
            yield return Learn(3,Tech.Scribes);
            int known=0;
            for(int id=0;id<Tech.Count;id++) if(M.Researched(id)) known++;
            // 救护路线可学 25 项，S1/S2 免费授予两项，另 23 项共 270 点，月结前已花 21。
            Check(known==25 && M.AvailableResearch==0 && M.Science==points-(270-21),"paid-total");
            yield return Tap(1450,148);
            try
            {
                saves.Write(1,chapter,manorName);
                var saved=JsonUtility.ToJson(chapter.Capture());
                chapter=saves.Read(1).Chapter;
                Check(saved==JsonUtility.ToJson(chapter.Capture()) && M.IsExcluded(Tech.Fortify) && M.IsExcluded(Tech.Rotation)
                    && M.Researched(Tech.Recovery) && M.EventTechMask==27,"reload");
            }
            catch(Exception e) { Debug.LogError(e); ok=false; }
            yield return Tap(762,42);
            yield return Tap(640,140);
            yield return Tap(851,220);
            yield return SelectNode(3,Tech.Rotation);
            yield return Snapshot("Reload");
            yield return Tap(1450,148);
            for(int i=0;i<10;i++)
            {
                if(chapter.WorldOffer) Check(chapter.ChooseWorld(false),"decline-before-caravan");
                chapter.EndMonth();
            }
            Check(M.Year==2 && M.Month==8 && chapter.EventId==2 && chapter.CaravanBonus==1,"second-august");
            int grain=M.Food,goldBefore=M.Gold;
            yield return Tap(130,155);
            Check(page==Page.World && chapter.WorldStage==2 && chapter.WorldHistory(1).StartsWith("洪峰分流") &&
                chapter.EventId==2,"august-after-flood");
            yield return Tap(1033,320);
            Check(page==Page.Decision,"caravan-via-world");
            yield return Snapshot("August");
            yield return Tap(280,628);
            Check(chapter.EventId==0 && M.Food==grain+13 && M.Gold==goldBefore-6 && !chapter.Choose(0),"caravan-bought");
            Debug.Log($"[Fief:august] y={M.Year} grain={grain}->{M.Food} gold={goldBefore}->{M.Gold}");
            chapter=saves.Read(1).Chapter;
            Debug.Log($"[Fief:full-tech] pass={ok} learned={known}/{Tech.Count} events={M.EventTechMask} science={M.Science}");
            Application.Quit(ok?0:9);
        }

        // Select the real map pins and orders. Advance the domain clock between
        // taps for this long campaign; ordinary Review still tests real-time inputs.
        IEnumerator StoryReview()
        {
            yield return new WaitForSecondsRealtime(1);
            yield return Tap(245,581);
            yield return Tap(630,520);
            bool ok=true;
            for (int i=0;i<story.Length;i++)
            {
                yield return new WaitForSecondsRealtime(1.2f);
                ok &= page==Page.Prologue && storyIndex==i;
                yield return Shot("Story"+i);
                if (i==0 || i==story.Length-1)
                    yield return new WaitForSecondsRealtime(storySeconds[i]-1);
                else yield return Tap(800,450);
            }
            ok &= page==Page.Guide && M.Month==3 && M.Idle==4 && M.Food==12 && M.Gold==12;
            yield return Shot("Guide");
            yield return Tap(797,616);
            ok &= page==Page.None && !cover && lesson==SpringStep.Zoom;
            yield return Shot("Manor");
            var ground=new Vector2(578,383);
            yield return Point(EventType.ScrollWheel,Card(0).center);
            ok &= lesson==SpringStep.Zoom && zoom==1;
            yield return Point(EventType.ScrollWheel,mapArea.center);
            ok &= lesson==SpringStep.Pan && zoom>1;
            ResetMap();
            ok &= lesson==SpringStep.Zoom;
            yield return Point(EventType.ScrollWheel,mapArea.center);
            yield return Shot("Pan");
            yield return Point(EventType.MouseDown,ground);
            yield return Point(EventType.MouseDrag,ground+Vector2.one);
            ok &= lesson==SpringStep.Pan;
            var end=ground-new Vector2(152,64);
            yield return Point(EventType.MouseDrag,end);
            yield return Point(EventType.MouseUp,end);
            ok &= lesson==SpringStep.Assign && !dragging && Vector2.Distance(pan,end-ground)<.1f;
            yield return Shot("Assign");
            MoveMap(new Vector2(5000,5000));
            yield return Tap(147,171);
            ok &= Vector2.Distance(Anchor(4),mapArea.center)<1 && lesson==SpringStep.Assign;
            yield return DragCard(Card(0).center,Anchor(1));
            ok &= M.Idle==4 && lesson==SpringStep.Assign;
            yield return DragCard(Card(0).center,DropLabel(4).center,false,"Drag");
            ok &= M.SiteWorkers(4,0)==1 && M.Idle==3 && lesson==SpringStep.Off;
            yield return Shot("Planted");
            Debug.Log($"[Fief:spring] pass={ok} step={lesson} workers={M.SiteWorkers(4,0)} harvest={M.Harvest} food={M.Food}");
            Debug.Log($"FIEF_STORY pass={ok} month={M.Month} idle={M.Idle}");
            Application.Quit(ok?0:1);
        }

        // Cross-process test: slot 2 is an unmodified 9/9 save from the previous build.
        IEnumerator TitleReview(bool readback)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            bool ok=cover;
            if(!readback)
            {
                var old=chapter;
                yield return Shot("Menu");
                yield return Tap(538,661);
                for(int rank=1;rank<=4;rank++)
                {
                    ok &= titlePractice && page==Page.Titles && chapter.PendingRank==rank;
                    int pick=rank%3;
                    yield return Tap(400+400*pick,472);
                    yield return Shot("Practice"+rank);
                    yield return Tap(800,750);
                    ok &= chapter.RewardAt(rank)==pick && chapter.PendingRank==0;
                    if(rank==4) yield return Shot("PracticeEnd");
                    else yield return Tap(1070,37);
                }
                yield return Tap(1410,35);
                ok &= cover && !titlePractice && chapter==old && chapter.Rank==0 && M.Gold==12;
                Debug.Log($"[Fief:titles] practice pass={ok} cover={cover}");
            }
            OpenFiles(false);
            CommitSlot(readback?1:2);
            yield return null;
            ok &= !cover && chapter.Rank==1 && chapter.Prestige==19 && M.Unified;
            if(!readback)
            {
                ok &= page==Page.Titles && chapter.PendingRank==1 && chapter.RetainerAvailable;
                int gold=M.Gold,nobles=M.Count(2);
                Close();
                yield return Tap(800,750);
                ok &= page==Page.Titles && chapter.PendingRank==1;
                yield return Tap(800,472);
                yield return Tap(400,472);
                yield return Shot("LegacyGift");
                yield return Tap(800,750);
                ok &= chapter.RewardAt(1)==0 && M.Gold==gold+16;
                yield return Tap(965,723);
                // Migrating a post-winter legacy slot queues the first world letter after promotion.
                if(page==Page.World && chapter.WorldOffer) yield return Tap(800,580);
                ok &= page==Page.None && M.Count(2)==nobles;
                yield return Tap(136,38);
                yield return Shot("Retainer");
                yield return Tap(1200,723);
                ok &= page==Page.Titles && !chapter.RetainerAvailable && M.Count(2)==nobles+1;
                yield return Tap(1255,710);
                ok &= page==Page.None;
                saves.Write(1,chapter,manorName);
            }
            else
            {
                var prior=saves.Read(2).Chapter;
                ok &= page==Page.None && chapter.RewardAt(1)==0 && chapter.PendingRank==0 &&
                    M.Gold==prior.M.Gold+16 && M.Count(2)==prior.M.Count(2)+1 &&
                    !chapter.RetainerAvailable && !chapter.ClaimReward(0) && !chapter.AcceptRetainer();
                yield return Shot("Readback");
                yield return Tap(136,38);
                ok &= page==Page.Titles;
                yield return Shot("History");
                Close();
                yield return Tap(135,345);
                ok &= page==Page.Atlas;
                yield return Shot("Atlas");
            }
            Debug.Log($"[Fief:titles] readback={readback} rank={chapter.Rank} gold={M.Gold} nobles={M.Count(2)} pass={ok}");
            Application.Quit(ok?0:10);
        }

        IEnumerator FrontierReview()
        {
            yield return new WaitForSecondsRealtime(1);
            yield return Tap(245,581);
            yield return Tap(630,520);
            yield return Tap(1460,832);
            yield return Tap(797,616);
            bool ok=page==Page.None && !cover && M.Idle==4 && M.Troops==0 && !M.Unified;
            yield return Shot("Map");
            bool scene=CheckGroveVisuals("campaign-start");
            yield return Tap(180,259);
            ok &= page==Page.Frontier;
            yield return Shot("Routes");
            yield return Tap(routes[9].x,routes[9].y);
            yield return Tap(1020,640);
            ok &= page==Page.Camp && campId==9 && chapter.Fight==null;
            yield return Shot("Locked");
            yield return Tap(550,640);
            yield return Tap(1270,742);
            ok &= page==Page.None && M.Move(-1,0,4) && M.Move(-1,1,2) && M.Move(-1,1,3) &&
                M.Move(-1,2,1) && M.BuySerf() && M.Build(9,true) && M.Move(-1,0,9);
            int n=0;
            foreach(int id in new[]{2,7,8,6,5,1,4,3,9})
            {
                if(!ok) break;
                var area=District.At(id);
                while(M.Troops<area.Defenders && chapter.Turn<70)
                {
                    if(chapter.EventId==2) chapter.Choose(2);
                    if(chapter.Crisis==1) chapter.Pay(0);
                    if(chapter.Crisis==2) chapter.Pay(1);
                    int turn=chapter.Turn;
                    chapter.EndMonth();
                    if(chapter.Turn==turn) { ok=false; break; }
                }
                if(!ok) break;
                if(id==8)
                {
                    yield return Tap(180,259);
                    ok &= page==Page.Frontier && !M.Owns(3) && M.CanAttack(8) && !M.CanAttack(9);
                    yield return Shot("Detour");
                    yield return Tap(routes[id].x,routes[id].y);
                }
                else
                {
                    var p=BannerRect(area).center;
                    yield return Tap(p.x,p.y);
                }
                ok &= page==Page.Camp && campId==id;
                if(!ok) break;
                if(id==9) yield return Shot("LastKeep");
                if(id==1) yield return Shot("WestIntel");
                if(area.Freemen>0) yield return Shot("ArrivalIntel"+id);
                yield return Tap(1020,640);
                if(page!=Page.Battle || chapter.Target!=area) { ok=false; break; }
                if(n==0)
                {
                    ok &= drillStep==0;
                    yield return Tap(360,490);
                    yield return Shot("SouthernDrill");
                    yield return Tap(1150,720);
                }
                ok &= drillStep==-1 && chapter.BattleGuideSeen;
                yield return Tap(360,490);
                if(id==1 || area.Freemen>0 || id==9) yield return Shot("Orders"+id);
                yield return Tap(1150,720);
                double begin=chapter.Fight.NextTime-Skirmish.Step;
                if(id==2)
                {
                    while(BattleTime-begin < 4.65) yield return null;
                    yield return Shot("Reserves");
                    while(BattleTime-begin < 12.65) yield return null;
                    yield return Shot("EnemyReserves");
                    while(BattleTime-begin < 20.15) yield return null;
                    ok &= chapter.Fight.Situation==BattleEvent.OurLeaderLost && !chapter.Fight.Finished;
                    yield return Shot("CommanderLost");
                }
                string approachShot=id switch
                {
                    1=>"WestAmbush", 5=>"PlainEncircle", 7=>"ValleyCounter",
                    8=>"RiverBarrage", 9=>"KeepEncircle", _=>null
                };
                if(approachShot!=null)
                {
                    // Capture actual real-time play before advancing the rest of the fight.
                    while(BattleTime-begin < (id==8?3.72:2.28)) yield return null;
                    if(id==5 || id==7)
                    {
                        location=new Vector2(590,725);
                        holdPointer=true; // Hover over guard without changing the attack-only run.
                    }
                    yield return Shot(approachShot);
                    holdPointer=false;
                    if(id==1)
                    {
                        while(BattleTime-begin < 4.65) yield return null;
                        ok &= chapter.Fight.Situation==BattleEvent.Feint;
                        yield return Shot("Feint");
                        while(BattleTime-begin < 8.25) yield return null;
                        ok &= chapter.Fight.Situation==BattleEvent.EnemyCollapse && !chapter.Fight.Finished;
                        yield return Shot("EnemyCollapse");
                    }
                    if(id==9)
                    {
                        while(BattleTime-begin < 10.28) yield return null;
                        yield return Shot("KeepAmbush");
                    }
                }
                chapter.AdvanceBattle(BattleTime+180);
                yield return null;
                n++;
                ok &= chapter.Fight.Won && M.Owns(id) && M.LandCount==n && M.Unified==(n==9);
                var fight=chapter.Fight;
                if(fight.Tick>=8)
                    Debug.Log($"[Fief:field] area={id} trait={area.Plan.Style} first={fight.History[0].Event} approach={fight.History[4].Event} volley={fight.History[7].Event} ticks={fight.Tick}");
                for(int j=8;j<fight.Tick;j+=16)
                    Debug.Log($"[Fief:incident] area={id} beat={j+1} event={fight.History[j].Event} order={fight.History[j].Used}");
                Debug.Log($"[Fief:campaign] area={id} turn={chapter.Turn} army={chapter.Fight.Army} enemy={chapter.Fight.Enemy} result={chapter.Fight.Result} held={M.LandCount} troops={M.Troops}");
                if(area.Freemen>0)
                {
                    yield return Shot("ArrivalReport"+id);
                    var beforeDetail=JsonUtility.ToJson(chapter.Capture());
                    yield return Tap(500,765);
                    ok &= detailOpen;
                    yield return Tap(500,765);
                    ok &= !detailOpen && beforeDetail==JsonUtility.ToJson(chapter.Capture());
                }
                if(M.Unified) yield return Shot("UnifiedReport");
                bool plot = M.Unified && Array.IndexOf(Environment.GetCommandLineArgs(),"-fief-border-plot")>=0;
                yield return Tap(plot?1100:790,764);
                if (M.Unified)
                {
                    ok &= page==Page.Prologue && storyIndex==0;
                    var state=JsonUtility.ToJson(chapter.Capture());
                    if (plot)
                    {
                        yield return Tap(1460,832);
                    }
                    else
                    {
                        for(int i=0;i<borderStory.Length;i++)
                        {
                            yield return new WaitForSecondsRealtime(1.1f);
                            ok &= page==Page.Prologue && storyIndex==i;
                            yield return Shot("Border"+i);
                            if (i==borderStory.Length-1) yield return new WaitForSecondsRealtime(borderSeconds[i]);
                            else yield return Tap(800,450);
                        }
                    }
                    ok &= state==JsonUtility.ToJson(chapter.Capture()) && page==Page.Titles &&
                        chapter.LocalPrestige==19 && chapter.RealmSize==10 && chapter.PendingRank==1;
                    int gold=M.Gold;
                    yield return Tap(400,472);
                    yield return Shot("Promotion");
                    yield return Tap(800,750);
                    ok &= chapter.RewardAt(1)==0 && M.Gold==gold+16 && chapter.RetainerAvailable;
                    yield return Shot("NewViscount");
                    yield return Tap(965,723);
                    if (plot)
                    {
                        ok &= page==Page.Site && selected==chapter.Target.Site;
                        yield return Shot("BorderPlot");
                        Debug.Log($"[Fief:border] plot pass={ok} selected={selected} page={page}");
                        Close();
                        ResetMap();
                        yield return Tap(180,259);
                    }
                    Debug.Log($"[Fief:border] pass={ok} plot={plot} page={page}");
                }
                ok &= page==(M.Unified?Page.Frontier:Page.None);
                if(area.Freemen>0) yield return Shot("ArrivalManor"+id);
            }
            if(!ok || !M.Unified)
            {
                Debug.LogError($"[Fief:campaign] abort: {page} camp={campId} areas={M.LandCount} remaining={M.Troops}");
                yield return Shot("Failed");
                Application.Quit(5);
                yield break;
            }
            yield return Shot("UnifiedRoutes");
            yield return Tap(1270,742);
            yield return Shot("UnifiedMap");
            scene &= CheckGroveVisuals("campaign-unified");
            // The two relocated plots must still open the original plot IDs.
            foreach(int site in new[]{19,20})
            {
                FocusSite(site);
                yield return TapPlace(site);
                ok &= page==Page.Site && selected==site && M.Level(site)==0;
                Debug.Log($"[Fief:scenery] requested={site} selected={selected} page={page} pin={Anchor(site)}");
                Close();
                yield return Shot("Plot"+site);
                ResetMap();
            }
            // Build on the final secondary plot, reassign a farmer at full-map scale.
            yield return Tap(180,259);
            yield return Tap(routes[9].x,routes[9].y);
            yield return Shot("Owned");
            yield return Tap(770,641);
            ok &= page==Page.Site && selected==22;
            yield return Tap(SiteRect().x+217,SiteRect().y+381);
            ResetMap();
            yield return DragCard(Anchor(4),DropLabel(22).center);
            ok &= M.Level(22)==1 && M.SiteWorkers(22,0)==1 && M.SiteWorkers(4)==0;
            yield return TapPlace(22);
            yield return Shot("NewFarm");
            yield return Tap(898,45);
            ok &= page==Page.People && M.Waiting(1)==1;
            yield return Shot("WaitingList");
            yield return Tap(666,306);
            yield return Shot("Housing");
            yield return Tap(1215,209);
            scene &= CheckGroveVisuals("campaign-new-farm");
            ok &= scene;
            saves.Write(2,chapter,manorName);
            var read=saves.Read(2).Chapter;
            ok &= read.M.Count(1)==4 && read.M.Waiting(1)==1 && read.M.SiteWorkers(-1,1)==1;
            ok &= read.M.Unified && read.BattleGuideSeen && read.M.SiteWorkers(22,0)==1 &&
                JsonUtility.ToJson(chapter.Capture())==JsonUtility.ToJson(read.Capture());
            Debug.Log($"[Fief:campaign] pass={ok} turns={read.Turn} held={read.TerritoryGain} prestige={read.Prestige} plot22={read.M.SiteWorkers(22,0)} guide={read.BattleGuideSeen}");
            // Separate in-memory fixtures after the natural campaign. Identical
            // orders in each run: vary only the seed, never force an event.
            foreach (var (seed, expected) in new[] {
                (13, BattleEvent.EnemyLeaderLost), (36, BattleEvent.OurLeaderLost),
                (4, BattleEvent.Feint), (12, BattleEvent.Fog), (1, BattleEvent.Flank) })
            {
                var state = new Chapter(seed).Capture();
                state.Manor.Troops = 6;
                state.BattleGuideSeen = true;
                chapter = Chapter.Restore(state);
                campId = District.East;
                Deploy();
                yield return Tap(800,490);
                yield return Tap(1150,720);
                var sample = chapter.Fight;
                if (sample == null || sample.Result != Outcome.Active) { ok=false; break; }
                double start = sample.NextTime-Skirmish.Step;
                while (BattleTime-start < 4.75) yield return null;
                bool match = sample.Cause==BattleCause.Blocked && sample.Situation==expected;
                ok &= match;
                Debug.Log($"[Fief:blocked] seed={seed} event={sample.Situation} cause={sample.Cause} pass={match}");
                yield return Shot("Blocked"+expected);
            }
            Application.Quit(ok?0:5);
        }

        // Standalone smoke test: measure the signal source, not the music mix.
        IEnumerator AudioReview()
        {
            yield return new WaitForSecondsRealtime(.8f);
            bool ok = true;
            var block = new float[1024];
            for (int i=(int)Cue.CampHorn; i<(int)Cue.Count; ++i)
            {
                Signal((Cue)i);
                float peak = 0;
                double until = BattleTime + .38;
                while (BattleTime < until)
                {
                    yield return null;
                    signals.GetOutputData(block,0);
                    foreach (float v in block) peak = Mathf.Max(peak,Mathf.Abs(v));
                }
                bool valid = cues[i] && cues[i].length > 0 && peak > .0001f;
                ok &= valid;
                Debug.Log($"[Fief:audio] {(Cue)i} peak={peak:F5} pass={valid}");
                signals.Stop();
            }
            yield return Tap(350,730); // high
            Signal(Cue.StartHorn);
            yield return Tap(350,730); // off, including a playing horn
            Signal(Cue.Raid);
            yield return null;
            bool muted = fxLevel==0 && !signals.isPlaying && signals.volume==0 && effects.volume==0;
            yield return Tap(350,730); // low
            yield return Tap(350,730); // medium
            ok &= muted && fxLevel==2 && Mathf.Approximately(signals.volume,.62f);
            Debug.Log($"[Fief:audio] pass={ok} mute={muted} restored={signals.volume:F2}");
            Application.Quit(ok?0:6);
        }

        IEnumerator LoadReview()
        {
            yield return new WaitForSecondsRealtime(.8f);
            yield return Tap(529,585);
            yield return Shot("LoadSlots");
            var saved=slots[3]?.Chapter.M;
            bool aides=saved!=null && saved.Aides(1)==1 && saved.Aides(2)==1 && saved.Aides(3)==1 &&
                saved.AideLevel(3)==2 && saved.TradeIncome==11 && saved.ScienceDelta==4 && saved.Training==3;
            Debug.Log($"[Fief:aide] readback={aides}");
            yield return Tap(1120,392);
            bool june=!cover && M.Month==6 && M.Reclaimed && M.Level(Manor.EastBank)==1 &&
                M.Population==5 && M.SerfPrice==15 && M.SiteWorkers(4,0)==1 && M.SiteWorkers(9,0)==1 &&
                M.SiteWorkers(2,1)==1 && M.SiteWorkers(3,1)==1 && M.SiteWorkers(1,2)==1 &&
                slots[1]!=null && M.Troops==2 && M.Wounded==3 && M.Roster==5 && M.Food==20 && M.Gold==11 && chapter.RaidLoss==0;
            june &= M.Training==2 && ExpectedRecruits==3 && lesson==SpringStep.Off;
            Debug.Log($"[Fief:troops] ready={M.Troops} wounded={M.Wounded} training={M.Training} recruits={ExpectedRecruits}");
            yield return Shot("LoadedJune");
            holdPointer=true; location=new Vector2(1308,46);
            yield return Shot("TroopTip");
            holdPointer=false;
            june &= CheckGroveVisuals("loaded-june");
            yield return Tap(1258,47);
            june &= page==Page.Site && selected==2 && SiteOutput(2)==M.Training;
            yield return Shot("WoundedBarracks");
            yield return Tap(SiteRect().x+215,SiteRect().y+481);
            june &= page==Page.Army && ExpectedRecruits==3 && M.Upkeep==1;
            yield return Shot("WoundedArmy");
            yield return Tap(1074,227);
            june &= page==Page.Site && selected==2 && M.Roster==5;
            // The second pass actually dismisses a wounded soldier in this
            // unsaved session; the manual slot must still contain all five.
            yield return Tap(SiteRect().x+215,SiteRect().y+481);
            for(int i=0;i<4;i++) yield return Tap(786,531);
            june &= discharge==1 && M.Roster==5;
            yield return Tap(976,654);
            june &= M.Troops==2 && M.Wounded==2 && M.Roster==4 && saves.Read(1).Chapter.M.Roster==5;
            yield return Shot("DismissedOne");
            yield return Tap(970,433);
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            yield return Tap(1536,39);
            yield return Tap(922,370);
            yield return Tap(1120,275);
            yield return Shot("ReplaceSession");
            yield return Tap(625,568);
            bool canceled=page==Page.Files && M.Month==6;
            yield return Tap(1120,275);
            yield return Tap(946,568);
            bool may=page==Page.Danger && M.Month==5 && chapter.Crisis==1 && !M.Reclaimed;
            yield return Shot("LoadedAuto");
            Debug.Log($"[Fief:readback] june={june} canceled={canceled} autoMay={may} backup={useBackup[1]}");
            Application.Quit(aides && june && canceled && may ? 0 : 4);
        }
        IEnumerator ManualSave()
        {
            yield return Tap(1536,39);
            yield return Tap(680,370);
            yield return Tap(1120,392);
            if (page==Page.Files && confirmSlot==1)
            {
                yield return Shot("Overwrite");
                yield return Tap(940,568);
            }
        }
        IEnumerator TapPlace(int id)
        {
            Vector2 pos=NamesVisible?NamePosition(id):Anchor(id);
            yield return Tap(pos.x,pos.y);
        }

        bool CheckMapGeometry()
        {
            // Exercise the same cursor zoom and edge constraints as the wheel/drag path.
            Vector2 castle=Anchor(0);
            ZoomAt(castle,MaxZoom);
            bool stable=Vector2.Distance(castle,Anchor(0))<.01f;
            MoveMap(new Vector2(-10000,10000));
            Vector2 limit=mapArea.size*((MaxZoom-1)*.5f);
            bool clamped=pan.x==-limit.x && pan.y==limit.y;
            ZoomAt(mapArea.center,.1f);
            return stable && clamped && pan==Vector2.zero && !NamesVisible && zoom==1;
        }

        bool rainRead, snowRead;
        IEnumerator ReviewPrelude(Dispatch expected)
        {
            string before=JsonUtility.ToJson(chapter.Capture());
            yield return Tap(156,154);
            bool opened=page==Page.Prelude && CurrentPrelude==expected;
            yield return Shot(expected==rain?"RainPrelude":"SnowPrelude");
            yield return Tap(797,649);
            bool ok=opened && page==Page.None && before==JsonUtility.ToJson(chapter.Capture());
            if(expected==rain) rainRead=ok; else snowRead=ok;
            Debug.Log($"[Fief:prelude] month={M.Month} title={expected.Title} readOnly={ok}");
        }
        bool aidesOK;
        // 继续使用首年结余和刚升好的交易所，不注入人、钱或科技点。
        IEnumerator ReviewAides()
        {
            for(int i=0;i<3;i++) yield return Tap(1175,832);
            bool ok=M.SiteWorkers(-1,0)==3 && M.HousingUsed==14 && M.Food==13 && M.Gold==18;
            yield return TapPlace(3);
            yield return Shot("AideBuild");
            yield return Tap(SiteRect().x+169,SiteRect().y+408);
            yield return Tap(SiteRect().x+104,SiteRect().y+408);
            ok &= M.AideLevel(3)==2 && M.Gold==2 && M.Aides(3)==0;
            yield return DragCard(Card(0).center,NamePosition(3),true,"AideDrag");
            ok &= M.Aides(3)==2 && M.MainWorkers(3)==1 && M.TradeIncome==14 && M.Idle==1;
            yield return Point(EventType.MouseDown,NamePosition(3));
            ok &= page==Page.Site && selected==3;
            ok &= SiteOutput(3)==14 && SiteOutput(3,true)>14;
            yield return Shot("AideMarket");
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            yield return Tap(1444,846);
            if(page==Page.World && chapter.WorldSign) yield return Tap(1085,580);
            ok &= M.Food==19 && M.Gold==14 && M.Science==9 && M.Troops==29;
            yield return Tap(759,40);
            yield return Tap(690,727);
            ok &= page==Page.Site && selected==1;
            yield return Tap(SiteRect().x+169,SiteRect().y+408);
            yield return Tap(SiteRect().x+256,SiteRect().y+408);
            ok &= M.Aides(1)==1 && M.ScienceDelta==4 && M.Idle==0;
            yield return Shot("AideStudy");
            yield return Tap(SiteRect().x+111,SiteRect().y+184);
            yield return Point(EventType.MouseDown,Card(2).center);
            ok &= M.Aides(1)==1 && M.ScienceDelta==0 && M.Idle==1;
            yield return Tap(762,42);
            yield return Tap(557,420);
            ok &= studyId==Tech.Escort && M.ScienceDelta==0 && M.Aides(1)==1;
            yield return Tap(837,420);
            ok &= studyId==Tech.Stone && M.ResearchMonths(studyId,M.ScienceDelta)==null;
            yield return Shot("Stopped");
            yield return Tap(1244,602);
            ok &= studyPlan && studyGoal==Tech.Stone && M.Science==9;
            yield return Shot("PlanStopped");
            yield return Tap(690,727);
            yield return Shot("AideWaiting");
            ok &= CheckGroveVisuals("aide-waiting");
            yield return DragCard(Card(2).center,NamePosition(1));
            yield return Tap(1280,42);
            ok &= page==Page.Site && selected==2;
            yield return Tap(SiteRect().x+169,SiteRect().y+408);
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            yield return Point(EventType.MouseDown,NamePosition(3));
            yield return Tap(SiteRect().x+357,SiteRect().y+408);
            holdPointer=true;
            location=NamePosition(2);
            yield return Shot("AideSwitch");
            Debug.Log($"[Fief:aide] preview={OutputPreview(3,-1)} / {OutputPreview(2,1)}");
            ok &= origin==3 && heldRank==0 && WorkAt(true)==2 && M.TradeIncome==14 && M.Training==2;
            holdPointer=false;
            yield return Point(EventType.MouseDown,NamePosition(2));
            ok &= M.Aides(3)==1 && M.Aides(2)==1 && M.TradeIncome==11 && M.ScienceDelta==4 &&
                M.Training==3 && M.Recruits==4 && M.Gold==2 && M.Idle==0;
            yield return Point(EventType.MouseDown,NamePosition(2));
            yield return Shot("AideCamp");
            ok &= CheckGroveVisuals("aide-reassigned");
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            yield return Tap(578,39);
            yield return Shot("AideLedger");
            yield return Tap(1156,159);
            yield return Tap(1444,846);
            if(page==Page.World && (chapter.WorldSign || chapter.WorldFirstIntel)) yield return Tap(1085,580);
            ok &= M.Food==24 && M.Gold==11 && M.Science==13 && M.Troops==33;
            saves.Write(3,chapter,manorName);
            aidesOK=ok && JsonUtility.ToJson(chapter.Capture())==JsonUtility.ToJson(saves.Read(3).Chapter.Capture());
            Debug.Log($"[Fief:aide] pass={aidesOK} wings={M.AideLevel(1)}/{M.AideLevel(2)}/{M.AideLevel(3)} workers={M.Aides(1)}/{M.Aides(2)}/{M.Aides(3)} food={M.Food} gold={M.Gold} science={M.Science} troops={M.Troops}");
        }

        IEnumerator Review()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            yield return Shot("01-title");
            yield return Tap(245,581);
            yield return Tap(630,520);
            yield return Tap(1460,832);
            yield return Shot("02-guide");
            yield return Tap(797,616);
            yield return Shot("03-manor");
            bool guide=lesson==SpringStep.Zoom && M.Training==0 && M.Wounded==0;
            yield return Tap(285,140);
            guide &= lesson==SpringStep.Off && M.Idle==4;
            yield return Tap(140,150);
            guide &= page==Page.Guide;
            yield return Tap(1064,616);
            guide &= lesson==SpringStep.Off && page==Page.None && M.Idle==4;
            Debug.Log($"[Fief:spring] skip={guide}");
            yield return TapPlace(5);
            bool housing=page==Page.Site && selected==5;
            holdPointer=true;
            location=new Vector2(5,86);
            yield return Shot("House");
            location=new Vector2(SiteRect().x+215,SiteRect().y+289);
            yield return Shot("HouseHover");
            yield return Tap(SiteRect().x+331,SiteRect().y+289);
            housing &= page==Page.Study && studyId==Tech.Timber && studySite==5;
            yield return Tap(1450,148);
            housing &= page==Page.Site && M.Gold==12 && M.Level(5)==1;
            holdPointer=false;
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            ResetMap();
            // A 2D fallback is not a passing 3D integration.
            bool imported=CheckGroveVisuals("opening") && CheckGroveAssets();
            bool map=CheckMapGeometry() && imported && housing;
            Debug.Log($"[Fief:scenery] complete={imported} grove={InGrove} geometry={map} plot20={Anchor(20)}");
            ZoomAt(mapArea.center,MaxZoom);
            yield return Shot("TripoClose");
            ResetMap();
            yield return ManualSave();
            yield return TapPlace(Manor.EastBank);
            yield return Tap(1020,640);
            bool empty=page==Page.Battle && M.Troops==0 && !M.Reclaimed;
            yield return Shot("Empty");
            yield return Tap(830,561);
            yield return Tap(550,641);
            bool idle=M.Idle==4 && M.Troops==0 && M.Population==4 && M.Food==12;
            yield return DragCard(Card(2).center,Anchor(4));
            yield return DragCard(Card(0).center,Anchor(1));
            bool cards=guide && M.Idle==4 && !Holding;
            yield return DragCard(Card(0).center,Anchor(4),false,"StaffDrag");
            cards &= M.SiteWorkers(4,0)==1 && M.Food==12;
            yield return DragCard(Anchor(4),Anchor(3));
            cards &= M.SiteWorkers(4,0)==1 && M.Workers(1)==0;
            yield return Tap(1175,832);
            cards &= M.Food==0 && M.SerfPrice==15 && M.Population==5 && M.SiteWorkers(-1,0)==1;
            ZoomAt(mapArea.center,zoom+.5f);
            map &= zoom==1.5f && !NamesVisible;
            yield return Shot("HalfZoom");
            ZoomAt(mapArea.center,zoom+.5f);
            map &= zoom==2 && NamesVisible;
            yield return Shot("BuildingNames");
            ZoomAt(mapArea.center,zoom-.5f);
            map &= !NamesVisible;
            ZoomAt(mapArea.center,zoom+.5f);
            yield return TapPlace(9);
            yield return Shot("04-build");
            yield return Tap(SiteRect().x+217,SiteRect().y+381);
            cards &= M.SiteWorkers(4)==1 && M.SiteWorkers(9)==0;
            yield return DragCard(NamePosition(4),NamePosition(9));
            cards &= M.SiteWorkers(4)==0 && M.SiteWorkers(9)==1;
            yield return DragCard(NamePosition(9),Card(0).center);
            cards &= M.Idle==5;
            yield return DragCard(Card(0).center,NamePosition(9));
            yield return DragCard(Card(0).center,NamePosition(4));
            yield return DragCard(Card(1).center,NamePosition(3));
            yield return DragCard(Card(2).center,NamePosition(1));
            cards &= SiteOutput(4)==10 && SiteOutput(4,true)==10 && SiteOutput(9)==11 && SiteOutput(2)==0;
            yield return Shot("SpringStaff");
            map &= CheckGroveVisuals("spring-staff");
            yield return Tap(898,45);
            yield return Shot("05-people");
            bool plan=M.Gold==6 && M.Level(9)==1 && M.Workers(0)==2 && M.Idle==1 && M.Harvest==21 && M.Workers(1)==1 && M.ScienceDelta==3;
            yield return Tap(1100,665);
            yield return TapPlace(0);
            yield return Shot("06-ledger");
            yield return Tap(1038,724);
            bool first=chapter.Turn==1 && M.Food==12 && M.Gold==12 && M.Population==5;
            bool warning=page==Page.Camp && M.Troops==1;
            yield return Shot("April");
            yield return Tap(1020,640);
            bool drill=drillStep==0 && !chapter.BattleGuideSeen;
            yield return Shot("DrillAttack");
            yield return Tap(800,490);
            drill &= drillRetry && drillStep==0;
            yield return Tap(360,490);
            yield return Shot("DrillGuard");
            yield return Tap(800,490);
            yield return Shot("DrillTrick");
            yield return Tap(1160,490);
            drill &= chapter.BattleGuideSeen && drillStep==-1 && !openingOrder.HasValue &&
                chapter.Fight.Result==Outcome.Preparing && chapter.Fight.Tick==0;
            yield return Tap(650,720);
            drill &= drillStep==0;
            yield return Tap(1160,720);
            drill &= drillStep==-1;
            // A lone soldier must take cover to survive the pursuit unhurt.
            yield return Tap(800,490);
            yield return Tap(1160,720);
            holdPointer=true;
            yield return Tap(1350,737);
            yield return new WaitForSecondsRealtime(1.14f);
            holdPointer=false;
            bool withdrew=chapter.Fight.Result==Outcome.Withdrawn && chapter.Fight.Tick==2 && M.Month==4 &&
                chapter.Fight.History[0].Event==BattleEvent.OurCollapse && M.Troops==1;
            yield return Shot("Retreat");
            yield return Tap(1100,765);
            drill &= drillStep==-1;
            Debug.Log($"[Fief:drill] pass={drill}");
            yield return Tap(360,490);
            yield return Tap(1150,720);
            yield return new WaitForSecondsRealtime(.62f);
            yield return Shot("OurCollapse");
            yield return new WaitForSecondsRealtime(3.65f);
            bool lost=page==Page.Battle && chapter.Fight.Result==Outcome.Defeat && !M.Reclaimed && chapter.Threat
                && chapter.Fight.Killed==1 && M.Roster==0 && M.Upkeep==0 && chapter.Fight.History[0].Suppressed;
            yield return Shot("Defeat");
            yield return Tap(1100,765);
            lost &= page==Page.None && M.Month==4;
            yield return DragCard(Card(1).center,NamePosition(2),false,"StaffCamp");
            cards &= M.SiteWorkers(2,1)==1 && M.Idle==0 && M.Training==2 && M.Wounded==0;
            yield return Tap(898,45);
            cards &= page==Page.People && M.Idle==0 && M.Tents==0;
            yield return Shot("AllWorking");
            yield return Tap(1100,665);
            yield return TapPlace(1);
            cards &= page==Page.Site && selected==1;
            yield return Shot("Observatory");
            yield return Tap(SiteRect().x+215,SiteRect().y+481);
            cards &= page==Page.Study && studySite==1;
            yield return Shot("07-research");
            yield return Tap(1450,148);
            yield return Tap(1258,47);
            cards &= page==Page.Site && selected==2;
            yield return Shot("08-army");
            yield return Tap(SiteRect().x+215,SiteRect().y+481);
            cards &= page==Page.Army;
            yield return Tap(970,433);
            cards &= page==Page.Site && selected==2;
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            yield return ReviewPrelude(rain);
            yield return Tap(422,34);
            bool ledger=page==Page.Ledger && FoodNet==1 && GoldNet==6 && chapter.RaidLoss==10 && GrainDetails().Contains("贼寇劫走 10 粮");
            yield return Shot("AprilLedger");
            yield return Tap(1156,159);
            yield return Tap(1444,846);
            ledger &= M.Month==5 && M.Food==13;
            yield return Shot("09-river");
            yield return Tap(626,603);
            yield return Tap(1444,846);
            ResetMap();
            yield return Shot("East");
            map &= zoom==1 && !NamesVisible;
            yield return TapPlace(Manor.EastBank);
            ledger &= M.Month==6 && M.Food==14 && chapter.RaidLoss==10;
            Debug.Log($"[Fief:raid] ledgerAndSettlement={ledger} JuneStock={M.Food} raid={chapter.RaidLoss}");
            yield return Shot("June");
            yield return Tap(1020,640);
            yield return Tap(360,490);
            yield return Shot("Orders");
            yield return Tap(1150,720);
            double started=chapter.Fight.NextTime-Skirmish.Step;
            yield return Shot("EventClash");
            while(BattleTime-started<1.7) yield return null;
            yield return Shot("VolleyReady");
            while(BattleTime-started<2.25) yield return null;
            location=new Vector2(970,740);
            holdPointer=true;
            yield return Shot("StandoffRaid");
            holdPointer=false;
            while(BattleTime-started<3.05) yield return null;
            yield return Tap(610,740);
            yield return Shot("Clash");
            while(BattleTime-started<3.73) yield return null;
            yield return Shot("EventVolley");
            while(BattleTime-started<4.2) yield return null;
            yield return Tap(970,740);
            yield return Shot("Opening");
            while(BattleTime-started<4.72) yield return null;
            yield return Shot("TrickResult");
            while(BattleTime-started<5.08) yield return null;
            yield return Tap(250,740);
            while(BattleTime-started<6.2) yield return null;
            var intent=chapter.Fight.Intent;
            yield return Shot("EventPursuit");
            while(BattleTime-started<8.05) yield return null;
            yield return Tap(970,740);
            while(BattleTime-started<8.65) yield return null;
            yield return Shot("Counter");
            while(BattleTime-started<10.05) yield return null;
            yield return Tap(250,740);
            // Leave attack selected to sample the unblocked aftermath.
            while(BattleTime-started<12.25 && !chapter.Fight.Finished) yield return null;
            yield return Shot("Unblocked");
            double deadline=BattleTime+16;
            while(!chapter.Fight.Finished && BattleTime<deadline) yield return null;
            yield return Shot("Victory");
            yield return Tap(500,765);
            yield return Tap(1210,492);
            yield return Shot("History");
            var f=chapter.Fight;
            bool tactics=detailOpen && detailPage==1 && f.Tick>24 && f.History[7].Used==Order.Guard && f.TrickRolls==6
                && intent==BattleEvent.Bulwark && f.History[16].Event==intent && f.History[16].Used==Order.Trick
                && f.History[8].Cause==BattleCause.Blocked && f.History[24].Cause==BattleCause.Hit;
            if(tactics)
            {
                Debug.Log($"[Fief:response] {f.History[8].Event} -> {f.History[12].Event} ({f.History[12].Cause}); intent={intent} -> {f.History[16].Event} vs {f.History[16].Used}; second volley -> {f.History[24].Event}");
                yield return Tap(1210,492);
                yield return Shot("ResponseHistory");
                yield return Tap(1210,492);
                yield return Shot("CounterHistory");
            }
            Debug.Log($"[Fief:tactics] {f.Result} tick={f.Tick} troops={f.Army} lost={f.Losses} enemyLost={f.EnemyLosses} survivors={M.Troops} trickRolls={f.TrickRolls}");
            yield return Tap(500,765);
            yield return Tap(1100,765);
            yield return Shot("Reclaimed");
            bool won=M.Month==6 && f.Army==6 && M.Troops==2 && f.Wounded==3 && M.Wounded==3 &&
                f.Killed==1 && f.EnemyLosses==f.Enemy && M.Roster==5 && M.Reclaimed && page==Page.Site && selected==Manor.EastBank;
            yield return Tap(SiteRect().x+217,SiteRect().y+381);
            won &= M.Level(Manor.EastBank)==1 && M.Food==20 && chapter.RaidLoss==0 && FoodNet==11;
            map &= NamesVisible && Vector2.Distance(Anchor(Manor.EastBank),mapArea.center)<100;
            ResetMap();
            yield return Shot("EastOwned");
            map &= CheckGroveVisuals("east-built");
            yield return TapPlace(Manor.EastBank);
            map &= page==Page.Site && selected==Manor.EastBank && NamesVisible;
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            Debug.Log($"[Fief:map] singleMap={map} labelsAt={LabelZoom} zoom={zoom}");
            yield return ManualSave();
            bool saved=page==Page.None && saves.Read(1,true).Chapter.M.Month==3 &&
                JsonUtility.ToJson(chapter.Capture())==JsonUtility.ToJson(saves.Read(1).Chapter.Capture());
            Debug.Log($"[Fief:save] manualJune={saved} path={saves.PathFor(1)}");
            yield return Tap(1444,846);
            won &= M.Month==7 && M.Troops==8 && M.Wounded==0;
            yield return Shot("JulyReturn");
            for(int i=0;i<15 && chapter.Turn<10;i++)
            {
                if(chapter.Turn==7 && page==Page.None && !snowRead) yield return ReviewPrelude(snow);
                if(page==Page.Decision)yield return Tap(642,628);
                else if(page==Page.Confirm)yield return Tap(959,604);
                else if(page==Page.Danger)yield return Tap(626,603);
                else yield return Tap(1444,846);
            }
            yield return Shot("10-report");
            bool report=page==Page.Report && chapter.Turn==10;
            yield return Tap(972,719);
            report &= page==Page.World && chapter.WorldOffer;
            yield return Tap(800,580);
            bool free=page==Page.None && M.Year==2 && !chapter.WorldOffer;
            // 在首年真实结余内走商业跨树路线。从建筑定位，不直接改研究状态。
            yield return TapPlace(3);
            yield return Tap(SiteRect().x+100,SiteRect().y+289);
            free &= page==Page.Site && M.Level(3)==1 && M.Science==30;
            yield return Tap(SiteRect().x+331,SiteRect().y+289);
            bool tree=page==Page.Study && studyId==Tech.Market && M.Science==30;
            yield return Tap(1244,602);
            yield return Tap(1330,725);
            yield return Tap(SiteRect().x+215,SiteRect().y+289);
            tree &= M.Researched(Tech.Market) && M.Level(3)==2 && M.SiteWorkers(3)==1;
            yield return Tap(SiteRect().x+331,SiteRect().y+289);
            yield return Tap(1244,602);
            tree &= page==Page.Study && studyPlan && studyId==Tech.Escort && !M.Researched(Tech.Escort) && M.Science==24;
            yield return Tap(867,231);
            tree &= !studyPlan && M.Science==24;
            yield return Shot("CrossTree");
            yield return Tap(1345,458);
            tree &= studyId==Tech.Scouts;
            yield return Tap(1244,602);
            yield return Shot("Military");
            yield return Tap(1244,550);
            tree &= studyId==Tech.Escort && M.Science==18 && M.CanResearch(Tech.Escort);
            yield return Shot("Escort");
            yield return Tap(1244,602);
            yield return Tap(1244,602);
            tree &= page==Page.Site && selected==3 && M.Level(3)==2 && M.Science==6;
            yield return Tap(SiteRect().x+215,SiteRect().y+289);
            tree &= M.Level(3)==3 && M.SiteWorkers(3)==1 && M.TradeIncome==8 && M.Gold==18;
            yield return Shot("MarketIII");
            tree &= CheckGroveVisuals("market-III");
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            free &= tree;
            Debug.Log($"[Fief:tech] pass={tree} market={M.Level(3)} science={M.Science} gold={M.Gold} trade={M.TradeIncome}");
            yield return ReviewAides();
            free &= aidesOK;
            // 在存好 3 号测试档后，核对共用科技的两个施工入口。查看不扣金币。
            yield return Tap(762,42);
            yield return Tap(850,277);
            yield return Tap(1244,602);
            yield return Shot("PlanTimber");
            free &= M.Researched(Tech.Timber) && M.Science==7 && M.Gold==11;
            yield return Tap(1340,610);
            free &= page==Page.Site && selected==5 && M.Gold==11 && M.Level(5)==1;
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            yield return Tap(762,42);
            yield return Tap(850,277);
            yield return Tap(1135,610);
            free &= page==Page.Site && selected==1 && M.Gold==11 && M.Level(1)==1;
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            yield return Tap(1536,39);
            yield return Tap(915,435);
            yield return Tap(903,539);
            bool reset=page==Page.Guide && chapter.Turn==0 && !M.Reclaimed && M.Troops==0 && M.Idle==4 && M.Food==12 && M.Gold==12;
            yield return Tap(800,621);
            yield return DragCard(Card(0).center,Anchor(4));
            reset &= lesson==SpringStep.Off;
            yield return DragCard(Card(2).center,Anchor(1));
            yield return Tap(1444,846);
            yield return Tap(550,641);
            yield return Tap(1444,846);
            yield return Tap(808,671);
            ZoomAt(mapArea.center,zoom+.5f);
            ZoomAt(mapArea.center,zoom+.5f);
            yield return Tap(764,43);
            yield return Shot("Economy");
            yield return Tap(1244,542);
            bool basicPlan=studyPlan && studyId==Tech.Fields && M.Science==6 && M.Gold==13;
            yield return Shot("PlanBasic");
            yield return Tap(866,231);
            // 查阅、切树、关闭与重开都不可消费科技点，且同一局的未学目标能找回。
            yield return Tap(262,554);
            yield return Tap(1244,602);
            yield return Shot("PlanGranary");
            yield return Tap(867,231);
            yield return Tap(563,554);
            yield return Tap(1244,602);
            yield return Shot("PlanWeights");
            yield return Tap(867,231);
            yield return Tap(556,422);
            yield return Shot("Trade");
            yield return Tap(1244,602);
            yield return Shot("PlanTrade");
            bool planOK=basicPlan && studyPlan && studyId==Tech.Escort && M.PathCost(studyId)==24 && M.UpgradeBudget(3,studyId)==22;
            yield return Tap(1450,148);
            yield return Tap(764,43);
            planOK &= !studyPlan && studyId==Tech.Escort && M.Science==6 && M.Gold==13;
            yield return Tap(710,150);
            yield return Tap(578,592);
            bool militaryPath=planOK && studyId==Tech.Survey && M.PathCost(studyId)==54;
            yield return Shot("Survey");
            yield return Tap(1244,602);
            militaryPath &= studyPlan && studyId==Tech.Survey && M.Science==6;
            yield return Shot("PlanSurvey");
            yield return Tap(256,490);
            militaryPath &= studyId==Tech.Fields && studyGoal==Tech.Survey && M.Science==6;
            yield return Shot("PlanStep");
            yield return Tap(1244,550);
            militaryPath &= studyId==Tech.Survey && studyPlan;
            yield return Tap(867,231);
            militaryPath &= !studyPlan && studyId==Tech.Survey && M.Science==6;
            yield return Tap(286,453);
            yield return Tap(1348,459);
            militaryPath &= studyGoal==Tech.Supply && studyId==Tech.Fields && M.Science==6;
            yield return Tap(1244,602);
            yield return Tap(1244,551);
            militaryPath &= studyId==Tech.Supply && M.PathCost(studyId)==18 && M.Science==0;
            yield return Shot("Supply");
            yield return Tap(262,554);
            yield return Tap(1244,602);
            yield return Shot("PlanMuster");
            yield return Tap(1450,148);
            yield return TapPlace(4);
            yield return Tap(SiteRect().x+217,SiteRect().y+288);
            bool upgraded=militaryPath && M.Level(4)==2 && M.Researched(0) && M.Science==0 && M.Population==4 && M.SiteWorkers(4,0)==1 && M.SiteWorkers(4)==1;
            upgraded &= SiteOutput(4)==11 && SiteOutput(4,true)==22;
            yield return Shot("Upgraded");
            upgraded &= CheckGroveVisuals("field-II");
            yield return Tap(SiteRect().xMax-40,SiteRect().y+43);
            ResetMap();
            yield return Shot("PartialField");
            ZoomAt(mapArea.center,2);
            yield return Point(EventType.MouseDown,NamePosition(4),false,1);
            cards &= M.SiteWorkers(4)==0;
            yield return DragCard(Card(1).center,NamePosition(4),true,"ShiftDrag");
            bool batch=M.SiteWorkers(4,1)==2 && M.SiteWorkers(-1,1)==0;
            cards &= batch;
            yield return Shot("ShiftFilled");
            yield return Point(EventType.MouseDown,NamePosition(4),false,1);
            yield return Point(EventType.MouseDown,Card(0).center);
            yield return Point(EventType.MouseUp,Card(0).center);
            yield return Point(EventType.MouseDown,NamePosition(4));
            cards &= M.SiteWorkers(4,0)==1 && M.SiteWorkers(4,1)==1;
            yield return Point(EventType.MouseDown,NamePosition(4));
            cards &= page==Page.Site;
            yield return Shot("MixedStaff");
            yield return Tap(SiteRect().x+112,SiteRect().y+184);
            yield return Point(EventType.MouseDown,Card(0).center);
            cards &= M.SiteWorkers(4,0)==0 && M.SiteWorkers(4,1)==1;
            yield return DragCard(Card(1).center,new Vector2(1441,841));
            cards &= M.Month==5 && M.Idle==2 && !Holding;
            Debug.Log($"[Fief:cards] pass={cards} upgraded={upgraded} shiftFilled={batch} mixedWithdrawal={M.SiteWorkers(4,0)==0 && M.SiteWorkers(4,1)==1}");
            bool pass=drill && cards && rainRead && snowRead && ledger && map && saved && empty && tactics && withdrew && lost && idle && warning && won && plan && first && report && free && reset && upgraded;
            Debug.Log($"[Fief:review] pass={pass} rain={rainRead} snow={snowRead} ledger={ledger} empty={empty} retreat={withdrew} defeat={lost} tactics={tactics} idle={idle} warning={warning} won={won} built={plan} first={first} report={report} free={free} restart={reset} upgrade={upgraded}");
            Application.Quit(pass?0:3);
        }
    }
}
