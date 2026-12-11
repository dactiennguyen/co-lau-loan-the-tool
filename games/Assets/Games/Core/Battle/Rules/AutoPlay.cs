using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Skills;
using TreeAuto = Games.Core.Skills.SkillTreeSpec.Auto;

namespace Games.Core.Battle.Rules
{
    public sealed class AutoPlayConfig
    {
        /// <summary>Các chưởng tích trong cửa sổ Tự động (mã kỹ năng, theo thứ tự đã học; chủ game 11/12). Rỗng: tự đánh tự cân mọi
        /// chưởng đã học; có: chỉ tự cân giữa các chưởng này (<c>AutoAi.Usable</c>).</summary>
        public List<int> Skills = new List<int>();
        public bool Potion = true;
        public int PotionPct = TreeAuto.DefaultPotionPct;
        public bool PotionTaken;
        /// <summary>"Dùng bình mana khi mana dưới" và ngưỡng % của cửa sổ Tự động (prefs <c>auto_mp_potion</c>, <c>auto_mp_pct</c>; phần
        /// thêm của bản làm lại). Bật và nội lực dưới ngưỡng thì tự đánh uống (tối đa 2 bình mỗi trận), trừ lượt hạ được quái hay
        /// phải uống bình máu (<c>AutoActions.Choose</c>).</summary>
        public bool MpPotion;
        public int MpPotionPct = TreeAuto.DefaultPotionPct;
        /// <summary>Mức tự đánh: Thường, Thông minh (docs/app/auto-fight-levels.md).</summary>
        public int Level = AutoPlaySpec.Levels.Default;
        /// <summary>"Thứ tự ưu tiên ăn quân" của cửa sổ Tự động (mã loại quân 0…6): chỉ dùng khi hai nước bằng điểm.</summary>
        public int[] PieceOrder = AutoPlaySpec.DefaultPieceOrder.Copy();

        /// <summary>Trận mới, hết phiên (<c>sqa.a()</c>): quên đã uống bình máu.</summary>
        public void Clear() => PotionTaken = false;

        /// <summary>Bản sao (mảng <see cref="PieceOrder"/> dùng chung, danh sách <see cref="Skills"/> chép riêng).</summary>
        public AutoPlayConfig Copy()
        {
            var c = (AutoPlayConfig)MemberwiseClone();
            c.Skills = new List<int>(Skills);
            return c;
        }

        /// <summary>Chép mọi giá trị của <paramref name="other"/> vào bộ này (người đang giữ bộ này thấy ngay).</summary>
        public void Set(AutoPlayConfig other)
        {
            Skills = new List<int>(other.Skills);
            Potion = other.Potion;
            PotionPct = other.PotionPct;
            PotionTaken = other.PotionTaken;
            MpPotion = other.MpPotion;
            MpPotionPct = other.MpPotionPct;
            Level = other.Level;
            PieceOrder = other.PieceOrder;
        }
    }

    // docs/app/checklist/05-skill-select-logic.md#g-tự-chơi-trong-trận-commhsqmaq-0x12d4684
    public static class AutoPlay
    {
        public static int SkillToUse(Fighter me, int skill)
        {
            if (me == null || skill < 0 || me.SkillLevel(skill) < 1) return TreeAuto.None;
            int cost = BattleSkillSpec.Cost(skill);
            return cost >= 1 && me.Mana >= cost ? skill : TreeAuto.None;
        }

        public static bool WantsPotion(bool on, long hp, long max, int pct, bool taken) =>
            !taken && on && max >= 1 && hp * TreeAuto.Percent < max * pct;

        public static int PotionSlot(IReadOnlyList<BattleItem> items)
        {
            if (items == null) return -1;
            foreach (BattleItem it in items)
                if (it.Potion && it.Quantity >= 1) return it.Slot;
            return -1;
        }
    }
}
