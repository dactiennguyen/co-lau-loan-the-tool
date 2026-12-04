using Games.Core.Sound;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    // docs/app/sound-settings.md
    public sealed class SoundSettingsTests
    {
        static readonly string[] Keys =
        {
            "cllt.sound_on", "cllt.sound_music", "cllt.sound_effects", "cllt.sound_volume", "cllt.crit_vibrate", "cllt.notice_scale",
            "cllt.board_scale", "cllt.character_scale", "cllt.auto_keep_awake", "cllt.power_saver_delay",
        };
        readonly string[] _kept = new string[Keys.Length];

        [SetUp]
        public void SetUp()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                _kept[i] = PlayerPrefs.HasKey(Keys[i]) ? PlayerPrefs.GetString(Keys[i]) : null;
                PlayerPrefs.DeleteKey(Keys[i]);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < Keys.Length; i++)
                if (_kept[i] != null) PlayerPrefs.SetString(Keys[i], _kept[i]);
                else PlayerPrefs.DeleteKey(Keys[i]);
            PlayerPrefs.Save();
        }

        [Test]
        public void Levels_follow_the_three_switches_and_volume()
        {
            Assert.AreEqual(0.8f, SoundLevels.Effects(true, true, 80), 1e-6f);
            Assert.AreEqual(0, SoundLevels.Effects(false, true, 80), "Bật âm thanh tắt: không tiếng hiệu ứng");
            Assert.AreEqual(0, SoundLevels.Effects(true, false, 80));
            Assert.AreEqual(0.8f * SoundLevels.MusicGain, SoundLevels.Music(true, true, 80), 1e-6f);
            Assert.AreEqual(0, SoundLevels.Music(false, true, 80), "Bật âm thanh tắt: không nhạc");
            Assert.AreEqual(0, SoundLevels.Music(true, false, 100));
            Assert.AreEqual(0, SoundLevels.Effects(true, true, 0), "Âm lượng 0");
            Assert.AreEqual(1, SoundLevels.Effects(true, true, 250), 1e-6f, "kẹp ở 100");
            Assert.AreEqual(0, SoundLevels.ClampVolume(-5));
        }

        [Test]
        public void Prefs_default_on_at_80_and_are_saved()
        {
            Assert.IsTrue(HudPrefs.SoundOn);
            Assert.IsTrue(HudPrefs.MusicOn);
            Assert.IsTrue(HudPrefs.EffectsOn);
            Assert.AreEqual(SoundLevels.VolumeDefault, HudPrefs.Volume);
            HudPrefs.MusicOn = false;
            HudPrefs.Volume = 130;
            Assert.IsFalse(HudPrefs.MusicOn);
            Assert.AreEqual(100, HudPrefs.Volume, "lưu đã kẹp");
            Assert.AreEqual(0, HudPrefs.MusicLevel);
            Assert.AreEqual(1, HudPrefs.EffectsLevel, 1e-6f);
        }

        [Test]
        public void Music_track_follows_the_screen()
        {
            Assert.AreEqual(MusicTrack.Battle, GameMusic.TrackFor(new BattleScreen()));
            Assert.AreEqual(MusicTrack.Map, GameMusic.TrackFor(new WorldScreen()));
            Assert.AreEqual(MusicTrack.Title, GameMusic.TrackFor(new LoginScreen()));
            Assert.AreEqual("music_battle", GameMusic.Key(MusicTrack.Battle));
            Assert.IsNull(GameMusic.Key(MusicTrack.None));
            var art = Resources.Load<MapExtraArt>(Games.UI.Specs.MapExtraViewSpec.ArtResource);
            foreach (MusicTrack t in new[] { MusicTrack.Title, MusicTrack.Map, MusicTrack.Battle })
                Assert.IsNotNull(art.Sound(GameMusic.Key(t)), "MapExtraArt có bài " + GameMusic.Key(t));
        }

        [Test]
        public void Settings_window_switches_write_prefs()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                Assert.IsTrue(hud.Open("settings"));
                Assert.IsFalse(Exists(root.transform, "Check Tự nhặt rương rơi trong tầm"), "mục TỰ ĐỘNG đã bỏ khỏi Cài đặt");
                Press(root.transform, "Check Nhạc nền");
                Assert.IsFalse(HudPrefs.MusicOn);
                Press(root.transform, "Check Hiệu ứng");
                Assert.IsFalse(HudPrefs.EffectsOn);
                Image music = Find<Image>(root.transform, "Check Nhạc nền");
                Assert.AreEqual(1, music.color.a, 1e-6f);
                Sprite off = HudArt.Current != null ? HudArt.Current.Get(HudSettingsSpec.Check.Off) : null;
                if (off != null) Assert.AreSame(off, music.sprite, "ô tích xanh bo góc như cửa sổ Tự động (checkbox-0/1)");
                Text head = Find<Text>(root.transform, "ÂM THANH");
                Image line = Find<Image>(root.transform, "ÂM THANH Line");
                Assert.AreEqual(UiColor.Of(HudSettingsSpec.Header.Ink), head.color, "tiêu đề mục nâu vàng");
                Assert.Greater(line.rectTransform.anchoredPosition.x, head.rectTransform.anchoredPosition.x + head.preferredWidth * 0.5f,
                    "đường kẻ nằm sau chữ tiêu đề");
                Press(root.transform, "Check Bật âm thanh");
                Assert.IsFalse(HudPrefs.SoundOn);
                Assert.Less(music.color.a, 1, "tắt Bật âm thanh: hai ô dưới mờ");
                Press(root.transform, "Volume Minus");
                Assert.AreEqual(SoundLevels.VolumeDefault - 10, HudPrefs.Volume);
                Press(root.transform, "Check Rung máy khi chí mạng");
                Assert.IsTrue(HudPrefs.CritVibrate, "cùng tệp với ô rung máy trong trận");
                Press(root.transform, "Notice Minus");
                Assert.AreEqual(90, HudPrefs.NoticeScale);
                Assert.IsTrue(HudPrefs.KeepScreenOnInAuto, "mặc định giữ màn hình sáng khi tự động");
                Press(root.transform, "Check Giữ màn hình sáng khi tự động");
                Assert.IsFalse(HudPrefs.KeepScreenOnInAuto);
                Assert.AreEqual(1, HudPrefs.PowerSaverDelay, "mặc định 1 phút");
                Press(root.transform, "5 phút Tap");
                Assert.AreEqual(3, HudPrefs.PowerSaverDelay);
                Press(root.transform, "Tắt Tap");
                Assert.AreEqual(0, HudPrefs.PowerSaverDelay);
                Text id = Find<Text>(root.transform, "ID nhân vật");
                Text saverRow = Find<Text>(root.transform, "Màn treo máy");
                Assert.Less(id.rectTransform.anchoredPosition.y, saverRow.rectTransform.anchoredPosition.y, "TÀI KHOẢN dời xuống dưới TREO MÁY");
                HudPrefs.BoardScale = 70;
                Press(root.transform, "Mặc định");
                Assert.AreEqual(100, HudPrefs.NoticeScale);
                Assert.AreEqual(100, HudPrefs.BoardScale);
            }
            finally { Object.DestroyImmediate(canvas); }
        }

        static void Press(Transform root, string name)
        {
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
                if (b.name == name)
                {
                    b.onClick.Invoke();
                    return;
                }
            Assert.Fail("không thấy nút " + name);
        }

        static T Find<T>(Transform root, string name) where T : Component
        {
            foreach (T c in root.GetComponentsInChildren<T>(true))
                if (c.name == name) return c;
            Assert.Fail("không thấy " + name);
            return null;
        }

        static bool Exists(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return true;
            return false;
        }
    }
}
