using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using TitlesP = Games.UI.Specs.HudTitlesSpec.Portrait;
using BachHoP = Games.UI.Specs.HudBachHoSpec.Portrait;
using RankingP = Games.UI.Specs.HudRankingSpec.Portrait;
using GuideP = Games.UI.Specs.HudGuideSpec.Portrait;
using PrivilegeP = Games.UI.Specs.HudPrivilegeSpec.Portrait;
using BaoDienP = Games.UI.Specs.HudBaoDienSpec.Portrait;
using TopUpP = Games.UI.Specs.HudTopUpSpec.Portrait;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md: Sứ quân, Danh hiệu, Cẩm nang, Nạp, Đặc quyền, Bảo điển, Bạch Hổ, BXH, Lật hình, Cộng đồng, Khu,
    // hộp "Chưa làm" khi dọc (stage 500 × 1068). Số đo từ giả lập bản 1.1.2 (sqo.g = true), chưa có ảnh P-*.png cho các cửa sổ này.
    public class PortraitMiscWindowsTests
    {
        const float W = 500, H = 1068;

        [Test]
        public void Fixed_dialogs_follow_the_shared_portrait_rule()
        {
            // sqat.a(W,S,A) 0x28f6634: khung cố định (Khu e.sqks 440×339, Lật hình e.sqcp 495×337, Cộng đồng e.sqai 458×200) giữa phần trên hàng nút 6.
            Assert.AreEqual(new Rect(30, 362, 440, 339), HudPortraitDialogSpec.Box(440, 339, W, H));
            Assert.AreEqual(new Rect(2, 363, 495, 337), HudPortraitDialogSpec.Box(495, 337, W, H));
            Assert.AreEqual(new Rect(21, 431, 458, 200), HudPortraitDialogSpec.Box(458, 200, W, H));
            // Ô ngang của remake dời về giữa stage dọc lệch tối đa 2 đơn vị so với luật trên, nên không đổi code.
            float dx = (HudStageSpec.Width - W) / 2, dy = (H - HudStageSpec.Height) / 2;
            Assert.AreEqual(30, HudZoneSpec.Box.x - dx, 2);
            Assert.AreEqual(362, HudZoneSpec.Box.y + dy, 2);
            Assert.AreEqual(2, HudEventsSpec.Box.x - dx, 2);
            Assert.AreEqual(363, HudEventsSpec.Box.y + dy, 2);
            Assert.AreEqual(21, HudCommunitySpec.BoxX - dx, 0.01f);
            // Hộp "Chưa làm" chỉ có ở remake: cùng luật.
            Rect todo = HudPortraitDialogSpec.Box(HudFrameSpec.Todo.Box.width, HudFrameSpec.Todo.Box.height, W, H);
            Assert.AreEqual(new Rect(75, 461, 350, 140), todo);
        }

        [Test]
        public void Clan_frame_scales_to_stage()
        {
            // com.g.p.sqi < sqba.a(FF) 0x2925b68 → sqat.a(W,S,khung) không Z; khung cố định 520×462, thu 500/520 quanh góc trái.
            Assert.AreEqual(500f / 520f, HudPortraitDialogSpec.Scale(HudClanSpec.Portrait.W, W), 1e-6f);
            Rect b = HudPortraitDialogSpec.Box(HudClanSpec.Portrait.W, HudClanSpec.Portrait.H, W, H);
            Assert.AreEqual(0, b.x);
            Assert.AreEqual(520, b.width);
            Assert.AreEqual(462, b.height);
        }

        [Test]
        public void Titles_stacks_list_over_detail()
        {
            // com.g.r.sqa nhánh dọc: nội dung sqat.a(480,U) = min(480, W − 40), khung 500 × 700.
            float cw = TitlesP.ContentW(W);
            Assert.AreEqual(460, cw);
            Assert.AreEqual(500, TitlesP.W(W));
            Assert.AreEqual(new Rect(0, 181, 500, 700), HudPortraitDialogSpec.Box(TitlesP.W(W), TitlesP.H, W, H));
            Assert.AreEqual(new Rect(20, 86, 460, 300), TitlesP.List(cw));
            Assert.AreEqual(new Rect(20, 398, 460, 72), TitlesP.Art(cw));
            Assert.AreEqual(new Rect(20, 474, 460, 142), TitlesP.Detail(cw));
            Assert.AreEqual(624, TitlesP.WearY(cw));
            Assert.AreEqual(400, TitlesP.RowW(cw));
            // Khi ngang thì khung giữ 480 (không đổi nhánh ngang).
            Assert.AreEqual(480, TitlesP.ContentW(HudStageSpec.Width));
        }

        [Test]
        public void BachHo_and_Ranking_grow_from_binary()
        {
            // e.sqjv: nội dung sqat.a(sqo.f()/2 = 534, U) = 460, danh sách 380 (0x2de0128) thay 220 (0x2de04f4).
            Assert.AreEqual(460, BachHoP.ContentW(W));
            Assert.AreEqual(-74, BachHoP.Shrink(W));
            Assert.AreEqual(528, BachHoP.FrameW(W));
            Assert.AreEqual(629, BachHoP.FrameH);
            Assert.AreEqual(0, BachHoP.Shrink(HudStageSpec.Width));
            // e.sqfr c() 0x2b8ffcc: rộng sqo.h − 40, thân 624 thay 310.
            Assert.AreEqual(5, RankingP.Grow(W));
            Assert.AreEqual(314, RankingP.ListGrow);
        }

        [Test]
        public void Guide_and_Privilege_fill_the_stage()
        {
            // sqbw nhánh dọc: danh sách (W − 24) × 240, thân (W − 24) × (H − 76 − 272) padTop 8; nút đóng sqbw.b() 0x29d17fc (W − 40, 4).
            Assert.AreEqual(476, GuideP.ContentW(W));
            Assert.AreEqual(332, GuideP.BodyY);
            Assert.AreEqual(720, GuideP.BodyH(H));
            Assert.AreEqual(new Rect(460, 4, 36, 36), GuideP.CloseRect(W));
            Assert.AreEqual(new Rect(1014, 18, 36, 36), HudGuideSpec.CloseRect(HudStageSpec.Width));
            Assert.AreEqual(0, GuideP.TabX(W, 600));
            Assert.AreEqual(50, GuideP.TabX(W, 400));
            // sqfn nhánh dọc (sqs 500 × 992, hẹp): thông tin 476 × 170, danh sách 476 × (h − 238) padTop 8; đóng sqfn.j() 0x2b81af8.
            Assert.AreEqual(476, PrivilegeP.ContentW(W));
            Assert.AreEqual(262, PrivilegeP.ListY);
            Assert.AreEqual(754, PrivilegeP.ListH(H));
            // Bảo điển sqr: chỉ nút đóng dời về (W − 40, 4) (sqr.h() 0x2875c2c), lệch như ô ngang.
            Assert.AreEqual(new Rect(461, 6, 32, 32), BaoDienP.Close(W));
            Assert.AreEqual(130, BaoDienP.PlateX(W));
        }

        [Test]
        public void TopUp_frame_and_cards_match_binary()
        {
            // g.sqag < sqf.d(FF) 0x2f0e1a0: khung (6, 42, W − 12, H − 48) co về nội dung + 64 rồi đặt giữa.
            Rect f = TopUpP.Frame(W, H, 6);
            Assert.AreEqual(new Rect(6, 150, 488, 804), f);
            Assert.AreEqual(new Rect(6, 42, 488, 1020), TopUpP.Frame(W, H, 9));
            Rect scroll = TopUpP.Scroll(f);
            Assert.AreEqual(new Rect(22, 194, 456, 740), scroll);
            Assert.AreEqual(new Rect(f.xMax - 40, f.y - 18, 44, 44), TopUpP.Close(f));
            // sqai dọc: thẻ min(150, (w − 32)/3), khe 6..24, cao 272..316; a(I) 0x302b4fc, b(I) 0x302c258.
            Assert.AreEqual(141.333f, TopUpP.CardW(scroll.width), 0.01f);
            Assert.AreEqual(6, TopUpP.Gap(scroll.width), 0.01f);
            Assert.AreEqual(316, TopUpP.CardH(scroll.height, 6), 0.01f);
            float[] xs = { 10, 157.333f, 304.667f };
            for (int i = 0; i < 6; i++)
            {
                Vector2 p = TopUpP.Slot(i, scroll.width, scroll.height, 6);
                Assert.AreEqual(xs[i % 3], p.x, 0.01f);
                Assert.AreEqual(i < 3 ? 88 : 410, p.y, 0.01f);
            }
            // sqai.a(F) 0x302dcd8, b(F) 0x302de64, c(F) 0x302dfc8.
            Assert.AreEqual(184.84f, TopUpP.AmountMid(316), 0.01f);
            Assert.AreEqual(256, TopUpP.PriceTop(316), 0.01f);
            Assert.AreEqual(0.45f * 280 + 45.5f, TopUpP.AmountMid(280), 0.01f);
            Assert.AreEqual(280 - 13 - 40, TopUpP.PriceTop(280), 0.01f);
        }
    }
}
