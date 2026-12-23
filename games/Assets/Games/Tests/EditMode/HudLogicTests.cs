using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class HudLogicTests
    {
        static float Mono(string s) => s.Length * 10;

        [Test]
        public void Map_name_ellipsis_at_142()
        {
            Assert.AreEqual("Làng Thanh Khê", HudLogic.Ellipsize("Làng Thanh Khê", Mono, 142, "..."));
            Assert.AreEqual("ABCDEFGHIJK...", HudLogic.Ellipsize("ABCDEFGHIJKLMNOPQRST", Mono, 142, "..."));
            Assert.AreEqual("ABCDEFGHIJKLMN", HudLogic.Ellipsize("ABCDEFGHIJKLMN", Mono, 142, "..."));
            Assert.AreEqual("", HudLogic.Ellipsize(null, Mono, 142, "..."));
            Assert.AreEqual(142, HudClusterSpec.MapName.width);
        }

        [Test]
        public void Collapse_easing_is_one_minus_square_both_ways()
        {
            Assert.AreEqual(0, HudLogic.Ease(0), 1e-6f);
            Assert.AreEqual(0.4375f, HudLogic.Ease(0.25f), 1e-6f);
            Assert.AreEqual(0.75f, HudLogic.Ease(0.5f), 1e-6f);
            Assert.AreEqual(0.9375f, HudLogic.Ease(0.75f), 1e-6f);
            Assert.AreEqual(1, HudLogic.Ease(1), 1e-6f);

            var go = new GameObject("slide", typeof(RectTransform));
            try
            {
                HudSlide slide = go.AddComponent<HudSlide>();
                slide.seconds = HudStageSpec.SlideSeconds;
                slide.open = Vector2.zero;
                slide.closed = new Vector2(280, 0);
                slide.Go(true, true);
                slide.Go(false, false);
                slide.Advance(0.0625f);
                Assert.AreEqual(280 * (1 - 0.9375f), ((RectTransform)go.transform).anchoredPosition.x, 1e-3f, "closing starts slowly");
                slide.Advance(0.125f);
                Assert.AreEqual(280 * (1 - 0.4375f), ((RectTransform)go.transform).anchoredPosition.x, 1e-3f);
                slide.Advance(1);
                Assert.AreEqual(280, ((RectTransform)go.transform).anchoredPosition.x, 1e-3f);
                slide.Go(true, false);
                slide.Advance(0.0625f);
                Assert.AreEqual(280 * (1 - 0.4375f), ((RectTransform)go.transform).anchoredPosition.x, 1e-3f, "opening starts fast");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            Assert.AreEqual(260, HudQuestSpec.CollapseShift);
            Assert.AreEqual(280, HudClusterSpec.Row.Width(5));
            Assert.AreEqual(226, HudClusterSpec.Row.Width(4), "G.width = 54n + 10");
        }

        [Test]
        public void Info_touch_area_is_stepped()
        {
            var hits = new (float x, float y, bool hit)[]
            {
                (6, 4, true), (253, 4, true), (254, 4, false), (6, 89, true), (6, 103, true), (6, 104, false),
                (79, 79, true), (80, 79, true), (79, 80, true), (80, 80, false), (200, 85, false), (150, 90, false), (40, 95, true),
                (5, 10, false), (10, 3, false),
            };
            foreach ((float x, float y, bool hit) in hits) Assert.AreEqual(hit, HudLogic.InfoTapHits(x, y), $"({x}, {y})");
        }

        [Test]
        public void Selected_portrait_x_from_sqi_a()
        {
            Assert.AreEqual(410, HudLogic.SelectedX(1068));
            Assert.AreEqual(367, HudLogic.SelectedX(983));
            Assert.AreEqual(368, HudLogic.SelectedX(985));
            Assert.AreEqual(256, HudLogic.SelectedX(700));
            Assert.AreEqual(626, HudLogic.SelectedX(1500));
        }

        [Test]
        public void Chat_button_x_follows_the_stage_width_past_1178()
        {
            Assert.AreEqual(305, HudLogic.ChatButtonX(1068), 1e-4);
            Assert.AreEqual(305, HudLogic.ChatButtonX(889), 1e-4);
            Assert.AreEqual(305, HudLogic.ChatButtonX(1178), 1e-4);
            Assert.AreEqual(316, HudLogic.ChatButtonX(1200), 1e-4);
            Assert.AreEqual(366, HudLogic.ChatButtonX(1300), 1e-4);
        }

        [Test]
        public void Zone_arrow_follows_sqfq_j()
        {
            Assert.IsTrue(HudLogic.ZoneArrow(false, null, 1));
            Assert.IsTrue(HudLogic.ZoneArrow(false, new[] { 5, 7, 9 }, 8));
            Assert.IsFalse(HudLogic.ZoneArrow(false, new[] { 5, 7, 9 }, 7), "sqm.a(id): bản đồ trong danh sách");
            Assert.IsFalse(HudLogic.ZoneArrow(true, null, 1), "sqae.a().o() != null");
            Assert.AreEqual(16f, HudClusterSpec.MapNameSize);
        }

        [Test]
        public void Self_money_plus_sits_inside_the_box()
        {
            // Người dùng 04/12: nút + nằm gọn trong ô, giữa theo chiều dọc (gốc ngang cao hơn tâm 6, thò ra phải 6).
            const float box = HudSelfSpec.Money.BoxBatchH;
            float hitMid = HudSelfSpec.Money.HitDy + HudSelfSpec.Money.HitSize / 2;
            float plusMid = HudSelfSpec.Money.HitDy + HudSelfSpec.Money.PlusInHit + HudSelfSpec.Money.PlusSize / 2;
            Assert.AreEqual(box / 2, hitMid);
            Assert.AreEqual(box / 2, plusMid);
            Assert.AreEqual(4f, HudSelfSpec.Money.PlusRight - HudSelfSpec.Money.PlusSize, "cách mép phải ô 4, bằng cách trên/dưới");
            Assert.AreEqual(HudSelfSpec.Money.PlusRight + HudSelfSpec.Money.PlusInHit, HudSelfSpec.Money.HitRight, "vùng chạm cùng tâm ảnh");
        }

        [Test]
        public void Mail_button_and_dot_move_right_when_the_top_up_button_is_hidden()
        {
            Assert.IsTrue(new HudState().TopUp.Button, "chưa có nguồn: mặc định hiện");
            Assert.IsFalse(new HudState().TopUp.Enabled, "máy chủ chưa có nạp: mặc định tắt");
            Assert.IsFalse(HudLogic.TopUpShown(new HudState()), "nạp tắt thì ẩn nút Nạp");
            Assert.IsTrue(HudLogic.TopUpShown(new HudState { TopUp = { Enabled = true } }));
            Assert.IsFalse(HudLogic.TopUpShown(new HudState { TopUp = { Enabled = true, Button = false } }), "gốc: !sqo.d()");
            Assert.AreEqual(718f, HudLogic.MailX(true));
            Assert.AreEqual(768f, HudLogic.MailX(false));
            Assert.AreEqual(new Rect(750, 12, 14, 14), HudLogic.MailDot(true));
            Assert.AreEqual(new Rect(800, 12, 14, 14), HudLogic.MailDot(false));
            Assert.AreEqual(HudClusterSpec.Round.MailDot, HudLogic.MailDot(true));
        }
    }
}
