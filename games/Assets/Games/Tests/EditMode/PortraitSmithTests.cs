using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using SmithP = Games.UI.Specs.HudSmithSpec.Portrait;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md: Lò rèn / Luyện đá / Chế tạo (sqjf, sqad), bảng chi tiết vật phẩm và Chợ trời (sqcl) khi dọc,
    // số đọc bằng giả lập 1.1.2 với sqo.g = true, stage 500 × 1068 (không có ảnh máy dọc của các cửa sổ này).
    public class PortraitSmithTests
    {
        const int W = 500, H = 1068;

        [Test]
        public void Smith_frame_matches_emulated_sqjf()
        {
            // sqjf.b() 0x2d7af00: min(sqo.h, 668) − 40 = 460; 44 + 32 + 400 + 48 + 46 + 20 = 590.
            Assert.AreEqual(500, SmithP.W(W));
            Assert.AreEqual(460, SmithP.ContentW(W));
            Assert.AreEqual(590, SmithP.H);
            Assert.AreEqual(560, SmithP.ContentW(600));
            Assert.AreEqual(668, SmithP.W(900));
            // sqat.a(Window, Stage, c, true): tỉ lệ 1, khung giữa phần trên hàng nút rỗng 6.
            Assert.AreEqual(new Rect(0, 236, 500, 590), SmithWindow.SmithPortraitBox(W, H));
            Assert.AreEqual(new Rect(0, 147, 500, 590), SmithWindow.SmithPortraitBox(W, 889));
        }

        [Test]
        public void Smith_parts_match_emulation()
        {
            const float cw = 460;
            Assert.AreEqual(new Rect(132, 44, 116, 32), SmithP.Tab(0, cw));
            Assert.AreEqual(new Rect(250, 44, 116, 32), SmithP.Tab(1, cw));
            Assert.AreEqual(new Rect(20, 76, 460, 400), SmithP.Stack(cw));
            Assert.AreEqual(new Rect(370, 530, 110, 40), SmithP.Start(cw));
            // sqjf.draw: sqdn.a(Batch, 20, 74, 460); game gốc ba ô 146 ở 20 / 176 / 332, bản làm lại hai ô Xu, Kim 225 ở 20 / 255; đỉnh 590 − 74 − 32 + 6.
            Assert.AreEqual(225, SmithP.MoneyW(cw));
            Assert.AreEqual(490, SmithP.MoneyY);
            // sqbm(18, 460, 400, true): hàng ô 48 + 5, lưới 460 × 209, chữ 460 × 130 padTop 8.
            Assert.AreEqual(new Rect(0, 53, 460, 209), SmithP.UpgradeGrid(cw));
            Assert.AreEqual(new Rect(0, 270, 460, 130), SmithP.UpgradeText(cw));
            Assert.AreEqual(144, SmithP.SlotLeft(cw, false));
            Assert.AreEqual(206, SmithP.SlotLeft(cw, true));
            Assert.AreEqual(432, SmithP.TextWidth(cw));
            Assert.AreEqual(8, SmithP.BagColumns(cw));
        }

        [Test]
        public void Fuse_grid_matches_emulated_sqj_and_sqfs()
        {
            const float cw = 460;
            // sqfs(460): 8 cột; ô đầu 17 (n ≥ 8), 167 (n 2), 92 (n 5) trong sqfs, cộng lề 14.
            Assert.AreEqual(8, SmithP.Columns(cw));
            Assert.AreEqual(31, SmithP.CellLeft(24, cw));
            Assert.AreEqual(31, SmithP.CellLeft(18, cw));
            Assert.AreEqual(181, SmithP.CellLeft(2, cw));
            Assert.AreEqual(106, SmithP.CellLeft(5, cw));
            // sqj.k(): min(262, 28 + prefH); prefH 154 (3 hàng), 54 (1 hàng); bảng 400 căn giữa khối lưới + 8 + 130.
            Assert.AreEqual(182, SmithP.FuseGridH(24, cw));
            Assert.AreEqual(82, SmithP.FuseGridH(2, cw));
            Assert.AreEqual(new Rect(0, 40, 460, 182), SmithP.FuseGrid(24, cw));
            Assert.AreEqual(new Rect(0, 230, 460, 130), SmithP.FuseText(24, cw));
            Assert.AreEqual(new Rect(0, 90, 460, 82), SmithP.FuseGrid(2, cw));
            Assert.AreEqual(new Rect(0, 180, 460, 130), SmithP.FuseText(2, cw));
            // Giới hạn trên của lưới: 400 − 130 − 8.
            Assert.AreEqual(262, SmithP.FuseGridH(64, cw));
        }

        [Test]
        public void Item_detail_centres_like_sqcl()
        {
            // sqcl 400 × 358 (360 + 2·20, 270 + 6 + 42 + 2·20): Dialog lấp stage, khung (50, 352); ngang vẫn (334, 68).
            Assert.AreEqual(new Rect(50, 352, 400, 358), HudWindows.DetailPortraitBox(400, 358, W, H));
            Assert.AreEqual(new Rect(334, 68, 400, 358), HudWindows.DetailPortraitBox(400, 358, 1068, 500));
        }

        [Test]
        public void Smith_layout_keeps_landscape_numbers()
        {
            Vector2Int? old = StageSize.ScreenOverride;
            try
            {
                StageSize.ScreenOverride = new Vector2Int(2307, 1080);
                SmithWindow.SmithGeo l = SmithWindow.SmithLayout();
                Assert.IsFalse(l.Portrait);
                Assert.AreEqual(HudSmithSpec.Box.size, new Vector2(l.W, l.H));
                Assert.AreEqual(HudSmithSpec.Stack, l.Stack);
                Assert.AreEqual(HudSmithSpec.Start, l.Start);
                Assert.AreEqual(HudSmithSpec.Close, l.Close);
                Assert.AreEqual(HudSmithSpec.Money.Y, l.MoneyY);
                Assert.AreEqual(HudSmithSpec.Money.Step, l.MoneyStep);

                StageSize.ScreenOverride = new Vector2Int(1080, 2307);
                SmithWindow.SmithGeo p = SmithWindow.SmithLayout();
                Assert.IsTrue(p.Portrait);
                Assert.AreEqual(new Vector2(500, 590), new Vector2(p.W, p.H));
                Assert.AreEqual(new Rect(464, 0, 36, 36), p.Close);
                Assert.AreEqual(235, p.MoneyStep);
                Assert.AreEqual(480, p.MoneyX + p.MoneyStep + p.MoneyW, "ô Kim tới mép phải nội dung");
                Assert.LessOrEqual(p.MoneyY + HudSmithSpec.Money.H, p.Start.y);
            }
            finally
            {
                StageSize.ScreenOverride = old;
            }
        }
    }
}
