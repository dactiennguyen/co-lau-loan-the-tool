using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md#trận-đánh: numbers from the 1.1.2 native code emulated with sqo.g on
    // (captures/portrait-2026-12-03/emu/battle/), checked against P-battle4.png (stage 500 × 1068).
    public class PortraitBattleTests
    {
        const int W = 500, H = 1068;

        [Test]
        public void Board_cell_and_scale_cap_follow_the_portrait_formulas()
        {
            Assert.AreEqual(52, BattlePortrait.CellAt100(W, H));
            Assert.AreEqual(59, BattlePortrait.MaxCell(W, H));
            Assert.AreEqual(110, BattlePortrait.MaxScale(W, H));
            Assert.AreEqual(52, BattlePortrait.Cell(W, H, 100));
            Assert.AreEqual(57, BattlePortrait.Cell(W, H, 110));
            Assert.AreEqual(57, BattlePortrait.Cell(W, H, 120), "a 120 % setting from landscape is held at 110 % in portrait");
            Assert.AreEqual(26, BattlePortrait.Cell(W, H, 50));
            Assert.AreEqual((42, 542), BattlePortrait.Origin(W, H, 52));
            Assert.AreEqual(12, BattlePortrait.FramePad(W, H, 52));
            Assert.AreEqual(46, BattlePortrait.CellAt100(W, 889));
            Assert.AreEqual((66, 411), BattlePortrait.Origin(W, 889, 46));
        }

        [Test]
        public void Panels_fighters_and_clock_sit_where_the_native_layout_puts_them()
        {
            Assert.AreEqual((6, 287, 446), BattlePortrait.Panels(W, 542));
            Assert.AreEqual((80, 408), BattlePortrait.Spot(2, W, 542));
            Assert.AreEqual((420, 408), BattlePortrait.Spot(5, W, 542));
            Assert.AreEqual((101, 408), BattlePortrait.Spot(2, 607, 542));
            Assert.AreEqual((527, 408), BattlePortrait.Spot(5, 607, 542));
            Assert.AreEqual((250, 432), BattlePortrait.Clock(W, 542));
            Assert.AreEqual((250, 301), BattlePortrait.Clock(501, 411));
        }

        [Test]
        public void Backdrop_and_panel_follow_sqlm_a4()
        {
            Assert.AreEqual((-6f, -43f, 512f), BattlePortrait.Backdrop(W, 542));
            (float x, float y, float size) = BattlePortrait.Backdrop(600, 542);
            Assert.AreEqual(0f, x, 1e-3f);
            Assert.AreEqual(-120.516f, y, 1e-3f);
            Assert.AreEqual(600f, size, 1e-3f);
            (x, y, size) = BattlePortrait.Backdrop(W, 874);
            Assert.AreEqual(-170.044f, x, 1e-2f);
            Assert.AreEqual(0f, y, 1e-2f);
            Assert.AreEqual(432, BattlePortrait.PanelTop(542));
        }

        [Test]
        public void Bars_leave_the_board_sides_once_the_board_is_wider_than_W_minus_84()
        {
            // sqll.c(Z) 0x11cd274: N = !(8u / 8 ≤ (W − 84) / 8); sqll.a28 emulated with N = 0 / 1 (emu/battle/a28p.py).
            Assert.IsTrue(BattlePortrait.BarsBesideBoard(W, BattlePortrait.Cell(W, H, 100)), "100 %: u 52 ≤ 52");
            Assert.IsFalse(BattlePortrait.BarsBesideBoard(W, BattlePortrait.Cell(W, H, 110)), "110 %: u 57 > 52");
            Assert.IsTrue(BattlePortrait.BarsBesideBoard(W, 26), "50 %");
            Assert.IsTrue(BattlePortrait.BarsBesideBoard(507, 52), "(507 − 84) / 8 = 52");
            Assert.IsFalse(BattlePortrait.BarsBesideBoard(499, 52), "(499 − 84) / 8 = 51");
        }

        [Test]
        public void Vertical_bars_and_their_fill()
        {
            Assert.AreEqual((6, 539, 10, 422), BattlePortrait.Bar(false, false, 42, 542, 52));
            Assert.AreEqual((20, 539, 10, 422), BattlePortrait.Bar(false, true, 42, 542, 52));
            Assert.AreEqual((484, 539, 10, 422), BattlePortrait.Bar(true, false, 42, 542, 52));
            Assert.AreEqual((470, 539, 10, 422), BattlePortrait.Bar(true, true, 42, 542, 52));
            Assert.AreEqual((8, 541, 6, 418), BattlePortrait.Fill(BattlePortrait.Bar(false, false, 42, 542, 52)));
            Assert.AreEqual(155, BattlePortrait.ManaPixels(37, 100));
            Assert.AreEqual(163, BattlePortrait.ManaPixels(39, 100));
            Assert.AreEqual(418, BattlePortrait.ManaPixels(25, 20));
            Assert.AreEqual(0, BattlePortrait.ManaPixels(5, 0));
            Assert.AreEqual(7, BattlePortrait.PowerPoints(39, 100));
            Assert.AreEqual(18, BattlePortrait.PowerPoints(900, 1000));
            Assert.AreEqual(376, BattlePortrait.PowerPixels(18));
            Assert.AreEqual(0, BattlePortrait.PowerPixels(0));
            Assert.AreEqual(189, BattlePortrait.Drawn(200, 394));
            Assert.AreEqual(9, BattlePortrait.Drawn(10, 394));
            Assert.AreEqual(227, BattlePortrait.Drawn(200, 474));
            Assert.AreEqual(394, BattlePortrait.Drawn(500, 394));
        }

        [Test]
        public void Bottom_buttons_and_settings()
        {
            Assert.AreEqual(59, BattlePortrait.ButtonX(W, 0));
            Assert.AreEqual(169, BattlePortrait.ButtonX(W, 1));
            Assert.AreEqual(389, BattlePortrait.ButtonX(W, 2));
            Assert.AreEqual(279, BattlePortrait.ChatX(W));
            Assert.AreEqual(60, BattlePortrait.ButtonX(501, 0));
            Assert.AreEqual(61, BattlePortrait.ButtonX(503, 0));
            Assert.AreEqual(980, BattlePortrait.ButtonTop(H));
            Assert.AreEqual(1030, BattlePortrait.LabelTop(H));
            Assert.AreEqual(448, BattlePortrait.SettingsX(W));
        }

        [Test]
        public void Settings_button_goes_up_beside_the_notch()
        {
            Assert.AreEqual(0, BattlePortrait.SettingsTop(0), "không tai thỏ: góc trên phải như gốc");
            Assert.AreEqual(0, BattlePortrait.SettingsTop(20), "phần chừa thấp hơn 30: giữ nguyên, không tụt xuống");
            Assert.AreEqual(-47, BattlePortrait.SettingsTop(77), "iPhone 16 Pro: cách đỉnh màn 30");
            // Lỗ camera Android 1080×2400, nút từ x 967 điểm ảnh, vùng an toàn tới y 2300.
            Assert.IsTrue(StageSize.CutoutIn(new[] { new Rect(980, 2310, 70, 70) }, 967, 1080, 2300), "lỗ ở góc phải");
            Assert.IsFalse(StageSize.CutoutIn(new[] { new Rect(505, 2310, 70, 70) }, 967, 1080, 2300), "lỗ ở giữa");
            Assert.IsFalse(StageSize.CutoutIn(new Rect[0], 967, 1080, 2300));
            Assert.IsFalse(StageSize.CutoutIn(new[] { new Rect(980, 2310, 70, 70) }, 0, 367, 2300), "lỗ ở góc phải không vướng dòng FPS bên trái");
        }

        [Test]
        public void Fps_line_and_auto_bar_stack_at_the_top()
        {
            Assert.AreEqual(-14, FpsPingLabel.PortraitTop(77), "iPhone 16 Pro: dải hở ngay dưới Dynamic Island");
            Assert.AreEqual(-14, FpsPingLabel.PortraitTop(58), "iPhone 11: tai thỏ 44–48 pt");
            Assert.AreEqual(4, FpsPingLabel.PortraitTop(0), "không tai thỏ: sát đỉnh màn");
            Assert.AreEqual(4, FpsPingLabel.PortraitTop(30), "phần chừa thấp: dưới phần chừa");
            Assert.GreaterOrEqual(HudAutoBarSpec.PortraitBattleDrop, WorldHudSpec.Fps.height, "thanh tự động nằm dưới dòng FPS, không đè");
        }
    }
}
