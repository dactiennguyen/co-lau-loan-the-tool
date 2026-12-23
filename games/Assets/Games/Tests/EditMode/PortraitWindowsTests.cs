using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using MarketP = Games.UI.Specs.HudMarketSpec.Portrait;
using QuestsP = Games.UI.Specs.HudQuestsSpec.Portrait;
using WelfareP = Games.UI.Specs.HudWelfareSpec.Portrait;
using CheckinP = Games.UI.Specs.HudCheckinSpec.Portrait;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md: Bạn bè, Nhiệm vụ, Chợ trời, Bản đồ thế giới, Phúc lợi khi dọc (stage 500 × 1068).
    public class PortraitWindowsTests
    {
        const float W = 500, H = 1068;

        [Test]
        public void Dialog_boxes_match_frida()
        {
            // P-friends / P-shop / P-quests.tw.log (03/12): khung e.sqbf 0,219 500×624; e.sqdm 0,181 500×700; e.sqiw thu 500/528, thấy ở 0, 301,9.
            Assert.AreEqual(new Rect(0, 219, 500, 624), HudPortraitDialogSpec.Box(HudFriendsSpec.Portrait.W, HudFriendsSpec.Portrait.H, W, H));
            Assert.AreEqual(new Rect(0, 181, 500, 700), HudPortraitDialogSpec.Box(MarketP.W, MarketP.H, W, H));
            Rect q = HudPortraitDialogSpec.Box(QuestsP.W(W), QuestsP.H, W, H);
            Assert.AreEqual(528, q.width);
            Assert.AreEqual(484, q.height);
            Assert.AreEqual(301.9f, q.y, 0.05f);
            Assert.AreEqual(500f / 528f, HudPortraitDialogSpec.Scale(QuestsP.W(W), W), 1e-5f);
            // Landscape dùng cùng công thức (khung Bạn bè ngang 300, 70).
            Assert.AreEqual(new Rect(300, 70, 468, 354), HudPortraitDialogSpec.Box(468, 354, 1068, 500));
        }

        [Test]
        public void Quests_portrait_parts_match_frida()
        {
            // Stack (20, 76) 488 × 388, v.sqco lùi 14, tab (146 / 264, 44).
            Assert.AreEqual(new Rect(20, 76, 488, 388), QuestsP.Detail(W));
            Assert.AreEqual(new Rect(34, 90, 460, 360), QuestsP.Empty(W));
            Assert.AreEqual(146, QuestsP.MainTab(W).x);
            Assert.AreEqual(264, QuestsP.SideTab(W).x);
        }

        [Test]
        public void Market_portrait_parts_match_frida_and_binary()
        {
            Assert.AreEqual(474, MarketP.BuyH);
            Assert.AreEqual(512, MarketP.SellingH);
            Assert.AreEqual(new Rect(50, 605, 260, 30), MarketP.Number);
            Assert.AreEqual(new Rect(340, 599, 140, 42), MarketP.Refresh);
            // Game gốc (sqdn.a4): ba ô ⌊440 / 3⌋ = 146 cách 10 ở 20 / 176 / 332. Bản làm lại hai ô Xu, Kim chia đều bề rộng 460: 225, cách 10.
            Assert.AreEqual(225, MarketP.MoneyW);
            Assert.AreEqual(20 + 460, MarketP.MoneyX + MarketP.MoneyStep + MarketP.MoneyW);
            // sqau.a(III): (417 − (1 − 1)·8 − 6) / 1 = 411.
            Assert.AreEqual(1, MarketP.Columns);
            Assert.AreEqual(411, MarketP.CardW);
            Assert.AreEqual(8, MarketP.Cols);
        }

        [Test]
        public void World_map_portrait_content_matches_frida()
        {
            // sqbz 1080 × 1068, Group (0, 174) (Frida, cuộn x −173 tới Thanh Khê).
            Assert.AreEqual(new Vector2(1080, 1068), WorldMapRules.ContentSize(W, H));
            Assert.AreEqual(new Vector2(0, 174), WorldMapRules.MapOffset(W, H));
            Assert.AreEqual(173, WorldMapRules.ScrollFor(HudWorldMapSpec.Regions[0].Hit, W, H).x);
            // Ngang 1068 × 500: không đổi.
            Assert.AreEqual(Vector2.zero, WorldMapRules.MapOffset(1068, 500));
        }

        [Test]
        public void Welfare_portrait_frame_matches_emulation_and_frida()
        {
            // sqf.d(FF) giả lập: khung 6, 42, 488 × 1020 (bản làm lại vẽ khung xanh ui/x1 ở ô này, không có tấm tên / nút đóng của sqf).
            Assert.AreEqual(new Rect(6, 42, 488, 1020), WelfareP.Frame(W, H));
            // Tab: cột 39,33 / 194 / 348,67, hàng 86 / 160; tab chọn 124 × 76 lùi (6, 4).
            Assert.AreEqual(39.333f, WelfareP.Tab(0, W).x, 0.01f);
            Assert.AreEqual(194f, WelfareP.Tab(4, W).x, 0.01f);
            Assert.AreEqual(160f, WelfareP.Tab(3, W).y);
            Assert.AreEqual(new Rect(33.333f, 156, 124, 76).ToString(), WelfareP.On(WelfareP.Tab(3, W)).ToString());
            // Bản làm lại: 3 tab hiện (Nạp đầu ẩn) một hàng, ScrollPane (22, 166) 456 × 876; 4 tab hai hàng (22, 240) 456 × 802;
            // 7 tab (1.2.0): (22, 314) 456 × 728 như Frida P-welfare.tw.log.
            Assert.AreEqual(new Rect(22, 166, 456, 876), WelfareP.View(3, W, H));
            Assert.AreEqual(new Rect(22, 240, 456, 802), WelfareP.View(4, W, H));
            Assert.AreEqual(new Rect(22, 314, 456, 728), WelfareP.View(7, W, H));
        }
    
        [Test]
        public void Checkin_portrait_page_matches_emulation()
        {
            // sql.a(F) 456: 3 khối, cao 1020 (= Frida P-welfare sqj 456 × 1020).
            Assert.AreEqual(1020, CheckinP.Calendar.yMax);
            Assert.AreEqual(CheckinP.ContentH, CheckinP.Calendar.yMax);
            // Rương mốc 7 / 28: tâm 130, 49,6 × 48 ở y 422; mốc 28 rương lớn 59,2 × 50,4 bị kẹp ở x 378,8 (chữ giữa 408,4).
            Rect r7 = CheckinP.ChestAt(7, 28, false), r28 = CheckinP.ChestAt(28, 28, true);
            Assert.AreEqual(105.2f, r7.x, 0.01f);
            Assert.AreEqual(422f, r7.y, 0.01f);
            Assert.AreEqual(378.8f, r28.x, 0.01f);
            Assert.AreEqual(419.6f, r28.y, 0.01f);
            Assert.AreEqual(408.4f, r28.center.x, 0.01f);
            // Ô lịch ngày 31/12/2026 (ô 31: cột 3, hàng 4) ở (201, 870); chấm đỏ tab chọn ở ô 3 (hàng 2, cột 1) (137,33; 162).
            Assert.AreEqual(201, CheckinP.DayX + CheckinP.DayStep * 3);
            Assert.AreEqual(870, CheckinP.DayY + CheckinP.DayStep * 4);
            Rect on = WelfareP.On(WelfareP.Tab(3, W));
            Assert.AreEqual(137.333f, on.xMax - WelfareP.DotRight, 0.01f);
            // Bản làm lại: Điểm danh là tab 1 (hàng 1, cột 2), chấm đỏ ở (292; 88).
            Rect checkin = WelfareP.On(WelfareP.Tab(1, W));
            Assert.AreEqual(292f, checkin.xMax - WelfareP.DotRight, 0.01f);
            Assert.AreEqual(88f, checkin.y + WelfareP.DotDy - WelfareP.OnDy, 0.01f);
        }
    }
}
