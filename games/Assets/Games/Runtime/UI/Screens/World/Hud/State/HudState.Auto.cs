using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class AutoMob
        {
            public string name = "";
            public int level;
            public bool selected;
        }

        public List<AutoMob> autoMobs = new List<AutoMob>();
        public int autoSeconds;
        public List<int> autoSkillIds = new List<int> { 2000, 2001, 2002, 2003, 2004, 2006, 2007 };
        public int autoFreeUsed = -1, autoFreeMax;
        public bool autoRunning;
        public int autoSkill = -1;
        public bool autoPotion = true;
        public int autoPotionPct = 30;
        public int[] autoPieceOrder = { 0, 1, 2, 3, 4, 5, 6 };
        public bool autoRows45 = true, autoHeartWhenLow = true;
        public bool autoPickChest = true, autoRepair;
        public int autoRepairMask = 0x7F;
    }
}
