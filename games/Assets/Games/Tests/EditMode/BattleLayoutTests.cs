using Games.Core.Battle.Presentation;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleLayoutTests
    {
        [Test]
        public void The_frame_pad_follows_the_cell_ratio()
        {
            Assert.AreEqual(12, BattleGeometry.FramePad(1068, 500, 48));
            Assert.AreEqual(9, BattleGeometry.FramePad(1068, 500, 24));
            Assert.AreEqual(14, BattleGeometry.FramePad(1068, 500, 56));
        }

        [Test]
        public void The_checker_uses_the_two_black_alphas()
        {
            Assert.AreEqual(128 / 255f, BattleGeometry.CheckerAlpha(0, 0), 1e-6);
            Assert.AreEqual(179 / 255f, BattleGeometry.CheckerAlpha(0, 1), 1e-6);
            Assert.AreEqual(205 / 255f, BattleGeometry.CheckerAlpha(0, 0, true), 1e-6, "phòng tháp nhiều màu: ô đục hơn");
            Assert.AreEqual(230 / 255f, BattleGeometry.CheckerAlpha(0, 1, true), 1e-6);
        }

        [Test]
        public void The_clock_sits_above_the_board_or_beside_it()
        {
            Assert.AreEqual((534, 52), BattleGeometry.Clock(500, 342, 93, 48));
            Assert.AreEqual((534, 148), BattleGeometry.Clock(500, 438, 189, 24));
            (int x, int y) = BattleGeometry.Origin(1068, 500, 56);
            (int cx, int cy) = BattleGeometry.Clock(500, x, y, 56);
            Assert.AreEqual((x - 92 + 39 - 14, BattleGeometry.PanelTop(y) + 92 + 39 + 8), (cx, cy));
            Assert.Less(cx + BattleClockSpec.ArtX + BattleClockSpec.ArtW, x - BattleGeometry.FramePad(1068, 500, 56), "the clock art stays off the board frame");
        }

        [Test]
        public void The_buttons_follow_sqad_and_sqdk()
        {
            Assert.AreEqual(8, BattleGeometry.ButtonLeft());
            Assert.AreEqual(200, BattleGeometry.ButtonTop(500, 0));
            Assert.AreEqual(276, BattleGeometry.ButtonTop(500, 1));
            Assert.AreEqual(352, BattleGeometry.ButtonTop(500, 2));
            Assert.AreEqual(250, BattleGeometry.LabelTop(500, 0));
            // Trận đánh quái: thêm nút Đánh hộ ở ô đầu (bản làm lại): nút đầu dưới khung máu, chữ nút cuối trên dòng FPS.
            Assert.AreEqual(176, BattleGeometry.ButtonTop(500, 0, true));
            for (int i = 1; i < 4; i++) Assert.AreEqual(76, BattleGeometry.ButtonTop(500, i, true) - BattleGeometry.ButtonTop(500, i - 1, true));
            Assert.LessOrEqual(BattleGeometry.LabelTop(500, 3, true) + 20, 476, "dòng FPS");
            Assert.AreEqual(919, BattleGeometry.ChatX(1068));
            Assert.AreEqual(967, BattleGeometry.SettingsX(1068));
        }

        [Test]
        public void The_background_covers_the_stage()
        {
            (float x, float y, float w, float h) = BattleGeometry.Cover(1068, 500, 1074, 600);
            Assert.AreEqual(1068, w, 0.01);
            Assert.AreEqual(596.65, h, 0.01);
            Assert.AreEqual(-48.32, y, 0.01);
            (x, y, w, h) = BattleGeometry.Cover(794, 500, 1074, 600);
            Assert.AreEqual(895, w, 0.01);
            Assert.AreEqual(-50.5, x, 0.01);
        }

        [Test]
        public void The_turn_banner_scale_follows_the_cell()
        {
            Assert.AreEqual(48 / 52f, BattleGeometry.BannerScale(48), 1e-6);
            Assert.AreEqual(0.6f, BattleGeometry.BannerScale(24), 1e-6);
            Assert.AreEqual(35, BattleGeometry.BandEdge(384));
        }
    }
}
