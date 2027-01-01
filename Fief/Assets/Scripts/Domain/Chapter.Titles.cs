using System;
using System.IO;

namespace Fief
{
    // 序号也是 v7 的存档索引。封赏列固定为经济、军事、人才。
    public static class NobleTitle
    {
        public const int King = 4, PrestigePerManor = 3;
        static readonly (string name, int size, int prestige, int monthly)[] titles =
        {
            ("男爵", 1,   0, 1),
            ("子爵",10,  18, 2),
            ("伯爵",20,  60, 4),
            ("公爵",40, 140, 8),
            ("国王",80, 300, 0) // 称王后的月增尚未设定
        };
        static readonly (string name, int gold, int soldiers, int nobles, int freemen)[,] gifts =
        {
            { ("修堡捐款", 16,0,0,0), ("老兵归队",0, 5,0,0), ("匠户来投",0,0,0,1) },
            { ("行会献金", 32,0,0,0), ("乡勇集结",0,10,0,0), ("商户迁入",0,0,0,2) },
            { ("商路分红", 60,0,0,0), ("边军归队",0,18,0,0), ("学士携徒",0,0,1,2) },
            { ("加冕贺金",100,0,0,0), ("禁卫入列",0,30,0,0), ("百工进京",0,0,2,4) }
        };

        public static string Name(int rank) => titles[rank].name;
        public static int Size(int rank) => titles[rank].size;
        public static int Prestige(int rank) => titles[rank].prestige;
        public static int Monthly(int rank) => titles[rank].monthly;
        public static (string name, int gold, int soldiers, int nobles, int freemen) Gift(int rank, int choice)
            => gifts[rank - 1, choice];
    }

    [Serializable]
    public sealed class TitleState
    {
        public int Rank, ExternalSize, Earned, Spent;
        public bool RetainerTaken;
        public int[] Choices;
    }

    public sealed partial class Chapter
    {
        // 已收复地区本身就是地方威望的凭据，外征同理。Earned 仅记实际发过的月增。
        const int MaxExternal = 1_000_000;
        int earnedPrestige, spentPrestige;
        bool retainerTaken;
        readonly int[] choices = { -1, -1, -1, -1 };
        public int Rank { get; private set; }
        public int ExternalSize { get; private set; }
        public int RealmSize => 1 + TerritoryGain + ExternalSize;
        int LifetimePrestige => LocalPrestige + ExternalSize * NobleTitle.PrestigePerManor + earnedPrestige;
        public int Prestige => LifetimePrestige - spentPrestige;
        public bool RetainerAvailable => Rank > 0 && !retainerTaken && jam?.Won != true;
        public int RewardAt(int rank) => rank >= 1 && rank <= Rank ? choices[rank - 1] : -1;
        public int PendingRank
        {
            get
            {
                // 参赛结局直接晋爵，不弹封赏，也不在存档里伪造已领取的选项。
                if (jam?.Won == true) return 0;
                for (int r = 1; r <= Rank; r++)
                    if (RewardAt(r) < 0) return r;
                return 0;
            }
        }

        // 跟随月末预计收支；恢复的第二个月若不再为负，本次即能领到威望。
        public int MonthlyPrestige => ProjectedFood >= 0 && ProjectedGold >= 0 &&
            (!M.FoodShort || M.FoodRecovery == 1) && (!M.GoldShort || M.GoldRecovery == 1)
            ? NobleTitle.Monthly(Rank) : 0;

        bool CanPromote => Rank < NobleTitle.King && RealmSize >= NobleTitle.Size(Rank + 1)
            && Prestige >= NobleTitle.Prestige(Rank + 1);
        void Promote()
        {
            while (CanPromote) Rank++;
            M.LordRank = Rank;
        }

        bool TitleActionAllowed => jam?.Won != true && PendingRank == 0 && (Fight == null || Fight.Finished);

        // 世界地图胜利结算只传实际新增的规模；不要把外围或已属领地传进来。
        public bool AddExternalLand(int amount)
        {
            if (!TitleActionAllowed || amount <= 0 || amount > MaxExternal - ExternalSize) return false;
            ExternalSize += amount;
            Promote();
            return true;
        }

        public bool SpendPrestige(int amount)
        {
            if (!TitleActionAllowed || amount <= 0 || amount > Prestige) return false;
            spentPrestige += amount;
            return true; // 后续消费不降爵
        }

        public bool ClaimReward(int choice) => ClaimReward(PendingRank, choice);
        public bool ClaimReward(int rank, int choice)
        {
            if (rank <= 0 || rank != PendingRank || choice < 0 || choice > 2 ||
                (Fight != null && !Fight.Finished)) return false;
            var gift = NobleTitle.Gift(rank, choice);
            if (gift.gold > 0) M.Reward(0, gift.gold);
            else if (gift.soldiers > 0) M.EnlistGift(gift.soldiers);
            else M.Arrive(0, gift.freemen, gift.nobles);
            choices[rank - 1] = choice;
            return true;
        }

        public bool AcceptRetainer()
        {
            if (!TitleActionAllowed || !RetainerAvailable) return false;
            M.Arrive(0, 0, 1);
            retainerTaken = true;
            return true;
        }

        TitleState CaptureTitles() => new TitleState
        {
            Rank = Rank, ExternalSize = ExternalSize, Earned = earnedPrestige, Spent = spentPrestige,
            RetainerTaken = retainerTaken, Choices = (int[])choices.Clone()
        };

        void LoadTitles(TitleState state, int version)
        {
            if (version < 7)
            {
                // 旧存档只有已收复地，不猜测曾经的月增。符合条件则保留待选，不代领。
                Promote();
                return;
            }
            if (state == null || state.Choices?.Length != choices.Length ||
                state.Rank < 0 || state.Rank > NobleTitle.King ||
                state.ExternalSize < 0 || state.ExternalSize > MaxExternal ||
                state.Earned < 0 || state.Earned > Turn * NobleTitle.Monthly(Math.Min(state.Rank, NobleTitle.King - 1)) ||
                state.Spent < 0 || (state.Rank == 0 && state.RetainerTaken))
                throw new InvalidDataException("存档爵位或威望数据不完整");
            Rank = state.Rank;
            M.LordRank = Rank;
            ExternalSize = state.ExternalSize;
            earnedPrestige = state.Earned;
            spentPrestige = state.Spent;
            retainerTaken = state.RetainerTaken;
            if (Prestige < 0 || RealmSize < NobleTitle.Size(Rank) ||
                LifetimePrestige < NobleTitle.Prestige(Rank) || CanPromote)
                throw new InvalidDataException("存档晋爵条件与领地、威望不符");

            bool pending = false;
            int nobles = retainerTaken ? 1 : 0, freemen = 0;
            for (int i = 0; i < choices.Length; i++)
            {
                int pick = state.Choices[i];
                if (pick == -1) { pending = true; continue; }
                if (pending || i >= Rank || pick < 0 || pick > 2)
                    throw new InvalidDataException("存档封赏选项或领取顺序无效");
                var gift = NobleTitle.Gift(i + 1, pick);
                nobles += gift.nobles;
                freemen += gift.freemen;
                choices[i] = pick;
            }
            if ((retainerTaken && choices[0] < 0) ||
                M.Count(2) < TrialBalance.Knights + M.Level(0) - 1 + nobles ||
                M.Count(1) < TrialBalance.Freemen + freemen)
                throw new InvalidDataException("存档缺少已接纳的旧臣或封赏领民");
        }
    }

    public sealed partial class Manor
    {
        // 军赏立即成为普通常规军。伤兵、自动补兵余数和容量不变。
        internal void EnlistGift(int amount) => Troops += amount;
    }
}
