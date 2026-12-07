using Games.Core.AutoFarm;
using NUnit.Framework;

namespace Games.Tests.EditMode
{
    // docs/app/auto-power-saver.md
    public sealed class PowerSaverTests
    {
        const int Delay = 60;
        const long Minute = 60_000;

        [Test]
        public void Shows_after_the_delay_without_touch_while_auto_runs()
        {
            var s = new PowerSaver();
            s.Tick(true, false, true, Delay, 1_000);
            Assert.IsFalse(s.Showing);
            Assert.IsTrue(s.KeepAwake);
            s.Tick(true, false, true, Delay, 1_000 + Minute - 1);
            Assert.IsFalse(s.Showing, "chưa đủ 1 phút");
            s.Tick(true, false, true, Delay, 1_000 + Minute);
            Assert.IsTrue(s.Showing);
        }

        [Test]
        public void Picture_in_picture_hides_the_saver_and_restarts_the_wait()
        {
            var s = new PowerSaver();
            s.Tick(true, false, true, Delay, 0);
            s.Tick(true, false, true, Delay, Minute);
            Assert.IsTrue(s.Showing);
            s.Tick(true, false, true, Delay, Minute + 1, pinned: true);
            Assert.IsFalse(s.Showing, "thu nhỏ vào cửa sổ nổi: bỏ màn đen");
            s.Tick(true, false, true, Delay, 10 * Minute, pinned: true);
            Assert.IsFalse(s.Showing, "đang ở cửa sổ nổi: không hiện dù lâu không chạm");
            Assert.IsTrue(s.KeepAwake);
            s.Tick(true, false, true, Delay, 10 * Minute + 1);
            Assert.IsFalse(s.Showing, "vừa phóng to lại: đếm từ lúc rời cửa sổ nổi");
            s.Tick(true, false, true, Delay, 11 * Minute);
            Assert.IsTrue(s.Showing);
        }

        [Test]
        public void A_touch_restarts_the_wait()
        {
            var s = new PowerSaver();
            s.Tick(true, false, true, Delay, 0);
            s.Tick(true, true, true, Delay, 50_000);
            s.Tick(true, false, true, Delay, Minute + 10_000);
            Assert.IsFalse(s.Showing, "chạm lúc 50 s: đếm lại từ đó");
            s.Tick(true, false, true, Delay, 50_000 + Minute);
            Assert.IsTrue(s.Showing);
        }

        [Test]
        public void The_wait_starts_when_auto_starts_not_at_an_old_touch()
        {
            var s = new PowerSaver();
            s.Tick(false, true, true, Delay, 0);
            s.Tick(false, false, true, Delay, 10 * Minute);
            Assert.IsFalse(s.Showing, "không tự động: không hiện");
            Assert.IsFalse(s.KeepAwake, "không tự động: để máy tự tắt màn");
            s.Tick(true, false, true, Delay, 10 * Minute);
            Assert.IsFalse(s.Showing, "vừa bật tự động: chờ đủ 1 phút từ lúc này");
            s.Tick(true, false, true, Delay, 11 * Minute);
            Assert.IsTrue(s.Showing);
        }

        [Test]
        public void Settings_turn_each_part_off()
        {
            var s = new PowerSaver();
            s.Tick(true, false, false, Delay, 0);
            Assert.IsFalse(s.KeepAwake, "bỏ ô Giữ màn hình sáng");
            s.Tick(true, false, true, 0, 0);
            s.Tick(true, false, true, 0, 100 * Minute);
            Assert.IsFalse(s.Showing, "Màn treo máy: Tắt");
            Assert.IsTrue(s.KeepAwake);
        }

        [Test]
        public void Touches_do_not_close_it_only_wake_does()
        {
            var s = new PowerSaver();
            s.Tick(true, false, true, Delay, 0);
            s.Tick(true, false, true, Delay, Minute);
            s.Tick(true, true, true, Delay, Minute + 1_000);
            Assert.IsTrue(s.Showing, "chạm không mở khoá");
            s.Wake(2 * Minute);
            s.Tick(true, false, true, Delay, 2 * Minute);
            Assert.IsFalse(s.Showing);
            s.Tick(true, false, true, Delay, 3 * Minute - 1);
            Assert.IsFalse(s.Showing, "mở khoá: đếm lại từ lúc mở");
            s.Tick(true, false, true, Delay, 3 * Minute);
            Assert.IsTrue(s.Showing);
        }

        [Test]
        public void Stays_when_auto_stops_but_lets_the_screen_sleep()
        {
            var s = new PowerSaver();
            s.Tick(true, false, true, Delay, 0);
            s.Tick(true, false, true, Delay, Minute);
            s.Tick(false, false, true, Delay, Minute + 1);
            Assert.IsTrue(s.Showing, "để người chơi đọc lý do dừng");
            Assert.IsFalse(s.KeepAwake);
        }

        [Test]
        public void A_key_unlock_keeps_swallowing_input_until_every_key_is_released()
        {
            var s = new PowerSaver();
            s.Tick(true, false, true, Delay, 0);
            s.Tick(true, false, true, Delay, Minute);
            Assert.IsTrue(s.SwallowsInput, "màn đang hiện");
            s.Wake(Minute + 1, byKey: true);
            s.Tick(true, true, true, Delay, Minute + 1);
            Assert.IsFalse(s.Showing);
            Assert.IsTrue(s.SwallowsInput, "phím mở khoá còn giữ: chưa tạm dừng tự động");
            s.Tick(true, true, true, Delay, Minute + 500);
            Assert.IsTrue(s.SwallowsInput, "vẫn giữ phím");
            s.Tick(true, false, true, Delay, Minute + 600);
            Assert.IsFalse(s.SwallowsInput, "nhả phím: chạm sau đó lại tạm dừng tự động như thường");
        }

        [Test]
        public void A_swipe_unlock_stops_swallowing_at_once()
        {
            var s = new PowerSaver();
            s.Tick(true, false, true, Delay, 0);
            s.Tick(true, false, true, Delay, Minute);
            s.Wake(Minute + 1);
            s.Tick(true, true, true, Delay, Minute + 1);
            Assert.IsFalse(s.SwallowsInput);
        }

        [Test]
        public void Delay_choices_and_fallback()
        {
            CollectionAssert.AreEqual(new[] { 0, 60, 180, 300 }, PowerSaverSpec.DelayChoices);
            Assert.AreEqual(60, PowerSaverSpec.DelaySeconds(PowerSaverSpec.DefaultDelayIndex));
            Assert.AreEqual(300, PowerSaverSpec.DelaySeconds(3));
            Assert.AreEqual(60, PowerSaverSpec.DelaySeconds(9), "ngoài bảng: mặc định");
            Assert.AreEqual(60, PowerSaverSpec.DelaySeconds(-1));
        }
    }
}
