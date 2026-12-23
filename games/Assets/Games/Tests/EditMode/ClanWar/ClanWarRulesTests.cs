using Games.Core.ClanWar;
using Games.Core.Social;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Luật phía game của Tranh Bá Sứ Quân (docs/remake/clan-war-plan.md): chiến trường M32, Khiêu chiến chỉ ở Tàn Sát với người khác
    /// sứ quân, màu tên, đồng hồ theo giờ server, chữ của khung trên bản đồ.
    /// </summary>
    public class ClanWarRulesTests
    {
        const int Field = ClanWarSpec.Map;

        // Giai đoạn 1 từ 1 000 000 ms tới 2 800 000 ms (30 phút) của server.
        const ulong BossAt = 1_000_000, SlaughterAt = 2_800_000, EndAt = 4_600_000;

        /// <param name="serverNow">giờ server của gói; 0 là gói không có (lệch giờ ước từ giai đoạn).</param>
        static ClanWarStatus At(ClanWarPhase phase, long received = 0, ulong serverNow = 0) => new ClanWarStatus
        {
            Phase = phase, OpenAtMs = BossAt - 300_000, BossAtMs = BossAt, SlaughterAtMs = SlaughterAt, EndAtMs = EndAt, ReceivedMs = received,
            ServerNowMs = serverNow,
            PhaseEndMs = phase == ClanWarPhase.Open ? BossAt : phase == ClanWarPhase.Boss ? SlaughterAt : phase == ClanWarPhase.Slaughter ? EndAt : 9_000_000,
        };

        [Test]
        public void Phase_ids_match_the_server()
        {
            Assert.AreEqual(0, (int)ClanWarPhase.Closed);
            Assert.AreEqual(1, (int)ClanWarPhase.Open);
            Assert.AreEqual(2, (int)ClanWarPhase.Boss);
            Assert.AreEqual(3, (int)ClanWarPhase.Slaughter);
            Assert.AreEqual(4, (int)ClanWarPhase.Over);
            Assert.AreEqual(32, ClanWarSpec.Map);
            Assert.IsTrue(ClanWarRules.IsWarBoss(49020));
            Assert.IsFalse(ClanWarRules.IsWarBoss(101010));
            Assert.IsTrue(ClanWarRules.IsRankingTab(12) && ClanWarRules.IsRankingTab(13));
            Assert.IsFalse(ClanWarRules.IsRankingTab(11));
        }

        [Test]
        public void Direct_challenge_only_on_the_field_in_slaughter()
        {
            Assert.IsTrue(ClanWarRules.DirectChallenge(Field, ClanWarPhase.Slaughter));
            Assert.IsFalse(ClanWarRules.DirectChallenge(Field, ClanWarPhase.Boss));
            Assert.IsFalse(ClanWarRules.DirectChallenge(Field, ClanWarPhase.Over));
            Assert.IsFalse(ClanWarRules.DirectChallenge(PlayerMenu.ArenaMapId, ClanWarPhase.Slaughter));
        }

        [Test]
        public void Challenge_menu_on_the_field()
        {
            PlayerMenuBlock B(ClanWarPhase phase, bool same, int me = 50, int them = 50) =>
                PlayerMenu.Disabled(PlayerAction.Challenge, new PlayerMenuContext(Field, me, them, false, phase, same));
            Assert.AreEqual(PlayerMenuBlock.None, B(ClanWarPhase.Slaughter, false));
            Assert.AreEqual(PlayerMenuBlock.NotSlaughter, B(ClanWarPhase.Boss, false));
            Assert.AreEqual(PlayerMenuBlock.NotSlaughter, B(ClanWarPhase.Open, true), "giai đoạn kiểm trước");
            Assert.AreEqual(PlayerMenuBlock.WarOver, B(ClanWarPhase.Over, false), "hết giờ: câu kết thúc, không phải chưa tới giờ");
            Assert.AreEqual(PlayerMenuBlock.WarOver, B(ClanWarPhase.Over, true));
            Assert.AreEqual(PlayerMenuBlock.SameClan, B(ClanWarPhase.Slaughter, true));
            Assert.AreEqual(PlayerMenuBlock.SelfLevel, B(ClanWarPhase.Slaughter, false, 9));
            // Ngoài chiến trường giữ luật Đấu Trường; giai đoạn, sứ quân không đổi gì.
            Assert.AreEqual(PlayerMenuBlock.ArenaOnly,
                PlayerMenu.Disabled(PlayerAction.Challenge, new PlayerMenuContext(1, 50, 50, false, ClanWarPhase.Slaughter)));
            Assert.AreEqual(PlayerMenuBlock.None,
                PlayerMenu.Disabled(PlayerAction.Challenge, new PlayerMenuContext(PlayerMenu.ArenaMapId, 50, 50, false, ClanWarPhase.Boss, true)));
            Assert.AreEqual(PlayerMenuBlock.None,
                PlayerMenu.Disabled(PlayerAction.AddFriend, new PlayerMenuContext(Field, 50, 50, false, ClanWarPhase.Boss, true)));
        }

        [Test]
        public void Name_tint_only_on_the_field_with_both_clans_known()
        {
            Assert.AreEqual(ClanWarNameTint.Ally, ClanWarRules.Tint(Field, 7, 7));
            Assert.AreEqual(ClanWarNameTint.Enemy, ClanWarRules.Tint(Field, 7, 8));
            Assert.AreEqual(ClanWarNameTint.Normal, ClanWarRules.Tint(Field, 0, 8), "mình chưa có sứ quân");
            Assert.AreEqual(ClanWarNameTint.Normal, ClanWarRules.Tint(Field, 7, 0), "chưa biết sứ quân người kia");
            Assert.AreEqual(ClanWarNameTint.Normal, ClanWarRules.Tint(PlayerMenu.ArenaMapId, 7, 8));
            Assert.AreEqual(ClanWarSpec.AllyNameColor, ClanWarRules.NameColor(ClanWarNameTint.Ally));
            Assert.AreEqual(ClanWarSpec.EnemyNameColor, ClanWarRules.NameColor(ClanWarNameTint.Enemy));
            Assert.IsNull(ClanWarRules.NameColor(ClanWarNameTint.Normal));
        }

        [Test]
        public void Server_clock_in_the_packet_is_exact_on_a_device_two_minutes_fast()
        {
            const long Fast = 120_000;
            // Săn Boss, server 2 780 000 (còn 20 giây tới Tàn Sát), máy 2 900 000: máy đã qua mốc Tàn Sát nhưng server chưa.
            ClanWarStatus s = At(ClanWarPhase.Boss, 2_780_000 + Fast, 2_780_000);
            Assert.AreEqual(-Fast, ClanWarRules.ClockOffset(s));
            Assert.AreEqual(2_780_000, ClanWarRules.ServerNow(s, 2_780_000 + Fast));
            Assert.AreEqual(ClanWarPhase.Boss, ClanWarRules.PhaseAt(s, 2_780_000 + Fast));
            Assert.AreEqual(20, ClanWarRules.PhaseSecondsLeft(s, 2_780_000 + Fast));
            Assert.AreEqual(ClanWarPhase.Boss, ClanWarRules.PhaseAt(s, (long)SlaughterAt + Fast - 1));
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.PhaseAt(s, (long)SlaughterAt + Fast), "đổi đúng lúc server đổi");
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.ActionPhaseAt(s, (long)SlaughterAt + Fast));
            Assert.AreEqual(1_800, ClanWarRules.PhaseSecondsLeft(s, (long)SlaughterAt + Fast));

            // Tàn Sát, server 4 000 000 (còn 10 phút), máy 4 120 000, bảo vệ tới 4 015 000 của server.
            s = At(ClanWarPhase.Slaughter, 4_000_000 + Fast, 4_000_000);
            s.ProtectedUntilMs = 4_015_000;
            Assert.AreEqual(600, ClanWarRules.PhaseSecondsLeft(s, 4_000_000 + Fast));
            Assert.AreEqual(15, ClanWarRules.ProtectionSecondsLeft(s, 4_000_000 + Fast));
            Assert.AreEqual(5, ClanWarRules.ProtectionSecondsLeft(s, 4_010_000 + Fast));
            Assert.AreEqual(0, ClanWarRules.ProtectionSecondsLeft(s, 4_015_000 + Fast));
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.PhaseAt(s, (long)EndAt), "giờ máy tới mốc kết thúc, server còn 2 phút: chưa hết");
            Assert.AreEqual(120, ClanWarRules.PhaseSecondsLeft(s, (long)EndAt));
            Assert.AreEqual(ClanWarPhase.Over, ClanWarRules.PhaseAt(s, (long)EndAt + Fast));
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.ActionPhaseAt(s, (long)EndAt + Fast), "nút vẫn chờ gói báo Đã hết");
        }

        [Test]
        public void Server_clock_in_the_packet_is_exact_on_a_device_ten_minutes_slow()
        {
            const long Slow = 600_000;
            // Săn Boss, server 2 790 000 (còn 10 giây tới Tàn Sát), máy 2 190 000: giờ máy vẫn nằm trong giai đoạn nên cách ước cũ không dời.
            ClanWarStatus s = At(ClanWarPhase.Boss, 2_790_000 - Slow, 2_790_000);
            Assert.AreEqual(Slow, ClanWarRules.ClockOffset(s));
            Assert.AreEqual(0, ClanWarRules.ClockOffset(At(ClanWarPhase.Boss, 2_790_000 - Slow)), "gói không có giờ server: ước 0, đồng hồ thừa 10 phút");
            Assert.AreEqual(10, ClanWarRules.PhaseSecondsLeft(s, 2_790_000 - Slow));
            Assert.AreEqual(ClanWarPhase.Boss, ClanWarRules.PhaseAt(s, (long)SlaughterAt - Slow - 1));
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.PhaseAt(s, (long)SlaughterAt - Slow), "đổi đúng lúc server đổi, không trễ 10 phút");
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.ActionPhaseAt(s, (long)SlaughterAt - Slow));
            Assert.AreEqual(1_800, ClanWarRules.PhaseSecondsLeft(s, (long)SlaughterAt - Slow));

            // Tàn Sát, server 3 000 000, máy 2 400 000 (trước cả mốc Tàn Sát), bảo vệ tới 3 015 000 của server.
            s = At(ClanWarPhase.Slaughter, 3_000_000 - Slow, 3_000_000);
            s.ProtectedUntilMs = 3_015_000;
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.PhaseAt(s, 3_000_000 - Slow));
            Assert.AreEqual(1_600, ClanWarRules.PhaseSecondsLeft(s, 3_000_000 - Slow));
            Assert.AreEqual(15, ClanWarRules.ProtectionSecondsLeft(s, 3_000_000 - Slow));
            Assert.AreEqual(0, ClanWarRules.ProtectionSecondsLeft(s, 3_015_000 - Slow));
            Assert.AreEqual(ClanWarPhase.Over, ClanWarRules.PhaseAt(s, (long)EndAt - Slow));
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.ActionPhaseAt(s, (long)EndAt - Slow));

            // Chưa mở, Đã hết cũng có giờ server đúng; chưa có giờ nhận thì không tính lệch.
            Assert.AreEqual(Slow, ClanWarRules.ClockOffset(At(ClanWarPhase.Closed, 5_000_000 - Slow, 5_000_000)));
            Assert.AreEqual(Slow, ClanWarRules.ClockOffset(At(ClanWarPhase.Over, 5_000_000 - Slow, 5_000_000)));
            Assert.AreEqual(0, ClanWarRules.ClockOffset(At(ClanWarPhase.Boss, 0, 1_200_000)));
        }

        [Test]
        public void Clocks_count_from_the_phase_and_round_up()
        {
            // Gói không có giờ server (ServerNowMs 0): lệch giờ ước từ giai đoạn.
            // Giờ máy khớp server (nhận lúc 1 200 000, trong giai đoạn): không dời.
            ClanWarStatus s = At(ClanWarPhase.Boss, 1_200_000);
            Assert.AreEqual(0, ClanWarRules.ClockOffset(s));
            Assert.AreEqual(1_600, ClanWarRules.PhaseSecondsLeft(s, 1_200_000));
            Assert.AreEqual(1_600, ClanWarRules.PhaseSecondsLeft(s, 1_200_001), "1 599,999 giây làm tròn lên");
            Assert.AreEqual(1_600, ClanWarRules.PhaseSecondsLeft(s, 3_000_000), "qua lúc Tàn Sát: đếm tới lúc kết thúc, không chờ gói sau");

            // Máy chậm 10 phút (nhận lúc 600 000, trước lúc boss ra): dời tới lúc giai đoạn bắt đầu, đếm đủ 30 phút.
            s = At(ClanWarPhase.Boss, 600_000);
            Assert.AreEqual(400_000, ClanWarRules.ClockOffset(s));
            Assert.AreEqual(1_800, ClanWarRules.PhaseSecondsLeft(s, 600_000));
            Assert.AreEqual(1_790, ClanWarRules.PhaseSecondsLeft(s, 610_000));

            // Máy nhanh (nhận sau lúc giai đoạn hết): ngay trước lúc hết, không báo 00:00 khi server còn đang ở giai đoạn này.
            s = At(ClanWarPhase.Boss, 5_000_000);
            Assert.AreEqual(1, ClanWarRules.PhaseSecondsLeft(s, 5_000_000));
            Assert.AreEqual(1_800, ClanWarRules.PhaseSecondsLeft(s, 5_000_001), "sang Tàn Sát theo mốc giờ của gói");

            // Đã hết, chưa mở: không đồng hồ, không dời; chưa có giờ nhận: dùng thẳng giờ máy.
            Assert.AreEqual(0, ClanWarRules.PhaseSecondsLeft(At(ClanWarPhase.Over, 5_000_000), 5_000_000));
            Assert.AreEqual(0, ClanWarRules.ClockOffset(At(ClanWarPhase.Closed, 5_000_000)));
            Assert.AreEqual(5, ClanWarRules.PhaseSecondsLeft(new ClanWarStatus { Phase = ClanWarPhase.Open, PhaseEndMs = 10_000 }, 5_000));
        }

        [Test]
        public void Phase_follows_the_marks_between_packets()
        {
            // Gói báo Săn Boss lúc 1 200 000 (giờ máy khớp server): qua lúc Tàn Sát, lúc kết thúc thì đổi không chờ gói 5 giây sau.
            ClanWarStatus s = At(ClanWarPhase.Boss, 1_200_000);
            Assert.AreEqual(ClanWarPhase.Boss, ClanWarRules.PhaseAt(s, 2_799_999));
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.PhaseAt(s, 2_800_000));
            Assert.AreEqual(ClanWarPhase.Over, ClanWarRules.PhaseAt(s, 4_600_000));
            Assert.AreEqual(ClanWarPhase.Over, ClanWarRules.PhaseAt(s, 9_000_000));

            // Máy chậm 10 phút: theo giờ server ước, không theo giờ máy.
            s = At(ClanWarPhase.Boss, 600_000);
            Assert.AreEqual(ClanWarPhase.Boss, ClanWarRules.PhaseAt(s, 2_399_999));
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.PhaseAt(s, 2_400_000));

            // Không lùi về trước giai đoạn gói báo; Chưa mở, Đã hết giữ như gói.
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.PhaseAt(At(ClanWarPhase.Slaughter, 3_000_000), 0));
            Assert.AreEqual(ClanWarPhase.Closed, ClanWarRules.PhaseAt(At(ClanWarPhase.Closed, 3_000_000), 3_000_000));
            Assert.AreEqual(ClanWarPhase.Over, ClanWarRules.PhaseAt(At(ClanWarPhase.Over, 3_000_000), 0));
            Assert.AreEqual(ClanWarPhase.Open, ClanWarRules.PhaseAt(new ClanWarStatus { Phase = ClanWarPhase.Open, PhaseEndMs = 10_000 }, 50_000),
                "gói không có mốc giờ: giữ giai đoạn gói báo");

            // Bảo hộ hết khi buổi hết dù gói chưa báo Đã hết.
            s = At(ClanWarPhase.Slaughter, 3_000_000);
            s.ProtectedUntilMs = 4_700_000;
            Assert.AreEqual(1_700, ClanWarRules.ProtectionSecondsLeft(s, 3_000_000));
            Assert.AreEqual(0, ClanWarRules.ProtectionSecondsLeft(s, 4_600_000));
        }

        [Test]
        public void Challenge_stays_open_until_the_server_says_over()
        {
            // Gói không có giờ server, máy nhanh 2 phút: gói Tàn Sát nhận lúc giờ máy 4 120 000 (server 4 000 000). Giờ máy tới 4 600 000
            // thì đồng hồ báo hết, nhưng nút Khiêu chiến vẫn theo gói (server còn nhận trận tới 4 600 000 của server).
            ClanWarStatus s = At(ClanWarPhase.Slaughter, 4_120_000);
            Assert.AreEqual(ClanWarPhase.Over, ClanWarRules.PhaseAt(s, 4_600_000));
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.ActionPhaseAt(s, 4_600_000));
            Assert.AreEqual(ClanWarPhase.Over, ClanWarRules.ActionPhaseAt(At(ClanWarPhase.Over, 4_700_000), 4_700_000));

            // Sang Tàn Sát thì vẫn theo mốc giờ, không chờ gói.
            Assert.AreEqual(ClanWarPhase.Slaughter, ClanWarRules.ActionPhaseAt(At(ClanWarPhase.Boss, 1_200_000), 2_800_000));
        }

        [Test]
        public void Challenge_gate_blocks_double_taps()
        {
            var gate = new ClanWarChallengeGate();
            Assert.IsTrue(gate.TryStart(1_000));
            Assert.IsFalse(gate.TryStart(1_100), "bấm đúp");
            Assert.IsTrue(gate.Waiting(1_000 + ClanWarSpec.ChallengeWaitMs - 1));
            Assert.IsTrue(gate.TryStart(1_000 + ClanWarSpec.ChallengeWaitMs), "chờ lâu không có kết quả: bấm lại được");
            gate.Settle();
            Assert.IsFalse(gate.Waiting(0));
            Assert.IsTrue(gate.TryStart(5_000), "có kết quả (DuelStart, Notice): bấm lại được ngay");
        }

        [Test]
        public void Protection_counts_only_in_slaughter()
        {
            ClanWarStatus s = At(ClanWarPhase.Slaughter, 3_000_000);
            s.ProtectedUntilMs = 3_015_000;
            Assert.AreEqual(15, ClanWarRules.ProtectionSecondsLeft(s, 3_000_000));
            Assert.AreEqual(0, ClanWarRules.ProtectionSecondsLeft(s, 3_015_000));
            s.Phase = ClanWarPhase.Over;
            Assert.AreEqual(0, ClanWarRules.ProtectionSecondsLeft(s, 3_000_000));
        }

        [Test]
        public void Counting_board_and_mine()
        {
            Assert.AreEqual(ClanWarBoardKind.Boss, ClanWarRules.Counting(ClanWarPhase.Open));
            Assert.AreEqual(ClanWarBoardKind.Boss, ClanWarRules.Counting(ClanWarPhase.Boss));
            Assert.AreEqual(ClanWarBoardKind.Pk, ClanWarRules.Counting(ClanWarPhase.Slaughter));
            Assert.AreEqual(ClanWarBoardKind.Pk, ClanWarRules.Counting(ClanWarPhase.Over));
            var row = new ClanWarRow { Rank = 1, ClanId = 5 };
            Assert.IsTrue(ClanWarRules.IsMine(row, 5));
            Assert.IsFalse(ClanWarRules.IsMine(row, 6));
            Assert.IsFalse(ClanWarRules.IsMine(new ClanWarRow(), 0), "chưa vào sứ quân");
            Assert.IsFalse(ClanWarRules.StreakPays(4));
            Assert.IsTrue(ClanWarRules.StreakPays(5));
        }

        [Test]
        public void Frame_text()
        {
            Assert.AreEqual("Tranh Bá Sứ Quân", ClanWarText.Title);
            Assert.AreEqual("Chuẩn bị", ClanWarText.PhaseName(ClanWarPhase.Open));
            Assert.AreEqual("Săn Boss", ClanWarText.PhaseName(ClanWarPhase.Boss));
            Assert.AreEqual("Tàn Sát", ClanWarText.PhaseName(ClanWarPhase.Slaughter));
            Assert.AreEqual("Đã kết thúc", ClanWarText.PhaseName(ClanWarPhase.Over));
            Assert.AreEqual("Chưa mở", ClanWarText.PhaseName(ClanWarPhase.Closed));
            Assert.AreEqual("00:00", ClanWarText.Countdown(-3));
            Assert.AreEqual("29:59", ClanWarText.Countdown(1799));
            Assert.AreEqual("1:00:05", ClanWarText.Countdown(3605));

            ClanWarStatus s = At(ClanWarPhase.Boss);
            s.ClanDamage = 12_345_678;
            s.MyDamage = 1_500;
            s.ClanPoints = 120;
            s.MyPoints = 34;
            s.ClanBossRank = 2;
            s.Streak = 6;
            const long InBoss = 1_200_000, InSlaughter = 3_000_000;
            Assert.AreEqual("Sứ quân (hạng 2)", ClanWarText.ClanLabel(s, InBoss));
            Assert.AreEqual("12.345.678", ClanWarText.ClanValue(s, InBoss));
            Assert.AreEqual("1.500", ClanWarText.MineValue(s, InBoss));
            Assert.AreEqual("", ClanWarText.StreakLine(s, InBoss), "Liên Trảm chỉ ở Tàn Sát");
            Assert.AreEqual("Sứ quân", ClanWarText.ClanLabel(s, InSlaughter), "gói còn báo Săn Boss nhưng đã qua lúc Tàn Sát: đếm PK");
            s.Phase = ClanWarPhase.Slaughter;
            Assert.AreEqual("Sứ quân", ClanWarText.ClanLabel(s, InSlaughter), "chưa có hạng PK");
            Assert.AreEqual("120", ClanWarText.ClanValue(s, InSlaughter));
            Assert.AreEqual("34", ClanWarText.MineValue(s, InSlaughter));
            Assert.AreEqual("Liên Trảm 6", ClanWarText.StreakLine(s, InSlaughter));
            Assert.AreEqual("Tranh Bá", ClanWarText.ZoneBox(null), "chưa có ClanWarState");
            Assert.AreEqual("Tranh Bá", ClanWarText.ZoneBox(s), "gói báo không ở khu nào (255)");
            s.Zone = 0;
            Assert.AreEqual("Tranh Bá · Khu 0", ClanWarText.ZoneBox(s), "số khu của gói, từ 0 như hộp khu thường và lời của server");
            s.Zone = 9;
            Assert.AreEqual("Tranh Bá · Khu 9", ClanWarText.ZoneBox(s));
            Assert.AreEqual("Bảo vệ 12 giây", ClanWarText.ProtectionLine(12));
            Assert.AreEqual("", ClanWarText.ProtectionLine(0));
            s.Phase = ClanWarPhase.Over;
            Assert.AreEqual("", ClanWarText.Clock(s, 50_000));

            Assert.AreEqual("Sát Thương Boss", ClanWarText.Board(ClanWarBoardKind.Boss));
            Assert.AreEqual("Chiến PK", ClanWarText.Board(ClanWarBoardKind.Pk));
            Assert.AreEqual("Sát thương", ClanWarText.Column(ClanWarBoardKind.Boss));
            Assert.AreEqual("Điểm", ClanWarText.Column(ClanWarBoardKind.Pk));
            Assert.AreEqual("Bạn chưa ở sứ quân nào", ClanWarText.NotRanked(new ClanWarBoard()));
            Assert.AreEqual("Sứ quân của bạn chưa có hạng", ClanWarText.NotRanked(new ClanWarBoard { MyClanId = 3 }));
        }
    }
}
