using System.Collections.Generic;
using Games.Core.Chat;
using NUnit.Framework;

namespace Games.Tests
{
    // Số chờ: kịch bản giả lập com.g.o.sqi (captures/evidence-notice-0512/t6_scen.out), docs/app/hud-windows.md#thanh-tin-chạy-comgosqi.
    public class NoticeTickerTests
    {
        const float Dt = 1f / 60;
        const int Inner = 448; // thanh 560 − 112

        /// <summary>Mỗi chuỗi rộng đúng số ghi trong bảng, không có thì 10 px mỗi ký tự.</summary>
        static NoticeTicker Ticker(Dictionary<string, int> widths = null) =>
            new NoticeTicker(s => widths != null && widths.TryGetValue(s, out int w) ? w : s.Length * 10);

        /// <summary>Chạy tới khi hết tin đang hiện; trả số giây.</summary>
        static float RunCurrent(NoticeTicker t)
        {
            NoticeLine first = t.Current;
            float time = 0;
            while (t.Current == first && time < 60)
            {
                t.Tick(Dt, Inner);
                time += Dt;
            }
            return time;
        }

        [Test]
        public void A_short_message_fades_in_holds_4_s_and_fades_out_in_4_45_s()
        {
            NoticeTicker t = Ticker();
            t.Add(NoticeKind.System, "BOSS đang ở Tam Khê");
            t.Tick(0, Inner);
            Assert.AreEqual(NoticePhase.FadeIn, t.Phase);
            Assert.AreEqual(4.45f, RunCurrent(t), 2 * Dt);
            Assert.IsNull(t.Current);
        }

        [Test]
        public void A_waiting_message_cuts_the_hold_to_2_5_s_and_starts_the_same_frame()
        {
            NoticeTicker t = Ticker();
            t.Add(NoticeKind.System, "một");
            t.Add(NoticeKind.System, "hai");
            t.Tick(0, Inner);
            Assert.AreEqual(2.95f, RunCurrent(t), 2 * Dt);
            Assert.AreEqual("hai", t.Current.Body);
            Assert.AreEqual(1f, t.BackgroundAlpha, "nền không tắt giữa hai tin");
        }

        [Test]
        public void A_message_arriving_mid_hold_ends_the_hold_at_0_2_plus_2_5_s()
        {
            NoticeTicker t = Ticker();
            t.Add(NoticeKind.System, "một");
            float time = 0;
            while (time < 1)
            {
                t.Tick(Dt, Inner);
                time += Dt;
            }
            t.Add(NoticeKind.System, "hai");
            while (t.Phase == NoticePhase.Hold)
            {
                t.Tick(Dt, Inner);
                time += Dt;
            }
            Assert.AreEqual(2.7f, time, 2 * Dt);
        }

        [Test]
        public void A_long_message_scrolls_at_60_px_s_to_its_end_then_holds_and_fades()
        {
            NoticeTicker t = Ticker(new Dictionary<string, int> { ["dài"] = 700 });
            t.Add(NoticeKind.System, "dài");
            t.Tick(0, Inner);
            // j = 700 − 448 = 252: 0,2 + 1,5 + 4,2 + 1,5 + 0,25.
            float time = 0;
            float maxOffset = 0;
            while (t.Current != null && time < 60)
            {
                t.Tick(Dt, Inner);
                time += Dt;
                if (t.Current != null) maxOffset = System.Math.Max(maxOffset, t.Offset);
                if (t.Phase == NoticePhase.Scroll) Assert.LessOrEqual(t.Offset, 252);
            }
            Assert.AreEqual(7.65f, time, 2 * Dt);
            Assert.AreEqual(252, maxOffset);
        }

        [Test]
        public void Fade_out_keeps_the_offset_where_the_text_stopped()
        {
            NoticeTicker t = Ticker(new Dictionary<string, int> { ["dài"] = 700 });
            t.Add(NoticeKind.System, "dài");
            while (t.Phase != NoticePhase.FadeOut) t.Tick(Dt, Inner);
            Assert.AreEqual(252, t.Offset);
            Assert.Less(t.TextAlpha, 1f);
        }

        [Test]
        public void Prefix_counts_toward_the_overflow()
        {
            NoticeTicker t = Ticker(new Dictionary<string, int> { ["@n: "] = 49, ["dài"] = 700 });
            t.Add(NoticeKind.World, "dài", "@n: ");
            while (t.Phase != NoticePhase.HoldTail) t.Tick(Dt, Inner);
            Assert.AreEqual(301, t.Offset);
        }

        [Test]
        public void System_and_arena_go_before_world_and_private_but_never_cut_the_current_one()
        {
            NoticeTicker t = Ticker();
            t.Add(NoticeKind.World, "w1");
            t.Add(NoticeKind.World, "w2");
            t.Add(NoticeKind.World, "w3");
            t.Tick(0.5f, Inner);
            t.Add(NoticeKind.System, "SYS");
            var order = new List<string> { t.Current.Body };
            for (int i = 0; i < 2000 && t.Current != null; i++)
            {
                t.Tick(Dt, Inner);
                if (t.Current != null && t.Current.Body != order[order.Count - 1]) order.Add(t.Current.Body);
            }
            CollectionAssert.AreEqual(new[] { "w1", "SYS", "w2", "w3" }, order);
        }

        [Test]
        public void Each_queue_keeps_the_newest_ten()
        {
            NoticeTicker t = Ticker();
            for (int i = 0; i < 12; i++) t.Add(NoticeKind.World, "W" + i.ToString("00"));
            Assert.AreEqual(10, t.Waiting);
            t.Tick(0, Inner);
            Assert.AreEqual("W02", t.Current.Body);
        }

        [Test]
        public void Text_is_cleaned_empty_is_dropped_and_duplicates_stay()
        {
            NoticeTicker t = Ticker();
            Assert.IsFalse(t.Add(NoticeKind.System, " \r\n\t "));
            Assert.IsTrue(t.Add(NoticeKind.System, " a\r\nb\tc\nd "));
            Assert.IsTrue(t.Add(NoticeKind.System, "a b c d"));
            Assert.AreEqual(2, t.Waiting);
            t.Tick(0, Inner);
            Assert.AreEqual("a b c d", t.Current.Body);
        }

        [Test]
        public void Background_fades_in_and_out_over_0_2_s()
        {
            NoticeTicker t = Ticker();
            t.Add(NoticeKind.System, "x");
            t.Tick(0.1f, Inner);
            Assert.AreEqual(0.5f, t.BackgroundAlpha, 1e-4);
            RunCurrent(t);
            float a = t.BackgroundAlpha;
            t.Tick(0.1f, Inner);
            Assert.AreEqual(a - 0.5f, t.BackgroundAlpha, 1e-4);
            t.Tick(1, Inner);
            Assert.AreEqual(0f, t.BackgroundAlpha);
            t.Reset();
            Assert.IsNull(t.Current);
        }

        [Test]
        public void Layout_matches_the_emulated_1068_by_500_stage()
        {
            Assert.AreEqual((254, 4, 560), NoticeTicker.Layout(1068, battle: true, portrait: false, safeTop: 0));
            Assert.AreEqual((253, 4, 560), NoticeTicker.Layout(1067, battle: true, portrait: false, safeTop: 0));
            Assert.AreEqual((262, 108, 560), NoticeTicker.Layout(1068, battle: false, portrait: false, safeTop: 0));
            Assert.AreEqual((250, 4, 494), NoticeTicker.Layout(760, battle: true, portrait: false, safeTop: 0));
            Assert.AreEqual((262, 108, 464), NoticeTicker.Layout(960, battle: false, portrait: false, safeTop: 0));
            Assert.AreEqual(448, NoticeTicker.TextWidth(560));
        }

        [Test]
        public void Portrait_centres_with_a_margin_of_8_below_the_safe_area()
        {
            Assert.AreEqual((8, 48 + 20, 484), NoticeTicker.Layout(500, battle: true, portrait: true, safeTop: 20));
            Assert.AreEqual((8, 298, 484), NoticeTicker.Layout(500, battle: false, portrait: true, safeTop: 0));
            Assert.AreEqual((70, 298, 560), NoticeTicker.Layout(700, battle: false, portrait: true, safeTop: 0));
        }
        [Test]
        public void The_overflow_is_fixed_when_the_message_starts_even_if_the_bar_narrows()
        {
            // Thanh hẹp lại 300 sau 1 s (giả lập "resize"): gốc giữ j = 252.
            NoticeTicker t = Ticker(new Dictionary<string, int> { ["dài"] = 700 });
            t.Add(NoticeKind.System, "dài");
            t.Tick(0, Inner);
            float time = 0, maxOffset = 0;
            while (t.Current != null && time < 60)
            {
                t.Tick(Dt, time < 1 ? Inner : 300 - 112);
                time += Dt;
                if (t.Current != null) maxOffset = System.Math.Max(maxOffset, t.Offset);
            }
            Assert.AreEqual(252, maxOffset);
            Assert.AreEqual(7.65f, time, 2 * Dt);
        }

        [Test]
        public void One_long_tick_carries_the_leftover_through_several_phases()
        {
            NoticeTicker t = Ticker(new Dictionary<string, int> { ["dài"] = 700 });
            t.Add(NoticeKind.System, "dài");
            t.Tick(0, Inner);
            t.Tick(3f, Inner); // 0,2 vào + 1,5 giữ + 1,3 s chạy
            Assert.AreEqual(NoticePhase.Scroll, t.Phase);
            Assert.AreEqual(78f, t.Offset, 0.01f);
        }

        [Test]
        public void Trim_drops_every_char_up_to_space_like_java_but_keeps_nbsp()
        {
            Assert.AreEqual("\u00a0a\u00a0", NoticeTicker.Clean("\u0001 \u00a0a\u00a0\u001f"));
        }
    }
}
