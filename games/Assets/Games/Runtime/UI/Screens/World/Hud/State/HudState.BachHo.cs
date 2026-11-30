using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class BossRow
        {
            public string name = "";
            public int level;
            public long damage;
        }

        public string bossStatus = "", bossSession = "", bossKiller = "", bossMine = "", bossMineValue = "";
        public string[] bossTierInfo = { "", "", "", "" };
        public List<BossRow>[] bossTiers = { new List<BossRow>(), new List<BossRow>(), new List<BossRow>(), new List<BossRow>() };
        public int bossTier;
    }
}
