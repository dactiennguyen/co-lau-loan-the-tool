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
        public int PotionPct = TreeAuto.DefaultHpPct;
        /// <summary>Số bình máu mỗi trận (prefs <c>auto_hp_min</c>, <c>auto_hp_max</c>): tới tối thiểu thì uống khi máu dưới ngưỡng, từ đó tới
        /// tối đa chỉ uống lúc nguy hay khi lợi hơn việc khác (<c>AutoActions.Choose</c>). Game gốc: một bình mỗi trận.</summary>
        public int PotionMin = AutoPlaySpec.PotionCount.DefaultMin, PotionMax = AutoPlaySpec.PotionCount.DefaultMax;
        /// <summary>Số bình máu tự đánh đã uống trong trận (cờ <c>sqa.j</c> của game gốc).</summary>
        public int PotionsTaken;
        /// <summary>"Dùng bình mana khi mana dưới" và ngưỡng % của cửa sổ Tự động (prefs <c>auto_mp_potion</c>, <c>auto_mp_pct</c>; phần
        /// thêm của bản làm lại). Bật thì hết kiếm là bơm cho đủ chưởng đánh, không kể ngưỡng (<c>AutoAi.CanPump</c>); ngoài lúc đó, nội lực dưới ngưỡng mới
        /// được uống, theo <see cref="MpPotionMin"/>, <see cref="MpPotionMax"/> (<c>AutoActions.Choose</c>).</summary>
        public bool MpPotion;
        public int MpPotionPct = TreeAuto.DefaultPotionPct;
        /// <summary>Số bình mana mỗi trận (prefs <c>auto_mp_min</c>, <c>auto_mp_max</c>): tới tối đa thì thôi. Lúc không bơm: tới tối thiểu thì uống ngay khi được phép,
        /// từ đó chỉ uống khi lợi hơn việc khác.</summary>
        public int MpPotionMin = AutoPlaySpec.PotionCount.DefaultMin, MpPotionMax = AutoPlaySpec.PotionCount.DefaultManaMax;
        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        /// <summary>Mục "Luyện Ngục": "Farm nhanh" (prefs <c>auto_fast_farm</c>); tắt là "Thông minh". Chỉ ở trận tính giờ và khi bật <see cref="MpPotion"/>:
        /// cả hai ăn hết kiếm rồi uống bình mana tới khi đủ tung chưởng, không chờ dưới ngưỡng; Thông minh ăn cả âm dương trước khi uống, Farm nhanh thì không.</summary>
        public bool FastFarm;
        /// <summary>"Thứ tự ưu tiên ăn quân" của cửa sổ Tự động (mã loại quân 0…6): chỉ dùng khi hai nước bằng điểm.</summary>
        public int[] PieceOrder = AutoPlaySpec.DefaultPieceOrder.Copy();

        /// <summary>Trận mới, hết phiên (<c>sqa.a()</c>): quên số bình máu đã uống.</summary>
        public void Clear() => PotionsTaken = 0;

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
            PotionMin = other.PotionMin;
            PotionMax = other.PotionMax;
            PotionsTaken = other.PotionsTaken;
            MpPotion = other.MpPotion;
            MpPotionPct = other.MpPotionPct;
            MpPotionMin = other.MpPotionMin;
            MpPotionMax = other.MpPotionMax;
            FastFarm = other.FastFarm;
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
