using System.Collections.Generic;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class ChatBubbleTests
    {
        [Test]
        public void Bubble_anchor_is_an_integer_offset_from_the_hitbox_left()
        {
            Assert.AreEqual(10, ChatBubble.AnchorFromLeft(-2.5f), "m.a + 10 (quay trái)");
            Assert.AreEqual(19, ChatBubble.AnchorFromLeft(6.5f), "m.a + 19 (quay phải)");
            Assert.AreEqual(13, ChatBubble.AnchorFromLeft(0.5f), "m.a + 13 (thang)");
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
