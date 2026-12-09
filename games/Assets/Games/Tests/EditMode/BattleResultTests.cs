using System.Linq;
using Games.Core.Battle.Rules;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleResultTests
    {
        static BattleReward Reward(bool won, int exp, int money, int bonus, int extra, long beforeExp, long points, long pointsMax) => new BattleReward
        {
            Won = won, Exp = exp, Money = money, Bonus = bonus, Extra = extra,
            From = new[] { 150, 300, 500 }, To = new[] { 300, 500, 750 },
            Before = new ResultStats { Level = 3, Exp = beforeExp, Points = points },
            Now = new ResultStats { Level = 3, Hp = 130, HpMax = 150, PointsMax = pointsMax },
        };

        static ResultDialogModel Model(BattleReward r) => new ResultDialogModel(r, ResultLayout.At(1068, 500), BattleResultSpec.TitleLine);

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
            Assert.AreEqual((20, 7, 10), (won.ExpGain, won.MoneyGain, won.BonusGain));
            Assert.AreEqual("Thưởng", won.Title);
            Assert.AreEqual(9213, won.Stamp);
            ResultDialogModel lost = Model(Reward(false, 30, 7, 10, 9, 176, 0, 1000));
            Assert.AreEqual((0, 7, 10), (lost.ExpGain, lost.MoneyGain, lost.BonusGain));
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
            Assert.AreEqual(26, BattleResultSpec.Rule.Count);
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
            Assert.AreEqual("+8", ResultText.Row(8));
        }

        [Test]
        public void The_gains_count_down_while_the_bars_fill()
        {
            ResultDialogModel m = Model(Reward(true, 80, 40, 20, 0, 176, 0, 1000));
            Assert.AreEqual((60, 40, 20), (m.ExpShown, m.MoneyShown, m.BonusShown));
            for (int i = 0; i < 25; i++) m.Step();
            Assert.AreEqual((60, 40, 20), (m.ExpShown, m.MoneyShown, m.BonusShown));
            Assert.AreEqual(176L, m.ExpValue);
            m.Step();
            Assert.AreEqual((56, 37, 19), (m.ExpShown, m.MoneyShown, m.BonusShown));
            Assert.AreEqual(176L + 80 * 79 / 1000, m.ExpValue);
            for (int i = 0; i < 30; i++) m.Step();
            Assert.AreEqual((0, 0, 0), (m.ExpShown, m.MoneyShown, m.BonusShown));
            Assert.AreEqual(256L, m.ExpValue);
            Assert.AreEqual(40L, m.PointsValue);
        }

        [Test]
        public void Crossing_a_level_mark_moves_to_the_next_pair_and_sparkles()
        {
            ResultDialogModel m = Model(Reward(true, 30, 0, 0, 0, 296, 0, 1000));
            for (int i = 0; i < 60; i++) m.Step();
            Assert.AreEqual(4, m.Level);
            Assert.AreEqual((300, 500), (m.LevelExpFrom, m.LevelExpTo));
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

        static BattleReward Reward(int exp, int money, long beforeExp, long points, long pointsMax) => new BattleReward
        {
            Won = true, Exp = exp, Money = money,
            From = new[] { 150, 300, 500, 750 }, To = new[] { 300, 500, 750, 1050 },
            Before = new ResultStats { Level = 3, Exp = beforeExp, Points = points },
            Now = new ResultStats { Level = 6, Hp = 130, HpMax = 150, PointsMax = pointsMax },
        };

        [Test]
        public void Level_sparkles_and_sound_start_only_on_the_first_crossing()
        {
            var m = new ResultDialogModel(Reward(700, 0, 296, 0, 0), ResultLayout.At(1068, 500), BattleResultSpec.TitleLine);
            var heard = new System.Collections.Generic.List<string>();
            m.Sound = heard.Add;
            ResultSparkle exp = null;
            for (int i = 0; i < 60; i++)
            {
                m.Step();
                if (exp == null && m.ExpSpark != null) exp = m.ExpSpark;
                if (exp != null) Assert.AreSame(exp, m.ExpSpark, "a6chk.py: ah có rồi thì không dựng lại");
            }
            Assert.AreEqual(3, m.LevelUps, "vượt 3 mốc");
            CollectionAssert.AreEqual(new[] { "ui_level_up" }, heard, "sqkc.b() một lần (kcb.py)");
        }

        [Test]
        public void Points_sparkle_starts_on_the_first_wrap_only()
        {
            var m = new ResultDialogModel(Reward(0, 250, 176, 40, 100), ResultLayout.At(1068, 500), BattleResultSpec.TitleLine);
            ResultSparkle first = null;
            for (int i = 0; i < 80; i++)
            {
                m.Step();
                first ??= m.PointsSpark;
                if (first != null) Assert.AreSame(first, m.PointsSpark, "b7chk.py: ag có rồi thì không dựng lại");
            }
            Assert.Greater(m.Wraps, 1);
            Assert.IsFalse(m.PointsSpark.Visible, "chạy 32 tick rồi dừng, các lần quấn sau không bắt đầu lại");
            Assert.AreEqual(90L, m.PointsValue, "vẫn chia dư");
        }

        [Test]
        public void Hp_bar_width_wraps_in_32_bits_like_sqdn_b()
        {
            Assert.AreEqual(175, ResultBars.Width32(130, 150));
            Assert.AreEqual(unchecked(202 * 20_000_000) / 30_000_000, ResultBars.Width32(20_000_000, 30_000_000), "mul w 0xa82d84 rồi sdiv 0xa830a8");
            Assert.AreEqual(0, ResultBars.Width32(5, 0));
        }

        [Test]
        public void Rule_segments_are_one_screen_pixel_thick()
        {
            Assert.AreEqual((17f, 0f, 100f, 0.5f), ResultRule.Rect(new[] { 0, 117, 0, 17, 0 }, 0.5f), "line(FFFF) 0x257e538, không glLineWidth");
            Assert.AreEqual((117f, -4f, 0.5f, 4f), ResultRule.Rect(new[] { 0, 117, 0, 117, -4 }, 0.5f));
        }

        [Test]
        public void Per_mille_is_full_when_the_span_is_empty()
        {
            Assert.AreEqual(1000, ResultBars.PerMille(150, 200, 100), "sqh.a(JJJ) 0x1cbe114: span < 1 → 1000");
            Assert.AreEqual(1000, ResultBars.PerMille(0, 0, -1));
            Assert.AreEqual(500, ResultBars.PerMille(150, 100, 199));
            Assert.AreEqual(0, ResultBars.PerMille(99, 100, 100));
            Assert.AreEqual(1000, ResultBars.PerMille(101, 100, 100));
        }

        [TestCase(40, 1000, 8)]
        [TestCase(999, 1000, 201)]
        [TestCase(1000, 1000, 202)]
        [TestCase(2500, 1000, 101)]
        [TestCase(20000000, 30000000, -8)]
        [TestCase(-5, 7, -144)]
        [TestCase(404, 1, 0)]
        [TestCase(2000000000, 2100000000, 0)]
        public void Points_bar_wraps_in_32_bits_then_folds_past_the_trough(int ab, int max, int w)
        {
            Assert.AreEqual(w, ResultBars.Wrap(ResultBars.Width32(ab, max)), "bars-native.out (sqdn.b 0xa8ea10, 0xa8ed34, 0xa8f310)");
            var m = new ResultDialogModel(new BattleReward { Now = new ResultStats { PointsMax = max } }, ResultLayout.At(1068, 500), BattleResultSpec.LevelSparkLine);
            m.PointsValue = ab;
            Assert.AreEqual(w, m.PointsWidth);
        }

        [TestCase(40, 1000, 8)]
        [TestCase(999, 1000, 201)]
        [TestCase(1000, 1000, 202)]
        [TestCase(2500, 1000, 202)]
        [TestCase(20000000, 30000000, 134)]
        [TestCase(-5, 7, 0)]
        [TestCase(404, 0, 0)]
        [TestCase(404, -3, 0)]
        [TestCase(4000000000000000000, 8000000000000000000, 101)]
        public void A_server_bar_fills_in_64_bits_and_stops_at_the_trough(long value, long max, int w)
        {
            Assert.AreEqual(w, ResultBars.Clamped(value, max));
            var m = new ResultDialogModel(new BattleReward { Now = new ResultStats { PointsMax = max }, PointsEnd = value }, ResultLayout.At(1068, 500), BattleResultSpec.LevelSparkLine);
            m.PointsValue = value;
            Assert.AreEqual(w, m.PointsWidth, "số của server: không tràn 32 bit, không gập quá rãnh như sqdn.b");
        }

        [Test]
        public void A_server_bar_wraps_only_as_often_as_the_server_traded_it_in()
        {
            // 40 + 250 = 290 với mức đầy 100: game gốc chia dư còn 90; server báo 190 thì chỉ quấn một lần.
            BattleReward r = Reward(0, 250, 176, 40, 100);
            r.PointsEnd = 190;
            var m = new ResultDialogModel(r, ResultLayout.At(1068, 500), BattleResultSpec.TitleLine);
            long top = 0;
            for (int i = 0; i < 80; i++)
            {
                m.Step();
                top = System.Math.Max(top, m.PointsValue);
            }
            Assert.AreEqual((190L, 190L), (m.PointsValue, top), "quấn một lần lúc tới 100 rồi chạy tiếp tới số server");
            Assert.IsNotNull(m.PointsSpark);
            Assert.AreEqual(BattleResultSpec.TroughW, m.PointsWidth, "190/100: thanh đầy");
            Assert.AreEqual("190/100", m.PointsText);
        }

        [Test]
        public void Bars_scale_by_the_trough_texture_width()
        {
            var m = new ResultDialogModel(new BattleReward { Now = new ResultStats { Hp = 1, HpMax = 2, PointsMax = 4 } }, ResultLayout.At(1068, 500), BattleResultSpec.LevelSparkLine);
            m.PointsValue = 3;
            Assert.AreEqual((101, 151), (m.HpWidth, m.PointsWidth));
            m.Trough = 100;
            Assert.AreEqual((50, 75), (m.HpWidth, m.PointsWidth), "M.getWidth() (sqk.M = trough, vẽ ở (443,149))");
        }

        [Test]
        public void Rule_segments_are_delta_long_and_points_draw_nothing()
        {
            Assert.AreEqual((17f, 0f, 100f, 0.5f), ResultRule.Rect(new[] { 0, 117, 0, 17, 0 }, 0.5f), "GL_LINES dài |Δ|");
            Assert.AreEqual((117f, -4f, 0.5f, 4f), ResultRule.Rect(new[] { 0, 117, 0, 117, -4 }, 0.5f));
            Assert.AreEqual(0f, ResultRule.Rect(new[] { 0, 8, 0, 8, 0 }, 0.5f).w, "đoạn dài 0 không có điểm");
        }

        [Test]
        public void Level_sparkle_uses_the_sqbi_line_height()
        {
            var layout = ResultLayout.At(1068, 500);
            Assert.AreEqual(11, BattleResultSpec.LevelSparkLine, "sqey.c = new sqbi() (MyGame2D.e7 0x259d4bc), sqdh.h = 11 (b14.out)");
            Assert.AreEqual((layout.X + 42, layout.Y + 18), layout.LevelSpark(BattleResultSpec.LevelSparkLine));
        }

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
            Assert.AreEqual(("+60", "+40", "+20"), (ResultText.Row(m.ExpShown), ResultText.Row(m.MoneyShown), ResultText.Row(m.BonusShown)));
            for (int i = 0; i < BattleResultSpec.Delay + BattleResultSpec.EaseTicks; i++) m.Step();
            Assert.AreEqual(("   0", "   0", "   0"), (ResultText.Row(m.ExpShown), ResultText.Row(m.MoneyShown), ResultText.Row(m.BonusShown)), "sqeh.a(v, 50) = 0");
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
    }
}
