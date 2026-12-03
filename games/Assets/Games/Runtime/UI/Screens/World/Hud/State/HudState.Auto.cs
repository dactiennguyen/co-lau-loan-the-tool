using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Skills;
using Games.Core.Specs;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class AutoMob
        {
            public string Name = "";
            /// <summary>Mã loại quái gửi trong gói bắt đầu (Online: mã của server).</summary>
            public int Id;
            public int Level;
            public bool Selected;
        }

        public List<AutoMob> AutoMobs = new List<AutoMob>();
        public List<OwnedSkill> AutoSkills => SkillRules.AutoList(Skills);
        public int AutoSkill { get => AutoPlay.Settings.Skill; set => AutoPlay.Settings.Skill = value; }
        public bool AutoPotion { get => AutoPlay.Settings.Potion; set => AutoPlay.Settings.Potion = value; }
        public int AutoPotionPct { get => AutoPlay.Settings.PotionPct; set => AutoPlay.Settings.PotionPct = value; }
        public int AutoLevel { get => AutoAiSpec.Levels.Clamp(AutoPlay.Settings.Level); set => AutoPlay.Settings.Level = AutoAiSpec.Levels.Clamp(value); }
        public int[] AutoPieceOrder => AutoPlay.Settings.PieceOrder;
        public bool AutoRows45 = true, AutoHeartWhenLow = true;
        public bool AutoPickChest = true, AutoRepair;
        public int AutoRepairMask = 0x7F;
    }
}
