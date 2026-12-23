using Games.Core.ClanWar;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Tranh Bá Sứ Quân (C2S 310, S2C 310, 311; docs/remake/clan-war-plan.md mục 14): đọc đúng từng trường, viết lại
    /// đúng byte của server.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] ClanWarCovered =
        {
            "c2s ClanWar(state)", "c2s ClanWar(board)", "s2c ClanWarClock", "s2c ClanWarState", "s2c ClanWarState(closed)", "s2c ClanWarBoard", "s2c ClanWarBoard(empty)",
        };

        [Test]
        public void Clan_war_packets()
        {
            Same(V("c2s ClanWar(state)", Opcodes.C2S.ClanWar).Bytes, ClanWarMessages.AskState(), "hỏi trạng thái");
            Same(V("c2s ClanWar(board)", Opcodes.C2S.ClanWar).Bytes, ClanWarMessages.AskBoard(), "hỏi bảng");

            byte[] state = V("s2c ClanWarState", Opcodes.S2C.ClanWarState).Bytes;
            ClanWarStatus s = ClanWarMessages.State(state, 5);
            Assert.AreEqual(ClanWarPhase.Slaughter, s.Phase);
            Assert.AreEqual((1797170400000ul, 1797166500000ul, 1797166800000ul, 1797168600000ul, 1797170400000ul),
                (s.PhaseEndMs, s.OpenAtMs, s.BossAtMs, s.SlaughterAtMs, s.EndAtMs));
            Assert.AreEqual((true, 3), (s.Inside, s.Zone));
            Assert.AreEqual((62u, 5, 1234567ul, 6u, 1u, 1797169000000ul), (s.MyPoints, s.Streak, s.MyDamage, s.Wins, s.Losses, s.ProtectedUntilMs));
            Assert.AreEqual((7ul, 140u, 9876543ul, 2, 1), (s.ClanId, s.ClanPoints, s.ClanDamage, s.ClanBossRank, s.ClanPkRank));
            Assert.AreEqual(93, state.Length);
            byte[] clock = V("s2c ClanWarClock", Opcodes.S2C.ClanWarClock).Bytes;
            s.ServerNowMs = ClanWarMessages.Clock(clock);
            Assert.AreEqual(1797168900000ul, s.ServerNowMs, "giờ server lúc gửi (ClanWarClock): 5 phút sau lúc Tàn Sát bắt đầu");
            Same(clock, ClanWarMessages.Clock(s.ServerNowMs), "viết lại giờ server");
            Assert.AreEqual((ClanWarPhase.Slaughter, 25 * 60L), (ClanWarRules.PhaseAt(s, 5), ClanWarRules.PhaseSecondsLeft(s, 5)),
                "đồng hồ theo giờ server của gói, không theo giờ máy lúc nhận (5)");
            Same(state, ClanWarMessages.State(s), "viết lại trạng thái");

            byte[] closedBytes = V("s2c ClanWarState(closed)", Opcodes.S2C.ClanWarState).Bytes;
            ClanWarStatus closed = ClanWarMessages.State(closedBytes, 5);
            Assert.AreEqual((ClanWarPhase.Closed, false, ClanWarSpec.NoZone, 0ul), (closed.Phase, closed.Inside, closed.Zone, closed.ClanId));
            Assert.AreEqual((93, 0ul), (closedBytes.Length, closed.ServerNowMs));
            Same(closedBytes, ClanWarMessages.State(closed), "viết lại trạng thái chưa mở");

            byte[] board = V("s2c ClanWarBoard", Opcodes.S2C.ClanWarBoard).Bytes;
            (ClanWarBoard boss, ClanWarBoard pk) = ClanWarMessages.Board(board);
            Assert.AreEqual((true, 0ul), (boss.Live, boss.SettledAtMs));
            Assert.AreEqual(2, boss.Rows.Count);
            Assert.AreEqual((1, 4ul, "Long Hổ", 2, 9999999ul), (boss.Rows[0].Rank, boss.Rows[0].ClanId, boss.Rows[0].Name, boss.Rows[0].Flag, boss.Rows[0].Value));
            Assert.AreEqual((2, 7ul, "Thanh Phong", 9876543ul), (boss.Rows[1].Rank, boss.Rows[1].ClanId, boss.Rows[1].Name, boss.Rows[1].Value));
            Assert.AreEqual((2, 9876543ul), (boss.MyRank, boss.MyValue));
            Assert.AreEqual(2, pk.Rows.Count);
            Assert.AreEqual((1, 7ul, "Thanh Phong", 140ul), (pk.Rows[0].Rank, pk.Rows[0].ClanId, pk.Rows[0].Name, pk.Rows[0].Value));
            Assert.AreEqual((1, 140ul), (pk.MyRank, pk.MyValue));
            Same(board, ClanWarMessages.Board(boss, pk), "viết lại bảng");
            Assert.IsTrue(ClanWarRules.IsMine(ClanWarRules.Own(pk, s.ClanId, "x").Rows[0], pk.MyClanId), "dòng sứ quân 7 là của mình");

            byte[] emptyBytes = V("s2c ClanWarBoard(empty)", Opcodes.S2C.ClanWarBoard).Bytes;
            (ClanWarBoard none, ClanWarBoard nonePk) = ClanWarMessages.Board(emptyBytes);
            Assert.AreEqual((false, 0, 0, 0), (none.Live, none.Rows.Count, nonePk.Rows.Count, none.MyRank));
            Same(emptyBytes, ClanWarMessages.Board(none, nonePk), "viết lại bảng trống");
        }
    }
}
