using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Net;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Ngôi sao "x2" dưới khung nhân vật (docs/app/hud-windows.md#ngôi-sao-x2-exp): chữ giờ như <c>sqhp.b(J)</c> 0xe1dcec, nhịp
    /// cập nhật như <c>sqhp.b_</c> 0xe1bdf4, chỗ đặt như <c>sqir.b</c> 0xed34a4 (88, 78, mỗi ô + 32), gói Effects của server → ngôi sao.
    /// </summary>
    public class HudEffectTests
    {
        const long Start = 1_000_000;

        [TearDown]
        public void End() => GameClock.Unfreeze();

        // Giả lập sqhp.b(J) 0xe1dcec (hp_fmt.py): giây khi ≤ 60, phút khi ≤ 60, giờ khi ≤ 24, không thì ngày; chia nguyên về 0.
        [TestCase(0L, "0s")]
        [TestCase(999L, "0s")]
        [TestCase(1_000L, "1s")]
        [TestCase(60_999L, "60s")]
        [TestCase(61_000L, "1m")]
        [TestCase(119_999L, "1m")]
        [TestCase(3_659_999L, "60m")]
        [TestCase(3_660_000L, "1h")]
        [TestCase(13_257_567L, "3h")]
        [TestCase(14_399_999L, "3h")]
        [TestCase(86_400_000L, "24h")]
        [TestCase(89_999_999L, "24h")]
        [TestCase(90_000_000L, "1d")]
        [TestCase(172_800_000L, "2d")]
        [TestCase(8_640_000_000L, "100d")]
        [TestCase(-1L, "0s")]
        [TestCase(-5_000L, "-5s")]
        public void Time_left_reads_like_the_game(long ms, string text)
        {
            Assert.AreEqual(text, HudLogic.EffectTime(ms));
        }

        // Giả lập sqhp.b_ (hp_tick.py, 200 ms mỗi tick): chữ đổi ở tick thứ 6 rồi mỗi 5 tick, theo giờ thật đã trôi, xuống cả số âm.
        [Test]
        public void Text_changes_on_the_sixth_tick_then_every_fifth_and_goes_below_zero()
        {
            var t = new HudEffectTimer(1_000, Start);
            Assert.AreEqual("1s", t.Text);
            var seen = new List<string>();
            for (int tick = 1; tick <= 16; tick++)
                if (t.Step(Start + tick * 200)) seen.Add(tick + ":" + t.Text);
            CollectionAssert.AreEqual(new[] { "6:0s", "11:-1s", "16:-2s" }, seen);
        }

        [Test]
        public void Star_shows_for_x2_exp_and_hides_without_effects()
        {
            GameClock.Freeze(0, Start);
            WithHud((hud, root) =>
            {
                Assert.AreEqual(0, hud.Effects.Count, "chưa có hiệu ứng: không vẽ");
                Assert.IsNull(Find(root, "Star"));

                hud.State.Effects.Set(new[] { X2(13_257_567) });
                hud.Refresh();
                Assert.AreEqual(1, hud.Effects.Count);
                Assert.AreEqual("3h", hud.Effects.TextAt(0));
                var star = (RectTransform)Find(root, "Star");
                Assert.AreEqual(new Vector2(88, -78) * HudStageSpec.Scale, star.anchoredPosition);
                Assert.AreEqual(new Vector2(32, 29) * HudStageSpec.Scale, star.sizeDelta);
                var time = (RectTransform)Find(root, "Time");
                Assert.AreEqual(new Vector2(88, -(78 + 29 + 0.5f)) * HudStageSpec.Scale, time.anchoredPosition, "chữ căn trái ở y + cao ảnh");
                Assert.AreEqual(TextAnchor.UpperLeft, time.GetComponent<Text>().alignment);

                hud.State.Effects.Set(new[] { X2(60_000), X2(120_000) });
                hud.Refresh();
                Assert.AreEqual(2, hud.Effects.Count);
                Assert.AreEqual(("60s", "2m"), (hud.Effects.TextAt(0), hud.Effects.TextAt(1)));
                var at = new List<Vector2>();
                foreach (Transform c in hud.Effects.Root)
                    if (c.name == "Star") at.Add(((RectTransform)c).anchoredPosition);
                CollectionAssert.AreEqual(new[] { new Vector2(88, -78) * HudStageSpec.Scale, new Vector2(88 + 32, -78) * HudStageSpec.Scale }, at,
                    "ô sau cách 32");

                hud.State.Effects.Set(new[] { new EffectState.TimedEffect { Kind = 2, MsLeft = 5_000 } });
                hud.Refresh();
                Assert.AreEqual(0, hud.Effects.Count, "loại chưa có ảnh: không vẽ");

                hud.State.Effects.Set(null);
                hud.Refresh();
                Assert.AreEqual(0, hud.Effects.Count);
                Assert.IsNull(Find(root, "Star"), "hết hiệu ứng: bỏ ngôi sao");
            });
        }

        // Như game gốc: gói mới dựng lại với giờ mới; vào bản đồ (sqir.J) dựng lại từ ms đã lưu lúc nhận gói, không trừ phần đã trôi.
        [Test]
        public void Refresh_keeps_the_countdown_and_map_entry_rebuilds_from_the_stored_ms()
        {
            GameClock.Freeze(0, Start);
            WithHud((hud, root) =>
            {
                hud.State.Effects.Set(new[] { X2(61_000) });
                hud.Refresh();
                Assert.AreEqual("1m", hud.Effects.TextAt(0));
                GameClock.Freeze(0, Start + 1_000);
                for (int i = 0; i < HudEffectSpec.TextAt; i++) hud.Effects.Step();
                Assert.AreEqual("60s", hud.Effects.TextAt(0));
                hud.Refresh();
                Assert.AreEqual("60s", hud.Effects.TextAt(0), "Refresh không có gói mới: giữ đồng hồ");
                hud.Show(null, null);
                Assert.AreEqual("1m", hud.Effects.TextAt(0), "vào bản đồ: dựng lại từ ms của gói");
            });
        }

        [Test]
        public void Online_effects_packet_becomes_the_star()
        {
            GameClock.Freeze(0, Start);
            var router = new PacketRouter();
            var character = new RemoteCharacter(router, (op, p) => true);
            var source = new RemoteWorldSource(character, null);
            void Push(params EffectRow[] rows) => router.Dispatch(new Frame(Opcodes.S2C.Effects, CharacterMessages.Effects(rows)));
            WithHud((hud, root) =>
            {
                HudState s = hud.State;
                source.Apply(s, null);
                hud.Refresh();
                Assert.AreEqual(0, hud.Effects.Count, "chưa có gói Effects");

                Push(new EffectRow(1, 200, 86_400_000));
                source.Apply(s, null);
                Assert.AreEqual(1, s.Effects.Active.Count);
                Assert.AreEqual((1, 86_400_000L), (s.Effects.Active[0].Kind, s.Effects.Active[0].MsLeft));
                int version = s.Effects.Version;
                hud.Refresh();
                Assert.AreEqual("24h", hud.Effects.TextAt(0));

                source.Apply(s, null);
                Assert.AreEqual(version, s.Effects.Version, "cùng gói: không dựng lại");

                Push(new EffectRow(1, 200, 1_800_000));
                source.Apply(s, null);
                Assert.AreEqual(version + 1, s.Effects.Version);
                hud.Refresh();
                Assert.AreEqual("30m", hud.Effects.TextAt(0), "gói mới (dùng thêm): giờ mới");

                Push();
                source.Apply(s, null);
                hud.Refresh();
                Assert.AreEqual(0, hud.Effects.Count, "server báo hết: bỏ ngôi sao");
            });
        }

        // Server remake gửi Effects rỗng đúng lúc x2 hết (game-server handlers/effects.rs); giữa hai tick sao vẫn có thể đếm tới
        // "0s"/số âm như sqhp.b_, gói tới thì ngôi sao tắt.
        [Test]
        public void Expiry_packet_from_the_server_removes_the_counted_down_star()
        {
            GameClock.Freeze(0, Start);
            var router = new PacketRouter();
            var character = new RemoteCharacter(router, (op, p) => true);
            var source = new RemoteWorldSource(character, null);
            void Push(params EffectRow[] rows) => router.Dispatch(new Frame(Opcodes.S2C.Effects, CharacterMessages.Effects(rows)));
            WithHud((hud, root) =>
            {
                Push(new EffectRow(1, 200, 1_000));
                source.Apply(hud.State, null);
                hud.Refresh();
                Assert.AreEqual("1s", hud.Effects.TextAt(0));
                GameClock.Freeze(0, Start + 2_000);
                for (int i = 0; i < HudEffectSpec.TextAt; i++) hud.Effects.Step();
                Assert.AreEqual("-1s", hud.Effects.TextAt(0), "chưa có gói: đếm xuống số âm như game gốc");

                Push();
                source.Apply(hud.State, null);
                hud.Refresh();
                Assert.AreEqual(0, hud.Effects.Count);
                Assert.IsNull(Find(root, "Star"));
            });
        }

        static EffectState.TimedEffect X2(long ms) => new EffectState.TimedEffect { Kind = HudEffectSpec.X2ExpKind, MsLeft = ms };

        static void WithHud(System.Action<WorldHud, Transform> body)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                body(hud, root.transform);
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform f)
                    return f;
            return null;
        }
    }
}
