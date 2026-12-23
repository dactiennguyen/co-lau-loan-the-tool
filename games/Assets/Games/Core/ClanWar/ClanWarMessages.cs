using Games.Core.Net;

namespace Games.Core.ClanWar
{
    /// <summary>
    /// Gói Tranh Bá Sứ Quân, giao thức 18 (docs/remake/clan-war-plan.md mục 14, game-server/docs/rules/clan.md#gói-tranh-bá): C2S ClanWar 310,
    /// S2C ClanWarState 310, ClanWarBoard 311. Bố cục như <c>game-server/crates/server/src/packets/clan_war.rs</c>.
    /// </summary>
    public static class ClanWarMessages
    {
        /// <summary>Việc của C2S ClanWar.</summary>
        public const int AskStateAction = 0, AskBoardAction = 1;

        /// <summary>ClanWar (C2S 310) việc 0: hỏi trạng thái (trả ClanWarState).</summary>
        public static byte[] AskState() => new PacketWriter().U8(AskStateAction).ToArray();

        /// <summary>ClanWar (C2S 310) việc 1: hỏi hai bảng xếp hạng (trả ClanWarBoard).</summary>
        public static byte[] AskBoard() => new PacketWriter().U8(AskBoardAction).ToArray();

        /// <summary>
        /// ClanWarState (S2C 310, 93 byte): <c>u8 giai đoạn, u64 giai đoạn hết, u64 mở cửa, u64 boss ra, u64 Tàn Sát, u64 kết thúc, u8 ở chiến
        /// trường, u8 khu, u32 điểm PK, u16 chuỗi, u64 sát thương boss, u32 thắng, u32 thua, u64 bảo vệ tới, u32 mã sứ quân, u32 điểm PK sứ
        /// quân, u64 sát thương sứ quân, u16 hạng boss, u16 hạng PK</c>. <paramref name="receivedMs"/>: giờ máy lúc nhận. Giờ server lúc gửi tới
        /// trong ClanWarClock ngay trước gói này (<see cref="Clock(byte[])"/>, <see cref="RemoteClanWar"/> ghép vào
        /// <see cref="ClanWarStatus.ServerNowMs"/>); ở đây để 0.
        /// </summary>
        public static ClanWarStatus State(byte[] payload, long receivedMs)
        {
            var r = new PacketReader(payload);
            var s = new ClanWarStatus
            {
                Phase = (ClanWarPhase)r.U8(), PhaseEndMs = r.U64(), OpenAtMs = r.U64(), BossAtMs = r.U64(), SlaughterAtMs = r.U64(), EndAtMs = r.U64(),
                Inside = r.U8() != 0, Zone = r.U8(), MyPoints = r.U32(), Streak = r.U16(), MyDamage = r.U64(), Wins = r.U32(), Losses = r.U32(),
                ProtectedUntilMs = r.U64(), ClanId = r.U32(), ClanPoints = r.U32(), ClanDamage = r.U64(), ClanBossRank = r.U16(), ClanPkRank = r.U16(),
                ReceivedMs = receivedMs,
            };
            r.End();
            return s;
        }

        /// <summary>Viết ClanWarState (mock, test).</summary>
        public static byte[] State(ClanWarStatus s) => new PacketWriter()
            .U8((int)s.Phase).U64(s.PhaseEndMs).U64(s.OpenAtMs).U64(s.BossAtMs).U64(s.SlaughterAtMs).U64(s.EndAtMs)
            .U8(s.Inside ? 1 : 0).U8(s.Zone).U32(s.MyPoints).U16(s.Streak).U64(s.MyDamage).U32(s.Wins).U32(s.Losses)
            .U64(s.ProtectedUntilMs).U32((uint)s.ClanId).U32(s.ClanPoints).U64(s.ClanDamage).U16(s.ClanBossRank).U16(s.ClanPkRank)
            .ToArray();

        /// <summary>ClanWarClock (S2C 312): <c>u64 giờ server lúc gửi</c> (ms Unix).</summary>
        public static ulong Clock(byte[] payload)
        {
            var r = new PacketReader(payload);
            ulong now = r.U64();
            r.End();
            return now;
        }

        /// <summary>Viết ClanWarClock (mock, test).</summary>
        public static byte[] Clock(ulong serverNowMs) => new PacketWriter().U64(serverNowMs).ToArray();

        /// <summary>
        /// ClanWarBoard (S2C 311): <c>u8 đang diễn ra, u64 lúc chốt</c>, rồi bảng Sát Thương Boss và bảng Chiến PK, mỗi bảng <c>u16 n, n × {u16
        /// hạng, u32 mã sứ quân, str tên, u8 cờ, u64 số}, u16 hạng sứ quân mình, u64 số sứ quân mình</c>. Mã sứ quân của mình không có trong
        /// gói (<see cref="ClanWarBoard.MyClanId"/> để 0).
        /// </summary>
        public static (ClanWarBoard Boss, ClanWarBoard Pk) Board(byte[] payload)
        {
            var r = new PacketReader(payload);
            bool live = r.U8() != 0;
            ulong settled = r.U64();
            ClanWarBoard boss = Table(r, ClanWarBoardKind.Boss, live, settled), pk = Table(r, ClanWarBoardKind.Pk, live, settled);
            r.End();
            return (boss, pk);
        }

        static ClanWarBoard Table(PacketReader r, ClanWarBoardKind kind, bool live, ulong settled)
        {
            var b = new ClanWarBoard { Kind = kind, Live = live, SettledAtMs = settled };
            int n = r.U16();
            for (int i = 0; i < n; i++)
                b.Rows.Add(new ClanWarRow { Rank = r.U16(), ClanId = r.U32(), Name = r.Str(), Flag = r.U8(), Value = r.U64() });
            b.MyRank = r.U16();
            b.MyValue = r.U64();
            return b;
        }

        /// <summary>Viết ClanWarBoard (mock, test); <paramref name="boss"/> cho cờ đang diễn ra và lúc chốt.</summary>
        public static byte[] Board(ClanWarBoard boss, ClanWarBoard pk)
        {
            PacketWriter w = new PacketWriter().U8(boss.Live ? 1 : 0).U64(boss.SettledAtMs);
            foreach (ClanWarBoard b in new[] { boss, pk })
            {
                w.U16(b.Rows.Count);
                foreach (ClanWarRow row in b.Rows) w.U16(row.Rank).U32((uint)row.ClanId).Str(row.Name).U8(row.Flag).U64(row.Value);
                w.U16(b.MyRank).U64(b.MyValue);
            }
            return w.ToArray();
        }
    }
}
