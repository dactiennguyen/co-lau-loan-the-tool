using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Mũi tên nhiệm vụ <c>com.mh.sqmk</c> (docs/app/quest-pathfind.md#mũi-tên-nhiệm-vụ). Số mẫu từ giả lập
    /// captures/evidence-questpath-0312/arrow (mkb.py, mka.py).</summary>
    public class QuestArrowTests
    {
        const float W = 800, H = 480;
        const float Tol = 0.001f;

        // Nhân vật giữa màn: hitbox 25 × 48 góc trên-trái (387.5, 216) → tâm (387,5 − 29 + 42, 216 − 33 + 40,5 + 10) = (400,5; 233,5).
        const float HeroLeft = 387.5f, HeroTop = 216f;

        static QuestArrow.Npc Npc(float centerX, float centerY, long id = 102) => new QuestArrow.Npc
        {
            Id = id, Width = 47, Height = 69, MarkHeight = MapEntitySpec.Npc.QuestHeight,
            X = centerX - 47 * 0.5f, Y = centerY - 69 * 0.5f - QuestArrowSpec.NpcDrop,
        };

        static QuestArrow.Pose Place(QuestArrow a, QuestArrow.Npc? npc, bool selected = false, bool hero = true, bool hud = true) =>
            a.Place(npc, selected, hero, hud, HeroLeft, HeroTop, W, H);

        [Test]
        public void Math_matches_the_emulated_binary()
        {
            (float x, float y) = QuestArrow.OnEllipse(412.5f, 634f, 607.5f, 3f, 33.6f, 29.76f);
            Assert.AreEqual(446.0995f, x, Tol, "sqml.a(FFFFFF[F) 0x135a7a4");
            Assert.AreEqual(634.1659f, y, Tol);
            Assert.AreEqual(-0.2829f, QuestArrow.Angle(607.5f, 3f), Tol, "sqml.a(FF) 0x135a3f4");
            Assert.AreEqual(4.0821f, QuestArrow.Angle(574.5f, -41f), Tol);
            Assert.AreEqual(252f, QuestArrow.Above(307f, 39f, 28f), Tol, "sqml.a(FFF) 0x135aeb4");
            Assert.IsTrue(QuestArrow.InView(false, 420, 337, 800, 480, 48, 16), "sqml.a(ZFFFFII) 0x135a1f4");
            Assert.IsFalse(QuestArrow.InView(false, 1020, 637, 800, 480, 48, 16));
            Assert.AreEqual(11, QuestArrow.Frames(56, 616), "sqh.c(cao, rộng): pointer_arrow 56 × 616");
            (float hx, float hy) = QuestArrow.HeroCenter(HeroLeft, HeroTop);
            Assert.AreEqual((400.5f, 233.5f), (hx, hy), "d_() = m.a − (84 − 25)/2 = m.a − 29, l() = m.b − 33; + 42, + 40,5 + 10");
        }

        [Test]
        public void Points_at_an_off_screen_npc_on_each_side()
        {
            var a = new QuestArrow();
            QuestArrow.Pose right = Place(a, Npc(2000, 233.5f));
            Assert.IsTrue(right.Visible && !right.OnScreen);
            Assert.AreEqual(0f, right.Angle, Tol, "phải: 0°");
            Assert.AreEqual(400.5f + 81 * 0.7f, right.X, Tol, "elip bán trục 56,7 bên phải nhân vật");
            Assert.AreEqual(233.5f, right.Y, Tol);

            QuestArrow.Pose left = Place(new QuestArrow(), Npc(-1000, 233.5f));
            Assert.AreEqual(180f, System.Math.Abs(left.Angle), Tol, "trái: 180°");
            Assert.AreEqual(400.5f - 81 * 0.7f, left.X, Tol);

            QuestArrow.Pose up = Place(new QuestArrow(), Npc(400.5f, -1000));
            Assert.AreEqual(90f, up.Angle, Tol, "trên: 90° (ngược kim đồng hồ, y màn hình hướng xuống)");
            Assert.AreEqual(233.5f - 81 * 0.62f, up.Y, Tol, "bán trục dọc 50,22");

            QuestArrow.Pose down = Place(new QuestArrow(), Npc(400.5f, 2000));
            Assert.AreEqual(-90f, down.Angle, Tol, "dưới: −90°");
            Assert.AreEqual(233.5f + 81 * 0.62f, down.Y, Tol);
        }

        [Test]
        public void An_on_screen_npc_gets_the_arrow_over_its_head_pointing_down()
        {
            var a = new QuestArrow();
            QuestArrow.Npc n = Npc(600, 300);
            QuestArrow.Pose p = Place(a, n);
            Assert.IsTrue(p.Visible && p.OnScreen);
            Assert.AreEqual(-90f, p.Angle, "sqmk.c = −90");
            Assert.AreEqual(600f, p.X, Tol, "giữa NPC");
            Assert.AreEqual(n.Y + 7 - (10 + 29) - 2 - 14, p.Y, Tol, "(B + 7) − (10 + cao dấu hỏi) − 2 − 28/2");
        }

        [Test]
        public void On_screen_test_has_hysteresis_48_then_16()
        {
            var a = new QuestArrow();
            // Tâm NPC cách mép phải 30: ngoài màn khi đang ngoài (lề 48), vẫn trong màn khi đã trong (lề 16).
            Assert.IsFalse(Place(a, Npc(W - 30, 240)).OnScreen);
            Assert.IsTrue(Place(a, Npc(W - 60, 240)).OnScreen, "vào màn khi cách mép ≥ 48");
            Assert.IsTrue(Place(a, Npc(W - 30, 240)).OnScreen, "ở lại khi cách mép ≥ 16");
            Assert.IsFalse(Place(a, Npc(W - 10, 240)).OnScreen, "ra khi cách mép < 16");
        }

        [Test]
        public void A_new_target_resets_the_on_screen_state()
        {
            var a = new QuestArrow();
            Place(a, Npc(W - 60, 240, 1));
            Assert.IsTrue(Place(a, Npc(W - 30, 240, 1)).OnScreen);
            Assert.IsFalse(Place(a, Npc(W - 30, 240, 2)).OnScreen, "đổi đích (đổi bước): e = false, lề lại 48");
        }

        [Test]
        public void Hidden_without_a_target_when_selected_or_with_the_hud_or_hero_hidden()
        {
            Assert.IsFalse(Place(new QuestArrow(), null).Visible, "không có NPC đích trên bản đồ");
            Assert.IsFalse(Place(new QuestArrow(), Npc(2000, 233.5f), selected: true).Visible, "NPC đích đang được chọn (sqlp.H)");
            Assert.IsFalse(Place(new QuestArrow(), Npc(2000, 233.5f), hud: false).Visible, "sqlf.p ẩn");
            Assert.IsFalse(Place(new QuestArrow(), Npc(2000, 233.5f), hero: false).Visible, "nhân vật ẩn (sqfk.F)");
        }

        [Test]
        public void Clamped_inside_the_screen()
        {
            var a = new QuestArrow();
            QuestArrow.Pose p = a.Place(Npc(5000, 240), false, true, true, W - 30, HeroTop, W, H);
            Assert.AreEqual(W - QuestArrowSpec.EdgeInset, p.X, Tol, "kẹp [18, rộng − 18]");
            QuestArrow.Pose q = new QuestArrow().Place(Npc(600, -40), false, true, true, HeroLeft, -60, W, H);
            Assert.AreEqual(QuestArrowSpec.EdgeInset, q.Y, Tol, "kẹp [18, cao − 18]");
        }

        [Test]
        public void Frames_step_every_80_ms_and_wrap()
        {
            var a = new QuestArrow();
            Assert.AreEqual(0, a.Frame(11));
            a.Advance(0.05f, 11);
            a.Advance(0.05f, 11);
            Assert.AreEqual(1, a.Frame(11), "floor(0,1 / 0,08) = 1");
            a.Advance(5f, 11);
            Assert.AreEqual(0.2f, a.Time, Tol, "mỗi lần cộng tối đa 0,1 (min(sqfr.a, 0.1))");
            for (int i = 0; i < 7; i++) a.Advance(0.1f, 11);
            Assert.AreEqual(0.02f, a.Time, 0.0005f, "quấn ở 11 × 0,08 = 0,88");
            Assert.AreEqual(0, a.Frame(11));
        }
    }
}
