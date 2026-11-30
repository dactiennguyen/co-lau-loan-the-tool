using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class BossRow
        {
            public string Name = "";
            public int Level;
            public long Damage;
        }

        public string BossStatus = "", BossSession = "", BossKiller = "", BossMine = "", BossMineValue = "";
        public string[] BossTierInfo = { "", "", "", "" };
        public List<BossRow>[] BossTiers = { new List<BossRow>(), new List<BossRow>(), new List<BossRow>(), new List<BossRow>() };
        public int BossTier;
    }
}
