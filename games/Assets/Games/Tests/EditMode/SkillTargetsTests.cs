using System.Linq;
using Games.Core.Battle.Rules;
using NUnit.Framework;

namespace Games.Tests
{
    // Điểm neo hiệu ứng kỹ năng dựng lại từ các ô server phá (Core/Battle/Rules/SkillTargets.cs).
    public class SkillTargetsTests
    {
        static int[] Row(int row) => Enumerable.Range(row * 8, 8).ToArray();
        static int[] Column(int col) => Enumerable.Range(0, 8).Select(r => r * 8 + col).ToArray();

        [Test]
        public void Block_anchors_are_the_top_left_cell_of_each_full_area()
        {
            CollectionAssert.AreEqual(new[] { 0, 20 }, SkillTargets.Anchors(1000, new[] { 0, 1, 8, 9, 20, 21, 28, 29 }));
            CollectionAssert.AreEqual(new[] { 0 }, SkillTargets.Anchors(1000, new[] { 0, 1, 2, 8, 9, 10 }), "vùng thiếu ô không có điểm neo");
            CollectionAssert.AreEqual(new[] { 9 }, SkillTargets.Anchors(1006, new[] { 9, 10, 11, 17, 18, 19, 25, 26, 27 }), "khối 3×3");
        }

        [Test]
        public void Row_and_column_anchor_on_their_first_cell_when_the_whole_line_is_broken()
        {
            CollectionAssert.AreEqual(new[] { 16 }, SkillTargets.Anchors(2006, Row(2)));
            CollectionAssert.IsEmpty(SkillTargets.Anchors(2006, Row(2).Take(7).ToArray()), "thiếu một ô của hàng");
            CollectionAssert.AreEqual(new[] { 3 }, SkillTargets.Anchors(1008, Column(3)));
        }

        [Test]
        public void Random_fire_unknown_and_empty_have_no_anchor()
        {
            CollectionAssert.IsEmpty(SkillTargets.Anchors(2000, new[] { 5, 40 }));
            CollectionAssert.IsEmpty(SkillTargets.Anchors(1001, new[] { 5 }));
            CollectionAssert.IsEmpty(SkillTargets.Anchors(9999, new[] { 0, 1, 8, 9 }));
            CollectionAssert.IsEmpty(SkillTargets.Anchors(1000, null));
            CollectionAssert.IsEmpty(SkillTargets.Anchors(1000, new int[0]));
        }
    }
}
