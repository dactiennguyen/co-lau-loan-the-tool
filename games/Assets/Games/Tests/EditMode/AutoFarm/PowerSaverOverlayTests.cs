using System.Collections.Generic;
using Games.Core.AutoFarm;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    // docs/app/auto-power-saver.md
    public sealed class PowerSaverOverlayTests
    {
        static readonly string[] Keys = { "cllt.auto_keep_awake", "cllt.power_saver_delay" };
        readonly string[] _kept = new string[Keys.Length];
        GameObject _main;

        [SetUp]
        public void SetUp()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                _kept[i] = PlayerPrefs.HasKey(Keys[i]) ? PlayerPrefs.GetString(Keys[i]) : null;
                PlayerPrefs.DeleteKey(Keys[i]);
            }
            _main = new GameObject("UI", typeof(RectTransform), typeof(Canvas));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_main);
            GameObject saver = GameObject.Find("Power Saver");
            if (saver != null) Object.DestroyImmediate(saver);
            Application.targetFrameRate = AppSpec.TargetFrameRate;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            AudioListener.volume = 1;
            for (int i = 0; i < Keys.Length; i++)
                if (_kept[i] != null) PlayerPrefs.SetString(Keys[i], _kept[i]);
                else PlayerPrefs.DeleteKey(Keys[i]);
            PlayerPrefs.Save();
        }

        static AutoFarmController Running()
        {
            var farm = new AutoFarmController(new FakeAutoTransport());
            farm.Begin(new AutoSettings { Mobs = new List<int> { 7 } }, 5, 0);
            farm.OnStatus(new AutoStatus { Kind = AutoMessages.Start, Running = true, LeftMs = 3_723_000, Level = 10 }, 0);
            Assert.AreEqual(AutoFarmPhase.Seeking, farm.Phase);
            return farm;
        }

        // docs/app/auto-fight-original.md#đánh-hộ
        [Test]
        public void Assisting_keeps_the_screen_on_without_the_black_cover()
        {
            var overlay = new PowerSaverOverlay(new AutoFarmController(new FakeAutoTransport()), _main.GetComponent<Canvas>());
            overlay.Tick(1, 0, false, assisting: true);
            Assert.IsTrue(overlay.KeepAwake, "đánh hộ: máy không tự tắt màn");
            overlay.Tick(1, 600_000, false, assisting: true);
            Assert.IsFalse(overlay.Showing, "không phủ màn treo máy");
            overlay.Tick(1, 601_000, false);
            Assert.IsFalse(overlay.KeepAwake, "hết trận thì thôi");
            HudPrefs.KeepScreenOnInAuto = false;
            overlay.Tick(1, 602_000, false, assisting: true);
            Assert.IsFalse(overlay.KeepAwake, "theo ô Giữ màn hình sáng của Cài đặt");
        }

        // Đứt mạng lúc tự động: để máy tự tắt màn lúc đang nối lại thì game dừng, không nối lại được.
        [Test]
        public void Reconnecting_keeps_the_screen_on_and_says_so_on_the_cover()
        {
            AutoFarmController farm = Running();
            var overlay = new PowerSaverOverlay(farm, _main.GetComponent<Canvas>());
            overlay.Tick(1, 0, false);
            overlay.Tick(1, 60_000, false);
            Assert.IsTrue(overlay.Showing);
            farm.Suspend(61_000);
            overlay.Tick(1, 61_000, false, returning: true);
            Assert.IsTrue(overlay.KeepAwake);
            Assert.AreEqual("Mất kết nối, đang kết nối lại...", Find(GameObject.Find("Power Saver"), "Status").text);
            overlay.Tick(1, 62_000, false);
            Assert.IsFalse(overlay.KeepAwake, "thôi nối lại thì máy được tắt màn");
        }

        [Test]
        public void Covers_every_screen_after_a_minute_and_unlocks()
        {
            AutoFarmController farm = Running();
            Canvas main = _main.GetComponent<Canvas>();
            var overlay = new PowerSaverOverlay(farm, main);
            overlay.Tick(1, 0, false);
            Assert.IsFalse(overlay.Showing);
            Assert.IsTrue(overlay.KeepAwake, "mặc định giữ màn hình sáng khi tự động");
            overlay.Tick(1, 60_000, false);
            Assert.IsTrue(overlay.Showing, "mặc định 1 phút không chạm");
            Assert.IsFalse(main.enabled, "thôi vẽ canvas chính");
            Assert.AreEqual(PowerSaverSpec.FrameRate, Application.targetFrameRate);
            GameObject saver = GameObject.Find("Power Saver");
            Assert.IsNotNull(saver);
            Assert.Greater(saver.GetComponent<Canvas>().sortingOrder, main.sortingOrder);
            Assert.AreEqual("Đang tự động - còn <color=#6fc7f2>1:01:03</color>", Find(saver, "Status").text, "dòng giờ như thanh tự động, đã trôi 1 phút");
            Assert.AreEqual("07:01", Find(saver, "Clock").text, "giờ Việt Nam");
            Assert.AreEqual("Đã đánh <color=#7ed957>0</color> trận, thua <color=#aaaaaa>0</color>", Find(saver, "Count").text, "chưa thua thì số không đỏ");

            farm.Phase = AutoFarmPhase.Seeking;
            Assert.IsTrue(farm.EnteredBattle());
            farm.LeftBattle(true, 60_000);
            overlay.Tick(1, 60_000, true);
            Assert.IsTrue(overlay.Showing, "chạm không mở khoá");
            Assert.AreEqual("Đã đánh <color=#7ed957>1</color> trận, thua <color=#ff6b5e>1</color>", Find(saver, "Count").text);

            farm.StopWith("Thua 1 trận", 60_000);
            overlay.Tick(1, 60_000, false);
            Assert.IsTrue(overlay.Showing);
            Assert.IsFalse(overlay.KeepAwake, "dừng rồi thì để máy tự tắt màn");
            Assert.AreEqual("Đã dừng tự động: Thua 1 trận", Find(saver, "Status").text);
            Assert.AreEqual(UiColor.Of(PowerSaverViewSpec.StoppedInk), Find(saver, "Status").color);

            overlay.Unlock();
            overlay.Tick(1, 61_000, false);
            Assert.IsFalse(overlay.Showing);
            Assert.IsTrue(main.enabled);
            Assert.AreEqual(AppSpec.TargetFrameRate, Application.targetFrameRate);
            Assert.IsFalse(saver.activeSelf);
        }

        [Test]
        public void Small_window_is_silent_at_30_fps_and_repeats_why_auto_stopped()
        {
            AutoFarmController farm = Running();
            var said = new List<string>();
            var overlay = new PowerSaverOverlay(farm, _main.GetComponent<Canvas>(), notify: said.Add);
            overlay.Tick(1, 0, false);
            Assert.AreEqual(1, AudioListener.volume);
            overlay.Tick(1, 60_000, false);
            Assert.AreEqual(PowerSaverSpec.FrameRate, Application.targetFrameRate, "màn treo máy đang hiện");
            overlay.Tick(1, 61_000, false, pinned: true);
            Assert.IsFalse(overlay.Showing);
            Assert.AreEqual(0, AudioListener.volume, "không chồng tiếng lên app khác");
            Assert.AreEqual(PowerSaverSpec.PinnedFrameRate, Application.targetFrameRate);
            overlay.Tick(1, 62_000, false);
            Assert.AreEqual(1, AudioListener.volume);
            Assert.AreEqual(AppSpec.TargetFrameRate, Application.targetFrameRate);
            CollectionAssert.IsEmpty(said, "tự động còn chạy thì không báo gì");

            overlay.Tick(1, 63_000, false, pinned: true);
            farm.StopWith("Thua 1 trận", 63_500);
            overlay.Tick(1, 64_000, false, pinned: true);
            CollectionAssert.IsEmpty(said);
            overlay.Tick(1, 65_000, false);
            CollectionAssert.AreEqual(new[] { "Đã dừng tự động: Thua 1 trận" }, said, "phóng to lại thì nhắc lý do");
            overlay.Tick(1, 66_000, false, pinned: true);
            overlay.Tick(1, 67_000, false);
            Assert.AreEqual(1, said.Count, "chỉ nhắc một lần");
        }

        [Test]
        public void A_refused_start_keeps_the_reason()
        {
            var farm = new AutoFarmController(new FakeAutoTransport());
            farm.Begin(new AutoSettings { Mobs = new List<int> { 7 } }, 5, 0);
            farm.OnStatus(new AutoStatus { Kind = AutoMessages.Start, Running = false, Text = "Hết giờ tự động", Level = 10 }, 0);
            Assert.IsFalse(farm.Active);
            Assert.AreEqual("Hết giờ tự động", farm.StopReason);
        }

        // docs/app/auto-power-saver.md#vuốt-home-không-tạm-dừng
        [TestCase(2400, 1080, 1200, 4, true, TestName = "Edge: bottom, landscape")]
        [TestCase(2400, 1080, 2390, 500, true, TestName = "Edge: right, landscape")]
        [TestCase(2400, 1080, 10, 500, true, TestName = "Edge: left, landscape")]
        [TestCase(1080, 2400, 540, 4, true, TestName = "Edge: bottom, portrait")]
        [TestCase(2400, 1080, 1200, 1076, false, TestName = "Edge: top counts at once")]
        [TestCase(2400, 1080, 1200, 540, false, TestName = "Edge: middle counts at once")]
        public void System_swipes_do_not_count_as_the_player(int w, int h, int x, int y, bool waits)
        {
            var screen = new Vector2(w, h);
            Vector2 at = new Vector2(x, y), centre = screen / 2;
            var touch = new AutoTouch();
            Assert.AreEqual(!waits, touch.Counts(0, TouchPhase.Began, at, screen, 10));
            Assert.AreEqual(waits, touch.Waiting(0));
            if (!waits) return;
            Assert.IsFalse(touch.Counts(0, TouchPhase.Moved, centre, screen, 10.1));
            Assert.IsFalse(touch.Counts(0, TouchPhase.Canceled, centre, screen, 10.2), "vuốt về Home: hệ thống huỷ");
            Assert.IsFalse(touch.Waiting(0));
            touch.Counts(0, TouchPhase.Began, at, screen, 11);
            Assert.IsFalse(touch.Counts(0, TouchPhase.Ended, centre, screen, 11.2), "vuốt hiện thanh điều hướng");
            touch.Counts(0, TouchPhase.Began, at, screen, 12);
            Assert.IsTrue(touch.Counts(0, TouchPhase.Ended, at + Vector2.one, screen, 12.1), "chạm tại chỗ là của người chơi");
            touch.Counts(0, TouchPhase.Began, at, screen, 13);
            Assert.IsTrue(touch.Counts(0, TouchPhase.Moved, centre, screen, 13.6), "giữ lâu (kéo cần ảo) là của người chơi");
            Assert.IsFalse(touch.Counts(0, TouchPhase.Began, at, screen, 14, onBar: true));
            Assert.IsFalse(touch.Counts(0, TouchPhase.Stationary, at, screen, 15), "ngón mới trên thanh tự động không dính lần chờ cũ");
            touch.Counts(0, TouchPhase.Began, at, screen, 16);
            touch.Clear();
            Assert.IsFalse(touch.Counts(0, TouchPhase.Ended, at, screen, 16.1));
        }

        [Test]
        public void Settings_turn_it_off()
        {
            HudPrefs.KeepScreenOnInAuto = false;
            HudPrefs.PowerSaverDelay = 0;
            var overlay = new PowerSaverOverlay(Running(), _main.GetComponent<Canvas>());
            overlay.Tick(1, 0, false);
            overlay.Tick(1, 3_600_000, false);
            Assert.IsFalse(overlay.KeepAwake);
            Assert.IsFalse(overlay.Showing);
        }

        static Text Find(GameObject root, string name)
        {
            foreach (Text t in root.GetComponentsInChildren<Text>(true))
                if (t.name == name) return t;
            Assert.Fail("không thấy " + name);
            return null;
        }
    }
}
