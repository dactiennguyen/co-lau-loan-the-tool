using System.Collections.Generic;

namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Kỹ năng phá ô trên bàn: hình dạng mỗi lần phá (docs/app/checklist/05-skill-select-logic.md#đối-chiếu-codex-bước-3).
    /// Bản Offline dùng để chọn ô; bản Online dùng để dựng lại các điểm neo (<c>MoveResult.Targets</c>) từ các ô server gửi.
    /// </summary>
    public static class SkillBoardSpec
    {
        public const int None = 0, Block = 1, Row = 2, Column = 3, Random = 4, Fire = 5;

        /// <summary>Mã kỹ năng → (kiểu, số hàng, số cột) của một vùng.</summary>
        public static readonly IReadOnlyDictionary<int, (int kind, int h, int w)> Pattern = new Dictionary<int, (int, int, int)>
        {
            { 1000, (Block, 2, 2) }, { 4000, (Block, 2, 2) }, { 4008, (Block, 2, 2) },
            { 1006, (Block, 3, 3) }, { 4006, (Block, 3, 3) },
            { 1007, (Block, 4, 4) }, { 4007, (Block, 4, 4) },
            { 2007, (Block, 3, 4) },
            { 2006, (Row, 1, 0) }, { 1008, (Column, 0, 1) },
            { 2000, (Random, 1, 1) }, { 2008, (Random, 1, 1) },
            { 1001, (Fire, 1, 1) },
        };
    }
}
