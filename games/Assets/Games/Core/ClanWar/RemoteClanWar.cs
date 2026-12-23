using System;
using Games.Core.Net;

namespace Games.Core.ClanWar
{
    /// <summary>
    /// Tranh Bá Sứ Quân của chế độ Online (giao thức 18; docs/remake/clan-war-plan.md mục 14). Server gửi ClanWarState lúc vào game khi
    /// Tranh Bá bật, khi vào hay rời chiến trường, sau mỗi trận Tàn Sát và mỗi 5 giây cho người ở chiến trường; ClanWarBoard trả lời
    /// <see cref="AskBoard"/>. Ngay trước mỗi ClanWarState là ClanWarClock (giờ server lúc gửi): ghép vào trạng thái kế tiếp. Server
    /// chưa có ClanWarClock thì <see cref="ClanWarStatus.ServerNowMs"/> là 0 và đồng hồ tự ước (<see cref="ClanWarRules.ClockOffset"/>).
    /// Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteClanWar
    {
        readonly Func<int, byte[], bool> _send;
        /// <summary>Giờ server của ClanWarClock vừa nhận, chờ ClanWarState đi ngay sau; 0: chưa có.</summary>
        ulong _clock;

        /// <summary>Giờ máy (ms Unix) lúc nhận gói, để tính lệch giờ với server (<see cref="ClanWarRules.ClockOffset"/>).</summary>
        public Func<long> Now = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public RemoteClanWar(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteClanWar(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.ClanWarClock, f => _clock = ClanWarMessages.Clock(f.Payload));
            r.On(Opcodes.S2C.ClanWarState, f =>
            {
                // Lấy giờ trước khi đọc gói: gói trạng thái hỏng cũng không để giờ cũ dính sang gói sau.
                ulong clock = _clock;
                _clock = 0;
                ClanWarStatus s = ClanWarMessages.State(f.Payload, Now());
                s.ServerNowMs = clock;
                Status = s;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.ClanWarBoard, f =>
            {
                (BossBoard, PkBoard) = ClanWarMessages.Board(f.Payload);
                BoardChanged?.Invoke();
            });
        }

        /// <summary>ClanWarState gần nhất; null khi chưa nhận (server cũ, Tranh Bá tắt, phiên mới).</summary>
        public ClanWarStatus? Status { get; private set; }

        /// <summary>ClanWarBoard gần nhất; null khi chưa hỏi.</summary>
        public ClanWarBoard? BossBoard { get; private set; }
        public ClanWarBoard? PkBoard { get; private set; }

        public event Action? Changed;
        public event Action? BoardChanged;

        /// <summary>
        /// Hỏi trạng thái. Hàm này không tự chặn: server cũ (giao thức 17) đóng kết nối khi gặp gói lạ, nên người gọi chỉ hỏi khi đang ở
        /// chiến trường (chỉ server 18 đưa người vào M32; WorldScreen.ClanWarMapShown).
        /// </summary>
        public bool AskState() => _send(Opcodes.C2S.ClanWar, ClanWarMessages.AskState());

        /// <summary>Hỏi hai bảng xếp hạng (một gói cho cả hai tab).</summary>
        public bool AskBoard() => _send(Opcodes.C2S.ClanWar, ClanWarMessages.AskBoard());

        /// <summary>Phiên mới: quên trạng thái và bảng tới khi server gửi lại.</summary>
        public void Reset()
        {
            Status = null;
            _clock = 0;
            BossBoard = PkBoard = null;
            Changed?.Invoke();
            BoardChanged?.Invoke();
        }
    }
}
