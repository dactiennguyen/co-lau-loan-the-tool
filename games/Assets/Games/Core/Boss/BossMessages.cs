using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Boss
{
    /// <summary>Máu chung của boss thế giới (BossHp 70).</summary>
    public sealed class BossHp
    {
        public uint Spawn, Session, Hp, MaxHp;
        public int Fighting, Players;

        /// <summary>% máu như <c>sqrk.b()</c> của game gốc: HP × 100 / HP tối đa, làm tròn xuống.</summary>
        public int Percent => MaxHp == 0 ? 0 : (int)((ulong)Hp * 100 / MaxHp);
    }

    /// <summary>Một dòng xếp hạng của một bậc.</summary>
    public sealed class BossBoardRow
    {
        public uint Rank;
        public ulong Id;
        public string Name = "";
        public int Level;
        public ulong Damage;
    }

    /// <summary>Một bậc (khung cấp nhân vật) của bảng: ngưỡng, số người đã gây sát thương, tối đa 255 dòng.</summary>
    public sealed class BossTier
    {
        public int Tier, MinLevel, MaxLevel;
        public ulong Threshold;
        public uint Count;
        public List<BossBoardRow> Rows = new List<BossBoardRow>();

        /// <summary>Bậc cuối không có cấp trên (server gửi 0).</summary>
        public bool Open => MaxLevel == 0;
    }

    /// <summary>Trạng thái của bảng (BossBoard): như <c>sqto.a</c> của <c>s2c/1275</c> game gốc.</summary>
    public enum BossState
    {
        Open = 0,
        Killed = 1,
        Escaped = 2,
        NoSession = 3,
    }

    /// <summary>Bảng công trạng (BossBoard 71).</summary>
    public sealed class BossBoard
    {
        public uint Spawn, Session, Hp, MaxHp;
        public BossState State;
        public ulong Started, NextOpen;
        public ulong KillerId;
        public string KillerName = "";
        public int KillerTier;
        public ulong KillerDamage;
        public List<BossTier> Tiers = new List<BossTier>();
        /// <summary>0: chưa đánh phiên này.</summary>
        public int MyTier;
        /// <summary>0: chưa gây sát thương.</summary>
        public uint MyRank;
        public ulong MyDamage;
        public bool MyReached;

        public bool HasKiller => KillerId != 0;
        public int Percent => MaxHp == 0 ? 0 : (int)((ulong)Hp * 100 / MaxHp);
    }

    /// <summary>Người dẫn đầu một bậc của một phiên trong Lịch sử (hạng 1 của bậc có sát thương).</summary>
    public sealed class BossHistoryLeader
    {
        public int Tier, MinLevel, MaxLevel;
        public ulong CharacterId;
        public string Name = "";
        public int Level;
        public ulong Damage;

        /// <summary>Bậc cuối không có cấp trên (server gửi 0).</summary>
        public bool Open => MaxLevel == 0;
    }

    /// <summary>Một phiên đã kết thúc trong Lịch sử Bạch Hổ (BossHistory 73).</summary>
    public sealed class BossHistoryEntry
    {
        /// <summary>Mã phiên trong lịch sử, hỏi bảng đầy đủ bằng BossSession 74.</summary>
        public ulong Id;
        /// <summary>Giờ mở và giờ kết thúc, ms Unix.</summary>
        public ulong Started, Ended;
        /// <summary><see cref="BossState.Killed"/> hay <see cref="BossState.Escaped"/> (cùng số trên gói: 1, 2).</summary>
        public BossState Outcome;
        /// <summary>"" khi không ai kết liễu (tẩu thoát).</summary>
        public string KillerName = "";
        /// <summary>0 khi không ai kết liễu.</summary>
        public int KillerTier;
        public uint Participants;
        /// <summary>Hạng 1 của mỗi bậc có sát thương, bậc tăng dần.</summary>
        public List<BossHistoryLeader> Leaders = new List<BossHistoryLeader>();

        public bool HasKiller => KillerName.Length > 0;
    }

    /// <summary>Một trang Lịch sử Bạch Hổ (BossHistory 73), mới nhất trước.</summary>
    public sealed class BossHistoryPage
    {
        public uint Spawn;
        /// <summary>Trang đang xem, từ 1.</summary>
        public int Page;
        /// <summary>0 khi chưa có phiên nào kết thúc.</summary>
        public int Pages;
        public uint Total;
        public List<BossHistoryEntry> Sessions = new List<BossHistoryEntry>();
    }

    /// <summary>Bảng đầy đủ của một phiên đã kết thúc (BossSession 74): cùng bố cục BossBoard.</summary>
    public sealed class BossPastSession
    {
        public ulong Id, Ended;
        public BossBoard Board = null!;
    }

    /// <summary>
    /// Gói boss thế giới 70–74 (game-server/README.md, docs/rules/boss.md). Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class BossMessages
    {
        /// <summary>BossBoard 70: <c>u32 mã spawn</c>; 0 là boss thế giới đầu tiên (nút Bạch Hổ khi chưa biết spawn).</summary>
        public static byte[] AskBoard(uint spawn) => new PacketWriter().U32(spawn).ToArray();

        /// <summary>BossHp 70: <c>u32 spawn, u32 phiên, u32 HP, u32 HP tối đa, u16 đang đánh, u16 đã tham gia</c>.</summary>
        public static BossHp Hp(byte[] payload)
        {
            var r = new PacketReader(payload);
            var h = new BossHp { Spawn = r.U32(), Session = r.U32(), Hp = r.U32(), MaxHp = r.U32(), Fighting = r.U16(), Players = r.U16() };
            r.End();
            return h;
        }

        public static byte[] Hp(BossHp h) =>
            new PacketWriter().U32(h.Spawn).U32(h.Session).U32(h.Hp).U32(h.MaxHp).U16(h.Fighting).U16(h.Players).ToArray();

        /// <summary>BossBoard 71 (bố cục ở game-server/README.md).</summary>
        public static BossBoard Board(byte[] payload)
        {
            var r = new PacketReader(payload);
            BossBoard b = Board(r);
            r.End();
            return b;
        }

        static BossBoard Board(PacketReader r)
        {
            var b = new BossBoard
            {
                Spawn = r.U32(), State = (BossState)r.U8(), Session = r.U32(), Started = r.U64(), NextOpen = r.U64(),
                Hp = r.U32(), MaxHp = r.U32(), KillerId = r.U64(), KillerName = r.Str(), KillerTier = r.U8(), KillerDamage = r.U64(),
            };
            for (int i = r.U8(); i > 0; i--)
            {
                var t = new BossTier { Tier = r.U8(), MinLevel = r.U16(), MaxLevel = r.U16(), Threshold = r.U64(), Count = r.U32() };
                for (int k = r.U8(); k > 0; k--)
                    t.Rows.Add(new BossBoardRow { Rank = r.U32(), Id = r.U64(), Name = r.Str(), Level = r.U16(), Damage = r.U64() });
                b.Tiers.Add(t);
            }
            b.MyTier = r.U8();
            b.MyRank = r.U32();
            b.MyDamage = r.U64();
            b.MyReached = r.U8() != 0;
            return b;
        }

        public static byte[] Board(BossBoard b) => Board(new PacketWriter(), b).ToArray();

        static PacketWriter Board(PacketWriter w, BossBoard b)
        {
            w.U32(b.Spawn).U8((int)b.State).U32(b.Session).U64(b.Started).U64(b.NextOpen)
                .U32(b.Hp).U32(b.MaxHp).U64(b.KillerId).Str(b.KillerName).U8(b.KillerTier).U64(b.KillerDamage).U8(b.Tiers.Count);
            foreach (BossTier t in b.Tiers)
            {
                w.U8(t.Tier).U16(t.MinLevel).U16(t.MaxLevel).U64(t.Threshold).U32(t.Count).U8(t.Rows.Count);
                foreach (BossBoardRow r in t.Rows) w.U32(r.Rank).U64(r.Id).Str(r.Name).U16(r.Level).U64(r.Damage);
            }
            return w.U8(b.MyTier).U32(b.MyRank).U64(b.MyDamage).U8(b.MyReached ? 1 : 0);
        }

        /// <summary>BossHistory 73: <c>u32 spawn (0 = boss thế giới đầu tiên), u16 trang (từ 1)</c>. Hỏi được cả khi đang trong trận.</summary>
        public static byte[] AskHistory(uint spawn, int page) => new PacketWriter().U32(spawn).U16(page).ToArray();

        /// <summary>BossSession 74: <c>u64 mã phiên trong lịch sử</c>. Mã không có: server trả Notice thay vì BossSession.</summary>
        public static byte[] AskSession(ulong id) => new PacketWriter().U64(id).ToArray();

        /// <summary>
        /// BossHistory 73: <c>u32 spawn, u16 trang, u16 số trang (0 = chưa có phiên), u32 tổng số phiên, u8 n, n × { u64 mã, u64 mở ms,
        /// u64 kết thúc ms, u8 kết quả (1 tiêu diệt, 2 tẩu thoát), str người kết liễu, u8 bậc người kết liễu, u32 số người, u8 m,
        /// m × { u8 bậc, u16 cấp từ, u16 cấp tới (0 = không giới hạn), u64 mã nhân vật, str tên, u16 cấp, u64 sát thương } }</c>.
        /// </summary>
        public static BossHistoryPage History(byte[] payload)
        {
            var r = new PacketReader(payload);
            var p = new BossHistoryPage { Spawn = r.U32(), Page = r.U16(), Pages = r.U16(), Total = r.U32() };
            for (int i = r.U8(); i > 0; i--)
            {
                var e = new BossHistoryEntry
                {
                    Id = r.U64(), Started = r.U64(), Ended = r.U64(), Outcome = (BossState)r.U8(), KillerName = r.Str(), KillerTier = r.U8(),
                    Participants = r.U32(),
                };
                for (int k = r.U8(); k > 0; k--)
                    e.Leaders.Add(new BossHistoryLeader
                    {
                        Tier = r.U8(), MinLevel = r.U16(), MaxLevel = r.U16(), CharacterId = r.U64(), Name = r.Str(), Level = r.U16(), Damage = r.U64(),
                    });
                p.Sessions.Add(e);
            }
            r.End();
            return p;
        }

        public static byte[] History(BossHistoryPage p)
        {
            PacketWriter w = new PacketWriter().U32(p.Spawn).U16(p.Page).U16(p.Pages).U32(p.Total).U8(p.Sessions.Count);
            foreach (BossHistoryEntry e in p.Sessions)
            {
                w.U64(e.Id).U64(e.Started).U64(e.Ended).U8((int)e.Outcome).Str(e.KillerName).U8(e.KillerTier).U32(e.Participants).U8(e.Leaders.Count);
                foreach (BossHistoryLeader l in e.Leaders)
                    w.U8(l.Tier).U16(l.MinLevel).U16(l.MaxLevel).U64(l.CharacterId).Str(l.Name).U16(l.Level).U64(l.Damage);
            }
            return w.ToArray();
        }

        /// <summary>BossSession 74: <c>u64 mã, u64 kết thúc ms</c> rồi đúng thân BossBoard 71 (trạng thái 1 hay 2, mở tiếp = 0).</summary>
        public static BossPastSession Session(byte[] payload)
        {
            var r = new PacketReader(payload);
            var s = new BossPastSession { Id = r.U64(), Ended = r.U64() };
            s.Board = Board(r);
            r.End();
            return s;
        }

        public static byte[] Session(BossPastSession s) => Board(new PacketWriter().U64(s.Id).U64(s.Ended), s.Board).ToArray();
    }
}
