using System.Collections.Generic;
using Games.Core.Match3;

namespace Games.Core.Battle.Rules
{
    /// <summary>Ô đích của hiệu ứng kỹ năng, tính từ các ô bị phá (chế độ Online: server chỉ gửi ô phá).</summary>
    public static class SkillTargets
    {
        /// <summary>
        /// Điểm neo của hiệu ứng kỹ năng từ các ô server phá (đã sắp, đã bỏ trùng): ô trên trái của từng vùng (lấy tham lam theo thứ
        /// tự ô), ô đầu của từng hàng hay cột. Kỹ năng phá ngẫu nhiên, kiếm lửa: không có điểm neo.
        /// </summary>
        public static List<int> Anchors(int skill, IReadOnlyList<int> cells)
        {
            var anchors = new List<int>();
            if (cells == null || cells.Count == 0 || !SkillBoardSpec.Pattern.TryGetValue(skill, out var p)) return anchors;
            const int n = Match3Spec.BoardSize;
            var set = new HashSet<int>(cells);
            switch (p.kind)
            {
                case SkillBoardSpec.Block:
                {
                    var covered = new HashSet<int>();
                    foreach (int a in cells)
                    {
                        if (covered.Contains(a) || a / n + p.h > n || a % n + p.w > n) continue;
                        bool full = true;
                        for (int dr = 0; dr < p.h && full; dr++)
                            for (int dc = 0; dc < p.w && full; dc++) full = set.Contains(a + dr * n + dc);
                        if (!full) continue;
                        anchors.Add(a);
                        for (int dr = 0; dr < p.h; dr++)
                            for (int dc = 0; dc < p.w; dc++) covered.Add(a + dr * n + dc);
                    }
                    break;
                }
                case SkillBoardSpec.Row:
                    for (int row = 0; row < n; row++)
                        if (set.Contains(row * n) && AllInLine(set, row * n, 1, n)) anchors.Add(row * n);
                    break;
                case SkillBoardSpec.Column:
                    for (int col = 0; col < n; col++)
                        if (set.Contains(col) && AllInLine(set, col, n, n)) anchors.Add(col);
                    break;
            }
            return anchors;
        }

        static bool AllInLine(HashSet<int> set, int start, int step, int n)
        {
            for (int i = 0; i < n; i++)
                if (!set.Contains(start + i * step)) return false;
            return true;
        }
    }
}
