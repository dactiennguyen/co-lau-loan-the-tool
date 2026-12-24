using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using ClusterPortrait = Games.UI.Specs.HudClusterSpec.Portrait;
using Chat = Games.UI.Specs.HudChatSpec.Portrait;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md#hud-bản-đồ: cụm trên phải, khung chân dung thứ hai, bàn phím 4 nút, thanh chat khi dọc.
    public class PortraitHudTopTests
    {
        [Test]
        public void Cluster_matches_the_portrait_branch_of_sqfq()
        {
            // Giả lập sqfq.a(500, 1068, true) + layout 0x39198f0 + draw 0x39248e0; cụm (200, 10) như Frida v.sqfu.
            Assert.AreEqual(new Rect(262, 50, 38, 38), ClusterPortrait.Mail);
            Assert.AreEqual(new Rect(289, 4, 38, 38), ClusterPortrait.Topup);
            Assert.AreEqual(new Rect(304, 50, 38, 38), ClusterPortrait.Menu);
            Assert.AreEqual(new Rect(346, 50, 38, 38), ClusterPortrait.Map);
            Assert.AreEqual(new Rect(288, 48, 14, 14), ClusterPortrait.MailDot);
            Assert.AreEqual(new Rect(388, 55, 112, 28), ClusterPortrait.NameBacking);
            Assert.AreEqual(new Rect(392, 58, 104, 22), ClusterPortrait.MapName);
            // sqfq draw: đỉnh chữ = đáy nền + (28 + sqd.b())/2, b() = 17 regular14 → đỉnh chữ hoa = nền.y + 10 (ảnh máy 65.3).
            Assert.AreEqual(ClusterPortrait.NameBacking.y + 10, ClusterPortrait.MapNameCapTop);
            Assert.AreEqual(new Rect(388, 85, 112, 26), ClusterPortrait.Zone.Box);
            // Chữ "Khu N": tâm (rộng − 14)/2 có mũi tên, rộng/2 không mũi tên (a11 0x3930da4: x 437 / 444 khi ô ở 388).
            Assert.AreEqual(49f, ClusterPortrait.Zone.Text.center.x);
            Assert.AreEqual(56f, ClusterPortrait.Zone.TextNoArrow.center.x);
            Assert.AreEqual(new Rect(86, 10, 14, 10), ClusterPortrait.Zone.ArrowRect);
        }

        [Test]
        public void Quick_row_is_shorter_and_lower_in_portrait()
        {
            // G = (W − (54n + 14), …, 54n + 14, 60): n = 5 → nền 216, 115, 284 × 60; n = 4 → 270, 115, 230 × 60.
            Assert.AreEqual(new Rect(216, 115, 284, 60), ClusterPortrait.Row.Backing(5));
            Assert.AreEqual(new Rect(270, 115, 230, 60), ClusterPortrait.Row.Backing(4));
            Assert.AreEqual(new Rect(190, 115, 26, 40), ClusterPortrait.Row.Toggle(5));
            Assert.AreEqual(new Rect(244, 115, 26, 40), ClusterPortrait.Row.Toggle(4));
            Assert.AreEqual(230, ClusterPortrait.Row.IconX(5, 0));
            Assert.AreEqual(446, ClusterPortrait.Row.IconX(5, 4));
            Assert.AreEqual(284, ClusterPortrait.Row.IconX(4, 0));
            // Chữ dưới icon (a14 0x3936b3c): tâm x icon.x + 20, y lên 911 → hộp chữ trên 157 như bản ngang 128 = 500 − 372.
            Assert.AreEqual(ClusterPortrait.Row.IconSize / 2, HudClusterSpec.Row.LabelW / 2 - ClusterPortrait.Row.LabelDx);
            Assert.AreEqual(157, ClusterPortrait.Row.LabelY);
            Assert.AreEqual(1068 - 911, ClusterPortrait.Row.LabelY);
            Assert.AreEqual(28, ClusterPortrait.Row.WelfareDotDx);
            Assert.AreEqual(119, ClusterPortrait.Row.WelfareDotY);
            // Bản ngang không đổi.
            Assert.AreEqual(new Rect(788, 82, 280, 64), HudClusterSpec.Row.Backing(5));
            Assert.AreEqual(798, HudClusterSpec.Row.IconX(5, 0));
        }

        [Test]
        public void Selected_frame_moves_under_the_cluster_in_portrait()
        {
            Assert.AreEqual(246, HudLogic.SelectedX(500, true));
            Assert.AreEqual(814, HudLogic.SelectedX(1068, true));
            Assert.AreEqual(729, HudLogic.SelectedX(983, true));
            Assert.AreEqual(290f, HudLogic.SelectedY(true));
            Assert.AreEqual(410, HudLogic.SelectedX(1068, false));
            Assert.AreEqual(HudInfoSpec.Selected.Y, HudLogic.SelectedY(false));
        }

        [Test]
        public void Dpad_shifts_by_the_portrait_offset_of_sqag()
        {
            // (O, P): ngang (0, 8), dọc (−73, 40 + R); pad ngang đã gồm (0, 8).
            Assert.AreEqual(new Vector2(-73, 44), HudControlsSpec.Portrait.PadShift(1068));
            Assert.AreEqual(new Vector2(-73, 32), HudControlsSpec.Portrait.PadShift(889));
            // Tâm nút lên khi dọc ở 1068: x 199 − 73 = 126, cách đáy (500 − 378) + 44 = 166.
            Vector2 up = HudControlsSpec.Pad.UpCenter;
            Assert.AreEqual(126f, up.x + HudControlsSpec.Portrait.PadShift(1068).x);
            Assert.AreEqual(166f, HudStageSpec.Height - up.y + HudControlsSpec.Portrait.PadShift(1068).y);
        }

        [Test]
        public void Open_chat_bar_matches_frida()
        {
            Rect panel = Chat.Panel(500, 1068);
            Assert.AreEqual(new Rect(8, 638, 484, 150), panel);
            Assert.AreEqual(new Rect(10, 4, 424, 88), Chat.Messages(panel.width, panel.height));
            Assert.AreEqual(new Rect(440, 6, 36, 36), Chat.Expand(panel.width));
            Assert.AreEqual(new Rect(10, 106, 76, 24), Chat.Channel(panel.height));
            Assert.AreEqual(new Rect(92, 96, 332, 44), Chat.Input(panel.width, panel.height));
            Assert.AreEqual(new Rect(430, 96, 44, 44), Chat.Send(panel.width, panel.height));
            // Cùng công thức layout 0x3700fd8 cho ra bố cục ngang 464 × 174.
            Assert.AreEqual(HudChatSpec.Messages, Chat.Messages(464, 174));
            Assert.AreEqual(HudChatSpec.ExpandRect, Chat.Expand(464));
            Assert.AreEqual(HudChatSpec.ChannelRect, Chat.Channel(174));
            Assert.AreEqual(HudChatSpec.InputRect, Chat.Input(464, 174));
            Assert.AreEqual(HudChatSpec.SendRect, Chat.Send(464, 174));
            // Đáy 268 + R: 889 → 268.
            Assert.AreEqual(1068 - 268 - 150, Chat.Panel(500, 889).y);
        }

        // Project đặt 05/12: nạp tắt thì tầng dưới của cụm dời lên một tầng (46), hàng sự kiện 36; nạp bật thì như game gốc.
        [Test]
        public void Hidden_topup_lifts_the_portrait_cluster_into_the_corner()
        {
            Vector2Int? old = StageSize.ScreenOverride;
            StageSize.ScreenOverride = new Vector2Int(1080, 2376);
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var cluster = new HudCluster((RectTransform)host.transform, new HudCluster.Actions());
                Transform root = host.transform.Find("Cluster");
                float Top(string path) => -((RectTransform)root.Find(path)).anchoredPosition.y / HudStageSpec.Scale;
                var s = new HudState();
                Assert.IsFalse(s.TopUp.Enabled);
                cluster.Show("M", s);
                Assert.AreEqual(46, ClusterPortrait.Mail.y - ClusterPortrait.Topup.y);
                Assert.AreEqual(ClusterPortrait.Mail.y - ClusterPortrait.NoTopupLift, Top("Mail"), 0.01f);
                Assert.AreEqual(ClusterPortrait.Menu.y - ClusterPortrait.NoTopupLift, Top("Menu"), 0.01f);
                Assert.AreEqual(ClusterPortrait.NameBacking.y - ClusterPortrait.NoTopupLift, Top("NameBacking"), 0.01f);
                Assert.AreEqual(ClusterPortrait.Zone.Box.y - ClusterPortrait.NoTopupLift, Top("Zone"), 0.01f);
                Assert.AreEqual(-ClusterPortrait.RowLift, Top("QuickRow"), 0.01f);
                Assert.IsFalse(root.Find("Topup").gameObject.activeSelf);
                // Nút Nạp Kim: dưới Thư, không chạm hàng icon; có nút Nạp thì bên phải nút Nạp (docs/app/hud-windows.md#nút-nạp-kim).
                Assert.AreEqual(ClusterPortrait.Donate.y, Top("Donate"), 0.01f);
                Assert.GreaterOrEqual(ClusterPortrait.Donate.y, ClusterPortrait.Mail.yMax - ClusterPortrait.NoTopupLift);
                Assert.LessOrEqual(ClusterPortrait.Donate.yMax, ClusterPortrait.Row.IconY - ClusterPortrait.RowLift);

                s.TopUp.Enabled = true;
                cluster.Show("M", s);
                Assert.AreEqual(ClusterPortrait.Mail.y, Top("Mail"), 0.01f);
                Assert.AreEqual(ClusterPortrait.DonateWithTopup.y, Top("Donate"), 0.01f);
                Assert.GreaterOrEqual(ClusterPortrait.DonateWithTopup.x, ClusterPortrait.Topup.xMax);
                Assert.AreEqual(ClusterPortrait.Zone.Box.y, Top("Zone"), 0.01f);
                Assert.AreEqual(0, Top("QuickRow"), 0.01f);
                Assert.IsTrue(root.Find("Topup").gameObject.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(host);
                StageSize.ScreenOverride = old;
            }
        }

        // Hộp khu dọc rộng 112 (hộp ngang 150): chữ dài như "Tranh Bá · Khu 3" ở chiến trường Tranh Bá thu cỡ cho nằm trong hộp, cách hai
        // đầu bo tròn TextPad; "Khu N" giữ cỡ gốc, chữ quá dài dừng ở cỡ nhỏ nhất.
        [Test]
        public void Long_zone_label_shrinks_to_stay_inside_the_box()
        {
            Vector2Int? old = StageSize.ScreenOverride;
            var portrait = new GameObject("Portrait", typeof(RectTransform));
            var landscape = new GameObject("Landscape", typeof(RectTransform));
            try
            {
                int full = Mathf.RoundToInt(HudClusterSpec.Zone.TextSize * HudStageSpec.Scale), min = Mathf.RoundToInt(HudClusterSpec.Zone.MinTextSize * HudStageSpec.Scale);
                string label = Games.Core.ClanWar.ClanWarText.ZoneBox(new Games.Core.ClanWar.ClanWarStatus { Zone = 3 });
                Assert.AreEqual("Tranh Bá · Khu 3", label);

                StageSize.ScreenOverride = new Vector2Int(1080, 2376);
                var cluster = new HudCluster((RectTransform)portrait.transform, new HudCluster.Actions());
                var zone = portrait.transform.Find("Cluster/Zone/Text").GetComponent<UnityEngine.UI.Text>();
                var s = new HudState();
                cluster.Show("M", s);
                Assert.AreEqual(("Khu 0", full), (zone.text, zone.fontSize), "Khu N giữ cỡ gốc");
                s.Zone.Arrow = false;
                s.Zone.Label = label;
                cluster.Show("M", s);
                Assert.AreEqual(label, zone.text);
                Assert.GreaterOrEqual(zone.fontSize, min);
                Assert.LessOrEqual(UiKit.TextWidth(zone), ClusterPortrait.Zone.Box.width - 2 * HudClusterSpec.Zone.TextPad, "chữ nằm trong hộp dọc");
                s.Zone.Label = new string('W', 40);
                cluster.Show("M", s);
                Assert.AreEqual(min, zone.fontSize, "chữ quá dài: dừng ở cỡ nhỏ nhất");
                s.Zone.Label = null;
                s.Zone.Arrow = true;
                cluster.Show("M", s);
                Assert.AreEqual(full, zone.fontSize, "về chữ ngắn thì về cỡ gốc");

                StageSize.ScreenOverride = new Vector2Int(2307, 1080);
                var wide = new HudCluster((RectTransform)landscape.transform, new HudCluster.Actions());
                var wideZone = landscape.transform.Find("Cluster/Zone/Text").GetComponent<UnityEngine.UI.Text>();
                s.Zone.Arrow = false;
                s.Zone.Label = label;
                wide.Show("M", s);
                Assert.LessOrEqual(UiKit.TextWidth(wideZone), HudClusterSpec.Zone.Box.width - 2 * HudClusterSpec.Zone.TextPad, "chữ nằm trong hộp ngang");
            }
            finally
            {
                Object.DestroyImmediate(portrait);
                Object.DestroyImmediate(landscape);
                StageSize.ScreenOverride = old;
            }
        }
    }
}
