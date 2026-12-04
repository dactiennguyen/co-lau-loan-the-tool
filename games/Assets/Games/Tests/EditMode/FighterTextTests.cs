using Games.Core.Battle;
using Games.Core.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class FighterTextTests
    {
        [Test]
        public void Fighter_text_lives_twenty_steps_rises_and_keeps_its_spawn_anchor()
        {
            Assert.AreEqual((274, 359), FighterText.Anchor(232, 339, 84), "sqeb.a(ZZ): (G.d_ + G.m/2, G.l + 20)");
            Assert.AreEqual((274, 359), FighterText.Anchor(232, 339, 85), "nửa chia nguyên");
            var t = new FighterText();
            Assert.IsTrue(t.Set(BattleFighterSpec.Fx.Miss, 274, 359, false));
            for (int i = 1; i <= BattleFighterSpec.Fx.TextTicks; i++)
            {
                t.Step();
                Assert.IsTrue(t.Showing, "bước " + i);
                Assert.AreEqual(359 - i, t.DrawY);
                Assert.AreEqual(274, t.X);
            }
            t.Step();
            Assert.IsFalse(t.Showing);
        }

        [Test]
        public void Miss_and_block_text_wait_for_the_old_text_but_revive_replaces_it()
        {
            var t = new FighterText();
            t.Set(BattleFighterSpec.Fx.Miss, 274, 359, false);
            t.Step();
            Assert.IsFalse(t.Set(BattleFighterSpec.Fx.Block, 300, 300, false), "!p.b() mới ghi");
            Assert.AreEqual((BattleFighterSpec.Fx.Miss, 274, 1), (t.Key, t.X, t.Age));
            Assert.IsTrue(t.Set(BattleFighterSpec.Fx.Revive, 280, 360, true), "sqa.a(String) không xét p.b()");
            Assert.AreEqual((BattleFighterSpec.Fx.Revive, 280, 360, 0), (t.Key, t.X, t.Y, t.Age));
        }
    }
}
