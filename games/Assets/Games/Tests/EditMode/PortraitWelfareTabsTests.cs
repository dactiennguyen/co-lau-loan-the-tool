using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using PageC = Games.UI.Specs.HudWelfarePageSpec.Common;
using PageOnline = Games.UI.Specs.HudWelfarePageSpec.Online;
using PageThanks = Games.UI.Specs.HudWelfarePageSpec.Thanks;
using PageGroup = Games.UI.Specs.HudWelfarePageSpec.GroupBuy;
using PageGift = Games.UI.Specs.HudWelfarePageSpec.Giftcode;
using PageFirst = Games.UI.Specs.HudWelfarePageSpec.FirstCharge;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md#phúc-lợi: các tab Phúc lợi ngoài Điểm danh khi dọc, số giả lập 04/12 (1.1.2, sqo.g = 1, trang 456).
    public class PortraitWelfareTabsTests
    {
        const float PageW = 456, RowW = PageW - PageC.RowTrim;

        [Test]
        public void Card_row_matches_sqad()
        {
            // sqad.b(I) 0x2fd4810: 448 rộng, thẻ 146: 1 thẻ giữa ở 155, 2 thẻ 80/230, 3+ từ 8 bước 150 (x tuyệt đối = 4 + x trong hàng).
            Assert.AreEqual(155, PageC.RowX + PageC.CardX(0, 1, 146, RowW));
            Assert.AreEqual(80, PageC.RowX + PageC.CardX(0, 2, 146, RowW));
            Assert.AreEqual(230, PageC.RowX + PageC.CardX(1, 2, 146, RowW));
            Assert.AreEqual(8, PageC.RowX + PageC.CardX(0, 4, 146, RowW));
            Assert.AreEqual(458, PageC.RowX + PageC.CardX(3, 4, 146, RowW));
            // Ngang 884 rộng, 4 thẻ: giữa từ 148.
            Assert.AreEqual(148, PageC.RowX + PageC.CardX(0, 4, 146, 884));
            // sqad.a() = 4 + n · 150; cuộn sqad.a(I) với 6 thẻ (nội dung 904): thẻ 2 → 300, thẻ 3 → 450, thẻ 4, 5 → giới hạn 904 − 448 = 456.
            Assert.AreEqual(604, PageC.RowContent(4, 146));
            Assert.AreEqual(300, PageC.Scroll(2, 6, 146, RowW));
            Assert.AreEqual(450, PageC.Scroll(3, 6, 146, RowW));
            Assert.AreEqual(456, PageC.Scroll(4, 6, 146, RowW));
            Assert.AreEqual(456, PageC.Scroll(5, 6, 146, RowW));
            Assert.AreEqual(0, PageC.Scroll(1, 2, 146, RowW));
        }

        static void Near(float x, float y, Vector2 v)
        {
            Assert.AreEqual(x, v.x, 1e-3f);
            Assert.AreEqual(y, v.y, 1e-3f);
        }

        [Test]
        public void Card_cells_match_sqd_a21()
        {
            // Thẻ (8, 77, 146, 202): nhãn tâm y 104; 2 ô tâm (55, 192) (107, 192); 3 ô: (55, 166) (107, 166) (81, 218).
            Rect card = new Rect(8, 77, 146, 202);
            Assert.AreEqual(104, card.y + card.height * PageC.LabelRatio, 1e-3f);
            Near(55, 192, PageC.CellCenter(0, 2, card));
            Near(107, 192, PageC.CellCenter(1, 2, card));
            Near(81, 218, PageC.CellCenter(2, 3, card));
            Near(81, 192, PageC.CellCenter(0, 1, card));
            // Thẻ online (8, 380, 130, 180): nhãn 404,06, ô tâm y 482,48.
            Rect online = new Rect(8, 380, 130, 180);
            Assert.AreEqual(404.0594f, online.y + online.height * PageC.LabelRatio, 1e-3f);
            Assert.AreEqual(482.4752f, PageC.CellCenter(0, 2, online).y, 1e-3f);
            // Thỏi vàng sqh.D 29 × 18 cao 16.
            Assert.AreEqual(25.7778f, PageC.GoldW, 1e-3f);
        }

        [Test]
        public void Online_and_thanks_heights_match_emulation()
        {
            // sqv.a(456) = 606 (có thanh phút), phần online ở 302; thanh (48, 572) rộng 360.
            Assert.AreEqual(302, PageOnline.OnlineTop);
            Assert.AreEqual(606, PageOnline.Height);
            Assert.AreEqual(572, PageOnline.OnlineTop + PageC.HeaderH + PageOnline.BarDy);
            Assert.AreEqual(360, Mathf.Min(PageOnline.BarMax, PageW - PageOnline.BarTrim));
            // sqae.a(456) = 570, phần hai ở 304, thẻ ở 78.
            Assert.AreEqual(304, PageThanks.SectionTop(1));
            Assert.AreEqual(570, PageThanks.Height);
            Assert.AreEqual(78, PageThanks.SectionTop(0) + PageC.HeaderH + PageThanks.RowDy);
            // Nút Nhận quà (308, 2).
            Assert.AreEqual(308, PageW - PageC.ButtonRight);
        }

        [Test]
        public void Group_buy_and_giftcode_match_emulation()
        {
            // sqs.a(456), 2 gói: s = [114, 552], máng [154, 592] cao 388, gói (144, 164), hàng thẻ y 350; trang 990.
            Assert.AreEqual(114, PageGroup.PackTop(0));
            Assert.AreEqual(552, PageGroup.PackTop(1));
            Assert.AreEqual(990, PageGroup.Height(2));
            Assert.AreEqual(144, (PageW - PageGroup.PackW) / 2);
            Assert.AreEqual(350, PageGroup.PackTop(0) + PageGroup.PlateToTrough + PageGroup.RowDy);
            Assert.AreEqual(396, PageW - PageGroup.BarTrim);
            // sqn.a(456) = 798; dòng mã (12, 450 + 84 i) rộng 432; ô nhập (62, 149).
            Assert.AreEqual(798, PageGift.Height);
            Assert.AreEqual(534, PageGift.ListTop + PageGift.RowDy + PageGift.RowStep);
            Assert.AreEqual(62, PageW / 2 - PageGift.InputW / 2);
            Assert.AreEqual(595, PageGift.EmptyMid);
            Assert.AreEqual(3, PageGift.RowsPerPage);
        }

        [Test]
        public void First_charge_matches_emulation()
        {
            // sqb.a(456) = 886 cho 3 mốc; cột 1 ở y 324; nút (157, 227).
            Assert.AreEqual(886, PageFirst.Height(3));
            Assert.AreEqual(324, PageFirst.ColumnTop + PageFirst.ColumnStep);
            Assert.AreEqual(227, PageFirst.ColumnTop + PageFirst.ButtonDy);
            Assert.AreEqual(157, PageW / 2 - PageFirst.ButtonW / 2);
            // ScrollPane (22, 86, 456, 956) ở 500 × 1068 (sqf.d(FF), không tab).
            Assert.AreEqual(956, 1068 - PageFirst.ViewTop - PageFirst.ViewBottom);
        }

        [Test]
        public void Login_clear_margin_matches_phone()
        {
            // P-login.png (1.2.0): chữ Xóa dữ liệu hết ở x 468,06 trên 500, đáy cách 12,4; dùng lề bản ngang (38, 15) / 1,2.
            Vector2 m = LoginScreenSpec.Portrait.ClearMargin;
            Assert.AreEqual(500 - 468.06f, m.x, 0.5f);
            Assert.AreEqual(12.4f, m.y, 0.2f);
        }
    }
}
