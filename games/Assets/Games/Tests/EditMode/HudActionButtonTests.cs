using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using ActionButtonSpec = Games.UI.Specs.HudControlsSpec.Action;

namespace Games.Tests
{
    public class HudActionButtonTests
    {
        static BattleReward Reward(long hpMax = 2, long pointsMax = 4) =>
            new BattleReward { Won = true, Exp = 80, Money = 40, Bonus = 20, Now = new ResultStats { Hp = 1, HpMax = hpMax, PointsMax = pointsMax } };

        [Test]
        public void Hud_action_button_sits_where_sqag_layout_puts_it()
        {
            Assert.AreEqual((464, 20), HudActionButton.At(1068, 500, false), "((W − 140) × 0.5, 20) 0x36a3158");
            Assert.AreEqual((464, 20), HudActionButton.At(1069, 500, false), "(int) cắt 464,5");
            Assert.AreEqual((583, 20), HudActionButton.At(1307, 500, false));
            Assert.AreEqual((180, 272 + 15), HudActionButton.At(500, 1110, true), "Q: 272 + R, R = max(0, round(1110·60/889) − 60) = 15 (0x36a1f3c, 0x36a2040)");
            Assert.AreEqual((180, 272), HudActionButton.At(500, 889, true));
            Assert.AreEqual((180, 272), HudActionButton.At(500, 500, true), "R không âm");
            Assert.AreEqual((140, 42), (ActionButtonSpec.W, ActionButtonSpec.H));
        }

        [Test]
        public void Hud_action_button_fires_on_release_inside_and_drops_its_label_while_pressed()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var b = new HudActionButton(host.transform);
                Assert.IsFalse(b.Shown, "lệnh của bản đồ là sqa.o: b = false");
                int fired = 0;
                b.Set(BattleResultSpec.Close.Label, () => fired++);
                Assert.AreEqual((true, "Đóng"), (b.Shown, b.Label));
                RectTransform label = b.Node.Find("Label") as RectTransform;
                Vector2 up = label.anchoredPosition;
                b.Press(true);
                Assert.AreEqual(-ActionButtonSpec.PressDrop * HudStageSpec.Scale, label.anchoredPosition.y - up.y, 1e-4, "bấm: chữ thấp 2 (0x27e5ccc)");
                b.Release(false);
                Assert.AreEqual((0, false), (fired, b.Pressed), "nhả ngoài ô: không bắn (0x369e2d4)");
                Assert.AreEqual(up, label.anchoredPosition);
                b.Press(true);
                b.Release(true);
                Assert.AreEqual(1, fired, "nhả trong ô: sqag.b() 0x36b33c8");
                b.Release(true);
                Assert.AreEqual(1, fired, "không bấm thì nhả không bắn");
                b.Clear();
                Assert.IsFalse(b.Shown);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void Closing_from_the_hud_puts_the_button_back_and_removes_the_dialog()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var world = new WorldScreen();
                world.Create(null, host.transform);
                HudActionButton action = world.Hud.ActionButton;
                var view = new ResultDialogView(world.Root, Reward(), 1068, 500, false);
                world.AttachResult(view);
                Assert.AreEqual((true, "Đóng"), (action.Shown, action.Label), "sqlf.D 0x113b928, 0x113bfb0");
                Assert.Less(view.Root.GetSiblingIndex(), world.Hud.Root.GetSiblingIndex(), "hộp sql vẽ dưới HUD scene2d");
                action.Press(true);
                action.Release(true);
                Assert.IsTrue(view.Root == null, "sqaf.e(−241219)");
                Assert.IsFalse(action.Shown, "t.a(sqir.a): sqa.o → ẩn");
                Assert.IsNull(world.Result);

                var other = new ResultDialogView(world.Root, Reward(), 1068, 500, false);
                world.AttachResult(other);
                other.Close();
                Assert.IsFalse(action.Shown, "hộp đóng đường khác cũng trả nút");
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
