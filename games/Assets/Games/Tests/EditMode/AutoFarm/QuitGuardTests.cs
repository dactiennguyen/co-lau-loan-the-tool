using Games.Core.AutoFarm;
using NUnit.Framework;

namespace Games.Tests.EditMode
{
    // docs/app/auto-power-saver.md#máy-tính-bấm-x-khi-đang-tự-động
    public sealed class QuitGuardTests
    {
        [Test]
        public void Quits_at_once_on_phones_or_without_auto()
        {
            var g = new QuitGuard();
            Assert.AreEqual(QuitDecision.Quit, g.OnQuitRequest(false, true), "điện thoại");
            Assert.AreEqual(QuitDecision.Quit, g.OnQuitRequest(true, false), "máy tính, tự động tắt");
            Assert.IsFalse(g.Asking);
        }

        [Test]
        public void Asks_once_while_auto_is_on()
        {
            var g = new QuitGuard();
            Assert.AreEqual(QuitDecision.Ask, g.OnQuitRequest(true, true));
            Assert.IsTrue(g.Asking);
            Assert.AreEqual(QuitDecision.Wait, g.OnQuitRequest(true, true), "bấm X lần nữa khi hộp đang hiện");
        }

        [Test]
        public void Hide_closes_the_box_and_the_next_x_asks_again()
        {
            var g = new QuitGuard();
            g.OnQuitRequest(true, true);
            g.Closed();
            Assert.IsFalse(g.Asking);
            Assert.AreEqual(QuitDecision.Ask, g.OnQuitRequest(true, true));
        }

        [Test]
        public void Allowed_quit_never_asks()
        {
            var g = new QuitGuard();
            g.OnQuitRequest(true, true);
            g.Allow();
            Assert.IsFalse(g.Asking);
            Assert.AreEqual(QuitDecision.Quit, g.OnQuitRequest(true, true), "đã chọn Tắt hẳn");
            var own = new QuitGuard();
            own.Allow();
            Assert.AreEqual(QuitDecision.Quit, own.OnQuitRequest(true, true), "game tự thoát (đổi màn dọc/ngang)");
        }
    }
}
