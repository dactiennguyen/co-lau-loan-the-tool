using System.Collections.Generic;
using Games.Core.Controls;
using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    public class StickTests
    {
        [Test]
        public void Gated_stick_press_still_sends_the_other_changed_bits()
        {
            var sent = new List<string>();
            var feed = new KeyFeed { Down = code => { sent.Add("+" + code); return code == AttackSpec.Key.Left; }, Up = code => sent.Add("-" + code) };
            feed.Stick(StickSpec.Right);
            Assert.IsTrue(feed.Stick(StickSpec.Left));
            CollectionAssert.AreEqual(new[] { "+96", "+97", "-96" }, sent, "sqct.f() 0x37b981c đi hết 4 bit: nhấn trái rồi nhả phải");
            feed.Stick(StickSpec.Right);
            CollectionAssert.AreEqual(new[] { "+96", "+97", "-96", "-97", "+96" }, sent, "bảng không kẹt: phải bấm lại được nhận");
        }

        [Test]
        public void Key_table_clear_drops_the_held_release_and_takes_a_new_press()
        {
            var sent = new List<string>();
            var feed = new KeyFeed { Down = code => { sent.Add("+" + code); return false; }, Up = code => sent.Add("-" + code) };
            feed.Stick(StickSpec.Up | StickSpec.Right);
            feed.Clear();
            feed.Stick(0);
            CollectionAssert.AreEqual(new[] { "+99", "+96" }, sent, "sqfr.d() 0xc8b954 đưa d[] về 0: nhả đang giữ bị bỏ (sqla.f cần d ≥ 2)");
            feed.Jump(true);
            feed.Jump(false);
            CollectionAssert.AreEqual(new[] { "+99", "+96", "+99", "-99" }, sent, "nút 99 bấm sau đó được nhận (sqla.e cần d = 0)");
        }
    }
}
