using System.Collections.Generic;
using Games.Core.Specs;
using A = Games.Core.Specs.SkillTreeSpec.Auto;

namespace Games.Core.Battle
{
    public sealed class AutoPlayConfig
    {
        public int Skill = A.None;
        public bool Potion = true;
        public int PotionPct = A.DefaultPotionPct;
        public bool PotionTaken;
        /// <summary>Mức tự đánh: Thường, Khá, Giỏi (docs/app/auto-fight-levels.md).</summary>
        public int Level = AutoAiSpec.Levels.Default;
        /// <summary>"Thứ tự ưu tiên ăn quân" của cửa sổ Tự động (mã loại quân 0…6): chỉ dùng khi hai nước bằng điểm.</summary>
        public int[] PieceOrder = { 0, 1, 2, 3, 4, 5, 6 };
    }

    // docs/app/checklist/05-skill-select-logic.md#g-tự-chơi-trong-trận-commhsqmaq-0x12d4684
    public static class AutoPlay
    {
        public static AutoPlayConfig Settings = new AutoPlayConfig();

        public static void Clear() => Settings.PotionTaken = false;

        public static int SkillToUse(Fighter me, int skill)
        {
            if (me == null || skill < 0 || me.SkillLevel(skill) < 1) return A.None;
            int cost = BattleSkillSpec.Cost(skill);
            return cost >= 1 && me.Mana >= cost ? skill : A.None;
        }

        public static bool WantsPotion(bool on, long hp, long max, int pct, bool taken) =>
            !taken && on && max >= 1 && hp * A.Percent < max * pct;

        public static int PotionSlot(IReadOnlyList<BattleItem> items)
        {
            if (items == null) return -1;
            foreach (BattleItem it in items)
                if (it.Potion && it.Quantity >= 1) return it.Slot;
            return -1;
        }
    }
}
