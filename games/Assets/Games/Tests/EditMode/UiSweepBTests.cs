using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using Self = Games.UI.Specs.HudSelfSpec;
using Detail = Games.UI.Specs.HudMarketSpec.Detail;

namespace Games.Tests
{
    // docs/app/hud-windows.md#bản-thân-bố-cục-theo-dump-và-giả-lập
    public class UiSweepBTests
    {
        const float K = Self.K;

        static void Near(float want, float got, string what) => Assert.AreEqual(want, got, 0.05f, what);

        static float ContentX(float batchX) => batchX * K - Self.BoxX;

        static float ContentTop(float batchTop) => HudStageSpec.Height - batchTop * K - Self.BoxY;

        [Test]
        public void Money_values_land_on_the_three_frida_text_draws()
        {
            float[] frida = { 155, 327, 504 };
            Vector2[] icons = { Self.Money.XuIcon, Self.Money.XuLockIcon, Self.Money.GoldIcon };
            for (int i = 0; i < 3; i++)
            {
                float box = Self.Money.X + Self.Money.Step * i;
                Near(ContentX(frida[i]), box + (Self.Money.IconDx + icons[i].x + Self.Money.ValueGap) * K, "chữ tiền " + i);
            }
            Near(ContentTop(56), Self.Money.Y + Self.Money.ValueDy * K, "đỉnh chữ tiền (Frida y 56)");
            Near((500 - 20) / 3, Self.Money.BoxBatchW, "rộng ô = (w − 20) / 3 với w = 500 (sqdn.a4)");
        }

        [Test]
        public void Bars_and_name_match_the_emulated_sqp_draw()
        {
            float[] fridaTop = { 173, 149, 125 };
            for (int row = 0; row < 3; row++)
                Near(ContentTop(fridaTop[row]), Self.Bar.HpTroughY + Self.Bar.Step * row + Self.Bar.FillDy, "đỉnh chữ thanh " + row);
            Near(ContentX(259), Self.Bar.X + Self.Bar.W / 2, "tâm chữ thanh x 259");
            Near(ContentX(155), Self.Name.x, "tên x 155 (a14)");
            Near(ContentTop(446), Self.Name.y, "tên đỉnh 446 (a14)");
            Near(207 * K, Self.Name.width, "tên rộng 207");
            Near(Self.Name.x, Self.ElementRect.x + Self.ElementRect.width, "tên ngay sau biểu tượng hệ 23");
        }

        [Test]
        public void Focus_corners_bounce_outward_and_clamp_to_the_widget()
        {
            const float s = HudSkillTabSpec.FocusSize, off = -HudSkillTabSpec.FocusBounce, cell = Self.Bag.Cell;
            var box = new Rect(10, 20, cell, cell);
            var open = Rect.MinMaxRect(-1000, -1000, 1000, 1000);
            Rect still = HudWindows.SkillFocus.Corners(box, open, 0, s);
            Assert.AreEqual(new Rect(10, 20, cell - s, cell - s), still);
            Rect out3 = HudWindows.SkillFocus.Corners(box, open, off, s);
            Near(10 + off, out3.xMin, "trái ra 3");
            Near(10 + cell - s - off, out3.xMax, "phải ra 3");
            Rect clipped = HudWindows.SkillFocus.Corners(box, new Rect(0, 20, 1000, 1000), off, s);
            Near(20, clipped.yMin, "kẹp trên = mép widget");
        }

        [Test]
        public void Market_detail_box_and_labels_follow_sqb()
        {
            CollectionAssert.AreEqual(new[] { "Giá bán", "Thời gian còn", "Người bán" }, Detail.Labels);
            Near(76, 3 * (Detail.Line + Detail.LineGap) + Detail.BoxPad + Detail.BoxBottom, "khung 3 dòng (b7: 76)");
            Near(54, 2 * (Detail.Line + Detail.LineGap) + Detail.BoxPad + Detail.BoxBottom, "khung 2 dòng (b7: 54)");
            Near(57, Detail.Cell + Detail.SepGap + Detail.SepH + Detail.BoxGap, "đỉnh khung (a1: 400 − 343)");
            Near(126, Detail.BoxPad + Detail.LabelW, "cột giá trị (b7: x + 126)");
        }

        [Test]
        public void Upgrade_flash_constants_match_sqbl()
        {
            Assert.AreEqual(0.48f, HudSmithSpec.Flash.Seconds);
            Assert.AreEqual(0.25f, HudSmithSpec.Flash.Grow, 1e-6f);
            Assert.AreEqual(0.40f, HudSmithSpec.Flash.GrowTier, 1e-6f);
        }
    }
}
