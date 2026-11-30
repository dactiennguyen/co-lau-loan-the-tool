using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class AutoMob
        {
            public string Name = "";
            public int Level;
            public bool Selected;
        }

        public List<AutoMob> AutoMobs = new List<AutoMob>();
        public int AutoSeconds;
        public List<int> AutoSkillIds = new List<int> { 2000, 2001, 2002, 2003, 2004, 2006, 2007 };
        public int AutoFreeUsed = -1, AutoFreeMax;
        public bool AutoRunning;
        public int AutoSkill = -1;
        public bool AutoPotion = true;
        public int AutoPotionPct = 30;
        public int[] AutoPieceOrder = { 0, 1, 2, 3, 4, 5, 6 };
        public bool AutoRows45 = true, AutoHeartWhenLow = true;
        public bool AutoPickChest = true, AutoRepair;
        public int AutoRepairMask = 0x7F;
    }
}
