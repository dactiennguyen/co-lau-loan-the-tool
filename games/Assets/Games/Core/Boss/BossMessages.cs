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

    /// <summary>Một bậc (khung cấp nhân vật) của bảng: ngưỡng, số người đã gây sát thương, tối đa 64 dòng.</summary>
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

    /// <summary>
    /// Gói boss thế giới 70–72 (game-server/README.md, docs/rules/boss.md). Vector byte: game-server/tests/vectors/protocol.txt.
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
            r.End();
            return b;
        }

        public static byte[] Board(BossBoard b)
        {
            PacketWriter w = new PacketWriter().U32(b.Spawn).U8((int)b.State).U32(b.Session).U64(b.Started).U64(b.NextOpen)
                .U32(b.Hp).U32(b.MaxHp).U64(b.KillerId).Str(b.KillerName).U8(b.KillerTier).U64(b.KillerDamage).U8(b.Tiers.Count);
            foreach (BossTier t in b.Tiers)
            {
                w.U8(t.Tier).U16(t.MinLevel).U16(t.MaxLevel).U64(t.Threshold).U32(t.Count).U8(t.Rows.Count);
                foreach (BossBoardRow r in t.Rows) w.U32(r.Rank).U64(r.Id).Str(r.Name).U16(r.Level).U64(r.Damage);
            }
            return w.U8(b.MyTier).U32(b.MyRank).U64(b.MyDamage).U8(b.MyReached ? 1 : 0).ToArray();
        }
    }
}
