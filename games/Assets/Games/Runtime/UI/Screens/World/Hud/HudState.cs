using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public HudState() => WorldData.Source?.Seed(this);

        public long Hp = 100, MaxHp = 100;
        public float ExpPercent;
        public long Stamina = 10000, MaxStamina = 10000;
        public long Id;
        public int Zone;
        public int ZoneCount = 10, ZoneCapacity = 20;
        public int[] ZonePopulation = new int[0];

        public int[] ZoneStatus = new int[0];

        public bool MailDot, WelfareDot;
        public bool QuickRowFull;
        public bool ZoneArrow = true;
        public bool SpecialScene;
        public int[] NoZoneMaps;
        public bool PathFinding;
        public bool BrokenEquip;

        public long Xu, XuLock, Luong;
        public int Potential, SkillPoints;
        public int[] Attributes = { 0, 0, 0, 0 };
        public List<KeyValuePair<string, string>> Stats = new List<KeyValuePair<string, string>>();
        public int BagOpen = 40;
        public int Ping = -1;
    }
}
