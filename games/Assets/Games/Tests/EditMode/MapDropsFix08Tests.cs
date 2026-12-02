using System.Collections.Generic;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class MapDropsFix08Tests
    {
        static MapLayout Floor()
        {
            const int rows = 20, cols = 40;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[13 * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static GroundDrop Drop(int y, int seconds = 600, long born = 0) =>
            new GroundDrop(new GroundDropRecord { Uid = "u1", ItemId = 415, Seconds = seconds, X = 1000, Y = y }, born, 1);

        [Test]
        public void Chest_sits_with_its_bottom_on_y_and_bounces_like_sqhg()
        {
            GroundDrop d = Drop(618);
            Assert.AreEqual((1000, 591, 38, 27), (d.A, d.B, d.C, d.D), "a_(x, y − D), itemchest bậc 2: 76 × 55 / 2 = 38 × 27 (qje2t.py)");
            var ys = new List<int>();
            for (int t = 0; t < 9; t++)
            {
                d.Tick(null, 0);
                ys.Add(d.B);
            }
            CollectionAssert.AreEqual(new[] { 587, 584, 582, 581, 581, 582, 584, 587, 591 }, ys, "giả lập hg.py tick 0–8");
            d.Tick(null, 0);
            Assert.AreEqual(595, d.B, "rơi +4 mỗi tick (trần 4)");
        }

        [Test]
        public void Chest_comes_back_to_the_ground_it_dropped_on()
        {
            GroundDrop d = Drop(13 * 48);
            for (int t = 0; t < 30; t++) d.Tick(Floor(), 0);
            Assert.AreEqual((DropSpec.PhaseRest, 13 * 48 - 27), (d.Phase, d.B));
        }

        [Test]
        public void Chest_blinks_every_tick_in_its_last_second_and_goes_at_u_plus_1()
        {
            GroundDrop d = Drop(618, 600, 0);
            d.Tick(null, 599_999);
            Assert.IsTrue(d.Visible, "h 599 < u: hiện");
            d.Tick(null, 600_000);
            Assert.IsFalse(d.Visible, "h 600 = u: đảo");
            d.Tick(null, 600_040);
            Assert.IsTrue(d.Visible, "đảo mỗi tick");
            d.Tick(null, 600_999);
            Assert.IsFalse(d.Visible);
            Assert.IsFalse(d.Gone);
            d.Tick(null, 601_000);
            Assert.IsTrue(d.Gone, "h 601 = u + 1: xoá (hft.py)");
        }

        [Test]
        public void Focus_mark_is_bottom_centre_six_above_the_chest()
        {
            GroundDrop d = Drop(618);
            Assert.AreEqual((1019, 585), d.Focus, "(A + C/2, B − sqjp.a(4))");
        }

        [Test]
        public void Bubble_is_200_wide_wraps_at_184_and_grows_by_line_height()
        {
            float W(string s) => s.Length * 10;
            List<string> one = ChatBubble.Wrap("xin chao", W, 184);
            Assert.AreEqual(1, one.Count);
            List<string> three = ChatBubble.Wrap("aaaaaaaaa bbbbbbbbb ccccccccc ddddddddd", W, 184);
            CollectionAssert.AreEqual(new[] { "aaaaaaaaa", "bbbbbbbbb", "ccccccccc", "ddddddddd" }, three);
            Assert.AreEqual((400, 271, 200, 29), ChatBubble.Frame(500, 300, 1, 17), "giả lập knd3.py: neo (500, 300), cao dòng 17");
            Assert.AreEqual((400, 254, 200, 46), ChatBubble.Frame(500, 300, 2, 17));
            Assert.AreEqual((500, 299), ChatBubble.Tail(500, 300), "sqkn.a_ 0x1089768: sql.a(Texture, x, y − 1, 0), neo 0 = trên-trái (sql.a 0x2580be0: Batch.draw(t, 500, −311))");
            Assert.AreEqual((408, 277, 184), ChatBubble.TextBox(400, 271), "chữ ở (trái + 8, đỉnh + 6), rộng e − 16, căn giữa");
        }

        [Test]
        public void Bubble_lives_65_ticks_and_queues_at_most_5()
        {
            var b = new ChatBubble();
            b.Say("1");
            b.Tick();
            Assert.AreEqual("1", b.Text);
            int shown = 1;
            while (b.Text != null) { b.Tick(); if (b.Text != null) shown++; }
            Assert.AreEqual(ChatBubbleSpec.Ticks, shown, "65 tick, hết thì mất ngay");
            for (int i = 1; i <= 7; i++) b.Say(i.ToString());
            Assert.AreEqual(5, b.Queued, "tối đa 5 câu, bỏ câu cũ nhất");
            b.Tick();
            Assert.AreEqual("3", b.Text);
        }

        [Test]
        public void Bubble_variant_self_clan_other()
        {
            Assert.AreEqual(ChatBubbleSpec.Self, ChatBubble.Variant(true, 1, 0));
            Assert.AreEqual(ChatBubbleSpec.Clan, ChatBubble.Variant(false, 7, 7));
            Assert.AreEqual(ChatBubbleSpec.Other, ChatBubble.Variant(false, 7, 8));
            Assert.AreEqual(ChatBubbleSpec.Other, ChatBubble.Variant(false, 0, 0), "không sứ quân thì không tính cùng nhóm");
        }
    }
}
