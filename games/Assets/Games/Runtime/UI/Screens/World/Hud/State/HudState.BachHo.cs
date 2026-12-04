using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public BachHoState BachHo { get; } = new BachHoState();
    }

    public sealed class BachHoState
    {
        public sealed class BossRow
        {
            public string Name = "";
            public int Level;
            public long Damage;
        }

        public string Status = "", Session = "", Killer = "", Mine = "", MineValue = "";
        public string[] TierInfo = { "", "", "", "" };
        public List<BossRow>[] Tiers = { new List<BossRow>(), new List<BossRow>(), new List<BossRow>(), new List<BossRow>() };
        public int Tier;
    }
}
