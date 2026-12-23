using Games.Core.Skills;
using NUnit.Framework;

namespace Games.Tests
{
    public class SkillGridTests
    {
        // Bảng [phải, trái, xuống, lên] của com.g.t.sqex.c(i) chạy trong giả lập 05/12 (lưới dựng bằng sqex.a(sqon[]) 0x38c04b0):
        // docs/app/battle-skills.md#phím-trong-hộp-kỹ-năng.
        static readonly int[][] Nine =
        {
            new[] { 1, -1, 5, -1 }, new[] { 2, 0, 6, -1 }, new[] { 3, 1, 7, -1 }, new[] { 4, 2, 8, -1 }, new[] { 5, 3, -1, -1 },
            new[] { 6, 4, -1, 0 }, new[] { 7, 5, -1, 1 }, new[] { 8, 6, -1, 2 }, new[] { -1, 7, -1, 3 },
        };

        static readonly int[][] Seven =
        {
            new[] { 1, -1, 5, -1 }, new[] { 2, 0, 6, -1 }, new[] { 3, 1, -1, -1 }, new[] { 4, 2, -1, -1 }, new[] { 5, 3, -1, -1 },
            new[] { 6, 4, -1, 0 }, new[] { -1, 5, -1, 1 },
        };

        static readonly int[][] Four =
        {
            new[] { 1, -1, -1, -1 }, new[] { 2, 0, -1, -1 }, new[] { 3, 1, -1, -1 }, new[] { -1, 2, -1, -1 },
        };

        [Test]
        public void Neighbours_match_the_table_the_original_grid_builds()
        {
            foreach (int[][] table in new[] { Nine, Seven, Four })
                for (int i = 0; i < table.Length; i++)
                    for (int m = 0; m < 4; m++)
                        Assert.AreEqual(table[i][m], SkillGrid.Neighbour(i, table.Length, (SkillGridMove)m), $"{table.Length} kỹ năng, ô {i}, hướng {(SkillGridMove)m}");
        }

        [Test]
        public void Columns_are_at_most_five()
        {
            Assert.AreEqual(4, SkillGrid.Columns(4));
            Assert.AreEqual(5, SkillGrid.Columns(9));
            Assert.AreEqual(1, SkillGrid.Columns(0));
            Assert.AreEqual(-1, SkillGrid.Neighbour(0, 0, SkillGridMove.Right));
        }
    }
}
