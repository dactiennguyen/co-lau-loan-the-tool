using Games.Core.Match3;

namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Người chọn nước khi tự đánh: <see cref="BattleFlow"/> cho xem mọi kết quả nước và hỏi một hành động mỗi lượt tự đánh của mình,
    /// không biết thuật toán. Cài đặt: <c>Games.Core.Ai.AutoAi</c> (docs/app/auto-fight-levels.md); người dựng trận tạo nó và truyền
    /// vào <see cref="BattleFlow"/>.
    /// </summary>
    public interface IBattleAdvisor
    {
        /// <summary>Kết quả một nước, trước khi áp: <paramref name="settled"/> là phần ăn quân client tự tính trên bàn (null với kỹ
        /// năng), <paramref name="before"/> là bên <paramref name="side"/> lúc chưa nhận kết quả.</summary>
        void Observe(MoveResult result, Outcome? settled, Fighter before, int side);

        /// <summary>Hành động cho lượt của mình: <paramref name="rejected"/> khi máy chủ vừa từ chối lần chọn trước,
        /// <paramref name="bonusLeft"/> số lượt được thêm còn lại.</summary>
        AutoChoice Decide(Board board, BattleStart start, AutoPlayConfig cfg, bool rejected, int bonusLeft);
    }

    /// <summary>Loại hành động tự đánh chọn cho một lượt.</summary>
    public enum AutoChoiceKind
    {
        None = 0,
        Skill = 1,
        Item = 2,
        Swap = 3,
    }

    public struct AutoChoice
    {
        public AutoChoiceKind Kind;
        public int SkillId;
        public int Slot;
        /// <summary>Bình đã chọn là bình máu (cờ <c>PotionTaken</c>: một bình máu mỗi trận); false với bình nội lực.</summary>
        public bool HpPotion;
        public Move Move;
    }
}
