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

        /// <summary>Hiệu ứng có hạn giờ (ngôi sao "x2" dưới khung nhân vật): loại (1 x2 EXP) và ms còn lại lúc nhận gói.</summary>
        public sealed class TimedEffect
        {
            public int Kind;
            public long MsLeft;
        }

        /// <summary>Danh sách hiệu ứng của gói gần nhất (Online: Effects). Như <c>sqcc.aj</c> của game gốc: giữ ms còn lại lúc
        /// nhận, không trừ dần.</summary>
        public readonly List<TimedEffect> Effects = new List<TimedEffect>();

        /// <summary>Tăng mỗi khi có danh sách hiệu ứng mới (gói mới); HUD dựng lại ngôi sao khi số này đổi.</summary>
        public int EffectsVersion;

        internal object EffectsFrom;

        /// <summary>Thay danh sách hiệu ứng (một gói mới): HUD dựng lại ngôi sao với giờ mới.</summary>
        public void SetEffects(IEnumerable<TimedEffect> effects)
        {
            Effects.Clear();
            if (effects != null) Effects.AddRange(effects);
            EffectsVersion++;
        }
    }
}
