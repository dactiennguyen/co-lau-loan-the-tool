using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class HudClusterTests
    {
        [Test]
        public void Hud_cluster_numbers()
        {
            Assert.AreEqual(new Rect(750, 12, 14, 14), HudClusterSpec.Round.MailDot);
            Assert.AreEqual(new Rect(918, 52, 150, 26), HudClusterSpec.Zone.Box);
            Assert.AreEqual(986, HudClusterSpec.Zone.Box.x + HudClusterSpec.Zone.Text.center.x, 1e-4f);
            Assert.AreEqual(10, HudClusterSpec.Zone.ArrowRect.height);
            Assert.AreEqual(new Rect(788, 82, 280, 64), HudClusterSpec.Row.Backing(5));
            Assert.AreEqual(86, HudClusterSpec.Row.WelfareDotY);
            // Dải 18+ (x 254) đã bỏ khỏi màn bản đồ theo yêu cầu 03/12; chữ phiên bản ở góc dưới-phải đối xứng dòng FPS.
            Assert.AreEqual(HudStageSpec.Width - WorldHudSpec.Fps.x, WorldHudSpec.Version.xMax, 1e-4f);
            Assert.AreEqual(305, HudChatSpec.ButtonRect.x);
            Assert.AreEqual(new Rect(0, 29, 26, 40), HudQuestSpec.ArrowRect);
            Assert.AreEqual(new Rect(2, 137, 18, 13), WorldHudSpec.Card.Focus);
            Assert.AreEqual(22, WorldHudSpec.Card.TextX);
            Assert.AreEqual(132, WorldHudSpec.Card.TextY);
        }

        [Test]
        public void Quick_row_has_four_icons_by_default_and_sizes_itself_by_count()
        {
            Assert.IsFalse(new HudState().Frame.QuickRowFull, "sqh.d khởi −1 → P = 0");
            Assert.AreEqual(226, HudClusterSpec.Row.Width(4));
            Assert.AreEqual(new Rect(842, 82, 226, 64), HudClusterSpec.Row.Backing(4));
            Assert.AreEqual(new Rect(816, 82, 26, 40), HudClusterSpec.Row.Toggle(4));
            Assert.AreEqual(new Rect(762, 82, 26, 40), HudClusterSpec.Row.Toggle(5));
            Assert.AreEqual(852, HudClusterSpec.Row.IconX(4, 0));
            Assert.AreEqual(1014, HudClusterSpec.Row.IconX(4, 3));
            Assert.AreEqual(798, HudClusterSpec.Row.IconX(5, 0));
        }

        [Test]
        public void Zone_arrow_sits_at_124_10_and_the_text_centres_without_it()
        {
            Assert.AreEqual(new Rect(124, 10, 14, 10), HudClusterSpec.Zone.ArrowRect);
            Assert.AreEqual(986, HudClusterSpec.Zone.Box.x + HudClusterSpec.Zone.Text.center.x, 1e-4);
            Assert.AreEqual(993, HudClusterSpec.Zone.Box.x + HudClusterSpec.Zone.TextNoArrow.center.x, 1e-4);
            Assert.IsTrue(new HudState().Zone.Arrow);
        }
    }
}
