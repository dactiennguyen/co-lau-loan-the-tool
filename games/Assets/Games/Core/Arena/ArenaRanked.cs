using System;
using Games.Core.Net;
using Games.Core.Players;

namespace Games.Core.Arena
{
    /// <summary>
    /// Trạng thái Đấu Trường xếp hạng (ArenaStatus, như <c>s2c/1269 0x07</c> / <c>0x69</c>, dữ liệu <c>com.mh.u.sqa</c> của tab "Đấu";
    /// game-server/docs/rules/arena.md#đấu-trường-xếp-hạng). Giờ là ms Unix của phiên đang mở, ngoài phiên là phiên kế.
    /// </summary>
    public sealed class ArenaStatus
    {
        /// <summary>Đang trong hàng chờ (<c>sqa.a</c>).</summary>
        public bool InQueue;
        /// <summary>Số giây đã chờ lúc server gửi (<c>sqa.b</c>); client tự đếm tiếp từ <see cref="ReceivedMs"/>.</summary>
        public uint QueuedSecs;
        /// <summary>Bậc 1–4 (30-50, 51-100, 101-150, 151+); 0 = dưới cấp 30 (<c>sqa.c</c>).</summary>
        public ArenaBracket Bracket;
        public uint Points;
        /// <summary>Hạng tuần; 0 chưa có (<c>sqa.e</c>).</summary>
        public uint Rank;
        /// <summary>Trận hôm nay và số trận cần cho thưởng ngày.</summary>
        public int Today, DailyNeeded;
        /// <summary>Trận tuần và số trận cần để xếp hạng tuần.</summary>
        public int Week, WeeklyNeeded;
        /// <summary>Giờ mở, giờ đóng (ms Unix; <c>sqa.h</c>, <c>sqa.i</c>).</summary>
        public long OpenMs, CloseMs;
        /// <summary>Server báo đang mở (byte cuối). Tab "Đấu" tính lại theo giờ máy như <c>sqb.a(sqa, J)</c>; giờ máy trái với cờ này lúc
        /// nhận thì chỉnh theo cờ (<see cref="ArenaTab.ClockOffset"/>).</summary>
        public bool OpenNow;
        /// <summary>Giờ máy (ms) lúc nhận gói (<c>sqa.j</c> = <c>System.currentTimeMillis</c> lúc đọc).</summary>
        public long ReceivedMs;
    }

    /// <summary>Ghép được trận xếp hạng (ArenaMatchFound): bậc, đối thủ như một người của Players, điểm hai bên. DuelStart tới ngay sau.</summary>
    public sealed class ArenaMatchFound
    {
        public ArenaBracket Bracket;
        public PlayerInfo Foe = new PlayerInfo();
        public uint FoePoints, MyPoints;
    }

    /// <summary>
    /// Gói Đấu Trường xếp hạng (giao thức 8; game-server/README.md, game-server/docs/rules/arena.md#gói-1). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class ArenaRankedMessages
    {
        /// <summary>ArenaStatus (C2S 240), ArenaLeaveQueue (C2S 241), ArenaSignup (C2S 242): rỗng.</summary>
        public static byte[] Empty() => new byte[0];

        /// <summary>ArenaStatus (S2C 240): <c>u8 trong hàng, u32 giây đã chờ, u8 bậc, u32 điểm, u32 hạng, u16 hôm nay, u16 cần mỗi
        /// ngày, u16 tuần, u16 cần mỗi tuần, u64 giờ mở, u64 giờ đóng, u8 đang mở</c>.</summary>
        public static ArenaStatus Status(byte[] payload, long receivedMs = 0)
        {
            var r = new PacketReader(payload);
            var s = new ArenaStatus
            {
                InQueue = r.U8() == 1, QueuedSecs = r.U32(), Bracket = (ArenaBracket)r.U8(), Points = r.U32(), Rank = r.U32(), Today = r.U16(),
                DailyNeeded = r.U16(), Week = r.U16(), WeeklyNeeded = r.U16(), OpenMs = (long)r.U64(), CloseMs = (long)r.U64(),
                OpenNow = r.U8() == 1, ReceivedMs = receivedMs,
            };
            r.End();
            return s;
        }

        public static byte[] Status(ArenaStatus s) =>
            new PacketWriter().U8(s.InQueue ? 1 : 0).U32(s.QueuedSecs).U8((int)s.Bracket).U32(s.Points).U32(s.Rank).U16(s.Today).U16(s.DailyNeeded)
                .U16(s.Week).U16(s.WeeklyNeeded).U64((ulong)s.OpenMs).U64((ulong)s.CloseMs).U8(s.OpenNow ? 1 : 0).ToArray();

        /// <summary>ArenaMatchFound (S2C 241): <c>u8 bậc</c>, đối thủ như một người của Players, <c>u32 điểm đối thủ, u32 điểm của
        /// mình</c>.</summary>
        public static ArenaMatchFound MatchFound(byte[] payload)
        {
            var r = new PacketReader(payload);
            var m = new ArenaMatchFound { Bracket = (ArenaBracket)r.U8(), Foe = PlayerMessages.ReadPlayer(r) };
            m.FoePoints = r.U32();
            m.MyPoints = r.U32();
            r.End();
            return m;
        }

        public static byte[] MatchFound(ArenaMatchFound m) =>
            PlayerMessages.WritePlayer(new PacketWriter().U8((int)m.Bracket), m.Foe).U32(m.FoePoints).U32(m.MyPoints).ToArray();
    }

    /// <summary>Đấu Trường xếp hạng của chế độ Online: trạng thái của tab "Đấu", ghép được trận, rời hàng chờ.</summary>
    public interface IArenaRanked
    {
        /// <summary>Trạng thái gần nhất (giữ cả khi màn bản đồ ẩn); null khi chưa nhận trong phiên.</summary>
        ArenaStatus? Status { get; }
        /// <summary>ArenaStatus vừa tới.</summary>
        event Action<ArenaStatus>? StatusChanged;
        /// <summary>ArenaMatchFound vừa tới (DuelStart theo ngay sau).</summary>
        event Action<ArenaMatchFound>? MatchFound;

        /// <summary>Xin trạng thái (ArenaStatus, như <c>c2s/1269 07</c> lúc vào M29); false khi không gửi được.</summary>
        bool RequestStatus();
        /// <summary>Rời hàng chờ (ArenaLeaveQueue, như dòng "Rời hàng chờ"; nút Rời hàng của tab "Đấu").</summary>
        bool LeaveQueue();
        /// <summary>Báo danh (ArenaSignup, nút Báo danh của tab "Đấu"); false khi không gửi được.</summary>
        bool Signup();
        /// <summary>
        /// Lấy trận xếp hạng vừa ghép với đối thủ <paramref name="foeId"/>; null khi DuelStart là khiêu chiến tự do. Mỗi DuelStart quên
        /// ArenaMatchFound đang giữ dù đối thủ khác (gói cũ không làm một trận tự do sau đó thành xếp hạng) [Suy luận].
        /// </summary>
        ArenaMatchFound? TakeMatch(ulong foeId);
        /// <summary>Quên ArenaMatchFound đang giữ (rời M29) [Suy luận].</summary>
        void ForgetMatch();
        /// <summary>Có ArenaMatchFound với đối thủ <paramref name="foeId"/> (không lấy đi).</summary>
        bool HasMatch(ulong foeId);
    }

    /// <summary>
    /// Đấu Trường xếp hạng qua server: ArenaStatus, ArenaLeaveQueue, ArenaSignup (C2S 240–242), ArenaStatus, ArenaMatchFound
    /// (S2C 240–241). Giờ nhận gói lấy từ <see cref="Now"/>.
    /// </summary>
    public sealed class RemoteArenaRanked : IArenaRanked
    {
        readonly Func<int, byte[], bool> _send;
        ArenaMatchFound? _match;

        /// <summary>Giờ máy (ms Unix) lúc nhận gói; test đặt giờ giả.</summary>
        public Func<long> Now = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public RemoteArenaRanked(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteArenaRanked(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.ArenaStatus, f =>
            {
                Status = ArenaRankedMessages.Status(f.Payload, Now());
                StatusChanged?.Invoke(Status);
            });
            r.On(Opcodes.S2C.ArenaMatchFound, f =>
            {
                _match = ArenaRankedMessages.MatchFound(f.Payload);
                MatchFound?.Invoke(_match);
            });
        }

        public ArenaStatus? Status { get; private set; }
        public event Action<ArenaStatus>? StatusChanged;
        public event Action<ArenaMatchFound>? MatchFound;

        public bool RequestStatus() => _send(Opcodes.C2S.ArenaStatus, ArenaRankedMessages.Empty());

        public bool LeaveQueue() => _send(Opcodes.C2S.ArenaLeaveQueue, ArenaRankedMessages.Empty());

        public bool Signup() => _send(Opcodes.C2S.ArenaSignup, ArenaRankedMessages.Empty());

        public ArenaMatchFound? TakeMatch(ulong foeId)
        {
            ArenaMatchFound? m = _match;
            _match = null;
            return m != null && m.Foe.Id == foeId ? m : null;
        }

        public void ForgetMatch() => _match = null;

        public bool HasMatch(ulong foeId) => _match != null && _match.Foe.Id == foeId;

        /// <summary>Đăng xuất, mất kết nối: quên trạng thái của nhân vật cũ.</summary>
        public void Reset()
        {
            Status = null;
            _match = null;
        }
    }
}
