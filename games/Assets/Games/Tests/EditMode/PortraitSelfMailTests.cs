using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md#cửa-sổ: Menu, Bản thân, Hòm thư, Trò chuyện khi dọc. Số từ 1.1.2 (jadx + arm64 giả lập)
    // và Frida captures/portrait-2026-12-03/P-*.tw.log (stage 500 × 1068).
    public class PortraitSelfMailTests
    {
        const int W = 500, H = 1068;

        static float Top(float w, float h) => HudPortraitDialogSpec.Box(w, h, W, H).y;

        [Test]
        public void Menu_hangs_under_the_event_row_and_fits_its_content()
        {
            Assert.AreEqual(179, HudFrameSpec.Menu.Portrait.Top);
            Assert.AreEqual(330, HudFrameSpec.Menu.Portrait.Content);
            Assert.AreEqual(414, HudFrameSpec.Menu.Portrait.Height(H));
            Assert.AreEqual(144, HudFrameSpec.Menu.Portrait.Height(300), "a short stage keeps the 60 scroll minimum");
        }

        [Test]
        public void Self_window_frame_panel_and_bars()
        {
            Assert.AreEqual(500, HudSelfSpec.Portrait.W);
            Assert.AreEqual(792, HudSelfSpec.Portrait.H);
            Assert.AreEqual(135, Top(HudSelfSpec.Portrait.W, HudSelfSpec.Portrait.H));
            Assert.AreEqual(214, HudSelfSpec.Portrait.EquipW);
            Assert.AreEqual(176, HudSelfSpec.Portrait.Equip.RightX);
            Assert.AreEqual(268, HudSelfSpec.Portrait.Bar.X);
            Assert.AreEqual(new Rect(242, 151, 26, 26), HudSelfSpec.Portrait.HideHat.Box);
            Assert.AreEqual(new Rect(84, 76, 62, 16), HudSelfSpec.Portrait.Id);
        }

        [Test]
        public void Money_row_is_drawn_six_below_the_table_and_the_plus_actor_keeps_its_stage_spot()
        {
            Assert.AreEqual(225, HudSelfSpec.Portrait.Money.W, "hai ô Xu, Kim chia đều bề rộng 460");
            Assert.AreEqual(235, HudSelfSpec.Portrait.Money.Step);
            Assert.AreEqual(698, HudSelfSpec.Portrait.Money.Y);
            Assert.AreEqual(688, HudSelfSpec.Portrait.Money.Y + HudSelfSpec.Portrait.Money.HitDy, "Frida f.sqa y 205 up");
            Assert.AreEqual(702, HudSelfSpec.Portrait.Money.Y + HudSelfSpec.Portrait.Money.HitDy + HudSelfSpec.Portrait.Money.PlusInHit);
        }

        [Test]
        public void Tabs_bag_and_stats_page()
        {
            Assert.AreEqual(73, HudSelfSpec.Portrait.TabX);
            Assert.AreEqual(342, HudSelfSpec.Portrait.TabY);
            Assert.AreEqual(8, HudSelfSpec.Portrait.Bag.Cols);
            Assert.AreEqual(51, HudSelfSpec.Portrait.Bag.X);
            Assert.AreEqual(391, HudSelfSpec.Portrait.Bag.Y);
            Assert.AreEqual(new Rect(340, 736, 140, 42), HudSelfSpec.Portrait.Bag.SortButton);
            Assert.AreEqual(213, HudSelfSpec.Portrait.Stats.CardW);
            Assert.AreEqual(253, HudSelfSpec.Portrait.Stats.CardRightX);
            Assert.AreEqual(538, HudSelfSpec.Portrait.Stats.RowTop);
        }

        [Test]
        public void Skill_tree_shrinks_x_only_and_draws_lines()
        {
            Assert.AreEqual(new Rect(74, 3, 42, 42), HudSkillTabSpec.Portrait.SlotRect(0));
            Assert.AreEqual(8, HudSkillTabSpec.Portrait.SlotRect(3).x);
            Assert.AreEqual(92, HudSkillTabSpec.Portrait.SlotRect(3).y);
            Assert.AreEqual(139, HudSkillTabSpec.Portrait.SlotRect(6).x);
            Assert.AreEqual(new Rect(92, 47, 6, 15), HudSkillTabSpec.Portrait.VerticalRects(95, 220, 235)[0]);
            Assert.AreEqual(new Rect(26, 59, 137, 6), HudSkillTabSpec.Portrait.HorizontalRects(29, 160, 220)[0]);
            Assert.AreEqual(new Rect(21, 78, 16, 12), HudSkillTabSpec.Portrait.ArrowRect(29, 192));
            Assert.AreEqual(new Rect(243, 374, 237, 25), HudSelfSpec.Portrait.Skills.Points);
        }

        [Test]
        public void Mail_window_layout()
        {
            Assert.AreEqual(704, HudMailSpec.Portrait.H);
            Assert.AreEqual(179, Top(HudMailSpec.Portrait.W, HudMailSpec.Portrait.H));
            HudMailSpec.Layout l = HudMailSpec.Portrait.Box;
            Assert.AreEqual(new Rect(20, 80, 460, 250), l.List);
            Assert.AreEqual(new Rect(20, 336, 460, 300), l.Detail);
            Assert.AreEqual(new Rect(370, 642, 110, 42), l.ClaimAll);
            Assert.AreEqual(112, l.RowGrow);
            Assert.AreEqual(new[] { 63f, 200f, 318f }, l.TabX);
        }

        [Test]
        public void Mail_send_tab_layout()
        {
            HudMailSendSpec.Layout l = HudMailSendSpec.Portrait.Box;
            Assert.AreEqual(new Rect(0, 20, 452, 34), l.To);
            Assert.AreEqual(new Rect(0, 76, 452, 34), l.Subject);
            Assert.AreEqual(new Rect(0, 132, 452, 70), l.Body);
            Assert.AreEqual(208, l.AttachY);
            Assert.AreEqual(318, l.AttachStep * 5 + l.AttachSize, "com.g.h.sqaf.getPrefWidth");
            Assert.AreEqual(new Rect(352, 342, 120, 40), l.Send);
            Assert.AreEqual(new Rect(20, 388, 460, 288), l.Bag);
            Assert.AreEqual(17, l.CellX);
            Assert.LessOrEqual(l.CellX + l.Step * (l.Cols - 1) + l.Cell, l.BagView.width);
            Assert.IsFalse(l.FormPanel);
            Assert.AreEqual(0, l.AttachLabel.height);
        }

        [Test]
        public void Mail_send_tab_parts_do_not_overlap([Values] bool portrait)
        {
            HudMailSendSpec.Layout l = portrait ? HudMailSendSpec.Portrait.Box : HudMailSendSpec.Layout.Landscape;
            Assert.IsFalse(l.Form.Overlaps(l.Bag));
            Assert.LessOrEqual(l.AttachY + l.AttachSize, l.Fee.y);
            Assert.LessOrEqual(l.Fee.yMax, l.Form.height);
            Assert.IsFalse(l.Send.Overlaps(l.Bag));
        }

        [Test]
        public void Chat_window_list_grows_with_the_stage()
        {
            Assert.AreEqual(700, HudWorldChatSpec.Portrait.ListH(H));
            Assert.AreEqual(884, HudWorldChatSpec.Portrait.H(H));
            Assert.AreEqual(89, Top(HudWorldChatSpec.Portrait.W, HudWorldChatSpec.Portrait.H(H)));
            Assert.AreEqual(788, HudWorldChatSpec.Portrait.BarY(H));
            Assert.AreEqual(824, HudWorldChatSpec.Portrait.InputY(H));
            Assert.AreEqual(300, HudWorldChatSpec.Portrait.ListH(600));
        }
    }
}
