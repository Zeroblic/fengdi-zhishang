using System;
using Fief;

// Same choices as the uninterrupted nine-district campaign. No injected stock,
// changes to the clock outside battles, or extra hands assigned to production.
class FreemenRoute
{
    static void Require(bool ok) { if (!ok) throw new InvalidOperationException(); }
    static void Main()
    {
        var c=new Chapter(17); var m=c.M;
        Require(m.Move(-1,0,4) && m.Move(-1,1,2) && m.Move(-1,1,3)
            && m.Move(-1,2,1) && m.BuySerf() && m.Build(9,true) && m.Move(-1,0,9));
        int[] needed={0,8,10,6,24,13,18,21,15,28};
        Console.WriteLine("district,turn,army,loot,food,residents,freemen,tents,idle,housing,rations,netBeforeRaids,serfPrice,remaining,renown");
        foreach (var id in new[]{2,7,8,6,5,1,4,3,9})
        {
            while(m.Troops<needed[id] && c.Turn<70)
            {
                if (c.EventId==2)c.Choose(2);
                if (c.Crisis==1)c.Pay(0);
                if (c.Crisis==2)c.Pay(1);
                c.EndMonth();
            }
            int before=m.Food;
            Require(c.Attack(id) && c.StartBattle(Order.Attack,0));
            c.AdvanceBattle(180);
            Require(c.Fight.Won && m.Owns(id));
            Console.WriteLine(string.Join(",",id,c.Turn,c.Fight.Army,m.Food-before,m.Food,m.Population,
                m.Count(1),m.Tents,m.Idle,m.HousingUsed,m.Rations,m.FoodDelta,m.SerfPrice,m.Troops,c.Prestige));
        }
        Require(m.Unified && c.Prestige==19);
    }
}
