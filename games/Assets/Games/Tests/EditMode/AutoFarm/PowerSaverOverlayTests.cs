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
