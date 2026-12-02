using System;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using A = Games.UI.Specs.HudControlsSpec.Action;

namespace Games.Tests
{
    public class RewardDialogFixTests
    {
        static BattleReward Reward(long hpMax = 2, long pointsMax = 4) =>
            new BattleReward { Won = true, Exp = 80, Money = 40, Bonus = 20, Now = new ResultStats { Hp = 1, HpMax = hpMax, PointsMax = pointsMax } };

        [Test]
        public void Row_numbers_follow_sqdn_d()
        {
            Assert.AreEqual("+125", ResultText.Row(125), "n >= 1: \"+\" + n (0xa9eecc, 0xa9f458)");
            Assert.AreEqual("+1", ResultText.Row(1));
            Assert.AreEqual("   0", ResultText.Row(0), "n == 0: cs[25] = 20 20 20 30 (0xa9f190)");
            Assert.AreEqual("-40", ResultText.Row(-40), "n < 0: String.valueOf(n) (0xa9f168, 0xa9f2c0)");
            Assert.AreEqual("-2147483648", ResultText.Row(int.MinValue));
        }

        [Test]
        public void Every_row_ends_the_count_at_three_spaces_and_zero()
        {
            BattleReward r = Reward();
            var m = new ResultDialogModel(r, ResultLayout.At(1068, 500), BattleResultSpec.LevelSparkLine);
            Assert.AreEqual(("+60", "+40", "+20"), (ResultText.Row(m.T), ResultText.Row(m.U), ResultText.Row(m.V)));
            for (int i = 0; i < BattleResultSpec.Delay + BattleResultSpec.EaseTicks; i++) m.Step();
            Assert.AreEqual(("   0", "   0", "   0"), (ResultText.Row(m.T), ResultText.Row(m.U), ResultText.Row(m.V)), "sqeh.a(v, 50) = 0");
        }

        [Test]
        public void Third_bar_wraps_only_when_its_max_is_at_least_one()
        {
            foreach ((long max, long extra, int wraps, long value) in new[] { (0L, 50L, 0, 50L), (-5L, 50L, 0, 50L), (1L, 1L, 1, 0L), (100L, 150L, 1, 50L) })
            {
                var r = new BattleReward { Won = true, Money = (int)extra, Now = new ResultStats { HpMax = 1, PointsMax = max } };
                var m = new ResultDialogModel(r, ResultLayout.At(1068, 500), BattleResultSpec.LevelSparkLine);
                for (int i = 0; i < BattleResultSpec.Delay + BattleResultSpec.EaseTicks; i++) m.Step();
                Assert.AreEqual((wraps > 0, value), (m.Wraps > 0, m.PointsValue), "b(J) 0xaa9200: cmp w8, 1; b.lt 0xaa9660, O = " + max);
                Assert.AreEqual(wraps > 0, m.PointsSpark != null);
            }
        }

        [Test]
        public void Zero_max_stops_the_draw_where_the_division_throws()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var hp = new ResultDialogView(host.transform, Reward(hpMax: 0), 1068, 500, false);
                Assert.AreEqual(new[] { "Frame", "Stamp", "Level", "Hp Trough" }, Visible(hp), "0xa830a4: sau rãnh HP");
                hp.Close();
                var points = new ResultDialogView(host.transform, Reward(pointsMax: 0), 1068, 500, false);
                string[] shown = Visible(points);
                Assert.AreEqual("Points Icon", shown[shown.Length - 1], "0xa8ed40: trước thanh 3");
                CollectionAssert.DoesNotContain(shown, "Points Fill");
                CollectionAssert.DoesNotContain(shown, "Exp Gain");
                points.Close();
                var negative = new ResultDialogView(host.transform, Reward(pointsMax: -5), 1068, 500, false);
                CollectionAssert.Contains(Visible(negative), "Bonus Gain");
                Assert.AreEqual("0/-5", negative.Root.Find("Points Text").GetComponent<Text>().text, "O < 0: chữ ab/O vẫn vẽ (0xa926c8)");
                negative.Close();
            }
            finally { Object.DestroyImmediate(host); }
        }

        static string[] Visible(ResultDialogView v)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (Transform c in v.Root)
                if (c.gameObject.activeSelf && !c.name.StartsWith("Spark", StringComparison.Ordinal) && !c.name.StartsWith("Stamp", StringComparison.Ordinal)) names.Add(c.name);
                else if (c.gameObject.activeSelf && c.name.StartsWith("Stamp", StringComparison.Ordinal) && !names.Contains("Stamp")) names.Add("Stamp");
            return names.ToArray();
        }

        [Test]
        public void Hud_action_button_sits_where_sqag_layout_puts_it()
        {
            Assert.AreEqual((464, 20), HudActionButton.At(1068, 500, false), "((W − 140) × 0.5, 20) 0x36a3158");
            Assert.AreEqual((464, 20), HudActionButton.At(1069, 500, false), "(int) cắt 464,5");
            Assert.AreEqual((583, 20), HudActionButton.At(1307, 500, false));
            Assert.AreEqual((180, 272 + 15), HudActionButton.At(500, 1110, true), "Q: 272 + R, R = max(0, round(1110·60/889) − 60) = 15 (0x36a1f3c, 0x36a2040)");
            Assert.AreEqual((180, 272), HudActionButton.At(500, 889, true));
            Assert.AreEqual((180, 272), HudActionButton.At(500, 500, true), "R không âm");
            Assert.AreEqual((140, 42), (A.W, A.H));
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
                Assert.AreEqual(-A.PressDrop * HudStageSpec.Scale, label.anchoredPosition.y - up.y, 1e-4, "bấm: chữ thấp 2 (0x27e5ccc)");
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

        [Test]
        public void Release_keys_clears_the_hero_flags_and_the_key_table()
        {
            var layout = new MapLayout { rows = 4, cols = 4, tiles = new byte[16], types = new byte[16], extra = new byte[16] };
            var body = new PlatformBody(layout, 100, 100);
            int cleared = 0;
            body.KeyTableCleared = () => cleared++;
            body.KeyDown(AttackSpec.Key.Up);
            body.KeyDown(AttackSpec.Key.Right);
            Assert.AreEqual((true, true), (body.KeyFlag(AttackSpec.Key.Up), body.KeyFlag(AttackSpec.Key.Right)));
            body.ReleaseKeys();
            Assert.AreEqual((false, false, 0, 1), (body.KeyFlag(AttackSpec.Key.Up), body.KeyFlag(AttackSpec.Key.Right), body.JumpBuffer, cleared),
                "sqlf.v 0x1150828: sqcf.b() rồi sqfr.d()");
        }
    }
}
