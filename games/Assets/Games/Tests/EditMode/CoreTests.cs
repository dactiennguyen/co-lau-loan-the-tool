using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Ai;
using Games.Core.Auth;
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
            // Hàng 7: "00123012", đổi (6,2)=0 với (7,2)=1 thành "000" ở hàng 7.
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
            Assert.IsTrue(o.ExtraTurn);
            Assert.AreEqual(4, o.Count(Piece.Sword));
        }

        [Test]
        public void A_fire_sword_cleared_in_a_run_blasts_three_by_three()
        {
            Board b = Parse(
                "F0012345", "12345123", "23451234", "34512345",
                "45123451", "51234512", "12345123", "23451234");
            Outcome o = Rules.Settle(b, null);
            // Đoạn F00 ở hàng 0, nổ 3×3 quanh (0,0) thêm (1,0),(1,1).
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
            foreach (MobOption o in MobAi.Options(b, w)) sum += o.P;
            Assert.AreEqual(1.0, sum, 1e-9);
        }
    }

    public class AuthTests
    {
        [Test]
        public void Register_then_login_with_the_right_password_only()
        {
            var auth = new LocalAuthService(new MemoryAccountStore());
            AuthResult reg = auth.Register("Tester_01", "secret1", "secret1").GetAwaiter().GetResult();
            Assert.IsTrue(reg.Ok, reg.Error);
            Assert.AreEqual("tester_01", reg.Session.Username);
            Assert.IsTrue(auth.Login("tester_01", "secret1").GetAwaiter().GetResult().Ok);
            Assert.IsFalse(auth.Login("tester_01", "wrong!!").GetAwaiter().GetResult().Ok);
        }

        [Test]
        public void The_same_username_cannot_register_twice()
        {
            var auth = new LocalAuthService(new MemoryAccountStore());
            Assert.IsTrue(auth.Register("abcd", "123456", "123456").GetAwaiter().GetResult().Ok);
            Assert.IsFalse(auth.Register("ABCD", "123456", "123456").GetAwaiter().GetResult().Ok);
        }

        [TestCase("ab", "123456", "123456")]
        [TestCase("có dấu", "123456", "123456")]
        [TestCase("abcd", "123", "123")]
        [TestCase("abcd", "123456", "654321")]
        public void Bad_registrations_are_refused(string u, string p, string c)
        {
            Assert.IsNotNull(AccountRules.CheckRegister(u, p, c));
        }

        [Test]
        public void One_character_per_server()
        {
            var auth = new LocalAuthService(new MemoryAccountStore());
            Session s = auth.Register("abcd", "123456", "123456").GetAwaiter().GetResult().Session;
            Assert.IsNull(auth.CreateCharacter(s, new CharacterRecord { name = "Hùng", serverId = "s1" }).GetAwaiter().GetResult());
            Assert.IsNotNull(auth.CreateCharacter(s, new CharacterRecord { name = "Lan", serverId = "s1" }).GetAwaiter().GetResult());
            Assert.AreEqual(1, auth.Characters(s).GetAwaiter().GetResult().Count);
        }
    }
}
