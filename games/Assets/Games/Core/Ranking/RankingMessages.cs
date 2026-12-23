using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Ranking
{
    /// <summary>Một tab của Bảng xếp hạng (RankingTabs): mã, tên, tên cột số ("Cấp độ", "Tổng cấp").</summary>
    public sealed class RankingTab
    {
        public int Id;
        public string Name = "", Column = "";
    }

    /// <summary>Một dòng của bảng: hạng, mã nhân vật, tên, giá trị (cấp, tổng cấp), lúc đạt (ms Unix).</summary>
    public sealed class RankingRow
    {
        public uint Rank;
        public ulong Id;
        public string Name = "";
        public uint Value;
        public ulong ReachedAt;
    }

    /// <summary>
    /// Một tab đã tải (RankingList): top 100 rồi dòng của người hỏi. <see cref="MyRank"/> 0: chưa có tên trong bảng (server dùng
    /// 0 thay cho <c>-1</c> của <c>s2c/1254</c> game gốc).
    /// </summary>
    public sealed class RankingBoard
    {
        public int Tab;
        public List<RankingRow> Rows = new List<RankingRow>();
        public uint MyRank, MyValue;
        public ulong MyReachedAt;

        public bool Ranked => MyRank > 0;
    }

    /// <summary>
    /// Gói Bảng xếp hạng 130–131 (game-server/docs/rules/ranking.md, như <c>c2s/1254</c>, <c>s2c/1254</c> của game gốc). Vector
    /// byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class RankingMessages
    {
        /// <summary>RankingTab 131: <c>u8 tab</c>. RankingOpen 130 không có dữ liệu.</summary>
        public static byte[] Tab(int tab) => new PacketWriter().U8(tab).ToArray();

        /// <summary>RankingTabs 130: <c>u8 n, n × {u8 tab, str tên, str cột}</c>.</summary>
        public static List<RankingTab> Tabs(byte[] payload)
        {
            var r = new PacketReader(payload);
            var tabs = new List<RankingTab>();
            for (int i = r.U8(); i > 0; i--) tabs.Add(new RankingTab { Id = r.U8(), Name = r.Str(), Column = r.Str() });
            r.End();
            return tabs;
        }

        public static byte[] Tabs(IReadOnlyList<RankingTab> tabs)
        {
            PacketWriter w = new PacketWriter().U8(tabs.Count);
            foreach (RankingTab t in tabs) w.U8(t.Id).Str(t.Name).Str(t.Column);
            return w.ToArray();
        }

        /// <summary>
        /// RankingList 131: <c>u8 tab, u8 n, n × {u32 hạng, u64 mã, str tên, u32 giá trị, u64 đạt lúc}</c>, rồi
        /// <c>u32 hạng, u32 giá trị, u64 đạt lúc</c> của người hỏi.
        /// </summary>
        public static RankingBoard List(byte[] payload)
        {
            var r = new PacketReader(payload);
            var b = new RankingBoard { Tab = r.U8() };
            for (int i = r.U8(); i > 0; i--)
                b.Rows.Add(new RankingRow { Rank = r.U32(), Id = r.U64(), Name = r.Str(), Value = r.U32(), ReachedAt = r.U64() });
            b.MyRank = r.U32();
            b.MyValue = r.U32();
            b.MyReachedAt = r.U64();
            r.End();
            return b;
        }

        public static byte[] List(RankingBoard b)
        {
            PacketWriter w = new PacketWriter().U8(b.Tab).U8(b.Rows.Count);
            foreach (RankingRow row in b.Rows) w.U32(row.Rank).U64(row.Id).Str(row.Name).U32(row.Value).U64(row.ReachedAt);
            return w.U32(b.MyRank).U32(b.MyValue).U64(b.MyReachedAt).ToArray();
        }
    }
}
