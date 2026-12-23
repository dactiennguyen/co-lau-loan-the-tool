using System.Collections.Generic;
using Games.Core.Arena;
using Games.Core.Character;
using Games.Core.Net;
using Games.Core.Ranking;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Đấu Trường xếp hạng (giao thức 8: C2S 240–241, S2C 240–241, dòng trận xếp hạng của WatchMatch, BXH tab 7–10):
    /// cùng giá trị mẫu với vectors.rs.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] ArenaCovered =
        {
            "c2s ArenaStatus", "c2s ArenaLeaveQueue", "c2s ArenaSignup", "s2c ArenaStatus", "s2c ArenaStatus(closed)", "s2c ArenaMatchFound", "s2c WatchMatch(ranked)",
            "c2s RankingTab(arena)", "s2c RankingTabs(arena)", "s2c RankingList(arena)",
            "c2s Titles", "c2s TitleWear", "c2s TitleWear(off)", "s2c Titles", "s2c Titles(empty)",
        };

        /// <summary>Sổ danh hiệu (giao thức 14: C2S 243–244, S2C 243): cùng giá trị mẫu với vectors.rs.</summary>
        [Test]
        public void Title_book_packets()
        {
            Same(V("c2s Titles", Opcodes.C2S.Titles).Bytes, new byte[0], "Titles");
            Same(V("c2s TitleWear", Opcodes.C2S.TitleWear).Bytes, CharacterMessages.TitleWear(726), "TitleWear");
            Same(V("c2s TitleWear(off)", Opcodes.C2S.TitleWear).Bytes, CharacterMessages.TitleWear(0), "TitleWear tháo");

            byte[] bytes = V("s2c Titles", Opcodes.S2C.Titles).Bytes;
            TitleBook book = CharacterMessages.Titles(bytes, 42);
            Assert.AreEqual((1_700_000_000_000L, 726, 2, 42L), (book.ServerNowMs, book.Worn, book.Rows.Count, book.ReceivedMs));
            Assert.AreEqual((723, 1_700_600_000_000L), (book.Rows[0].Title, book.Rows[0].UntilMs));
            Assert.AreEqual((726, 1_800_000_000_000L), (book.Rows[1].Title, book.Rows[1].UntilMs));
            Same(bytes, CharacterMessages.Titles(book), "Titles mã hoá lại");

            byte[] emptyBytes = V("s2c Titles(empty)", Opcodes.S2C.Titles).Bytes;
            TitleBook empty = CharacterMessages.Titles(emptyBytes);
            Assert.AreEqual((1_700_000_000_000L, 0, 0), (empty.ServerNowMs, empty.Worn, empty.Rows.Count));
            Same(emptyBytes, CharacterMessages.Titles(empty), "Titles rỗng mã hoá lại");
        }

        [Test]
        public void Arena_ranked_packets()
        {
            Same(V("c2s ArenaStatus", Opcodes.C2S.ArenaStatus).Bytes, ArenaRankedMessages.Empty(), "ArenaStatus");
            Same(V("c2s ArenaLeaveQueue", Opcodes.C2S.ArenaLeaveQueue).Bytes, ArenaRankedMessages.Empty(), "ArenaLeaveQueue");
            Same(V("c2s ArenaSignup", Opcodes.C2S.ArenaSignup).Bytes, ArenaRankedMessages.Empty(), "ArenaSignup");

            byte[] open = V("s2c ArenaStatus", Opcodes.S2C.ArenaStatus).Bytes;
            ArenaStatus s = ArenaRankedMessages.Status(open, 42);
            Assert.AreEqual((true, 14u, ArenaBracket.Lv101, 995u, 12u), (s.InQueue, s.QueuedSecs, s.Bracket, s.Points, s.Rank));
            Assert.AreEqual((1, 3, 8, 15), (s.Today, s.DailyNeeded, s.Week, s.WeeklyNeeded));
            Assert.AreEqual((1796475600000L, 1796478300000L, true, 42L), (s.OpenMs, s.CloseMs, s.OpenNow, s.ReceivedMs));
            Same(open, ArenaRankedMessages.Status(s), "ArenaStatus mã hoá lại");

            byte[] closedBytes = V("s2c ArenaStatus(closed)", Opcodes.S2C.ArenaStatus).Bytes;
            ArenaStatus closed = ArenaRankedMessages.Status(closedBytes);
            Assert.AreEqual((false, 0u, ArenaBracket.None, 0u, 0u, 0, 3, 0, 15), (closed.InQueue, closed.QueuedSecs, closed.Bracket, closed.Points, closed.Rank,
                closed.Today, closed.DailyNeeded, closed.Week, closed.WeeklyNeeded));
            Assert.AreEqual((1796648400000L, 1796651100000L, false), (closed.OpenMs, closed.CloseMs, closed.OpenNow));
            Same(closedBytes, ArenaRankedMessages.Status(closed), "ArenaStatus đóng mã hoá lại");

            byte[] foundBytes = V("s2c ArenaMatchFound", Opcodes.S2C.ArenaMatchFound).Bytes;
            ArenaMatchFound found = ArenaRankedMessages.MatchFound(foundBytes);
            Assert.AreEqual((ArenaBracket.Lv101, 1001ul, CharName, 12, 1274u, 995u), (found.Bracket, found.Foe.Id, found.Foe.Name, found.Foe.Level, found.FoePoints, found.MyPoints));
            Same(foundBytes, ArenaRankedMessages.MatchFound(found), "ArenaMatchFound mã hoá lại");

            byte[] ranked = V("s2c WatchMatch(ranked)", Opcodes.S2C.WatchMatch).Bytes;
            (ArenaMatch m, ulong removed) = WatchMessages.Match(ranked);
            Assert.AreEqual((7ul, true, ArenaBracket.Lv151, false, 0ul), (m.Id, m.Ranked, m.Bracket, m.NoSkills, removed));
            Same(ranked, WatchMessages.Match(m), "WatchMatch xếp hạng mã hoá lại");

            Same(V("c2s RankingTab(arena)", Opcodes.C2S.RankingTab).Bytes, RankingMessages.Tab(9), "RankingTab 9");
            List<RankingTab> tabs = RankingMessages.Tabs(V("s2c RankingTabs(arena)", Opcodes.S2C.RankingTabs).Bytes);
            Assert.AreEqual(new[] { (7, "Đấu 30+", "Điểm"), (8, "Đấu 51+", "Điểm"), (9, "Đấu 101+", "Điểm"), (10, "Đấu 151+", "Điểm") },
                tabs.ConvertAll(t => (t.Id, t.Name, t.Column)).ToArray());
            Assert.IsTrue(tabs.TrueForAll(t => RemoteRanking.IsArenaTab(t.Id)));
            Assert.AreEqual(9, RankingMessages.List(V("s2c RankingList(arena)", Opcodes.S2C.RankingList).Bytes).Tab);
        }
    }
}
