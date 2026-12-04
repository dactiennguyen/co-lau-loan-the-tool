using Games.Core.Battle.Rules;

namespace Games.Dev
{
    // docs/app/events/05-battle.md#battle-end
    public static class OfflineRewardSpec
    {
        public const int WinExp = 8, WinMoney = 4, WinBonus = 0, Extra = 0;
        public const int Level = 3, Exp = 176, Points = 0, PointsMax = 10000, Hp = 130, HpMax = 130;
        public static readonly int[] From = { 150, 300, 500, 750 };
        public static readonly int[] To = { 300, 500, 750, 1050 };
    }

    public static class OfflineReward
    {
        public static long BeforeExp = OfflineRewardSpec.Exp;
        public static int WinExp = OfflineRewardSpec.WinExp;

        public static BattleReward For(bool won) => new BattleReward
        {
            Won = won,
            Exp = won ? WinExp : 0,
            Money = won ? OfflineRewardSpec.WinMoney : 0,
            Bonus = won ? OfflineRewardSpec.WinBonus : 0,
            Extra = OfflineRewardSpec.Extra,
            From = (int[])OfflineRewardSpec.From.Clone(),
            To = (int[])OfflineRewardSpec.To.Clone(),
            Before = new ResultStats { Level = OfflineRewardSpec.Level, Exp = BeforeExp, Points = OfflineRewardSpec.Points },
            Now = new ResultStats
            {
                Level = OfflineRewardSpec.Level, Hp = OfflineRewardSpec.Hp, HpMax = OfflineRewardSpec.HpMax, PointsMax = OfflineRewardSpec.PointsMax,
            },
        };
    }
}
