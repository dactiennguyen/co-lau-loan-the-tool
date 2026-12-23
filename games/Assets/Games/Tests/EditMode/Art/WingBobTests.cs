using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Nhún khi có cánh (docs/app/character-sprites.md#nhún-khi-có-cánh): dãy <c>ai</c> lấy từ giả lập <c>sqlp.a_()</c> 0x123c048 của game
    /// gốc (đứng, có cánh, bắt đầu <c>aq = 0, ap = 0</c>): 10 tick giữ, tick 11 lên 1, giữ 11 tick, tick 22 về.
    /// </summary>
    public class WingBobTests
    {
        static List<int> Run(WingBob bob, bool wings, MoveState state, int ticks)
        {
            var offsets = new List<int>();
            for (int i = 0; i < ticks; i++)
            {
                bob.Tick(wings, state);
                offsets.Add(bob.Offset);
            }
            return offsets;
        }

        [Test]
        public void Standing_with_wings_bobs_one_unit_up_every_eleven_ticks()
        {
            List<int> offsets = Run(new WingBob(), true, MoveState.Stand, 30);
            var native = new List<int>();
            for (int i = 1; i <= 30; i++) native.Add(i >= 11 && i <= 21 ? -1 : 0);
            Assert.AreEqual(native, offsets);
        }

        [Test]
        public void Without_wings_never_bobs()
        {
            Assert.That(Run(new WingBob(), false, MoveState.Stand, 40), Is.All.EqualTo(0));
        }

        [Test]
        public void Moving_keeps_the_offset_and_count_where_they_are()
        {
            var bob = new WingBob();
            Run(bob, true, MoveState.Stand, 15);
            Assert.AreEqual(-1, bob.Offset);
            Assert.That(Run(bob, true, MoveState.Run, 50), Is.All.EqualTo(-1), "đang bay đi: game giữ nguyên ai, aq");
            List<int> resumed = Run(bob, true, MoveState.Stand, 7);
            Assert.AreEqual(new[] { -1, -1, -1, -1, -1, -1, 0 }, resumed, "đứng lại thì đếm tiếp từ aq = 4");
        }
    }
}
