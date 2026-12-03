using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Skills;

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
        public List<OwnedSkill> AutoSkills => SkillRules.AutoList(Skills);
        public int AutoFreeUsed = -1, AutoFreeMax;
        public bool AutoRunning;
        public int AutoSkill { get => AutoPlay.Settings.Skill; set => AutoPlay.Settings.Skill = value; }
        public bool AutoPotion { get => AutoPlay.Settings.Potion; set => AutoPlay.Settings.Potion = value; }
        public int AutoPotionPct { get => AutoPlay.Settings.PotionPct; set => AutoPlay.Settings.PotionPct = value; }
        public int AutoLevel { get => AutoPlay.Settings.Level; set => AutoPlay.Settings.Level = value; }
        public int[] AutoPieceOrder => AutoPlay.Settings.PieceOrder;
        public bool AutoRows45 = true, AutoHeartWhenLow = true;
        public bool AutoPickChest = true, AutoRepair;
        public int AutoRepairMask = 0x7F;
    }
}
