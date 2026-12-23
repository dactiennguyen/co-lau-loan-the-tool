using System;
using System.Collections.Generic;
using Games.Core.Battle.Net;
using Games.Core.Net;
using Games.Core.Players;

namespace Games.Core.Arena
{
    /// <summary>
    /// Một trận trong cửa sổ "Trận đang diễn ra" (như một trận của <c>s2c/1269</c> loại <c>0x67</c>, <c>com.mh.u.sqe</c>): hai bên (người
    /// mời trước), số giây đã đánh lúc nhận, số người xem, cờ "Không dùng kỹ năng".
    /// </summary>
    public sealed class ArenaMatch
    {
        public ulong Id;
        public ulong AId, BId;
        public string AName = "", BName = "";
        public int ALevel, BLevel;
        /// <summary>Số giây đã đánh lúc server gửi; client tự đếm tiếp (<see cref="ArenaMatchList.Seconds"/>).</summary>
        public uint Seconds;
        public int Viewers;
        public bool NoSkills;
        /// <summary>Trận xếp hạng (giao thức 8; <c>com.mh.u.sqe.n</c>).</summary>
        public bool Ranked;
        /// <summary>Bậc của trận xếp hạng (1–4), 0 với khiêu chiến (<c>sqe.o</c>).</summary>
        public ArenaBracket Bracket;
    }

    /// <summary>Xem trận bắt đầu (WatchStart): hai người (A người mời = bên 0, B người được mời), cờ, giờ, và phần BattleStart nhìn từ
    /// phía người mời với kiểu trận 9 (<see cref="Games.Core.Battle.Rules.BattleFlowSpec.WatchKind"/>).</summary>
    public sealed class WatchStartInfo
    {
        public ulong Id;
        public PlayerInfo A = new PlayerInfo(), B = new PlayerInfo();
        public bool NoSkills;
        public uint Seconds;
        /// <summary>Giây còn lại của lượt đang đánh lúc vào xem.</summary>
        public int TurnLeft;
        public BattleStartInfo Battle = new BattleStartInfo();
    }

    /// <summary>
    /// Gói Xem trận ở Đấu Trường (game-server/docs/rules/arena.md#xem-trận; game gốc: <c>s2c/1269</c>, <c>c2s/1269</c>, <c>c2s/49</c>).
    /// Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class WatchMessages
    {
        /// <summary>Lệnh của WatchList (C2S 222): làm mới, đóng cửa sổ (như <c>c2s/1269 08</c> / <c>09</c>).</summary>
        public const int Refresh = 0, Close = 1;

        /// <summary>WatchMatch (S2C 224) loại 0 thêm hay đổi một trận, loại 1 bỏ.</summary>
        public const int Upsert = 0, Remove = 1;

        /// <summary>WatchList (C2S 222): <c>u8 lệnh</c>.</summary>
        public static byte[] List(int command) => new PacketWriter().U8(command).ToArray();

        /// <summary>WatchStart (C2S 223): <c>u64 mã trận</c>.</summary>
        public static byte[] Watch(ulong id) => new PacketWriter().U64(id).ToArray();

        /// <summary>WatchLeave (C2S 224): rỗng.</summary>
        public static byte[] Leave() => new byte[0];

        /// <summary>WatchList (S2C 223): <c>u8 mở cửa sổ, u16 n</c>, n × trận. Trận: <c>u64 mã, u64 mã người mời, str tên, u16 cấp,
        /// u64 mã người được mời, str tên, u16 cấp, u32 giây đã đánh, u16 số người xem, u8 không dùng kỹ năng, u8 xếp hạng, u8 bậc</c>.</summary>
        public static (bool open, List<ArenaMatch> rows) Listed(byte[] payload)
        {
            var r = new PacketReader(payload);
            bool open = r.U8() == 1;
            int n = r.U16();
            var rows = new List<ArenaMatch>(n);
            for (int i = 0; i < n; i++) rows.Add(ReadMatch(r));
            r.End();
            return (open, rows);
        }

        public static byte[] Listed(bool open, IReadOnlyList<ArenaMatch> rows)
        {
            var w = new PacketWriter().U8(open ? 1 : 0).U16(rows.Count);
            foreach (ArenaMatch m in rows) WriteMatch(w, m);
            return w.ToArray();
        }

        /// <summary>WatchMatch (S2C 224): <c>u8 loại</c>; 0 + một trận, 1 + <c>u64 mã trận</c>. Trả trận (thêm hay đổi), hoặc null và mã
        /// trận bị bỏ.</summary>
        public static (ArenaMatch? match, ulong removed) Match(byte[] payload)
        {
            var r = new PacketReader(payload);
            int kind = r.U8();
            ArenaMatch? match = null;
            ulong removed = 0;
            if (kind == Upsert) match = ReadMatch(r);
            else if (kind == Remove) removed = r.U64();
            else throw new FormatException("WatchMatch " + kind);
            r.End();
            return (match, removed);
        }

        public static byte[] Match(ArenaMatch m) => WriteMatch(new PacketWriter().U8(Upsert), m).ToArray();

        public static byte[] Removed(ulong id) => new PacketWriter().U8(Remove).U64(id).ToArray();

        /// <summary>WatchStart (S2C 225): <c>u64 mã trận</c>, người mời rồi người được mời như hai người của Players, <c>u8 không dùng kỹ
        /// năng, u32 giây đã đánh, u8 giây còn lại của lượt</c>, rồi đúng bố cục BattleStart nhìn từ phía người mời (kiểu trận 9).</summary>
        public static WatchStartInfo Start(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = new WatchStartInfo { Id = r.U64(), A = PlayerMessages.ReadPlayer(r), B = PlayerMessages.ReadPlayer(r) };
            v.NoSkills = r.U8() == 1;
            v.Seconds = r.U32();
            v.TurnLeft = r.U8();
            v.Battle = BattleMessages.Start(r);
            r.End();
            return v;
        }

        static ArenaMatch ReadMatch(PacketReader r) => new ArenaMatch
        {
            Id = r.U64(), AId = r.U64(), AName = r.Str(), ALevel = r.U16(), BId = r.U64(), BName = r.Str(), BLevel = r.U16(), Seconds = r.U32(),
            Viewers = r.U16(), NoSkills = r.U8() == 1, Ranked = r.U8() == 1, Bracket = (ArenaBracket)r.U8(),
        };

        static PacketWriter WriteMatch(PacketWriter w, ArenaMatch m) =>
            w.U64(m.Id).U64(m.AId).Str(m.AName ?? "").U16(m.ALevel).U64(m.BId).Str(m.BName ?? "").U16(m.BLevel).U32(m.Seconds).U16(m.Viewers)
                .U8(m.NoSkills ? 1 : 0).U8(m.Ranked ? 1 : 0).U8((int)m.Bracket);
    }
}
