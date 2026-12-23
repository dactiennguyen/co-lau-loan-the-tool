using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Lucky;
using Games.Core.Snow;
using Games.Core.Spend;
using NUnit.Framework;

namespace Games.Tests
{
    public class SnowBoardTests
    {
        static SpendMilestone[] Rows(params (uint need, int status)[] rows) =>
            rows.Select((r, i) => new SpendMilestone((uint)i + 1, r.need, r.status, new LuckyCard[0])).ToArray();

        static SnowRecipe Recipe(ulong fee, params (uint item, uint qty)[] materials) =>
            new SnowRecipe(823, "Hộp", fee, 1, materials.Select(m => new LuckyCard(m.item, "", m.qty, false)).ToArray());

        [Test]
        public void Craftable_is_limited_by_the_scarcest_material_the_fee_and_the_cap()
        {
            var bag = new Dictionary<uint, long> { [819] = 7, [818] = 1503 };
            long Have(uint item) => bag.TryGetValue(item, out long n) ? n : 0;
            Assert.AreEqual(3, SnowBoard.Craftable(Recipe(0, (819, 2), (818, 1)), Have, _ => 0), "khăn 7 / 2");
            Assert.AreEqual(1, SnowBoard.Craftable(Recipe(10000, (819, 2)), Have, c => c == 1 ? 19999 : 0), "Xu khóa đủ một hộp");
            Assert.AreEqual(0, SnowBoard.Craftable(Recipe(0, (817, 1)), Have, _ => 0), "chưa có Người Tuyết Đỏ");
            Assert.AreEqual(1000, SnowBoard.Craftable(Recipe(0, (818, 1)), Have, _ => 0), "một lần nhiều nhất 1000 hộp");
        }

        [Test]
        public void Craftable_stops_at_the_limit_of_the_whole_event()
        {
            SnowRecipe r = Recipe(0, (818, 1));
            var limits = new[] { new SnowLimit(823, 990, 1000), new SnowLimit(824, 1200, 1000) };
            Assert.AreEqual(10, SnowBoard.Craftable(r, _ => 5000, _ => 0, SnowBoard.Limit(limits, 823)), "còn 10 hộp");
            Assert.AreEqual(3, SnowBoard.Craftable(r, _ => 3, _ => 0, SnowBoard.Limit(limits, 823)), "nguyên liệu ít hơn");
            Assert.AreEqual(0, SnowBoard.Craftable(r, _ => 5000, _ => 0, SnowBoard.Limit(limits, 824)), "giới hạn vừa hạ xuống dưới số đã chế");
            Assert.AreEqual(1000, SnowBoard.Craftable(r, _ => 5000, _ => 0, SnowBoard.Limit(limits, 900)), "hộp không giới hạn");
        }

        [TestCase(0u, 0)]
        [TestCase(4u, 0)]
        [TestCase(5u, 1)]
        [TestCase(30u, 3)]
        [TestCase(50u, 4)]
        public void Snowman_grows_with_each_of_four_milestones(uint built, int stage) =>
            Assert.AreEqual(stage, SnowBoard.Stage(new SnowInfo { Built = built, BuildRows = Rows((5, 0), (15, 0), (30, 0), (50, 0)) }));

        [Test]
        public void Snowman_is_finished_only_at_the_last_milestone_whatever_their_number()
        {
            SnowInfo At(uint built, int n) => new SnowInfo { Built = built, BuildRows = Rows(Enumerable.Range(1, n).Select(i => ((uint)i, 0)).ToArray()) };
            Assert.AreEqual(new[] { 0, 4 }, new[] { SnowBoard.Stage(At(0, 1)), SnowBoard.Stage(At(1, 1)) });
            Assert.AreEqual(new[] { 2, 4 }, new[] { SnowBoard.Stage(At(1, 2)), SnowBoard.Stage(At(2, 2)) });
            Assert.AreEqual(new[] { 1, 3, 4 }, new[] { SnowBoard.Stage(At(1, 8)), SnowBoard.Stage(At(7, 8)), SnowBoard.Stage(At(8, 8)) });
            Assert.AreEqual(0, SnowBoard.Stage(At(9, 0)), "chủ game bỏ hết mốc đắp");
        }

        [Test]
        public void Bar_runs_to_the_next_milestone()
        {
            SpendMilestone[] rows = Rows((50, 2), (200, 0));
            Assert.AreEqual((0.6f, "120 / 200"), (SnowBoard.Progress(rows, 120), SnowBoard.BarLine(rows, 120)));
            Assert.AreEqual((1f, "Đã đạt mọi mốc"), (SnowBoard.Progress(rows, 200), SnowBoard.BarLine(rows, 200)));
            Assert.IsFalse(SnowBoard.Ready(rows));
            Assert.IsTrue(SnowBoard.Ready(Rows((50, 1))));
        }

        [Test]
        public void Time_line_says_when_the_event_ends_then_when_the_npc_leaves()
        {
            DateTimeOffset now = DateTimeOffset.FromUnixTimeMilliseconds(1797872400000); // 00:00 22/12/2026 giờ Việt Nam
            var i = new SnowInfo { State = SnowState.Running, EndMs = 1797872400000 + 14 * 86400000L, CloseMs = 1797872400000 + 17 * 86400000L };
            string end = LuckyBoard.VnTime((long)i.EndMs), close = LuckyBoard.VnTime((long)i.CloseMs);
            Assert.AreEqual($"Kết thúc: {end} (còn 14 ngày)", SnowBoard.TimeLine(i, now));
            i.State = SnowState.Cleanup;
            Assert.AreEqual($"Đã hết sự kiện. Dùng nốt đồ, nhận quà tới {close} (còn 2 ngày)", SnowBoard.TimeLine(i, now.AddDays(15)));
        }

        [Test]
        public void Pick_up_takes_exactly_what_the_running_event_uses()
        {
            var i = new SnowInfo
            {
                State = SnowState.Running, SnowItem = 822, Token = new SnowToken(821, "", 0, false, 0, 0, 0), Recipes = new[] { Recipe(0, (819, 1), (820, 1)) },
            };
            CollectionAssert.AreEqual(new[] { true, true, true, true, false, false }, new uint[] { 819, 820, 821, 822, 817, 0 }.Select(id => SnowBoard.Collects(i, id)));
            i.State = SnowState.Cleanup;
            Assert.IsFalse(SnowBoard.Collects(i, 819), "hết sự kiện: theo Cài đặt như món khác");
        }
    }
}
