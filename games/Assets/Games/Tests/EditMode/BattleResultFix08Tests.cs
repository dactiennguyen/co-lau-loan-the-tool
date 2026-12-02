using System.IO;
using System.Linq;
using Games.Core.Art;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;
using F = Games.Core.Specs.BattleFighterSpec;
using S = Games.Core.Specs.BattleResultSpec;

namespace Games.Tests
{
    public class BattleResultFix08Tests
    {
        static BattleReward Reward(bool won, int exp, int money, int bonus, int extra, long beforeExp, long points, long pointsMax) => new BattleReward
        {
            Won = won, Exp = exp, Money = money, Bonus = bonus, Extra = extra,
            From = new[] { 150, 300, 500 }, To = new[] { 300, 500, 750 },
            Before = new ResultStats { Level = 3, Exp = beforeExp, Points = points },
            Now = new ResultStats { Level = 3, Hp = 130, HpMax = 150, PointsMax = pointsMax },
        };

        static ResultDialogModel Model(BattleReward r) => new ResultDialogModel(r, ResultLayout.At(1068, 500), S.TitleLine);

        [Test]
        public void The_count_up_waits_25_ticks_then_eases_out_over_25_like_sqeh()
        {
            int[] want =
            {
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 79, 154, 226, 295, 360, 423, 482, 538, 591, 640, 687,
                730, 770, 807, 840, 871, 898, 922, 943, 960, 975, 986, 994, 999, 1000, 1000, 1000,
            };
            CollectionAssert.AreEqual(want, Enumerable.Range(0, want.Length).Select(ResultEase.Progress).ToArray());
            CollectionAssert.AreEqual(new[] { 74, 68, 62, 57 }, new[] { 26, 27, 28, 29 }.Select(n => ResultEase.Down(80, n)).ToArray());
            CollectionAssert.AreEqual(new[] { -47, -43, -39, -36 }, new[] { 26, 27, 28, 29 }.Select(n => ResultEase.Down(-50, n)).ToArray());
            CollectionAssert.AreEqual(new[] { 7, 7, 7, 6, 6, 5, 5, 5, 4, 4, 3, 3, 3, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0 },
                Enumerable.Range(24, 28).Select(n => ResultEase.Down(7, n)).ToArray());
            CollectionAssert.AreEqual(new long[] { 197, 218, 238, 257 }, new[] { 26, 27, 28, 29 }.Select(n => ResultEase.Up(176, 276, n)).ToArray());
            Assert.AreEqual(237000100L, ResultEase.Up(100, 3000000000L, 26));
        }

        [Test]
        public void The_packet_numbers_map_like_sqnc_a48()
        {
            ResultDialogModel won = Model(Reward(true, 30, 7, 10, 9, 176, 0, 1000));
            Assert.AreEqual((20, 7, 10), (won.Q, won.R, won.S0));
            Assert.AreEqual("Thưởng", won.Title);
            Assert.AreEqual(9213, won.Stamp);
            ResultDialogModel lost = Model(Reward(false, 30, 7, 10, 9, 176, 0, 1000));
            Assert.AreEqual((0, 7, 10), (lost.Q, lost.R, lost.S0));
            Assert.AreEqual("Điểm Phạt", lost.Title);
            Assert.AreEqual(9214, lost.Stamp);
        }

        [Test]
        public void The_panel_is_laid_out_from_the_sqdn_constructor()
        {
            ResultLayout l = ResultLayout.At(1068, 500);
            Assert.AreEqual((413, 115, 242, 269), (l.X, l.Y, l.W, l.H));
            Assert.AreEqual((34, 60, 86, 116, 122), (l.HpY, l.ExpY, l.PointsY, l.RuleY, l.LabelY));
            Assert.AreEqual((164, 189, 199, 241), (l.PointsRowY, l.ExpRowY, l.TitleY, l.BonusRowY));
            Assert.AreEqual((398, 115, 272, 269), l.Frame);
            Assert.AreEqual((650, 379), l.Stamp);
            Assert.AreEqual((544, 186), l.ExpSpark);
            Assert.AreEqual((544, 212), l.PointsSpark);
            Assert.AreEqual((287, 262, 339), (l.TextY(l.ExpRowY), l.TextY(l.PointsRowY), l.TextY(l.BonusRowY)));
            Assert.AreEqual(26, S.Rule.Length);
        }

        [Test]
        public void The_bars_and_texts_match_the_draw_emulation()
        {
            ResultDialogModel m = Model(Reward(true, 8, 4, 0, 0, 176, 40, 1000));
            Assert.AreEqual(175, m.HpWidth);
            Assert.AreEqual(172, m.ExpPerMille);
            Assert.AreEqual(34, m.ExpWidth);
            Assert.AreEqual(8, m.PointsWidth);
            Assert.AreEqual("130/150", m.HpText);
            Assert.AreEqual("17,2%", m.ExpText);
            Assert.AreEqual("40/1.000", m.PointsText);
            Assert.AreEqual(new[] { 0, 986, 993, 6, 496, 1000, 0 },
                new long[] { 150, 299, 300, 151, 225, 400, 0 }.Select(v => ResultBars.PerMille(v, 150, 300)).ToArray());
            Assert.AreEqual("1.234.567", ResultText.Group(1234567));
            Assert.AreEqual("10.000", ResultText.Group(10000));
            Assert.AreEqual("999", ResultText.Group(999));
            Assert.AreEqual("-5000", ResultText.Group(-5000));
            Assert.AreEqual("0,5%", ResultText.Percent(5));
            Assert.AreEqual("100,0%", ResultText.Percent(1000));
            Assert.AreEqual("+8", ResultText.Plus(8));
        }

        [Test]
        public void The_gains_count_down_while_the_bars_fill()
        {
            ResultDialogModel m = Model(Reward(true, 80, 40, 20, 0, 176, 0, 1000));
            Assert.AreEqual((60, 40, 20), (m.T, m.U, m.V));
            for (int i = 0; i < 25; i++) m.Step();
            Assert.AreEqual((60, 40, 20), (m.T, m.U, m.V));
            Assert.AreEqual(176L, m.ExpValue);
            m.Step();
            Assert.AreEqual((56, 37, 19), (m.T, m.U, m.V));
            Assert.AreEqual(176L + 80 * 79 / 1000, m.ExpValue);
            for (int i = 0; i < 30; i++) m.Step();
            Assert.AreEqual((0, 0, 0), (m.T, m.U, m.V));
            Assert.AreEqual(256L, m.ExpValue);
            Assert.AreEqual(40L, m.PointsValue);
        }

        [Test]
        public void Crossing_a_level_mark_moves_to_the_next_pair_and_sparkles()
        {
            ResultDialogModel m = Model(Reward(true, 30, 0, 0, 0, 296, 0, 1000));
            for (int i = 0; i < 60; i++) m.Step();
            Assert.AreEqual(4, m.Level);
            Assert.AreEqual((300, 500), (m.K, m.L));
            Assert.AreEqual(326L, m.ExpValue);
            Assert.AreEqual(1, m.LevelUps);
            Assert.AreEqual((544, 186), (m.ExpSpark.X, m.ExpSpark.Y));
            Assert.AreEqual(455, m.LevelSpark.X);
        }

        [Test]
        public void The_points_bar_wraps_at_its_maximum()
        {
            ResultDialogModel m = Model(Reward(true, 0, 80, 0, 0, 176, 40, 100));
            for (int i = 0; i < 60; i++) m.Step();
            Assert.AreEqual(20L, m.PointsValue);
            Assert.Greater(m.Wraps, 0);
            Assert.AreEqual((544, 212), (m.PointsSpark.X, m.PointsSpark.Y));
        }

        [Test]
        public void The_sparkle_runs_four_cycles_of_eight_ticks_like_sqdd()
        {
            var s = new ResultSparkle(544, 186);
            Assert.IsFalse(s.Visible);
            s.Start();
            var frames = new System.Collections.Generic.List<int>();
            var dot1 = new System.Collections.Generic.List<(int, int)>();
            for (int t = 0; t < 34; t++)
            {
                frames.Add(s.Visible ? s.Frame : -1);
                dot1.Add(s.Dot(1));
                s.Step();
            }
            int[] cycle = { 0, 1, 2, 2, 1, 1, 0, 0 };
            CollectionAssert.AreEqual(cycle.Concat(cycle).Concat(cycle).Concat(cycle).Concat(new[] { -1, -1 }).ToArray(), frames.ToArray());
            CollectionAssert.AreEqual(new[] { (544, 186), (544, 186), (544, 186), (544, 186), (548, 181), (548, 181), (552, 177), (552, 177) },
                dot1.Take(8).ToArray());
            s.Start();
            Assert.AreEqual((0, (556, 173)), (s.Frame, s.Dot(1)));
            s.Step();
            Assert.IsTrue(s.Visible);
            s.Step();
            Assert.IsFalse(s.Visible);
        }

        [Test]
        public void The_sparkle_dots_follow_the_trig_table()
        {
            var s = new ResultSparkle(544, 186);
            s.Start();
            for (int i = 0; i < 4; i++) s.Step();
            CollectionAssert.AreEqual(new[] { 544, 548, 550, 548, 544, 539, 538, 539 }, Enumerable.Range(0, 8).Select(i => s.Dot(i).x).ToArray());
            CollectionAssert.AreEqual(new[] { 180, 181, 186, 190, 192, 190, 186, 181 }, Enumerable.Range(0, 8).Select(i => s.Dot(i).y).ToArray());
            s.Step();
            s.Step();
            CollectionAssert.AreEqual(new[] { 544, 552, 556, 552, 544, 535, 532, 535 }, Enumerable.Range(0, 8).Select(i => s.Dot(i).x).ToArray());
            CollectionAssert.AreEqual(new[] { 174, 177, 186, 194, 198, 194, 186, 177 }, Enumerable.Range(0, 8).Select(i => s.Dot(i).y).ToArray());
        }

        [Test]
        public void A_sparkle_restarted_every_tick_after_it_stops_keeps_flying_out()
        {
            var s = new ResultSparkle(544, 186);
            s.Start();
            for (int t = 0; t < 32; t++) s.Step();
            var dots = new System.Collections.Generic.List<(int, int)>();
            for (int t = 32; t < 50; t++)
            {
                s.Start();
                dots.Add(s.Dot(1));
                s.Step();
            }
            CollectionAssert.AreEqual(new[] { (569, 160), (573, 156), (573, 156), (577, 152), (577, 152), (582, 147), (582, 147), (586, 143), (586, 143), (590, 139), (590, 139) },
                dots.Skip(7).ToArray());
        }

        [Test]
        public void The_dialog_shows_only_with_a_result_and_not_for_kind_9()
        {
            BattleReward r = Reward(true, 8, 4, 0, 0, 176, 0, 1000);
            Assert.IsTrue(ResultRules.Shows(0, r));
            Assert.IsFalse(ResultRules.Shows(9, r));
            Assert.IsFalse(ResultRules.Shows(0, null));
        }

        static string Asset(string path) => Path.Combine(UnityEngine.Application.dataPath, "GameAssets", path);

        static Pet MakePet(int id) => new Pet(PetSheet.Parse(File.ReadAllText(Asset($"pets-wings/pet_{id}.pet.bytes"))), 0);

        [Test]
        public void The_battle_pet_stands_behind_the_owner_point_like_z_sqc()
        {
            (int pet, int side, bool wings, int x, int y, bool left, bool grounded)[] cases =
            {
                (9300, 0, false, 252, 400, false, true), (9300, 1, false, 348, 400, true, true), (9301, 0, false, 225, 380, false, false),
                (9300, 0, true, 204, 400, false, true), (9301, 1, true, 408, 380, true, false),
            };
            foreach (var c in cases)
            {
                var b = new BattlePet(MakePet(c.pet), c.side, c.wings);
                b.Place(300, 400);
                PetFollow f = b.Pet.Follow;
                Assert.AreEqual((c.x, c.y, c.left, c.grounded), (f.X, f.Y, f.FacingLeft, f.Grounded), $"{c.pet} side {c.side} wings {c.wings}");
                for (int t = 0; t < 50; t++) b.Step();
                Assert.AreEqual((c.x, c.y, c.left), (f.X, f.Y, f.FacingLeft));
                Assert.AreEqual(PetSpec.Motion.Idle, f.Motion);
                Assert.AreEqual(50, b.Pet.Animator.Ticks);
            }
        }

        [Test]
        public void The_battle_pet_owner_is_the_middle_of_the_box_and_ignores_the_lunge()
        {
            var player = new FighterMotion(false, 0, 232, 420, F.Player.FrameW, F.Player.FrameH);
            var mob = new FighterMotion(true, 1, 860 - 117, 420, 117, 71, m => m == F.Swing ? 8 : m == F.Hurt ? 8 : m == F.Lunge ? 1 : 28, 5);
            var b = new BattlePet(MakePet(9300), 0, false);
            b.Place(BattlePet.OwnerPoint(player.HomeX, player.W), player.HomeY);
            Assert.AreEqual((274, 420), (b.OwnerX, b.OwnerY));
            int x = b.Pet.Follow.X;
            player.Attack(mob, F.Flags.SwordHits - F.Spark.Trim, false, false, false, false, false);
            int maxX = player.X;
            for (int t = 0; t < 40; t++)
            {
                player.Step();
                mob.Step();
                b.Step();
                maxX = System.Math.Max(maxX, player.X);
                Assert.AreEqual(x, b.Pet.Follow.X);
            }
            Assert.Greater(maxX, player.HomeX);
            Assert.AreEqual((274, 420), (b.OwnerX, b.OwnerY));
        }
    }
}
