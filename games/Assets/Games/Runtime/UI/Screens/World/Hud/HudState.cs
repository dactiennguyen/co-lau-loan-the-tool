using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public HudState() => WorldData.Source?.Seed(this);

        public long hp = 100, maxHp = 100;
        public float expPercent;
        public long stamina = 10000, maxStamina = 10000;
        public long id;
        public int zone;
        public int zoneCount = 10, zoneCapacity = 20;
        public int[] zonePopulation = new int[0];

        public int[] zoneStatus = new int[0];

        public bool mailDot, welfareDot;
        public bool brokenEquip;

        public long xu, xuLock, luong;
        public int potential, skillPoints;
        public int[] attributes = { 0, 0, 0, 0 };
        public List<KeyValuePair<string, string>> stats = new List<KeyValuePair<string, string>>();
        public int bagOpen = 40;
        public int ping = -1;
    }
}
