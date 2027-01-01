using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        bool WorldPending => !chapter.IsJam && chapter.WorldOffer;
        bool WorldMustStay => chapter.Defending || chapter.WorldLost || chapter.WorldWon;

        // 告示与信件只取此刻已送达的消息。没有来信时，不按已选中的事件推断标题。
        string WorldHeading => chapter.IsJam && chapter.WorldWon ? "河湾归一" :
            chapter.IsJam && chapter.WorldLost ? "主庄园沦陷" :
            JamAlliance ? (chapter.Defending ? $"联军轮攻    第 {chapter.JamWavesWon+1} 波" : "联军集结") :
            chapter.FreePlay ? "庄园纪事" :
            chapter.WorldWon ? "河湾长存" : chapter.WorldLost ? "主庄园沦陷" :
            chapter.Defending ? "兵临城下" : WorldPending ? chapter.WorldOfferName :
            chapter.WorldSign ? "远方的消息" :
            chapter.WorldIntel ? (chapter.World switch
            {
                WorldKind.Trade => "驿路开裂",
                WorldKind.Flood => "河水暴涨",
                WorldKind.Famine => "北境缺粮",
                _ => chapter.WorldName
            }) : chapter.WorldDisaster ? chapter.WorldName :
            chapter.WorldClosed ? "平安回报" : "驿站平安";
        string WorldWarning => chapter.World switch
        {
            WorldKind.Flood => "洪峰随时可能抵达",
            WorldKind.Trade => "驿路随时可能中断",
            WorldKind.Famine => "饥民随时可能抵达",
            _ => $"敌军 {chapter.WorldEnemy} 人，随时可能抵庄"
        };
        string WorldSubtitle
        {
            get
            {
                if (chapter.FreePlay || chapter.WorldWon || chapter.WorldLost) return "翻阅手记";
                if (chapter.Defending) return $"来敌 {chapter.WorldEnemy} 人，立即布阵";
                if (JamAlliance) return $"停止出征  ·  备战余 {chapter.JamMonthsLeft(3)} 个月";
                if (chapter.WorldDisaster)
                {
                    if (chapter.World == WorldKind.Famine)
                        return chapter.WorldUsed ? "本月已发赈粮" : "城门外正等着赈粮";
                    if (chapter.World == WorldKind.Flood)
                        return M.Idle>=4 ? "两岸货物都能保住" : chapter.WorldSaveGold ? $"守商栈，损 {FerryFood} 粮" : $"守粮仓，损 {FerryGold} 金";
                    return $"商路受阻，少收 {chapter.TradeDamage} 金";
                }
                if (chapter.WorldUrgent) return WorldWarning;
                if (JamAwaitingReports) return JamAfterWaves;
                if (chapter.IsJam && JamActiveCount>1) return $"{JamActiveCount} 场局势同时进行  ·  G";
                if (chapter.IsJam && chapter.WorldClosed && JamActiveCount>0) return "尚有来信需要处理  ·  G";
                if (WorldPending) return "来信等候答复";
                if (chapter.WorldClosed) return "查看回报";
                if (chapter.WorldSign) return "驿站捎来一封信";
                if (!chapter.WorldIntel) return "今日没有新的急报";
                if (chapter.World==WorldKind.Riders && M.FordOpen)
                    return $"渡口工地   农奴 {M.FordWorkers} / 2";
                if (chapter.World==WorldKind.Pass && chapter.WorldFirstIntel && !chapter.WorldTried)
                    return "前锋落单，仅本月可截击";
                return chapter.World switch
                {
                    WorldKind.Flood => "上游水涨，准备人手",
                    WorldKind.Trade => "山路不稳，预备口粮",
                    WorldKind.Famine => "北境断粮，开仓在即",
                    _ => $"来敌 {chapter.WorldEnemy} 人，查看军情"
                };
            }
        }

        string WorldSender
        {
            get
            {
                if (chapter.WorldLost || chapter.WorldWon || chapter.FreePlay) return "庄园手记";
                if (chapter.Defending) return "城门急报";
                if (WorldPending) return "管家呈信";
                if (chapter.WorldClosed) return "管家回报";
                if (chapter.IsJam && chapter.WorldSign && !JamAlliance) return "驿站来信";
                if (!chapter.WorldSign && !chapter.WorldIntel && !chapter.WorldDisaster) return "驿站来信";
                return chapter.World switch
                {
                    WorldKind.Flood => "西堤巡守",
                    WorldKind.Trade => "驮队领队",
                    WorldKind.Famine => "粮仓管事",
                    WorldKind.Riders => "渡口船夫",
                    WorldKind.Pass => "山口斥候",
                    _ => "老骑士"
                };
            }
        }

        void WorldFrame()
        {
            if (chapter.IsJam && !chapter.WorldLost && !chapter.WorldWon) JamDispatches();
            else Panel(R(400,258,800,384));
            Rect strip=R(413,271,774,88);
            if (Event.current.type==EventType.Repaint && valley)
                GUI.DrawTextureWithTexCoords(strip,valley,R(.08f,.37f,.81f,.17f));
            Fill(strip,C(0x061712,112));
            Pic(strip,fade,C(0x051510,234));
            Pic(strip,shade,C(0x071815,208));
            Crest(461,315,.85f);
            bool urgent=chapter.WorldUrgent && !JamAlliance;
            string heading=WorldSender+"    /    "+(urgent ? WorldWarning : Date);
            Label(R(507,278,443,30),heading,17,urgent?coral:gold,Left,false,true);
            Label(R(505,304,440,51),WorldHeading,35,ivory,Left,true,true);
            if (WorldMustStay) return;
            var other=R(957,296,152,47);
            if (chapter.IsJam && chapter.Crisis>0)
            {
                if (Button(other,chapter.Crisis==1?"抢修河堤  ›":"严冬赈济  ›",false,true,
                    $"含本月还剩 {chapter.Left} 个月",18)) Show(Page.Danger);
            }
            else if (chapter.EventId==2)
            {
                if (Button(other,"商队来信  ›",false,true,"商队也在等候答复",18)) Show(Page.Decision);
            }
            else if (chapter.IsJam && CurrentPrelude!=null &&
                Button(other,CurrentPrelude.Title+"  ›",false,true,CurrentPrelude.Summary,18)) Show(Page.Prelude);
            if (X(1127,294)) Close();
        }

        // 一段见闻，一条可采取的措施，一句当前结果。库存与全庄收支仍查顶栏和账本。
        void WorldLetter(string news,string advice,string result,Color accent)
        {
            Label(R(444,368,712,70),news,22,ivory);
            Label(R(444,437,712,40),advice,20,muted);
            Divide(444,486,712);
            Label(R(444,491,712,52),result,20,accent,Center);
        }
        static Rect WorldButton(int col) => R(438+246*col,553,232,55);
        void WorldBack(string title="回庄园")
        {
            if (Button(WorldButton(2),title)) Close();
        }
        void WorldRead(string title="知道了")
        {
            if (Button(R(438,553,724,55),title)) Close();
        }
        void WorldPay(int column,int action,string text,bool hot=true)
        {
            bool enabled=chapter.CanWorldAct(action);
            if (!Button(WorldButton(column),text,hot,enabled,enabled?"":chapter.WorldReason(action),19)) return;
            if (!chapter.WorldAct(action)) return;
            if (JamVictory)
            {
                Checkpoint();
                BeginStory(StoryExit.JamEnding);
                return;
            }
            if (action==2) { EnterBattle(); return; }
            pending=chapter.World==WorldKind.Flood ? Cue.Click : Cue.Expense;
        }

        void WorldPanel()
        {
            WorldFrame();
            if (page!=Page.World) return;
            if (chapter.WorldLost || chapter.WorldWon || chapter.FreePlay) { WorldEpilogue(); return; }
            if (JamAlliance) { JamAllianceLetter(); return; }
            if (chapter.Defending) { DefenseOrders(); return; }
            if (WorldPending) { WorldPetition(); return; }
            if (!chapter.WorldIntel && !chapter.WorldDisaster) { WorldOverview(); return; }
            switch(chapter.World)
            {
                case WorldKind.Riders: WorldFord(); break;
                case WorldKind.Pass: WorldMountain(); break;
                case WorldKind.Siege: WorldSiege(); break;
                case WorldKind.Flood: WorldFerry(); break;
                case WorldKind.Trade: WorldCaravan(); break;
                case WorldKind.Famine: WorldRelief(); break;
            }
        }

        void PetitionText(string story,string voice)
        {
            Label(R(444,375,712,65),story,23,ivory);
            Fill(R(446,454,3,65),brass);
            Label(R(468,440,684,91),voice,20,gold);
        }

        void WorldPetition()
        {
            var (story,voice,yes,no)=chapter.WorldStage switch
            {
                1 => ("北方的马商来到河湾，愿意高价收购军马。",
                    "老骑士却有些担忧：“大人，最近北边收购军马的人，似乎越来越多了。”","允许交易","拒绝交易"),
                2 => ("矿场主送来一封信，想借河湾的驿路运一批铁矿。",
                    "车夫捏了捏帽檐：“大人，山路窄得很，前几趟车已经把路肩压裂了。”","接下运单","谢绝运单"),
                _ => ("几位诸侯派使者来，愿付一笔钱，借我们的库房存放军械。",
                    "老骑士低声说：“大人，箱子上刻的是三家的纹章，钥匙却只交给了一家。”","收存军械","婉言谢绝")
            };
            PetitionText(story,voice);
            bool take=Button(WorldButton(0),$"{yes}  +{chapter.WorldOfferGold} 金",true);
            if (take || Button(WorldButton(1),no))
            {
                if (chapter.ChooseWorld(take))
                {
                    if (take) pending=Cue.Income;
                    Note(take?$"{yes}，收入 {chapter.WorldOfferGold} 金。":no+"。");
                    Show(chapter.EventId==2?Page.Decision:Page.None);
                }
                return;
            }
            WorldBack("稍后决定");
        }

        void WorldOverview()
        {
            if (chapter.WorldSign)
            {
                var (news,voice)=chapter.World switch
                {
                    WorldKind.Riders => ("船夫今早去收网，在对岸发现一排马蹄印。",chapter.IsJam?
                        "“昨夜雾大，只听见几声马嘶。天一亮，河滩上就没人了。”":"“大人，昨夜有人牵着马下水。两处浅滩，他们都试过了。”"),
                    WorldKind.Flood => ("天亮时，巡守从河里捞起一扇谷仓的门。","“上游的雨还没停。岸边的货物，得早些找人照看。”"),
                    WorldKind.Pass => ("山口的村民看见两支队伍，走的不是同一条路。","“大人，旗号各不相同，可两边都在打听去河湾的路。”"),
                    WorldKind.Trade => ("驮队误了两天才到，车轮上沾满了黄泥。","“大人，半山腰总有碎石往下掉。再走这条路，怕是不成了。”"),
                    WorldKind.Siege => ("老骑士沿南路巡了一圈，回来时天已黑透。","“三家诸侯都在点兵。烽火一夜比一夜近了。”"),
                    _ => ("北来的粮商挨家挨户敲门，却连一袋麦子也不卖。","“大人，他们只肯买粮。听说北边的军营也在熬稀粥了。”")
                };
                PetitionText(news,voice);
            }
            else if (chapter.WorldClosed)
                PetitionText(chapter.WorldSummary.TrimEnd('。')+"。",chapter.IsJam && JamActiveCount>0?
                    "“大人，驿站还有别处的消息。”  请切换上方来报。":"“大人，守夜的人回来了。今晚可以让他们好好睡一觉。”");
            else
                PetitionText("驿站今日没有新的急报。","管家说：“大人，若有消息，我会派人送来。”");
            WorldRead();
        }

        void WorldFord()
        {
            int n=chapter.WorldProgress;
            string result=n>=2?"两处浅滩都已封住，工人已经回庄。":
                M.FordWorkers<2?$"渡口工地还缺 {Manor.FordCapacity-M.FordWorkers} 名已入住农奴。":
                "人手已齐，月底便能立起拒马。";
            string news=n>=2?$"“大人，骑兵被拒马拦了回去。还有 {chapter.WorldEnemy} 骑正往石桥赶。”":
                $"“河对岸还有 {chapter.WorldEnemy} 骑。大人，趁他们过河前，封住浅滩吧。”";
            WorldLetter(news,
                n>=2?"骑兵只剩石桥可走，守军正赶去布防。":
                $"两人合力修拒马，每月底封一处，挡回 {(chapter.IsJam?6:5)} 骑。已封 {n} 处。",
                result,n>=2 || M.FordWorkers==Manor.FordCapacity ? mint:gold);
            if (M.FordOpen && Button(WorldButton(0),"前往渡口工地",true)) { OpenFord(); return; }
            WorldBack();
        }

        void WorldMountain()
        {
            bool intercept=chapter.WorldFirstIntel && !chapter.WorldTried;
            int grain=chapter.IsJam?15:30, turned=chapter.IsJam?16:27;
            if (chapter.WorldIntercepted)
            {
                WorldLetter("“前锋已经溃散，山口只剩主力的旗帜。”","斥候已撤回，城门守军正等候调遣。",
                    $"来敌 {chapter.WorldEnemy} 人，守军可战 {M.Troops} 人。",mint);
                WorldRead("回庄园");
                return;
            }
            if (intercept)
            {
                WorldLetter(chapter.IsJam?"“前锋 36 人刚在山口扎营，后面的 64 人还没赶到。”":
                    "“前锋 72 人刚在山口扎营，后面的 88 人还没赶到。”",
                    chapter.IsJam?"仅本月可截击。若未击退前锋，下月起每月可交 15 粮挡回 16 人。":
                    "仅本月可截击。若打散前锋，守庄时只需对付主力。",
                    M.Troops>0?$"我方可战 {M.Troops} 人。出击可撤退，伤亡照算。":"无人可出战。可先备粮，另寻封路的办法。",
                    M.Troops>0?gold:coral);
                WorldPay(0,2,"截击前锋");
            }
            else if (chapter.WorldFirstIntel)
            {
                WorldLetter("“前锋没有退，山民答应帮咱们守住小路。”","下月起可送粮封路。",$"先备好 {grain} 粮。",gold);
            }
            else
            {
                bool done=chapter.WorldProgress>=2;
                string result=done?"两条小路已封，余敌只能走大路。":
                    chapter.WorldUsed?"本月已封住一条山路。":chapter.CanWorldAct(0)?
                    $"送粮后，来敌减至 {chapter.WorldEnemy-turned} 人。":chapter.WorldReason(0);
                WorldLetter($"山口传信，仍有 {chapter.WorldEnemy} 人正往河湾赶来。",
                    done?"城门守军已接到消息，正提防敌军包抄。":$"每月可送 {grain} 粮请山民封一条小路，挡回 {turned} 人。共两条路。",
                    result,done||chapter.WorldUsed?mint:gold);
                if (!done) WorldPay(0,0,chapter.WorldUsed?"本月已封路":$"送 {grain} 粮封路");
            }
            WorldBack();
        }

        void WorldSiege()
        {
            bool done=chapter.WorldPaidFood && chapter.WorldPaidGold;
            string report=done?"两营都已拔寨，中军仍在向河湾逼近。":
                chapter.WorldPaidGold?"雇军领饷撤走了，庄户们还在等粮。":
                chapter.WorldPaidFood?"庄户已带粮回乡，雇军还在催讨欠饷。":
                "三座营地，三面旗。庄户想带粮回家，雇军想讨饷，只有中军不肯退。";
            WorldLetter(report,done?"城头的弓手已经就位。":"每月可劝退一营，每营 50 人。",
                $"来敌 {chapter.WorldEnemy} 人    /    我方可战 {M.Troops} 人",done?mint:gold);
            WorldPay(0,0,chapter.WorldPaidFood?"庄户已回乡":"送 66 粮给庄户");
            WorldPay(1,1,chapter.WorldPaidGold?"雇军已撤离":"付 100 金结饷",!chapter.CanWorldAct(0));
            WorldBack();
        }

        int FerryFood => chapter.IsJam?15:18;
        int FerryGold => chapter.IsJam?8:12;
        void WorldFerry()
        {
            if (!chapter.WorldDisaster)
            {
                if(chapter.IsJam)
                    WorldLetter("洪峰正沿河而下，粮仓和商栈都在低处。",
                        "受灾期间，每月底留 4 名已入住的闲人，就能两岸都保。",
                        $"人手不足时，保粮仓损 {FerryGold} 金，保商栈损 {FerryFood} 粮。",gold);
                else PetitionText("洪峰正沿河而下，粮仓和商栈都在低处。","“渡船只能救一岸。请留 4 名已入住的闲人，再撑一艘筏子。”");
                WorldRead("回庄园调度");
                return;
            }
            bool both=M.Idle>=4;
            string loss=both?"两岸货物都能保住。":chapter.WorldSaveGold?$"月底将损失 {FerryFood} 粮。":$"月底将损失 {FerryGold} 金。";
            WorldLetter($"洪水已经漫过堤岸。算上本月，还要 {chapter.WorldLeft} 个月才能退去。",
                $"已入住闲人 {M.Idle} 名。月底留 4 名就能两岸都保。",loss,both?mint:coral);
            // When the second raft is staffed, the ferry is a fallback, not a charge.
            WorldPay(0,0,chapter.WorldSaveGold ? (both?"优先保粮仓":$"保粮仓  −{FerryGold} 金") : "渡船在粮仓",chapter.WorldSaveGold);
            WorldPay(1,1,chapter.WorldSaveGold ? "渡船在商栈" : (both?"优先保商栈":$"保商栈  −{FerryFood} 粮"),!chapter.WorldSaveGold);
            WorldBack();
        }

        void WorldCaravan()
        {
            if (!chapter.WorldDisaster)
            {
                if(chapter.IsJam)
                    WorldLetter("山路裂开了一道大缝，商队正派人探查绕行的小路。",
                        "若驿路中断，交易所每月只能收回三分之一的货款。",
                        "断路后可交 30 粮让商队绕行，当月恢复通商。",gold);
                else PetitionText("山路裂开了一道大缝，车队随时可能断在半道上。","“若是走远路，驮队得多备 30 粮。大人，能先替我们留出来吗？”");
                WorldRead("回庄园调度");
                return;
            }
            int trade=M.TradeIncome;
            WorldLetter("“山道塌了！货物运不出去。只要备足口粮，商队就能绕行。”",
                $"商路受阻，含本月还需 {chapter.WorldLeft} 个月修通。绕行当月即可恢复通商。",
                $"本月货款 {trade} 金，实收 {trade-chapter.TradeDamage} 金。",chapter.TradeDamage>0?coral:muted);
            WorldPay(0,0,"交 30 粮绕行");
            WorldBack();
        }

        void WorldRelief()
        {
            if (!chapter.WorldDisaster)
            {
                PetitionText("北境军仓见底，饥民正沿旧王道南下，驻军跟在后头。","“大人，救济一批人要 36 粮。若是断了供，恐怕有人会来抢。”");
                WorldRead("回庄园备粮");
                return;
            }
            int n=chapter.WorldProgress;
            bool sent=chapter.WorldUsed;
            bool missed=n+chapter.WorldLeft-(sent?1:0)<3;
            string status=n==3?"粮车都已送到，北境驻军答应月底交械。":
                missed?$"尚有 {chapter.WorldEnemy} 人准备攻庄。"+(sent?"本月已发车。":"再送一车可劝退 42 人。"):
                sent?"本月已发车，下一批人还在路上。":
                !chapter.CanWorldAct(0) && !chapter.CanWorldAct(1) ? $"本车还差 {36-M.Food} 粮。":
                chapter.WorldBought?"已动用过外购粮车，只能从粮仓发粮。":"可花钱外购一车，仅此一次。";
            WorldLetter($"第 {4-chapter.WorldLeft} 批饥民到了城外。田里的庄稼也在枯萎，每个农岗少产 2 粮。",
                $"每月赈济一批，三批都救到便能免战。已送 {n} 车。",
                status,missed?coral:sent?mint:gold);
            WorldPay(0,0,sent?"本月已发车":"开仓赈济  36 粮");
            WorldPay(1,1,chapter.WorldBought?"已外购一车":"外购一车  75 金",M.Food<36);
            WorldBack();
        }

        void DefenseOrders()
        {
            bool learned=M.HasEventTech(6);
            bool canLearn=chapter.CanClaimEventTech(6);
            string news=chapter.World switch
            {
                WorldKind.Riders=>"骑兵已到渡口！他们来势凶猛，当心迎面齐射。",
                WorldKind.Pass=>"山道上的军队已经抵达北门，留心两翼包抄。",
                WorldKind.Siege=>"诸侯的旗帜出现在城外。重箭将至，弓手身后还藏着骑兵。",
                _=>"北境驻军不肯再等，正朝庄园的粮仓杀来。"
            };
            if (chapter.IsJam && chapter.World==WorldKind.Riders && chapter.JamStageOpen(2) &&
                chapter.JamMonthsLeft(2)==0 && chapter.JamPublicLabel(2)=="山道会师")
                news="夜骑和山道联军同时到了！先守渡口，再守北门。两战间伤兵不归队。";
            if (chapter.World==WorldKind.Riders && chapter.FordFortified)
                news="拒马已建成，工人已回庄。\n"+news;
            WorldLetter(news,$"来敌 {chapter.WorldEnemy} 人，我军可战 {M.Troops} 人。守庄不能撤退。",
                learned||canLearn?"渡口拒马   /   守庄时首轮齐射承伤 −30%":
                M.FoodShort||M.GoldShort?"粮饷短缺，守军战力下降。":"城门已闭，守军等候号令。",
                learned?mint:canLearn?gold:coral);
            DefenseButtons(learned,canLearn);
        }

        void DefenseButtons(bool learned,bool canLearn)
        {
            const int stakes=6;
            if (Button(WorldButton(0),"守庄布阵   ›",true) && chapter.BeginDefense())
            {
                EnterBattle();
                return;
            }
            if (learned) Label(WorldButton(1),"渡口拒马  ·  已掌握",20,mint,Center);
            else if (canLearn && Button(WorldButton(1),"学习渡口拒马") && AcceptTechGift(stakes))
            {
                pending=Cue.Research;
                Checkpoint();
            }
        }

        void WorldEpilogue()
        {
            if (chapter.IsJam) { JamEpilogue(); return; }
            bool lost=chapter.WorldLost;
            int rows=0;
            for (int i=1;i<=chapter.WorldStage;i++)
            {
                string result=chapter.WorldHistory(i);
                if (string.IsNullOrEmpty(result) || result.StartsWith("演练")) continue;
                float y=370+43*rows++;
                Jewel(457,y+22,9,lost && i==chapter.WorldStage?coral:gold);
                Label(R(484,y,668,43),result,21,ivory);
            }
            string closing=lost?"最后一面家旗从城头落下。":"城门重新打开，河湾的旗帜仍在飘扬。";
            Label(R(444,499,712,42),closing,19,lost?coral:mint,Center);
            if (chapter.FreePlay) { WorldRead("继续经营"); return; }
            if (!lost && Button(WorldButton(0),"继续经营",true) && chapter.ContinueFree())
            {
                Checkpoint();
                Show(Page.None);
                return;
            }
            if (!worldPractice && Button(WorldButton(1),"重新开始",lost)) { StartGame(); return; }
            if (Button(WorldButton(2),worldPractice?"结束演练":"返回主菜单"))
            {
                if (worldPractice) { LeaveWorldPractice(); return; }
                cover=true; naming=returningToMenu=false;
                Show(Page.None);
            }
        }
    }
}
