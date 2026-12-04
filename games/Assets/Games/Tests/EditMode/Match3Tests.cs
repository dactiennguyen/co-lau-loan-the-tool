using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Ai;
using Games.Core.Match3;
using NUnit.Framework;

namespace Games.Tests
{
    public class Match3Tests
    {
        static Board Parse(params string[] rows)
        {
            var b = new Board();
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    char ch = rows[r][c];
                    b[r, c] = ch == '.' ? Piece.Empty : ch == 'G' ? Piece.Gold : ch == 'F' ? Piece.FireSword : (short)(ch - '0');
                }
            return b;
        }

        static readonly string[] NoRuns =
        {
            "01230123", "12301230", "23012301", "30123012",
            "01230123", "12301230", "23012301", "30123012",
        };

        [Test]
        public void A_board_without_three_in_a_row_has_no_run()
        {
            Assert.IsFalse(Rules.HasRun(Parse(NoRuns)));
        }

        [Test]
        public void A_swap_that_makes_three_clears_them_and_the_column_falls()
        {
            Board b = Parse(
                "01230123", "12301230", "23012301", "30123012",
                "01230123", "12301230", "23012301", "00123012");
            var m = new Move(6, 2, 7, 2);
            Assert.IsTrue(Rules.IsLegal(b, m));
            Outcome o = Rules.Play(b, m, new ListRefill(new short[] { 4, 5, 4 }));
            Assert.AreEqual(3, o.Count(Piece.Sword));
            Assert.AreEqual(1, o.Waves.Count);
            Assert.IsTrue(b.IsFullyKnown());
            Assert.IsFalse(Rules.HasRun(b));
        }

        [Test]
        public void Refill_goes_column_by_column_from_the_lowest_empty_cell_up()
        {
            var b = new Board();
            for (int i = 0; i < 64; i++) b[i] = (short)((i % 2) + 4 * ((i / 8) % 2));
            b[0, 0] = Piece.Empty; b[1, 0] = Piece.Empty; b[0, 1] = Piece.Empty;
            Rules.Fill(b, new ListRefill(new short[] { 2, 3, 5 }));
            Assert.AreEqual(2, b[1, 0]);
            Assert.AreEqual(3, b[0, 0]);
            Assert.AreEqual(5, b[0, 1]);
        }

        [Test]
        public void Four_in_a_row_gives_an_extra_turn()
        {
            Board b = Parse(
                "00012123", "12301230", "23012301", "30123012",
                "01230123", "12301230", "23012301", "30123012");
            var m = new Move(0, 3, 1, 3);
            b.Swap(m);
            Outcome o = Rules.Settle(b, null);
            Assert.AreEqual(1, o.ExtraTurns);
            Assert.AreEqual(4, o.Count(Piece.Sword));
        }

        const string E = "........";

        static int Turns(params string[] rows) => Rules.BonusTurns(Parse(rows));

        // docs/app/events/07-auto-battle.md#thêm-lượt
        [Test]
        public void Straight_four_and_five_give_one_turn_three_gives_none()
        {
            Assert.AreEqual(0, Turns("000.....", E, E, E, E, E, E, E));
            Assert.AreEqual(1, Turns("0000....", E, E, E, E, E, E, E));
            Assert.AreEqual(1, Turns("00000...", E, E, E, E, E, E, E));
            Assert.AreEqual(1, Turns("1.......", "1.......", "1.......", "1.......", "1.......", E, E, E));
        }

        [Test]
        public void L_t_and_a_crossing_with_a_four_give_one_turn()
        {
            Assert.AreEqual(1, Turns("222.....", "2.......", "2.......", E, E, E, E, E), "L");
            Assert.AreEqual(1, Turns("333.....", ".3......", ".3......", E, E, E, E, E), "T");
            Assert.AreEqual(1, Turns("5555....", "5.......", "5.......", E, E, E, E, E), "3 + 4");
            Assert.AreEqual(1, Turns("..1.....", "..1.....", "11111...", E, E, E, E, E), "3 + 5");
        }

        [Test]
        public void A_plus_crossing_at_both_middles_gives_nothing()
        {
            Assert.AreEqual(0, Turns(".4......", "444.....", ".4......", E, E, E, E, E));
        }

        [Test]
        public void Two_fours_crossing_and_a_u_of_three_threes_give_two()
        {
            Assert.AreEqual(2, Turns("0000....", "0.......", "0.......", "0.......", E, E, E, E), "4 + 4");
            Assert.AreEqual(2, Turns("3.3.....", "3.3.....", "333.....", E, E, E, E, E), "chữ U");
        }

        [Test]
        public void Runs_that_only_touch_side_by_side_give_nothing()
        {
            Assert.AreEqual(0, Turns("000.....", "000.....", E, E, E, E, E, E));
            Assert.AreEqual(0, Turns("000.111.", E, E, E, E, E, E, E));
            Assert.AreEqual(0, Turns("000.....", "...0....", "...0....", "...0....", E, E, E, E));
        }

        [Test]
        public void Every_shape_of_a_wave_counts()
        {
            Assert.AreEqual(2, Turns("0000.111", ".....1..", ".....1..", E, E, E, E, E));
            Assert.AreEqual(3, Turns("0000....", E, "1111....", E, "222.....", "2.......", "2.......", E));
        }

        [Test]
        public void Captured_l_of_five_swords_keeps_the_turn()
        {
            Board b = Parse(
                "53254151", "04401001", "024G0402", "GG050345",
                "53G25343", "14G41011", "334G34G0", "13055132");
            var m = new Move(1, 3, 1, 4);
            Assert.IsTrue(Rules.IsLegal(b, m));
            b.Swap(m);
            Assert.AreEqual(1, Rules.BonusTurns(b));
            Outcome o = Rules.Settle(b, null);
            Assert.AreEqual(5, o.Count(Piece.Sword));
            Assert.AreEqual(1, o.ExtraTurns);
        }

        [Test]
        public void Captured_plus_of_five_in_a_cascade_gives_nothing()
        {
            Board b = Parse(
                "143025G4", "GF34323G", "G4412521", "15525335",
                "2G4G2030", "344112G5", "5334FG13", "514G3210");
            var m = new Move(5, 0, 6, 0);
            Assert.IsTrue(Rules.IsLegal(b, m));
            b.Swap(m);
            Outcome o = Rules.Settle(b, null);
            Assert.AreEqual(2, o.Waves.Count);
            Assert.AreEqual(5, o.Count(Piece.Drop));
            Assert.AreEqual(3, o.Count(Piece.Peach));
            Assert.AreEqual(0, o.ExtraTurns);
        }

        [Test]
        public void A_fire_sword_cleared_in_a_run_blasts_three_by_three()
        {
            Board b = Parse(
                "F0012345", "12345123", "23451234", "34512345",
                "45123451", "51234512", "12345123", "23451234");
            Outcome o = Rules.Settle(b, null);
            Assert.AreEqual(5, o.Total);
        }

        [Test]
        public void Legal_moves_scan_rows_top_down_trying_the_cell_below_before_the_right()
        {
            Board b = Parse(NoRuns);
            List<Move> moves = Rules.LegalMoves(b);
            for (int i = 1; i < moves.Count; i++)
            {
                Move a = moves[i - 1], c = moves[i];
                Assert.IsTrue(a.R1 * 8 + a.C1 <= c.R1 * 8 + c.C1);
            }
        }

        [Test]
        public void Random_refill_gives_a_full_board_without_runs()
        {
            Board b = Rules.NewBoard(new RandomRefill(new Random(1)));
            Assert.IsTrue(b.IsFullyKnown());
            Assert.IsFalse(Rules.HasRun(b));
            Assert.Greater(Rules.LegalMoves(b).Count, 0);
        }

        [Test]
        public void Mob_odds_sum_to_one()
        {
            Board b = Rules.NewBoard(new RandomRefill(new Random(2)));
            var w = new MobAiWeights { piece = new[] { 0.38, 0.41, 0.26, 0.16, -0.07, -0.05, -0.03 }, extraTurn = 1.49, firstFound = 1.02 };
            double sum = 0;
            foreach (MobOption o in MobAi.Options(b, w)) sum += o.Probability;
            Assert.AreEqual(1.0, sum, 1e-9);
        }
    }
}
