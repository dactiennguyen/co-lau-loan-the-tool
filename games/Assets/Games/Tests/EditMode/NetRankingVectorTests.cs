using System.Collections.Generic;
using Games.Core.Net;
using Games.Core.Ranking;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Vector byte của Bảng xếp hạng (C2S 130–131, S2C 130–131): cùng giá trị mẫu với vectors.rs (<c>ranking_vectors</c>), và
    /// <see cref="RemoteRanking"/> với gói như server gửi.
    /// </summary>
    public partial class NetVectorTests
    {
        static readonly string[] RankingCovered =
        {
            "c2s RankingOpen", "c2s RankingTab", "s2c RankingTabs", "s2c RankingTabs(fame)", "s2c RankingList", "s2c RankingList(unranked)",
        };

        [Test]
        public void Ranking_packets()
        {
            Assert.IsEmpty(V("c2s RankingOpen", Opcodes.C2S.RankingOpen).Bytes);
            Same(V("c2s RankingTab", Opcodes.C2S.RankingTab).Bytes, RankingMessages.Tab(3), "RankingTab");

            byte[] tabsBytes = V("s2c RankingTabs", Opcodes.S2C.RankingTabs).Bytes;
            List<RankingTab> tabs = RankingMessages.Tabs(tabsBytes);
            Assert.AreEqual(7, tabs.Count);
            Assert.AreEqual((0, "Cao thủ", "Cấp độ"), (tabs[0].Id, tabs[0].Name, tabs[0].Column));
            Assert.AreEqual((3, "Cường hoá", "Tổng cấp"), (tabs[3].Id, tabs[3].Name, tabs[3].Column));
            Assert.AreEqual((6, "Thủy"), (tabs[6].Id, tabs[6].Name));
            Same(tabsBytes, RankingMessages.Tabs(tabs), "RankingTabs mã hoá lại");

            // Gói server gửi thật từ 09/12: 8 tab, tab cuối là Danh vọng (mã 11, không phải tab Đấu Trường).
            byte[] fameBytes = V("s2c RankingTabs(fame)", Opcodes.S2C.RankingTabs).Bytes;
            List<RankingTab> fame = RankingMessages.Tabs(fameBytes);
            Assert.AreEqual(8, fame.Count);
            Assert.AreEqual((6, "Thủy"), (fame[6].Id, fame[6].Name));
            Assert.AreEqual((11, "Danh vọng", "Danh vọng"), (fame[7].Id, fame[7].Name, fame[7].Column));
            Same(fameBytes, RankingMessages.Tabs(fame), "RankingTabs 8 tab mã hoá lại");

            byte[] listBytes = V("s2c RankingList", Opcodes.S2C.RankingList).Bytes;
            RankingBoard b = RankingMessages.List(listBytes);
            Assert.AreEqual(0, b.Tab);
            Assert.AreEqual(2, b.Rows.Count);
            Assert.AreEqual((1u, 1001ul, CharName, 121u, 1795440780000ul), (b.Rows[0].Rank, b.Rows[0].Id, b.Rows[0].Name, b.Rows[0].Value, b.Rows[0].ReachedAt));
            Assert.AreEqual((2u, 1002ul, "Hà", 121u), (b.Rows[1].Rank, b.Rows[1].Id, b.Rows[1].Name, b.Rows[1].Value));
            Assert.AreEqual((1094u, 4u, 1795000000000ul, true), (b.MyRank, b.MyValue, b.MyReachedAt, b.Ranked), "hạng của mình ngoài top 100");
            Same(listBytes, RankingMessages.List(b), "RankingList mã hoá lại");

            RankingBoard none = RankingMessages.List(V("s2c RankingList(unranked)", Opcodes.S2C.RankingList).Bytes);
            Assert.AreEqual((3, 0, 0u, false), (none.Tab, none.Rows.Count, none.MyRank, none.Ranked), "hạng 0: chưa có tên trong bảng");
        }

        [Test]
        public void Remote_ranking_keeps_the_latest_board_of_each_tab()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] data)>();
            var ranking = new RemoteRanking(router, (op, data) =>
            {
                sent.Add((op, data));
                return true;
            });
            int changed = 0;
            ranking.Changed += () => changed++;

            Assert.IsTrue(ranking.Open());
            Assert.IsTrue(ranking.RequestTab(3));
            Assert.AreEqual(new[] { Opcodes.C2S.RankingOpen, Opcodes.C2S.RankingTab }, sent.ConvertAll(s => s.op).ToArray());
            Same(new byte[] { 3 }, sent[1].data, "RankingTab 3");

            Assert.IsEmpty(ranking.Tabs);
            Assert.IsNull(ranking.Board(0));
            router.Dispatch(new Frame(Opcodes.S2C.RankingTabs, V("s2c RankingTabs", Opcodes.S2C.RankingTabs).Bytes));
            router.Dispatch(new Frame(Opcodes.S2C.RankingList, V("s2c RankingList", Opcodes.S2C.RankingList).Bytes));
            router.Dispatch(new Frame(Opcodes.S2C.RankingList, V("s2c RankingList(unranked)", Opcodes.S2C.RankingList).Bytes));
            Assert.AreEqual(3, changed);
            Assert.AreEqual(7, ranking.Tabs.Count);
            Assert.AreEqual(2, ranking.Board(0)!.Rows.Count);
            Assert.IsFalse(ranking.Board(3)!.Ranked);
            Assert.IsNull(ranking.Board(4));

            // Gói mới của cùng tab thay bảng cũ.
            var newer = new RankingBoard { Tab = 0, MyRank = 5, MyValue = 99 };
            router.Dispatch(new Frame(Opcodes.S2C.RankingList, RankingMessages.List(newer)));
            Assert.AreEqual((0, 5u), (ranking.Board(0)!.Rows.Count, ranking.Board(0)!.MyRank));

            ranking.Reset();
            Assert.IsEmpty(ranking.Tabs);
            Assert.IsNull(ranking.Board(0));
        }
    }
}
