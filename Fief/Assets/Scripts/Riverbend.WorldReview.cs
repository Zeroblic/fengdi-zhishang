using System;
using System.Collections;
using System.IO;
using UnityEngine;
using K = Fief.WorldKind;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // QA only: funds and starting roster are injected; never replace the player's saves.
        // The two seeds naturally draw three wars / three disasters when offers are declined.
        IEnumerator WorldReview(bool readback)
        {
            yield return new WaitForSecondsRealtime(1);
            bool pass=true;
            int assertions=0;
            var fordSlots=new SaveStore(Path.Combine(evidence,"FordSaves"));
            void Check(bool ok,string label)
            {
                assertions++;
                pass &= ok;
                Debug.Log($"[Fief:world-step] {label} pass={ok} page={page} T={chapter.Turn} kind={chapter.World} stage={chapter.WorldStage} progress={chapter.WorldProgress} ford={M.FordWorkers} idle={M.Idle} food={M.Food} gold={M.Gold}");
            }
            IEnumerator Snapshot(string name)
            {
                holdPointer=true;
                location=new Vector2(6,92);
                noteTime=seasonTime=savedAt=-10;
                yield return Shot(name);
            }
            void LoadSlot(int slot)
            {
                OpenFiles(false);
                CommitSlot(slot);
                Check(!cover && page!=Page.Files,"load-"+slot);
            }
            void Next()
            {
                if (chapter.Defending || chapter.WorldWon || chapter.WorldLost)
                {
                    Check(false,"blocked-month");
                    return;
                }
                int before=chapter.Turn;
                if(chapter.WorldOffer) chapter.ChooseWorld(false);
                if(chapter.EventId==2) chapter.Choose(2);
                if(chapter.Crisis!=0) chapter.Pay(0);
                Settle();
                if(chapter.Turn!=before+1 || !string.IsNullOrEmpty(saveWarning))
                    Check(false,"settlement-or-checkpoint");
            }
            void Setup(int seed)
            {
                StartGame();
                var state=new Chapter(seed).Capture();
                state.Manor.Troops=540;
                state.BattleGuideSeen=true;
                state.TechNotices=11; // 此局从首封委托开始，首年通知已读。
                chapter=Chapter.Restore(state);
                M.Reward(2000,8000,500);
                bool ready=M.Move(-1,0,4) && M.Move(-1,1,3);
                foreach(int id in new[]{Tech.Fields,Tech.Camp,Tech.Supply,Tech.Shields,Tech.Assault,
                    Tech.Scouts,Tech.Guides,Tech.Screen,Tech.Survey}) ready &= M.Research(id);
                ready &= M.Build(2) && M.Build(2);
                for(int t=0;t<10;t++) Next();
                Check(ready && page==Page.World && chapter.WorldOffer && M.Idle==2,"teaching-before-world");
                Check(page==Page.World && chapter.WorldStage==1,"first-offer");
            }
            IEnumerator Reach(K kind,bool disaster=false)
            {
                for(int step=0;step<21 && pass;step++)
                {
                    if (chapter.World==kind && (disaster?chapter.WorldDisaster:chapter.WorldFirstIntel)) break;
                    if(page==Page.World && chapter.WorldOffer) yield return Snapshot("Commission"+chapter.WorldStage);
                    if(page==Page.World && chapter.WorldSign) yield return Snapshot("Sign"+chapter.World);
                    if(page==Page.World && chapter.WorldFirstIntel) yield return Snapshot("Intel"+chapter.World);
                    Next();
                }
                Check(page==Page.World && chapter.World==kind &&
                    (disaster?chapter.WorldDisaster:chapter.WorldFirstIntel),"arrive-"+kind);
            }
            IEnumerator Clash(string name,int enemy,bool win=true,bool intercept=false,double plainVolley=0)
            {
                if (!pass) yield break;
                yield return Tap(515,580);
                var f=chapter.Fight;
                Check(page==Page.Battle && f!=null && f.Result==Outcome.Preparing && f.Enemy==enemy &&
                    (intercept?chapter.InterceptFight:chapter.DefenseFight),"orders-"+name);
                if (!pass) yield break;
                yield return Tap(415,490);
                if(name=="Siege" || intercept || name=="Riders") yield return Snapshot(name+"Orders");
                yield return Tap(1180,725);
                if(name=="Siege") yield return Snapshot("SiegeCombat");
                // Use the model clock to resolve the remaining beats rather than waiting minutes.
                chapter.AdvanceBattle(BattleTime+10000);
                Check(f.Finished && f.Won==win && M.LandCount==0,"battle-"+name);
                if (!pass) yield break;
                if(name=="Riders")
                {
                    double loss=f.History[6].Ours-f.History[7].Ours;
                    Check(f.Stakes && f.History[7].Volley && plainVolley>0 && Math.Abs(loss-.7*plainVolley)<1e-7,
                        $"S6-first-volley-{plainVolley:F4}-to-{loss:F4}");
                }
                if(name=="Siege" || intercept || !win) yield return Snapshot(name+"Report");
                yield return Tap(1100,765);
                Check(page!=Page.Battle,"exit-report-"+name);
            }

            IEnumerator FordPractice()
            {
                // No free serfs in the drill. Use the transfer panel, then return and reassign via actual drags.
                Check(M.FordOpen && M.FordWorkers==0 && M.Idle==0,"drill-full-employment");
                yield return Tap(515,580);
                Check(page==Page.Ford,"letter-opens-ford");
                if(!pass) yield break;
                yield return Snapshot("FordEmpty");
                yield return Tap(1045,508);
                yield return Snapshot("FordTransfers");
                yield return Tap(1100,361);
                Check(page==Page.Ford && M.FordWorkers==1 && M.Aides(1)==0 && M.Idle==0,"transfer-scribe");
                yield return Snapshot("FordOne");
                yield return Tap(1220,508);
                Check(page==Page.Ford && M.FordWorkers==0 && M.SiteWorkers(-1,0)==1,"recall-at-site");
                if(!pass) yield break;
                yield return DragCard(Card(0).center,FordAnchor());
                Check(M.FordWorkers==1 && M.Idle==0,"drag-from-open-panel");
                yield return Point(EventType.MouseDown,FordAnchor(),false,1);
                Check(M.FordWorkers==0 && M.SiteWorkers(-1,0)==1,"right-click-recall");
                OpenFord();
                yield return Tap(1170,605);
                Check(page==Page.None && mapArea.Contains(FordAnchor()),"ford-location");
                if(!pass) yield break;
                yield return DragCard(Card(0).center,FordAnchor(),false,"FordDrag");
                Check(M.FordWorkers==1 && M.Idle==0,"drag-to-ford");
                yield return Snapshot("FordMap");
                yield return DragCard(FordAnchor(),Card(0).center);
                Check(M.FordWorkers==0 && M.SiteWorkers(-1,0)==1,"drag-back-to-hand");
                if(!pass) yield break;
                foreach(float scale in new[]{1f,1.5f,2f,3.5f,4f,MaxZoom})
                {
                    ResetMap();
                    ZoomAt(mapArea.center,scale);
                    MoveMap(-FordOffset*zoom);
                    yield return null;
                    var pin=FordAnchor();
                    yield return DragCard(Card(0).center,pin);
                    Check(M.FordWorkers==1 && M.Idle==0 && !Holding,"ford-zoom-drop-"+scale);
                    if(scale==1f || scale==MaxZoom) yield return Snapshot(scale==1f?"FordWide":"FordDetail");
                    yield return Point(EventType.MouseDown,pin,false,1);
                    Check(M.FordWorkers==0 && M.SiteWorkers(-1,0)==1 && !Holding,"ford-zoom-recall-"+scale);
                    if(!pass) yield break;
                }
                ResetMap();
                OpenFord();
                yield return Tap(1045,508);
                Check(M.FordWorkers==1 && M.Idle==0,"hire-idle-at-site");
                yield return Tap(1045,508);
                yield return Tap(1100,361);
                Check(M.FordWorkers==2 && M.Aides(2)==0 && M.Idle==0,"transfer-camp-assistant");
                if(!pass) yield break;
                yield return Snapshot("FordFull");
                yield return Tap(1170,605);
                Next();
                Check(M.FordWorkers==2 && chapter.WorldProgress==1 && M.FordOpen,"practice-crew-stays");
                Next();
                Check(chapter.Defending && chapter.WorldEnemy==44 && !M.FordOpen && M.FordWorkers==0 &&
                    M.SiteWorkers(-1,0)==2 && M.Capacity(Manor.Ford)==0 && M.Level(Manor.Ford)==0 &&
                    page==Page.World,"practice-return-to-idle");
                yield return Tap(800,580);
                yield return DismissTechGifts();
                Check(M.HasEventTech(6) && chapter.Defending,"practice-S6");
                yield return Snapshot("FordPracticeStakes");
            }

            IEnumerator StaffFord()
            {
                yield return Tap(515,580);
                Check(page==Page.Ford,"campaign-ford");
                if(!pass) yield break;
                yield return Tap(1170,605);
                yield return Tap(1175,832);
                yield return Tap(1175,832);
                Check(M.SiteWorkers(-1,0)==2 && M.Idle==4 && page==Page.None,"purchase-two-serfs");
                if(!pass) yield break;
                var idle=Chapter.Restore(chapter.Capture());
                idle.EndMonth(); idle.EndMonth();
                Check(idle.Defending && idle.WorldProgress==0 && idle.WorldEnemy==54,"idle-serfs-do-not-build");
                foreach(int rank in new[]{1,2})
                {
                    yield return DragCard(Card(rank).center,FordAnchor());
                    Check(M.FordWorkers==0 && M.SiteWorkers(-1,rank)==1 && M.Idle==4 &&
                        M.Message==M.MoveReason(-1,rank,Manor.Ford) && M.Message.Contains("农奴"),"reject-class-"+rank);
                }
                yield return DragCard(Card(0).center,FordAnchor(),true,"FordShift");
                Check(M.FordWorkers==2 && M.SiteWorkers(-1,0)==0 && M.Idle==2,"shift-two-actual-serfs");
            }

            if(!readback)
            {
                var old=chapter;
                string Contents(string file) => File.Exists(file)?Convert.ToBase64String(File.ReadAllBytes(file)):null;
                string path=saves.PathFor(0), before=Contents(path), backup=Contents(path+".bak");
                yield return Tap(525,733);
                yield return Snapshot("PracticeMenu");
                for(int i=0;i<6 && pass;i++)
                {
                    var kind=(K)(i+1);
                    yield return Tap(i%2==0?575:1030,300+147*(i/2));
                    Check(page==Page.World && worldPractice && chapter!=old && chapter.World==kind &&
                        chapter.WorldFirstIntel,"practice-"+kind);
                    if(!pass) break;
                    yield return Snapshot("Practice"+kind);
                    if(kind==K.Riders) yield return FordPractice();
                    Checkpoint();
                    Check(Contents(path)==before && Contents(path+".bak")==backup &&
                        savedAt==-10 && string.IsNullOrEmpty(saveWarning),"no-practice-save-"+kind);
                    LeaveWorldPractice();
                    Check(cover && chapter==old && page==Page.WorldMenu,"leave-"+kind);
                }
                if(pass)
                {
                    Close();
                    Check(cover && chapter==old,"leave-practice");
                }
                if(pass)
                {
                    Setup(136);
                    yield return Snapshot("Commission");
                    var pendingLetter=chapter.Capture();
                    int treasury=M.Gold;
                    yield return Tap(1080,580);
                    Check(page==Page.None && chapter.WorldOffer && M.Gold==treasury,"postpone-letter");
                    yield return Tap(150,150);
                    Check(page==Page.World && chapter.WorldOffer,"reopen-letter");
                    yield return Tap(515,580);
                    Check(page==Page.None && !chapter.WorldOffer && M.Gold==treasury+6,"accept-letter-once");
                    yield return Tap(150,150);
                    Check(page==Page.World && !chapter.WorldOffer && M.Gold==treasury+6 &&
                        !chapter.ChooseWorld(true) && M.Gold==treasury+6,"no-repeat-letter");
                    yield return Snapshot("CommissionAccepted");
                    chapter=Chapter.Restore(pendingLetter);
                    Show(Page.World);
                    yield return Tap(800,580);
                    Check(!chapter.WorldOffer && page==Page.None && M.Gold==treasury,"decline");
                    Next();
                    Check(page==Page.World && chapter.WorldSign,"first-sign");
                    yield return Snapshot("FirstSign");
                    yield return Reach(K.Riders);
                    yield return Snapshot("Riders");
                    yield return StaffFord();
                }
                if(pass)
                {
                    Next();
                    Check(chapter.WorldProgress==1 && chapter.WorldEnemy==49 && M.FordWorkers==2,"one-ford");
                    fordSlots.Write(1,chapter,manorName);
                    Show(Page.None);
                    yield return Snapshot("ManorAlert");
                    OpenFord();
                    yield return Snapshot("FordProgress");
                    Close();
                    Next();
                    Check(page==Page.World && chapter.Defending && chapter.WorldEnemy==44 &&
                        M.FordWorkers==0 && M.SiteWorkers(-1,0)==2 && !M.FordOpen,"two-fords");
                    yield return Snapshot("Defend");
                }
                if(pass)
                {
                    // Compare first volley damage with an identical pre-claim branch, same order.
                    var plain=Chapter.Restore(chapter.Capture());
                    Check(plain.CanClaimEventTech(6) && plain.BeginDefense() && !plain.Fight.Stakes &&
                        plain.StartBattle(Order.Attack,0),"S6-before-claim");
                    plain.AdvanceBattle(8*Skirmish.Step);
                    int points=M.Science;
                    yield return Tap(800,580);
                    yield return DismissTechGifts();
                    Check(page==Page.World && chapter.Defending && M.HasEventTech(6) &&
                        !chapter.CanClaimEventTech(6) && M.Science==points,"S6-at-the-gate");
                    yield return Snapshot("Stakes");
                    yield return Clash("Riders",44,plainVolley:plain.Fight.History[6].Ours-plain.Fight.History[7].Ours);
                    if(pass)
                    {
                        Close();
                        location=FordAnchor();
                        holdPointer=true;
                        yield return null;
                        yield return null;
                        Check(page==Page.None && WorkAt(true)!=Manor.Ford && WorkAt(false)!=Manor.Ford &&
                            M.Slots(Manor.FordJob)==0 && M.LandCount==0,"old-landing-no-job-or-land");
                        yield return Snapshot("FordClosed");
                    }
                }
                if(pass)
                {
                    yield return Reach(K.Pass);
                    yield return Snapshot("Pass");
                    var route=chapter.Capture();
                    // Branch from the same forecast, first try paying for both blocked roads.
                    Next();
                    Show(Page.World);
                    yield return Tap(515,580);
                    Check(chapter.WorldEnemy==133 && chapter.WorldUsed,"first-road");
                    Next();
                    Show(Page.World);
                    yield return Tap(515,580);
                    Check(chapter.WorldEnemy==106 && chapter.WorldProgress==2,"both-roads");
                    yield return Snapshot("Blockade");
                    chapter=Chapter.Restore(route);
                    Show(Page.World);
                    yield return Clash("Vanguard",72,true,true);
                    Check(chapter.WorldIntercepted && chapter.WorldEnemy==88,"intercept");
                    if(pass)
                    {
                        Next(); Next(); Next();
                        yield return Clash("Pass",88);
                    }
                }
                if(pass)
                {
                    yield return Reach(K.Siege);
                    yield return Snapshot("Siege");
                    yield return Tap(800,580);
                    Check(chapter.WorldPaidGold && chapter.WorldEnemy==290 && !chapter.CanWorldAct(0),"deserters");
                    Next(); Show(Page.World);
                    yield return Tap(515,580);
                    Check(chapter.WorldPaidFood && chapter.WorldEnemy==240,"conscripts");
                    yield return Snapshot("TwoBanners");
                    Next(); Next(); Next();
                    Check(page==Page.World && chapter.Defending,"terminal-defense");
                    saves.Write(1,chapter,manorName);
                    yield return Clash("Siege",240);
                    Check(page==Page.World && chapter.WorldWon,"military-victory");
                    if(pass)
                    {
                        saves.Write(2,chapter,manorName);
                        yield return Snapshot("Victory");
                        yield return Tap(515,580);
                        Check(chapter.FreePlay && page==Page.None,"free-play");
                        Next();
                        Check(chapter.FreePlay && !chapter.WorldAlarm,"no-fourth");
                    }
                }
                if(pass)
                {
                    Setup(93);
                    yield return Reach(K.Flood,true);
                    yield return Tap(800,580);
                    Check(chapter.WorldSaveGold && chapter.WorldFoodLoss==18,"ferry");
                    yield return Snapshot("Flood");
                    Next();
                    Check(M.Move(4,0,-1) && M.Move(3,1,-1) && M.Idle==4 && chapter.WorldFoodLoss==0,"second-raft");
                    Show(Page.World);
                    yield return Snapshot("BothShores");
                    yield return Tap(515,580);
                    Check(!chapter.WorldSaveGold && chapter.WorldFoodLoss==0 && chapter.WorldGoldLoss==0,"raft-switch-free");
                    yield return Tap(800,580);
                    Check(chapter.WorldSaveGold && chapter.WorldFoodLoss==0 && chapter.WorldGoldLoss==0,"raft-switch-back-free");
                    Next();
                    Check(M.Move(-1,0,4) && M.Move(-1,1,3),"restore-workers");
                    yield return Reach(K.Trade,true);
                    Check(chapter.WorldGoldLoss==4,"trade-reduction");
                    yield return Snapshot("Trade");
                    Show(Page.Ledger);
                    yield return Snapshot("TradeLedger");
                    Show(Page.World);
                    int food=M.Food;
                    yield return Tap(515,580);
                    Check(chapter.WorldGoldLoss==0 && M.Food==food-30,"detour");
                    Next();
                    yield return Reach(K.Famine,true);
                    yield return Snapshot("Famine");
                    int cash=M.Gold;
                    yield return Tap(800,580);
                    Check(chapter.WorldProgress==1 && chapter.WorldBought && M.Gold==cash-75,"imported-cart");
                    saves.Write(3,chapter,manorName);
                    LoadSlot(3);
                }
            }
            else
            {
                var original=saves;
                saves=fordSlots;
                LoadSlot(1);
                saves=original;
                Check(page==Page.World && M.FordOpen && chapter.WorldProgress==1 && M.FordWorkers==2 &&
                      M.SiteWorkers(-1,0)==0 && chapter.WorldEnemy==49,"ford-crew-readback");
                if(pass)
                {
                    yield return Tap(515,580);
                    Check(page==Page.Ford,"reopen-restored-site");
                    yield return Snapshot("ReadFord");
                    Close();
                    Next();
                    Check(page==Page.World && chapter.Defending && chapter.WorldEnemy==44 &&
                        M.FordWorkers==0 && M.SiteWorkers(-1,0)==2 && !M.FordOpen,"restored-crew-released");
                }
                LoadSlot(1);
                Check(page==Page.World && chapter.Defending && chapter.WorldEnemy==240,"defense-readback");
                yield return Snapshot("ReadDefense");
                LoadSlot(2);
                Check(page==Page.World && chapter.WorldWon,"victory-readback");
                yield return Snapshot("ReadVictory");
                LoadSlot(3);
                yield return Snapshot("ReadFamine");
            }
            if(pass)
            {
                Check(page==Page.World && chapter.WorldBought && chapter.WorldUsed && !chapter.CanWorldAct(0),"cart-saved");
                for(int i=2;i<=3 && pass;i++)
                {
                    Next();
                    Show(Page.World);
                    Check(!chapter.CanWorldAct(1) && chapter.CanWorldAct(0),"no-more-imports");
                    int food=M.Food;
                    yield return Tap(515,580);
                    Check(chapter.WorldProgress==i && M.Food==food-36,"cart-"+i);
                }
                Next();
                Check(page==Page.World && chapter.WorldWon && !chapter.Defending,"noncombat-victory");
                yield return Snapshot(readback?"ReadDisarm":"Disarm");
                LoadSlot(1);
                Check(M.Dismiss(M.Roster-1),"one-defender");
                yield return Clash("LastStand",240,false);
                Check(page==Page.World && chapter.WorldLost,"fallen");
                yield return Snapshot(readback?"ReadDefeat":"Defeat");
                yield return Tap(800,580);
                Check(chapter.Turn==0 && chapter.WorldStage==0 && !chapter.WorldLost && !chapter.WorldWon,"new-campaign");
            }
            Debug.Log($"[Fief:world] readback={readback} checks={assertions} pass={pass}");
            Application.Quit(pass?0:31);
        }
    }
}
