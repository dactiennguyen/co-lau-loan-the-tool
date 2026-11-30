using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Ai;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Controls;
using Games.Core.Match3;
using Games.Core.World;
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
        static readonly DateTime Today = new DateTime(2026, 11, 29);

        static RegisterForm Form(string username = "tester_01", string password = "secret1", string confirm = null,
            string fullName = "Nguyễn Văn An", string phone = "0385123456", DateTime? birth = null) =>
            new RegisterForm
            {
                username = username, password = password, confirm = confirm ?? password,
                fullName = fullName, phone = phone, birthDate = birth ?? new DateTime(2000, 1, 15),
            };

        static AuthResult Register(LocalAuthService auth, RegisterForm f) => auth.Register(f).GetAwaiter().GetResult();

        [Test]
        public void Register_then_login_with_the_right_password_only()
        {
            var store = new MemoryAccountStore();
            var auth = new LocalAuthService(store);
            AuthResult reg = Register(auth, Form("Tester_01", fullName: "  Nguyễn   Văn An "));
            Assert.IsTrue(reg.Ok, reg.Error);
            Assert.AreEqual("tester_01", reg.Session.Username);
            Assert.AreEqual("Nguyễn Văn An", reg.Session.FullName);
            AccountRecord saved = store.Find("tester_01");
            Assert.AreEqual("2000-01-15", saved.birthDate);
            Assert.AreEqual("0385123456", saved.phone);
            AuthResult login = auth.Login("tester_01", "secret1").GetAwaiter().GetResult();
            Assert.IsTrue(login.Ok);
            Assert.AreEqual("Nguyễn Văn An", login.Session.FullName);
            Assert.IsFalse(auth.Login("tester_01", "wrong!!").GetAwaiter().GetResult().Ok);
        }

        [Test]
        public void The_same_username_cannot_register_twice()
        {
            var auth = new LocalAuthService(new MemoryAccountStore());
            Assert.IsTrue(Register(auth, Form("abcdef")).Ok);
            Assert.IsFalse(Register(auth, Form("ABCDEF")).Ok);
        }

        [TestCase("abcde", "123456", "123456", "Nguyễn An", "0385123456", "Tên tài khoản từ 6 đến 50 ký tự!")]
        [TestCase("có dấu ạ", "123456", "123456", "Nguyễn An", "0385123456", "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!")]
        [TestCase("abcdef", "12345", "12345", "Nguyễn An", "0385123456", "Mật khẩu từ 6 đến 50 ký tự!")]
        [TestCase("abcdef", "123456", "654321", "Nguyễn An", "0385123456", "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!")]
        [TestCase("abcdef", "123456", "123456", "   ", "0385123456", "Vui lòng nhập họ và tên!")]
        [TestCase("abcdef", "123456", "123456", "An", "0385123456", "Họ và tên từ 3 đến 100 ký tự!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "", "Vui lòng nhập số điện thoại!")]
        [TestCase("abcdef", "123456", "123456", "Nguyễn An", "0385-123", "Số điện thoại chỉ gồm chữ số!")]
        public void Bad_registrations_are_refused_with_the_game_message(string u, string p, string c, string name, string phone, string message)
        {
            Assert.AreEqual(message, AccountRules.CheckRegister(Form(u, p, c, name, phone), Today));
        }

        [Test]
        public void Relaxed_mode_lets_anything_through_for_ui_tests()
        {
            var auth = new LocalAuthService(new MemoryAccountStore()) { Relaxed = true };
            AuthResult reg = Register(auth, new RegisterForm());
            Assert.IsTrue(reg.Ok, reg.Error);
            StringAssert.StartsWith("thu_", reg.Session.Username);
            Assert.IsTrue(auth.Login("ab", "").GetAwaiter().GetResult().Ok);
            Assert.IsTrue(auth.Login("ab", "khac").GetAwaiter().GetResult().Ok);
            Session s = auth.Login("ab", "").GetAwaiter().GetResult().Session;
            var c = new CharacterRecord { name = "", serverId = "s1", element = 0 };
            Assert.IsNull(auth.CreateCharacter(s, c).GetAwaiter().GetResult());
            Assert.AreEqual("Nhân Vật Thử", c.name);
        }

        [Test]
        public void Lengths_follow_the_game()
        {
            Assert.IsNull(AccountRules.CheckUsername(new string('a', 50)));
            Assert.IsNotNull(AccountRules.CheckUsername(new string('a', 51)));
            Assert.IsNull(AccountRules.CheckPassword(new string('x', 50)));
            Assert.IsNotNull(AccountRules.CheckPassword(new string('x', 51)));
            Assert.IsNull(AccountRules.CheckFullName("Lê Ý"));
            Assert.IsNull(AccountRules.CheckFullName(new string('a', 100)));
            Assert.IsNotNull(AccountRules.CheckFullName(new string('a', 101)));
        }

        [Test]
        public void Birth_date_must_be_chosen_and_not_in_the_future()
        {
            Assert.IsNull(AccountRules.CheckBirthDate(Today, Today));
            Assert.IsNotNull(AccountRules.CheckBirthDate(null, Today));
            Assert.IsNotNull(AccountRules.CheckBirthDate(Today.AddDays(1), Today));
            Assert.IsNotNull(AccountRules.CheckBirthDate(new DateTime(1926, 1, 1), Today));
            Assert.IsNull(AccountRules.CheckBirthDate(new DateTime(1927, 1, 1), Today));
        }

        [Test]
        public void One_character_per_server()
        {
            var auth = new LocalAuthService(new MemoryAccountStore());
            Session s = Register(auth, Form("abcdef")).Session;
            Assert.IsNull(auth.CreateCharacter(s, new CharacterRecord { name = "Hùng Vương", serverId = "s1", element = 1 }).GetAwaiter().GetResult());
            Assert.IsNotNull(auth.CreateCharacter(s, new CharacterRecord { name = "Lan Anh", serverId = "s1", element = 4 }).GetAwaiter().GetResult());
            Assert.AreEqual(1, auth.Characters(s).GetAwaiter().GetResult().Count);
        }

        [TestCase("", "Chưa nhập tên nhân vật")]
        [TestCase("Hùng", "Tên nhân vật từ 5 đến 15 ký tự!")]
        [TestCase("Trần Hưng Đạo Vương", "Tên nhân vật từ 5 đến 15 ký tự!")]
        [TestCase("Hùng_Vương", "Tên nhân vật chỉ gồm chữ, số và dấu cách!")]
        [TestCase("Lý Công Uẩn", null)]
        public void Character_names_follow_the_game(string name, string message)
        {
            Assert.AreEqual(message, AccountRules.CheckCharacterName(name));
        }

        [Test]
        public void A_character_needs_one_of_the_three_elements()
        {
            var auth = new LocalAuthService(new MemoryAccountStore());
            Session s = Register(auth, Form("abcdef")).Session;
            Assert.AreEqual("Chưa chọn Hệ", auth.CreateCharacter(s, new CharacterRecord { name = "Hùng Vương", serverId = "s1", element = 3 }).GetAwaiter().GetResult());
            Assert.IsNull(auth.CreateCharacter(s, new CharacterRecord { name = "Hùng Vương", serverId = "s1", element = 2 }).GetAwaiter().GetResult());
        }

        [Test]
        public void The_creation_screen_has_six_rows_in_the_game_order()
        {
            CharacterOptionSet o = CharacterOptionSet.Default();
            CollectionAssert.AreEqual(new[] { "Giới Tính", "Khuôn Mặt", "Kiểu Tóc", "Màu Da", "Màu Tóc", "Hệ" }, CharacterOptionSet.Titles);
            Assert.AreEqual("Nam", o.Get(CharacterOptionSet.Gender, 0).name);
            Assert.AreEqual("Nữ", o.Get(CharacterOptionSet.Gender, 1).name);
            Assert.AreEqual("Lôi", CharacterOptionSet.ElementName(2));
            Assert.AreEqual("Thủy", CharacterOptionSet.ElementName(4));
            Assert.IsNull(o.Check(new Appearance()));
            Assert.IsNotNull(o.Check(new Appearance { element = 3 }));
            for (int row = 0; row < CharacterOptionSet.Rows; row++) Assert.Greater(o.Count(row), 0);
        }

        static string[] Names(CharacterOptionSet o, int row, int gender) => o.Choices(row, gender).ConvertAll(c => c.name).ToArray();

        [Test]
        public void Options_are_the_s2c8_of_an_account_without_character()
        {
            // s2c/8 bắt ngày 29/11 (captures/co1-2026-11-29/s2c8-items.json): 18 mục, docs/app/character-creation-options.md.
            CharacterOptionSet o = CharacterOptionSet.Default();
            int m = CharacterChoice.Male, f = CharacterChoice.Female;
            CollectionAssert.AreEqual(new[] { "Khôi Ngô", "Vui Vẻ", "Chất Phác", "Đa Nghi", "Kiên Định" }, Names(o, CharacterOptionSet.Face, m));
            CollectionAssert.AreEqual(new[] { "Dễ Thương", "Chất Phác", "Vui Vẻ", "Kiên Định", "Ngây Thơ" }, Names(o, CharacterOptionSet.Face, f));
            CollectionAssert.AreEqual(new[] { "Ngố", "Nhím", "Thư Sinh" }, Names(o, CharacterOptionSet.Hair, m));
            CollectionAssert.AreEqual(new[] { "Đuôi Gà", "Ngắn", "Búi" }, Names(o, CharacterOptionSet.Hair, f));
            CollectionAssert.AreEqual(new[] { 50100, 50400, 50500 }, o.Choices(CharacterOptionSet.Hair, m).ConvertAll(c => c.sheet));
            CollectionAssert.AreEqual(new[] { 60000, 60100, 60200, 60800, 60900 }, o.Choices(CharacterOptionSet.Face, f).ConvertAll(c => c.sheet));
            CollectionAssert.AreEqual(new[] { "Vàng", "Trắng", "Đen", "Tái", "Đỏ" }, Names(o, CharacterOptionSet.Skin, m));
            Assert.AreEqual(15, o.Count(CharacterOptionSet.HairColor));
            Assert.AreEqual(("Đen", 9), (o.Get(CharacterOptionSet.HairColor, 0).name, o.Get(CharacterOptionSet.HairColor, 0).palette.Length));
            Assert.AreEqual(("Bạc", 0xFFD1F9FFu), (o.Get(CharacterOptionSet.HairColor, 1).name, o.Get(CharacterOptionSet.HairColor, 1).palette[0]));
            Assert.AreEqual(("Tím", 0xFFB934B7u), (o.Get(CharacterOptionSet.HairColor, 14).name, o.Get(CharacterOptionSet.HairColor, 14).palette[0]));
            Assert.AreEqual(("Đỏ", 0xFFFF925Cu), (o.Get(CharacterOptionSet.Skin, 4).name, o.Get(CharacterOptionSet.Skin, 4).palette[0]));
            Assert.AreEqual(5, o.Get(CharacterOptionSet.Skin, 0).palette.Length, "Vàng giữ 5 màu gốc của da");
        }
    }

    public class CharacterMotionTests
    {
        [Test]
        public void Standing_holds_step_0_for_10_ticks_and_step_1_for_8_as_the_game()
        {
            // sqci.a[0] đọc bằng Frida (game 1.1.2, 29/11); tick 40 ms (video: 0,40 s rồi 0,32 s).
            Assert.AreEqual(18, CharacterMotion.Stand.Length);
            Assert.AreEqual(0, CharacterMotion.Step(CharacterMotion.Stand, 0));
            Assert.AreEqual(0, CharacterMotion.Step(CharacterMotion.Stand, 0.39));
            Assert.AreEqual(1, CharacterMotion.Step(CharacterMotion.Stand, 0.41));
            Assert.AreEqual(1, CharacterMotion.Step(CharacterMotion.Stand, 0.71));
            Assert.AreEqual(0, CharacterMotion.Step(CharacterMotion.Stand, 0.73), "18 tick = 0,72 s rồi quay lại");
        }
    }

    public class PlatformBodyTests
    {
        /// <summary>
        /// Bản đồ 10 cột × 8 hàng toàn không khí (15), hàng 6 là đất (27), một nền mỏng (27) ở hàng 3 cột 5–9, và một ô dốc
        /// lên bên phải (89) ở hàng 5 cột 2.
        /// </summary>
        static MapLayout Field()
        {
            const int rows = 8, cols = 10;
            var types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            for (int c = 5; c < cols; c++) types[3 * cols + c] = 27;
            types[5 * cols + 2] = 89;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        [Test]
        public void Falls_to_the_ground_and_stands_on_its_top_edge()
        {
            var b = new PlatformBody(Field(), 30, 0);
            Assert.AreEqual(MoveState.Fall, b.State);
            for (int i = 0; i < 200 && b.State != MoveState.Stand; i++) b.Step(0, false);
            Assert.AreEqual(MoveState.Stand, b.State);
            Assert.AreEqual(6 * 48, b.Y, 0.001, "chân ở mép trên ô đất của lớp 2");
        }

        [Test]
        public void Runs_and_jumps_204_units_high_like_the_game()
        {
            var b = new PlatformBody(Field(), 30, 6 * 48);
            Assert.AreEqual(MoveState.Stand, b.State);
            b.Step(1, false);
            Assert.AreEqual((MoveState.Run, 43f, true), (b.State, b.X, b.FacingRight), "13 đơn vị client mỗi tick 40 ms");
            float ground = b.Y, top = b.Y;
            b.Step(0, true);
            Assert.AreEqual(MoveState.Jump, b.State);
            int ticks = 1;
            while (b.State != MoveState.Land && ticks < 500) { b.Step(0, false); top = Math.Min(top, b.Y); ticks++; }
            Assert.AreEqual(ground, b.Y, 0.001);
            Assert.AreEqual(204, ground - top, 0.001, "lực nhảy 16, trọng lực 1: 136 đơn vị server = 204 client (video 200–206)");
            Assert.AreEqual(1.15, ticks * PlatformBody.Tick, 0.08, "video: cả cú nhảy ≈1,18 s");
        }

        [Test]
        public void Jumps_up_through_a_platform_and_lands_on_it()
        {
            // Nền ở hàng 3 (y 144), mặt đất y 288: cao 144 < 205 nên nhảy xuyên lên rồi đứng trên nền.
            var b = new PlatformBody(Field(), 6 * 48 + 10, 6 * 48);
            b.Step(0, true);
            for (int i = 0; i < 500 && b.State != MoveState.Land; i++) b.Step(0, false);
            Assert.AreEqual(3 * 48, b.Y, 0.001);
        }

        [Test]
        public void Walks_up_a_slope_one_to_one()
        {
            // Dốc 89 ở hàng 5 cột 2: mặt dốc = đáy ô − (x − mép trái), từ 288 ở x 96 lên 240 ở x 144.
            var b = new PlatformBody(Field(), 90, 6 * 48);
            for (int i = 0; i < 4; i++) b.Step(1, false);
            Assert.AreEqual(MoveState.Run, b.State);
            Assert.AreEqual(6 * 48 - (b.X - 96), b.Y, 0.001);
        }

        [Test]
        public void Falls_like_the_game_l_starts_at_1_adds_2_and_caps_at_the_jump_strength()
        {
            // sqcf.a trạng thái 6: m.b += d(l); l += 2; l = min(l, a); sqlp.f(6) đặt l = 1. d(1, 3, 5 … 15, 16) = 1, 4, 7 … 22, 24.
            var b = new PlatformBody(Field(), 30, 0);
            Assert.AreEqual(MoveState.Fall, b.State);
            var steps = new System.Collections.Generic.List<float>();
            for (int i = 0; i < 10; i++)
            {
                float y = b.Y;
                b.Step(0, false);
                steps.Add(b.Y - y);
            }
            CollectionAssert.AreEqual(new float[] { 1, 4, 7, 10, 13, 16, 19, 22, 24, 24 }, steps);
        }

        [Test]
        public void Jump_strength_from_the_move_stat_is_also_the_fall_cap()
        {
            var b = new PlatformBody(Field(), 30, 0);
            b.SetMoveStat(0);   // a = 14, i = d(7) = 10
            Assert.AreEqual((14, 10), (b.JumpStrength, b.RunSpeed));
            float last = 0;
            for (int i = 0; i < 9; i++) { float y = b.Y; b.Step(0, false); last = b.Y - y; }
            Assert.AreEqual(PlatformBody.Server(14), last, 0.001, "rơi tối đa d(14) = 21 mỗi tick");
        }

        /// <summary>
        /// 10 × 10: đất ở hàng 8, nền ở hàng 4 cột 3–9 với ô 51 (đất + thang) ở cột 5, thang 47 ở cột 5 hàng 5–7.
        /// </summary>
        static MapLayout LadderField()
        {
            const int rows = 10, cols = 10;
            var types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[8 * cols + c] = 27;
            for (int c = 3; c < cols; c++) types[4 * cols + c] = 27;
            types[4 * cols + 5] = 51;
            for (int r = 5; r < 8; r++) types[r * cols + 5] = 47;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        [Test]
        public void Grabs_a_ladder_climbs_it_and_steps_over_the_top_onto_the_platform()
        {
            var b = new PlatformBody(LadderField(), 5 * 48 + 20, 8 * 48);
            Assert.AreEqual(MoveState.Stand, b.State);
            b.Step(0, -1, true);
            Assert.AreEqual(MoveState.GrabLadder, b.State, "lên ở ô thang giữa thân: sqlp.d(8, 1)");
            Assert.AreEqual(5 * 48 + 11 + 12.5f, b.X, 0.001, "canh giữa ô: m.a = cột·48 + (48 − 25)/2");
            var steps = new List<int> { b.LadderStep };
            for (int i = 0; i < 5; i++)
            {
                b.Step(0, 0, false);
                Assert.AreEqual(MoveState.GrabLadder, b.State, "trạng thái 8 chờ hết hàng g[1] (6 bước)");
                steps.Add(b.LadderStep);
            }
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 1, 2, 3 }, steps, "bám thang hiện bảng sqcq.g[1] (sqlp.f(8) gọi b_(1))");
            Assert.AreEqual(8 * 48, b.Y, 0.001, "bám thang không dời chân");
            b.Step(0, -1, false);
            Assert.AreEqual(MoveState.Ladder, b.State, "tick thứ 7: sqlp.a_() thấy bước cuối, f(2), rồi vật lý leo ngay tick đó");
            Assert.AreEqual(8 * 48 - 13, b.Y, 0.001, "leo bằng tốc độ chạy sqlp.i");
            Assert.AreEqual(1, b.LadderStep, "f(2) giữ bước 5, rồi tăng bước: 0");
            Assert.IsTrue(b.Climbing);
            b.Step(0, 0, false);
            Assert.AreEqual((8 * 48 - 13f, false), (b.Y, b.Climbing), "không bấm thì đứng yên trên thang");
            int ticks = 0;
            while (b.State == MoveState.Ladder && ticks++ < 100) b.Step(0, -1, false);
            Assert.AreEqual(MoveState.LeaveLadder, b.State);
            Assert.AreEqual(0, b.LadderStep, "rời thang: b_(0), hàng g[0]");
            b.Step(0, -1, false);
            Assert.AreEqual(MoveState.LeaveLadder, b.State);
            b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Stand, 4 * 48f), (b.State, b.Y), "trèo qua đỉnh trong 2 tick (bước 1, 2 của g[0]) rồi đứng trên nền");
        }

        [Test]
        public void Climbs_down_from_the_top_and_stands_on_the_ground_below()
        {
            var b = new PlatformBody(LadderField(), 5 * 48 + 24, 4 * 48);
            Assert.AreEqual(MoveState.Stand, b.State);
            b.Step(0, 1, false);
            Assert.AreEqual((MoveState.GrabLadder, 5 * 48f), (b.State, b.Y), "xuống: thân vào ô thang, m.b = hàng·48 (sqlp.a_ rồi sqlp.d(8, 2))");
            int ticks = 0;
            while (b.State != MoveState.LeaveLadder && ticks++ < 100) b.Step(0, 1, false);
            Assert.AreEqual(8 * 48, b.Y, 0.001, "chân vào ô không phải thang: đặt lên mép trên ô");
            for (int i = 0; i < 2; i++) b.Step(0, 1, false);
            Assert.AreEqual(MoveState.Stand, b.State);
            b.Step(0, 1, false);
            Assert.AreEqual(MoveState.Stand, b.State, "dưới chân là đất, không phải thang: không bám");
        }

        [Test]
        public void Steps_off_a_ladder_sideways_by_16_and_falls()
        {
            var b = new PlatformBody(LadderField(), 5 * 48 + 24, 8 * 48);
            b.Step(0, -1, true);
            for (int i = 0; i < 8; i++) b.Step(0, -1, false);
            Assert.AreEqual(MoveState.Ladder, b.State);
            float x = b.X;
            b.Step(-1, 0, false);
            Assert.AreEqual((MoveState.Fall, x - 16, false), (b.State, b.X, b.FacingRight), "sqlp.c_(m.a − 16), sqlp.d(6, 4)");
            for (int i = 0; i < 100 && b.State != MoveState.Stand; i++) b.Step(0, 0, false);
            Assert.AreEqual(8 * 48, b.Y, 0.001);
        }

        [Test]
        public void With_wings_up_flies_and_nothing_falls()
        {
            var b = new PlatformBody(Field(), 30, 6 * 48) { Flying = true };
            b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Run, 1, 6 * 48 - 13f), (b.State, b.FlyDir, b.Y), "sqlp.d(1, 1): đi (b[1], c[1]) × i");
            b.Step(1, -1, false);
            Assert.AreEqual((9, 43f, 6 * 48 - 26f), (b.FlyDir, b.X, b.Y), "lên phải: hướng 9");
            b.Step(0, 0, false);
            b.Step(0, 0, false);
            Assert.AreEqual((MoveState.Stand, 6 * 48 - 26f), (b.State, b.Y), "đeo cánh: đứng giữa trời không rơi");
            b.Step(0, 1, false);
            b.Step(0, 1, false);
            Assert.AreEqual(6 * 48, b.Y, 0.001);
            b.Step(0, 1, false);
            Assert.AreEqual((MoveState.Stand, 6 * 48f), (b.State, b.Y), "dưới chân là đất: không bay xuống");
        }

        [Test]
        public void Stays_on_a_ledge_while_an_inset_column_is_over_ground_then_falls()
        {
            // Field: đất hàng 6 khắp nơi; nền hàng 3 cột 5–9. Mép trái nền ở x = 240: cột dò m.a + m.c − 7 = X + 5,5.
            var b = new PlatformBody(Field(), 7 * 48, 3 * 48);
            b.X = 240 - 5;
            b.Step(0, false);
            Assert.AreEqual((MoveState.Stand, 3 * 48f), (b.State, b.Y), "cột dò phải còn trên nền");
            b.X = 240 - 6;
            b.Step(0, false);
            Assert.AreEqual(MoveState.Fall, b.State, "cả hai cột dò ra ngoài nền: rơi");
        }

        [Test]
        public void Falling_past_the_lowest_row_stays_falling_at_the_map_bottom()
        {
            // Cột không có đất: sqt.b kẹp chân ở đáy (D), sqss.c ngoài lưới trả 0 nên không chạm đất, vẫn trạng thái rơi.
            MapLayout l = Field();
            for (int r = 0; r < l.rows; r++) l.types[r * l.cols + 0] = 15;
            var b = new PlatformBody(l, 20, 48);
            for (int i = 0; i < 100; i++) b.Step(0, false);
            Assert.AreEqual((MoveState.Fall, l.rows * 48f), (b.State, b.Y));
            b.Step(0, true);
            Assert.AreEqual(MoveState.Fall, b.State, "đang rơi thì không nhảy được");
        }

        [Test]
        public void A_jump_tap_in_a_frame_without_a_tick_is_not_lost_and_runs_diagonally()
        {
            // 60 khung/s: khung 16 ms đầu không có tick 40 ms; trước đây cờ nhảy mất ngay khung đó.
            var b = new PlatformBody(Field(), 30, 6 * 48);
            b.Update(1 / 60f, 1, 0, true, true);
            Assert.AreEqual(MoveState.Stand, b.State, "chưa tới tick");
            b.Update(1 / 60f, 1, 0, false, false);
            b.Update(1 / 60f, 1, 0, false, false);
            Assert.AreEqual(MoveState.Jump, b.State, "cờ sqcf.e[0] còn tới tick đầu tiên");
            float x = b.X;
            for (int i = 0; i < 6; i++) b.Update(1 / 60f, 1, 0, false, false);
            Assert.Greater(b.X, x, "đi ngang trên không");
            Assert.Less(b.Y, 6 * 48);
            // Nhảy xoá cờ (0x8f54fc): giữ lên mà không bấm lại thì chạm đất không nhảy tiếp.
            b.Update(0.04f, 0, -1, false, true);
            for (int i = 0; i < 80; i++) b.Update(0.04f, 0, -1, false, true);
            Assert.AreEqual(MoveState.Stand, b.State);
        }

        [Test]
        public void Walking_stops_at_a_wall_tile_at_body_height()
        {
            MapLayout f = Field();
            for (int r = 0; r < 6; r++) f.types[r * f.cols + 4] = 0;
            var b = new PlatformBody(f, 3 * 48 + 20, 6 * 48);
            for (int i = 0; i < 10; i++) b.Step(1, false);
            Assert.AreEqual((4 * 48 - PlatformBody.Width / 2, 6 * 48f), (b.X, b.Y), "sqcf.b lúc chạy: m.a = cột·48 − m.c");
        }

        [Test]
        public void A_ladder_up_to_row_0_stops_at_the_map_top_and_stays_on_the_ladder()
        {
            // Thang cột 5 từ hàng 0 tới hàng 7 (không có ô 51): hàng (m.b + d(10))/48 chia nguyên kiểu Java vẫn là 0, sqt.b kẹp m.b ≥ 0.
            MapLayout l = LadderField();
            for (int r = 0; r < 5; r++) l.types[r * l.cols + 5] = 47;
            var b = new PlatformBody(l, 5 * 48 + 24, 8 * 48);
            b.Step(0, -1, true);
            for (int i = 0; i < 100; i++) b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Ladder, PlatformBody.Height), (b.State, b.Y), "đỉnh hitbox ở mép trên bản đồ, vẫn trên thang");
            b.Step(0, 1, false);
            Assert.AreEqual((MoveState.Ladder, PlatformBody.Height + 13), (b.State, b.Y), "leo xuống lại được");
        }

        [Test]
        public void Climbing_up_into_a_ladder_tile_with_ground_stands_on_that_platform()
        {
            // Thang tiếp lên trên nền (ô 51 ở hàng 4): chân vào ô 51 mà đầu vẫn ở thang thì sqcf.f = chân − đáy ô (âm), rời thang.
            MapLayout l = LadderField();
            for (int r = 1; r < 4; r++) l.types[r * l.cols + 5] = 47;
            var b = new PlatformBody(l, 5 * 48 + 24, 8 * 48) { RunSpeed = 11 };
            b.Step(0, -1, true);
            int ticks = 0;
            while (b.State != MoveState.LeaveLadder && ticks++ < 100) b.Step(0, -1, false);
            Assert.AreEqual(230, b.Y, 0.001, "384 − 11·14: chân vừa vào hàng 4");
            for (int i = 0; i < 2; i++) b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Stand, 4 * 48f), (b.State, b.Y), "lùi 2 × 3 rồi m.b về bội 48: đứng trên nền");
        }

        [Test]
        public void Ladder_animation_runs_forward_both_ways_and_shifts_one_step_on_direction_change()
        {
            // sqlp.a_() chỉ tăng bước (o + 1) khi sqlp.o; đổi lên → xuống gọi sqcq.k() (o − 1), xuống → lên gọi sqcq.j() (o + 1).
            MapLayout l = LadderField();
            for (int r = 0; r < 5; r++) l.types[r * l.cols + 5] = 47;
            var b = new PlatformBody(l, 5 * 48 + 24, 8 * 48);
            b.Step(0, -1, true);
            for (int i = 0; i < 5; i++) b.Step(0, 0, false);
            b.Step(0, -1, false);
            Assert.AreEqual((MoveState.Ladder, 1), (b.State, b.LadderStep));
            var steps = new List<int>();
            foreach (int v in new[] { -1, -1, -1, 1, 1, -1 })
            {
                b.Step(0, v, false);
                steps.Add(b.LadderStep);
            }
            CollectionAssert.AreEqual(new[] { 2, 3, 1, 1, 2, 1 }, steps);
        }

        [Test]
        public void In_the_air_a_wall_at_feet_height_blocks_without_pushing()
        {
            // sqcf.a(sqlp, sqno, sqss, sqt) 0x933078: cờ đẩy 0, rồi dò thêm ô ở hàng chân (m.b + m.d)/48 bằng sqt.g khi đi phải.
            MapLayout f = Field();
            f.types[5 * f.cols + 4] = 26;
            var b = new PlatformBody(f, 170, 250);
            Assert.AreEqual(MoveState.Fall, b.State);
            b.Step(1, false);
            Assert.AreEqual(170, b.X, 0.001, "ô 26 ở hàng chân (hàng 5), giữa thân ở hàng 4 (không khí): vẫn bị chặn, không dồn");
            var c = new PlatformBody(f, 170, 230);
            c.Step(1, false);
            Assert.AreEqual(183, c.X, 0.001, "chân ở hàng 4: đi được");
        }

        [Test]
        public void Flying_stops_at_walls_but_not_at_slopes_on_their_open_side()
        {
            // Cột 4 là mã 0 (không bit nào): sqt.g và sqt.h đều true, tường cả hai phía.
            MapLayout f = Field();
            for (int r = 0; r < 6; r++) f.types[r * f.cols + 4] = 0;
            var b = new PlatformBody(f, 3 * 48 + 20, 6 * 48) { Flying = true };
            for (int i = 0; i < 10; i++) b.Step(1, 0, false);
            Assert.AreEqual(4 * 48 - PlatformBody.Width / 2, b.X, 0.001, "sqcf.b: m.a = cột·48 − m.c");
            var c = new PlatformBody(f, 6 * 48 + 20, 6 * 48) { Flying = true };
            for (int i = 0; i < 10; i++) c.Step(-1, 0, false);
            Assert.AreEqual(5 * 48 + PlatformBody.Width / 2, c.X, 0.001, "sqcf.a: m.a = (cột + 1)·48");
            for (int i = 0; i < 40; i++) c.Step(0, -1, false);
            Assert.AreEqual(PlatformBody.Height, c.Y, 0.001, "không có trần: bay lên tới mép trên bản đồ");
            Assert.IsTrue(PlatformBody.WallLeft(0) && PlatformBody.WallRight(0));
            Assert.IsFalse(PlatformBody.WallLeft(72) || PlatformBody.WallRight(72), "không khí hang 72 (0x48) có bit 0x40: không chặn");
            Assert.IsFalse(PlatformBody.WallLeft(15) || PlatformBody.WallRight(15) || PlatformBody.WallLeft(27) || PlatformBody.WallRight(27));
            Assert.IsTrue(PlatformBody.WallRight(26) && !PlatformBody.WallLeft(26), "ô mép trái 26 (0x1a) chặn khi đi phải");
            Assert.IsTrue(PlatformBody.WallLeft(25) && !PlatformBody.WallRight(25), "ô mép phải 25 (0x19) chặn khi đi trái");
            Assert.IsFalse(PlatformBody.WallRight(89) || PlatformBody.WallLeft(89) || PlatformBody.WallLeft(90) || PlatformBody.WallRight(90), "dốc không chặn");
        }
    }

    public class MapFloorTests
    {
        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        /// <summary>Thả nhân vật ở mỗi 3 cột rồi chạy hết bản đồ hai chiều, mọi lưới server: không bao giờ ra ngoài bản đồ (sqt.b kẹp).</summary>
        [Test]
        public void Walking_every_floor_never_leaves_the_map()
        {
            string dir = MapsDir();
            if (!System.IO.Directory.Exists(dir)) Assert.Ignore("Không thấy " + dir + " (đặt CLLT_MAPS_DIR)");
            var cliffs = new System.Collections.Generic.HashSet<string>();
            int maps = 0;
            foreach (string f in System.IO.Directory.GetFiles(dir, "*.bin"))
            {
                maps++;
                MapLayout l = MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
                float h = l.rows * 48f, w = l.cols * 48f;
                foreach (int dirX in new[] { 1, -1 })
                    for (int start = 0; start < l.cols; start += 3)
                    {
                        var b = new PlatformBody(l, start * 48 + 24, 48);
                        for (int i = 0; i < 400 && !b.Grounded; i++) b.Step(0, false);
                        for (int i = 0; i < 3000; i++)
                        {
                            b.Step(dirX, false);
                            Assert.LessOrEqual(b.Y, h, System.IO.Path.GetFileName(f) + ": chân dưới đáy bản đồ");
                            Assert.GreaterOrEqual(b.Y, PlatformBody.Height);
                            if (b.Y >= h) { cliffs.Add(System.IO.Path.GetFileNameWithoutExtension(f) + ":" + (int)(b.X / 48)); break; }
                            if (b.X <= 13 || b.X >= w - 13) break;
                        }
                    }
            }
            Assert.Greater(maps, 10);
            CollectionAssert.IsEmpty(cliffs, "ô mép 25/26 là tường khi đi ngang: không còn chỗ rơi xuống đáy");
        }

        [Test]
        public void Diagonal_jumps_work_on_every_map_floor_and_in_caves()
        {
            string dir = MapsDir();
            if (!System.IO.Directory.Exists(dir)) Assert.Ignore("Không thấy " + dir + " (đặt CLLT_MAPS_DIR)");
            foreach (string name in new[] { "M1", "M15", "M24", "M7" })
            {
                MapLayout l = MapLayout.ReadFile(System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir, name + ".bin")));
                int ok = 0, tried = 0;
                for (int start = 3; start < l.cols - 3; start += 7)
                {
                    var b = new PlatformBody(l, start * 48 + 24, 48);
                    for (int i = 0; i < 400 && !b.Grounded; i++) b.Step(0, false);
                    if (!b.Grounded) continue;
                    tried++;
                    float x0 = b.X, y0 = b.Y, top = b.Y;
                    // 60 khung/s, bấm nhảy một khung rồi giữ chéo lên-phải (cờ sqcf.e[0] giữ tới tick sau).
                    b.Update(1 / 60f, 1, -1, true, true);
                    for (int i = 0; i < 30; i++) { b.Update(1 / 60f, 1, -1, false, true); top = Math.Min(top, b.Y); }
                    if (top < y0 - 40 && b.X > x0 + 20) ok++;
                }
                Assert.Greater(tried, 0, name);
                Assert.GreaterOrEqual(ok, tried - 2, name + ": nhảy chéo được ở gần hết các chỗ (trừ chỗ có trần hoặc tường)");
            }
        }

        [Test]
        public void M1_one_tile_ledge_with_edge_tile_26_is_a_wall_and_can_be_jumped_onto()
        {
            string file = System.IO.Path.Combine(MapsDir(), "M1.bin");
            if (!System.IO.File.Exists(file)) Assert.Ignore("Không thấy " + file + " (đặt CLLT_MAPS_DIR)");
            MapLayout l = MapLayout.ReadFile(System.IO.File.ReadAllBytes(file));
            Assert.AreEqual((27, 26, 15), (l.Type(22, 38), l.Type(21, 39), l.Type(22, 39)), "đáy thung lũng, ô mép bậc, khoảng trống dưới bậc");
            var b = new PlatformBody(l, 36 * 48 + 24, 22 * 48);
            Assert.AreEqual(MoveState.Stand, b.State);
            for (int i = 0; i < 20; i++) b.Step(1, false);
            Assert.AreEqual((22 * 48f, 39 * 48 - PlatformBody.Width / 2), (b.Y, b.X), "sqcf.b: ô 26 ở giữa thân chặn, m.a = 39·48 − m.c");
            Assert.IsTrue(b.Grounded);
            b.Step(1, true);
            for (int i = 0; i < 60 && b.State != MoveState.Stand && b.State != MoveState.Run; i++) b.Step(1, false);
            Assert.LessOrEqual(b.Y, 21 * 48, "nhảy chéo lên bậc (hoặc nền cao hơn)");
            Assert.Greater(b.X, 39 * 48);
        }
    }

    public class DayNightTests
    {
        [Test]
        public void Backdrop_tint_follows_the_clock_like_sqst_and_sqks()
        {
            Assert.AreEqual(DayNight.Day, DayNight.Period(6));
            Assert.AreEqual(DayNight.Day, DayNight.Period(18));
            Assert.AreEqual(DayNight.Dusk, DayNight.Period(19));
            Assert.AreEqual(DayNight.Dusk, DayNight.Period(21));
            Assert.AreEqual(DayNight.Night, DayNight.Period(22));
            Assert.AreEqual(DayNight.Night, DayNight.Period(0));
            Assert.AreEqual(DayNight.Night, DayNight.Period(5));
            Assert.AreEqual(-1, DayNight.BackdropTint(12));
            Assert.AreEqual(0xFFD4B4, DayNight.BackdropTint(20));
            Assert.AreEqual(0x4D619E, DayNight.BackdropTint(23));
            Assert.AreEqual(0x7F7F7F, DayNight.Tint(-50));
            // Đáy ảnh 10045 (153, 149, 181) × 0x4D619E ≈ (46, 56, 112): màu tối dưới nền ở Hang Bạch Hổ (ảnh 1.1.2).
            Assert.AreEqual(46, 153 * 0x4D / 255);
            Assert.AreEqual(56, 149 * 0x61 / 255);
            Assert.AreEqual(112, 181 * 0x9E / 255);
        }

        [Test]
        public void Hour_is_vietnam_time_and_the_setting_and_asset_tier_gate_the_tint()
        {
            // sqtp.c(ms) = ((ms + 25 200 000) mod 86 400 000)/3 600 000: giờ UTC+7 cố định.
            Assert.AreEqual(7, DayNight.Hour(0));
            Assert.AreEqual(0, DayNight.Hour(17 * 3600000L));
            Assert.AreEqual(22, DayNight.Hour(new DateTimeOffset(2026, 11, 30, 15, 58, 0, TimeSpan.Zero).ToUnixTimeMilliseconds()));
            // sqst.a(int, int): time_of_day 1–3 thì dùng, 0 (auto) hay lạ thì theo giờ.
            Assert.AreEqual(DayNight.Dusk, DayNight.Period(2, 12));
            Assert.AreEqual(DayNight.Night, DayNight.Period(DayNight.Auto, 23));
            Assert.AreEqual(DayNight.Day, DayNight.Period(4, 12));
            // sqk.b(int): bậc 1, 2, 4.
            CollectionAssert.AreEqual(new[] { false, true, true, false, true, false }, Enumerable.Range(0, 6).Select(DayNight.Enabled).ToArray());
            Assert.IsFalse(DayNight.Enabled(-1));
            long night = new DateTimeOffset(2026, 11, 30, 16, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(); // 23:00 ở Việt Nam
            Assert.AreEqual(0x4D619E, DayNight.BackdropTint(night, DayNight.Auto, true));
            Assert.AreEqual(-1, DayNight.BackdropTint(night, DayNight.Day, true));
            Assert.AreEqual(-1, DayNight.BackdropTint(night, DayNight.Auto, false));
        }
    }

    public class StickSectorsTests
    {
        [Test]
        public void Eight_sectors_with_wide_horizontals_dead_zone_and_8_degree_hysteresis()
        {
            Assert.AreEqual(-1, StickSectors.Sector(0, 0, -1));
            Assert.AreEqual(-1, StickSectors.Sector(0.2f, 0, -1), "dx² + dy² ≤ chết² là không đẩy");
            Assert.AreEqual(StickSectors.Right, StickSectors.Keys(StickSectors.Sector(1, 0, -1)));
            Assert.AreEqual(StickSectors.Right | StickSectors.Up, StickSectors.Keys(StickSectors.Sector(1, 1, -1)));
            Assert.AreEqual(StickSectors.Up, StickSectors.Keys(StickSectors.Sector(0, 1, -1)));
            Assert.AreEqual(StickSectors.Left | StickSectors.Down, StickSectors.Keys(StickSectors.Sector(-1, -1, -1)));
            Assert.AreEqual(0, StickSectors.Keys(-1));
            float Rad(float deg) => deg * (float)Math.PI / 180;
            (float x, float y) At(float deg) => ((float)Math.Cos(Rad(deg)), (float)Math.Sin(Rad(deg)));
            var a29 = At(29); var a31 = At(31); var a37 = At(37); var a39 = At(39); var a23 = At(23); var a21 = At(21);
            Assert.AreEqual(0, StickSectors.Sector(a29.x, a29.y, -1), "phải: 330°–30° (rộng 60)");
            Assert.AreEqual(1, StickSectors.Sector(a31.x, a31.y, -1), "phải-lên: 30°–70°");
            Assert.AreEqual(0, StickSectors.Sector(a37.x, a37.y, 0), "giữ cung cũ tới 30 + 8");
            Assert.AreEqual(1, StickSectors.Sector(a39.x, a39.y, 0));
            Assert.AreEqual(1, StickSectors.Sector(a23.x, a23.y, 1), "giữ cung cũ tới 30 − 8");
            Assert.AreEqual(0, StickSectors.Sector(a21.x, a21.y, 1));
            Assert.AreEqual(7, StickSectors.Of(329.9f));
            Assert.AreEqual(4, StickSectors.Of(150));
            Assert.AreEqual(5, StickSectors.Of(210));
        }
    }

    public class CharacterLookTests
    {
        [Test]
        public void Five_layers_in_the_game_order_hat_replaces_hair_empty_slots_draw_defaults()
        {
            // Nhân vật thử trên Hang Bạch Hổ (Frida đọc sqci.x, 29/11): 99000, 60100, 97400, 77400, 83100.
            var worn = new CharacterLook { gender = 1, face = 60100, hair = 50000, hat = 97400, clothing = 77400, weapon = 83100 };
            CollectionAssert.AreEqual(new[] { 99000, 60100, 97400, 77400, 83100 }, worn.Layers());
            worn.hideHat = true;
            Assert.AreEqual(50000, worn.Layers()[2], "Ẩn Nón: vẽ tóc");
            var fresh = new CharacterLook { gender = 0, face = 60300, hair = 50100 };
            CollectionAssert.AreEqual(new[] { 99000, 60300, 50100, 79800, 89900 }, fresh.Layers());
            fresh.gender = 1;
            Assert.AreEqual(79900, fresh.Layers()[3]);
            Assert.AreEqual(89900, new CharacterLook { weapon = -1 }.Layers()[4], "ô trống là số < 1");
        }
    }

    public class ControlsTests
    {
        static float Length((float x, float y) v) => (float)Math.Sqrt(v.x * v.x + v.y * v.y);

        [Test]
        public void The_stick_stays_still_inside_the_dead_zone_and_tops_out_at_one()
        {
            Assert.AreEqual((0f, 0f), Stick.Value(10, 0, 100));
            Assert.AreEqual(1f, Length(Stick.Value(300, 400, 100)), 1e-5);
            Assert.AreEqual(0.5f, Length(Stick.Value(0, 57.5f, 100)), 1e-5);
            Assert.AreEqual((0f, 0f), Stick.Value(50, 50, 0));
        }

        [Test]
        public void Diagonal_keys_move_at_the_same_speed_and_opposite_keys_cancel()
        {
            Assert.AreEqual(1f, Length(Stick.Keys(false, true, false, true)), 1e-5);
            Assert.AreEqual((0f, 0f), Stick.Keys(true, true, false, false));
            Assert.AreEqual((-1f, 0f), Stick.Keys(true, false, true, true));
        }

        [Test]
        public void The_knob_is_kept_on_the_ring()
        {
            Assert.AreEqual((30f, 40f), Stick.Clamp(30, 40, 100));
            var (x, y) = Stick.Clamp(300, 400, 100);
            Assert.AreEqual(60, x, 1e-4);
            Assert.AreEqual(80, y, 1e-4);
        }

        [Test]
        public void A_press_is_seen_in_exactly_one_frame_even_if_released_at_once()
        {
            var latch = new ActionLatch();
            Assert.IsFalse(latch.Pressed(2, 1));
            latch.Down(2);
            latch.Up(2);
            Assert.IsFalse(latch.Pressed(2, 1), "frame 1 was already read before the press");
            Assert.IsTrue(latch.Pressed(2, 2));
            Assert.IsTrue(latch.Pressed(2, 2), "asking twice in the same frame");
            Assert.IsFalse(latch.Pressed(2, 3));
            Assert.IsFalse(latch.Held(2));
        }

        [Test]
        public void A_held_button_is_held_until_released()
        {
            var latch = new ActionLatch();
            latch.Down(0);
            Assert.IsTrue(latch.Pressed(0, 5));
            Assert.IsFalse(latch.Pressed(1, 5));
            Assert.IsFalse(latch.Pressed(0, 6));
            Assert.IsTrue(latch.Held(0));
            latch.Up(0);
            Assert.IsFalse(latch.Held(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => latch.Down(32));
        }
    }

    public class ArtTests
    {
        // 60399.meta rút gọn: một khung, một động tác hai bước (đứng thở), như docs/app/character-sprites.md.
        static readonly byte[] Version3 =
        {
            3, 0, 0, 0xEB, 0x8C, 0, 64, 0x01, 0x1E, 1, 0, 1,
            0, 0, 0, 150, 0, 64, 0, 42,
            1, 0, 0, 168, 0, 162, 2,
            0, 0, 0, 60, 0, 44,
            0, 0, 0, 60, 0, 40,
        };

        // 91399.meta rút gọn: đồ sự kiện, động tác 0 có hai bước với toạ độ âm.
        static readonly byte[] Version1 = { 1, 0, 1, 0x64, 0xA4, 1, 0, 1, 2, 0, 0, 12, 0xFF, 0xEE, 0, 0, 12, 0xFF, 0xED };

        [Test]
        public void A_version_3_meta_gives_frames_and_steps_on_the_shared_canvas()
        {
            SpriteMeta m = SpriteMeta.Parse(Version3);
            Assert.AreEqual(60300, m.id);
            Assert.AreEqual(286, m.sheetHeight);
            Assert.AreEqual(1, m.Scale);
            Assert.AreEqual(150, m.frames[0].y);
            Assert.AreEqual(168, m.anims[0].canvasWidth);
            Assert.AreEqual(44, m.Step(0, 0).y);
            Assert.AreEqual(40, m.Step(0, 3).y, "steps loop");
        }

        [Test]
        public void A_version_1_meta_reads_signed_offsets_and_is_drawn_three_times_larger()
        {
            SpriteMeta m = SpriteMeta.Parse(Version1);
            Assert.AreEqual(91300, m.id);
            Assert.AreEqual(3, m.Scale);
            Assert.AreEqual(1, m.anims[0].count);
            Assert.AreEqual(12, m.Step(0, 0).x);
            Assert.AreEqual(-19, m.Step(0, 1).y);
        }

        [Test]
        public void A_meta_with_bytes_left_over_or_cut_short_is_rejected()
        {
            var longer = new byte[Version1.Length + 1];
            Version1.CopyTo(longer, 0);
            Assert.Throws<FormatException>(() => SpriteMeta.Parse(longer));
            Assert.Throws<FormatException>(() => SpriteMeta.Parse(new byte[] { 3, 0, 0 }));
        }

        [Test]
        public void The_ramp_puts_the_target_at_the_anchor_and_keeps_outlines_dark_and_shine_white()
        {
            uint[] ramp = Recolor.Approximate(0xFFCA1C19, 0.4f);
            Assert.AreEqual(256, ramp.Length);
            Assert.AreEqual(0xFF000000u, ramp[0]);
            Assert.AreEqual(0xFFFFFFFFu, ramp[255]);
            Assert.AreEqual(0xFFCA1C19u, ramp[102]);
            Assert.AreEqual(1f, Recolor.Luma(0xFFFFFFFF), 1e-5);
            Assert.AreEqual(0.299f, Recolor.Luma(0xFFFF0000), 1e-3);
        }

        [Test]
        public void Colours_of_the_option_list_use_the_ramp_the_game_built()
        {
            // Đọc trong game 1.1.2 bằng Frida (captures/cc1-2026-11-29/ramps.json): tóc D1F9FF, ô 112 = CCF9FF, ô 0 đen, ô 255 trắng.
            uint[] hair = Recolor.Ramp(RecolorChannel.Hair, 0xFFD1F9FF);
            Assert.IsTrue(Recolor.IsExact(RecolorChannel.Hair, 0xD1F9FF));
            Assert.AreEqual(0xFFCCF9FFu, hair[112]);
            Assert.AreEqual(0xFF000000u, hair[0]);
            Assert.AreEqual(0xFFFFFFFFu, hair[255]);
            Assert.IsFalse(Recolor.IsExact(RecolorChannel.Skin, 0xD1F9FF), "the same colour on the other channel is another ramp");
            // Mọi màu trong bộ lựa chọn (tóc số 2–15, da số 2–5) đều có dải do game dựng (ramps2.json); số 1 giữ nguyên màu.
            for (int i = 1; i < CharacterOptionSet.HairColors.Length; i++)
                Assert.IsTrue(Recolor.IsExact(RecolorChannel.Hair, CharacterOptionSet.HairColors[i]), "hair " + (i + 1));
            for (int i = 1; i < CharacterOptionSet.SkinColors.Length; i++)
                Assert.IsTrue(Recolor.IsExact(RecolorChannel.Skin, CharacterOptionSet.SkinColors[i]), "skin " + (i + 1));
            // Tóc số 3 (82817E, đọc 29/11 lần hai): ô 0 đen, ô 255 trắng như mọi dải.
            uint[] grey = Recolor.Ramp(RecolorChannel.Hair, 0xFF82817E);
            Assert.AreEqual(0xFF000000u, grey[0]);
            Assert.AreEqual(0xFFFFFFFFu, grey[255]);
        }

        [Test]
        public void Colour_options_follow_the_server_numbering()
        {
            CharacterOptionSet o = CharacterOptionSet.Default();
            Assert.AreEqual(15, o.Count(CharacterOptionSet.HairColor));
            Assert.AreEqual(5, o.Count(CharacterOptionSet.Skin));
            Assert.AreEqual("Đen", o.Get(CharacterOptionSet.HairColor, 0).name);
            // Số 4 của server (ô 3) là đỏ CA1C19, như khối ngoại hình của người chơi.
            Assert.AreEqual(0xFFCA1C19u, o.Get(CharacterOptionSet.HairColor, 3).palette[0]);
            Assert.AreEqual(0xFFE2E1E6u, o.Get(CharacterOptionSet.Skin, 3).palette[0]);
        }

        [Test]
        public void The_target_sits_at_the_brightness_of_the_main_source_colour()
        {
            Assert.AreEqual(0x77778Du, Recolor.MainColor(RecolorChannel.Hair));
            Assert.AreEqual(0xFED3BAu, Recolor.MainColor(RecolorChannel.Skin));
            Assert.IsFalse(Recolor.Changes(RecolorChannel.Hair, 0xFF77778D), "the game builds no ramp for the main colour itself");
            uint[] ramp = Recolor.Ramp(RecolorChannel.Hair, 0xFF123456);
            // Mốc tóc ở 121,5/255, giữa hai ô: cả hai ô đều sát màu đích.
            int at = (int)(Recolor.Anchor(RecolorChannel.Hair) * 255);
            foreach (int i in new[] { at, at + 1 })
                for (int shift = 0; shift < 24; shift += 8)
                    Assert.AreEqual((0x123456 >> shift) & 0xFF, (int)(ramp[i] >> shift) & 0xFF, 2.0);
        }

        [Test]
        public void Only_a_one_colour_palette_recolours()
        {
            CharacterOptionSet o = CharacterOptionSet.Default();
            Assert.IsFalse(o.Get(CharacterOptionSet.HairColor, 0).Recolors, "default keeps the drawn colours");
            Assert.IsTrue(o.Get(CharacterOptionSet.HairColor, 1).Recolors);
            Assert.IsFalse(o.Get(CharacterOptionSet.Skin, 0).Recolors);
            Assert.IsTrue(o.Get(CharacterOptionSet.Skin, 1).Recolors);
        }
    }

    public class CharacterGenderTests
    {
        [Test]
        public void Each_gender_has_its_own_three_hairs_and_five_faces()
        {
            CharacterOptionSet o = CharacterOptionSet.Default();
            Assert.AreEqual(3, o.Count(CharacterOptionSet.Hair, CharacterChoice.Male));
            Assert.AreEqual(3, o.Count(CharacterOptionSet.Hair, CharacterChoice.Female));
            Assert.AreEqual(5, o.Count(CharacterOptionSet.Face, CharacterChoice.Male));
            Assert.AreEqual(5, o.Count(CharacterOptionSet.Face, CharacterChoice.Female));
            Assert.AreEqual(50100, o.Get(CharacterOptionSet.Hair, 0, CharacterChoice.Male).sheet);
            Assert.AreEqual(50000, o.Get(CharacterOptionSet.Hair, 0, CharacterChoice.Female).sheet);
            CollectionAssert.AreEqual(CharacterOptionSet.MaleHair, o.Choices(CharacterOptionSet.Hair, CharacterChoice.Male).ConvertAll(x => x.sheet));
            CollectionAssert.AreEqual(CharacterOptionSet.FemaleFaces, o.Choices(CharacterOptionSet.Face, CharacterChoice.Female).ConvertAll(x => x.sheet));
        }

        [Test]
        public void The_gender_row_picks_whose_list_is_checked()
        {
            CharacterOptionSet o = CharacterOptionSet.Default();
            var female = new Appearance { gender = 1, hair = 2, face = 4 };
            Assert.AreEqual(CharacterChoice.Female, CharacterOptionSet.GenderOf(female));
            Assert.IsNull(o.Check(female));
            Assert.IsNotNull(o.Check(new Appearance { gender = 1, hair = 3 }), "only three female hairs");
        }

        [Test]
        public void Rows_are_shown_in_the_order_of_the_game_screen()
        {
            CollectionAssert.AreEqual(new[] { "Giới Tính", "Hệ", "Khuôn Mặt", "Kiểu Tóc", "Màu Tóc", "Màu Da" },
                Array.ConvertAll(CharacterOptionSet.DisplayOrder, r => CharacterOptionSet.Titles[r]));
        }
    }

    public class MapTests
    {
        /// <summary>Thư mục lưới của server; test đọc file chỉ chạy khi có (mock.sh và lệnh test đặt CLLT_MAPS_DIR).</summary>
        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        static MapLayout Tiny() => new MapLayout
        {
            tileset = 1, far = 10019, near = 10020, rows = 1, cols = 2,
            tiles = new byte[] { 7, 0 }, types = new byte[] { 27, 15 }, extra = new byte[] { 1, 1 },
        };

        [Test]
        public void Map_packet_reads_the_bytes_the_server_writes()
        {
            // Như map_body của game-server: u16 mã, str tên, u16 rộng, u16 cao, u16 x, u16 y, NPC, cổng, u8 có lưới, lưới.
            byte[] payload =
            {
                0, 1, 0, 3, (byte)'L', (byte)'a', (byte)'g', 0x13, 0x80, 0x02, 0xE0, 0, 200, 0x01, 0x90,
                0, 1, 0, 0, 0, 102, 0, 1, (byte)'A', 0x01, 0x60, 0x02, 0x60,
                0, 0,
                1, 0, 1, 0x27, 0x23, 0x27, 0x24, 0, 1, 0, 2, 7, 0, 27, 15, 1, 1,
            };
            MapData m = MapPacket.Read(payload);
            Assert.AreEqual(1, m.id);
            Assert.AreEqual("Lag", m.name);
            Assert.AreEqual((4992, 736, 200, 400), (m.width, m.height, m.x, m.y));
            Assert.AreEqual(1, m.places.Count);
            Assert.AreEqual((MapPlace.Npc, 102u, "A", 352, 608), (m.places[0].type, m.places[0].id, m.places[0].name, m.places[0].x, m.places[0].y));
            Assert.AreEqual((1, 10019, 10020, 1, 2), (m.layout.tileset, m.layout.far, m.layout.near, m.layout.rows, m.layout.cols));
            CollectionAssert.AreEqual(new byte[] { 7, 0 }, m.layout.tiles);
            Assert.AreEqual(96f, m.Width, "rộng vẽ theo lưới: 2 ô × 48");
            CollectionAssert.AreEqual(payload, MapPacket.Write(m), "ghi lại ra đúng byte của server");
        }

        [Test]
        public void Map_packet_without_layout_and_broken_packets()
        {
            var m = new MapData { id = 2, name = "Rừng Tre", width = 2400, height = 800, x = 96, y = 400 };
            m.places.Add(new MapPlace { type = MapPlace.Portal, id = 2, name = "Đường về Làng", x = 32, y = 400 });
            byte[] bytes = MapPacket.Write(m);
            MapData back = MapPacket.Read(bytes);
            Assert.IsNull(back.layout);
            Assert.AreEqual("Rừng Tre", back.name);
            Assert.AreEqual(MapPlace.Portal, back.places[0].type);
            Assert.AreEqual(3600f, back.Width, "không có lưới thì vẽ theo cỡ server × 1,5");
            Assert.Throws<FormatException>(() => MapPacket.Read(bytes.Take(bytes.Length - 1).ToArray()), "thiếu byte");
            Assert.Throws<FormatException>(() => MapPacket.Read(bytes.Concat(new byte[] { 0 }).ToArray()), "thừa byte");
        }

        [Test]
        public void Tile_codes_count_tileset_cells_row_by_row_from_1()
        {
            Assert.AreEqual((0, 0), MapLayout.Cell(1, 10));
            Assert.AreEqual((9, 0), MapLayout.Cell(10, 10));
            Assert.AreEqual((0, 1), MapLayout.Cell(11, 10));
            Assert.AreEqual((9, 13), MapLayout.Cell(140, 10));
            Assert.AreEqual(27, Tiny().AirType(), "hai mã cùng số lần: lấy mã gặp trước");
        }

        [Test]
        public void Server_layout_of_M1_is_the_captured_village()
        {
            string file = System.IO.Path.Combine(MapsDir(), "M1.bin");
            if (!System.IO.File.Exists(file)) Assert.Ignore("Không thấy " + file + " (đặt CLLT_MAPS_DIR)");
            MapLayout m = MapLayout.ReadFile(System.IO.File.ReadAllBytes(file));
            Assert.AreEqual((1, 10019, 10020, 23, 156), (m.tileset, m.far, m.near, m.rows, m.cols));
            Assert.AreEqual(140, m.tiles.Max(b => (int)b), "tileset 1 = 10 × 14 ô 96 px");
            Assert.AreEqual(7, m.Tile(21, 0), "hàng 21 là mặt đất");
            Assert.AreEqual(15, m.AirType());
            Assert.Throws<FormatException>(() => MapLayout.ReadFile(new byte[] { 1, 2, 3, 4, 5 }));
        }

        [Test]
        public void Offline_map_is_a_map_packet_of_M1()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>("OfflineMap");   // WorldScreen.OfflineMap
            Assert.NotNull(asset, "Resources/OfflineMap.bytes (npm run export:maps)");
            MapData m = MapPacket.Read(asset.bytes);
            Assert.AreEqual((1, "Làng Thanh Khê", 4992, 736), (m.id, m.name, m.width, m.height));
            Assert.AreEqual((1, 23, 156), (m.layout.tileset, m.layout.rows, m.layout.cols));
            Assert.AreEqual(7, m.places.Count(p => p.type == MapPlace.Npc));
            Assert.AreEqual(3, m.places.Count(p => p.type == MapPlace.Portal));
            CollectionAssert.AreEqual(asset.bytes, MapPacket.Write(m), "đọc rồi ghi lại ra đúng gói");
        }
    }
}
