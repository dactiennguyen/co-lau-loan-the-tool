using Games.Core.Battle;
using Games.Core.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleBubbleTests
    {
        [Test]
        public void The_chat_bubble_sits_outside_the_speaker_and_clamps_to_the_stage()
        {
            int w = BattleBubble.Width(300, 700, 80);
            Assert.AreEqual(240, w);
            Assert.AreEqual(52, BattleBubble.Height(2));
            Assert.AreEqual(228, BattleBubble.Wrap(w));
            Assert.AreEqual((130, 348, 306, 397), BattleBubble.Place(300, 400, w, 52, 0, 983));
            Assert.AreEqual((710, 348, 766, 397), BattleBubble.Place(300, 400, w, 52, 1, 983));
            Assert.AreEqual((4, 348, 58, 397), BattleBubble.Place(52, 400, w, 52, 0, 983));
            Assert.AreEqual((739, 348, 1066, 397), BattleBubble.Place(600, 400, w, 52, 1, 983));
        }

        [Test]
        public void The_chat_bubble_lives_100_ticks_without_a_fade()
        {
            var m = new BattleBubble();
            m.Say("xin chào", 0);
            for (int i = 0; i < BattleLayoutSpec.Bubble.Life - 1; i++) m.Step();
            Assert.IsTrue(m.Visible);
            m.Step();
            Assert.IsFalse(m.Visible);
            m.Say("a", 0);
            m.Say("b", 0);
            Assert.AreEqual("b", m.Text);
        }
    }
}
