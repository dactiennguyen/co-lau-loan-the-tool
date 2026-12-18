using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Snow
{
    /// <summary>
    /// Sự kiện Noel của chế độ Online (game-server/docs/rules/snow.md): giữ SnowInfo mới nhất. Server gửi lúc vào game khi có sự kiện, mỗi
    /// khi đổi, và trả lời mọi lệnh bằng một gói SnowInfo (bị từ chối thì Notice đi trước). Cửa sổ chỉ mở khi server bảo
    /// (<see cref="Opened"/>, sau khi chọn dòng của NPC). Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteSnow
    {
        readonly Func<int, byte[], bool> _send;

        public RemoteSnow(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteSnow(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.SnowInfo, f =>
            {
                Set(SnowMessages.Info(f.Payload));
                if (Info.Tab != SnowTab.None) Opened?.Invoke(Info.Tab);
            });
            r.On(Opcodes.S2C.SnowLimits, f =>
            {
                Limits = SnowMessages.Limits(f.Payload);
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.SnowRanking, f =>
            {
                Ranking = SnowMessages.Ranking(f.Payload);
                Changed?.Invoke();
            });
        }

        public SnowInfo Info { get; private set; } = SnowInfo.Off;

        /// <summary>Bảng xếp hạng Người Tuyết lần hỏi gần nhất; null khi chưa có.</summary>
        public SnowRanking? Ranking { get; private set; }

        /// <summary>Giới hạn chế cả đợt của các loại hộp có giới hạn; trống khi không có (hay server cũ).</summary>
        public IReadOnlyList<SnowLimit> Limits { get; private set; } = NoLimits;

        static readonly SnowLimit[] NoLimits = new SnowLimit[0];

        /// <summary>Đã gửi lệnh, server chưa trả lời.</summary>
        public bool Waiting { get; private set; }

        /// <summary>Có SnowInfo mới hay vừa <see cref="Reset"/>.</summary>
        public event Action? Changed;

        /// <summary>Server bảo mở cửa sổ ở thẻ này (chạy sau <see cref="Changed"/>).</summary>
        public event Action<SnowTab>? Opened;

        public bool Craft(uint item, int quantity) => Send(SnowMessages.Craft(item, quantity));
        public bool Free() => Send(SnowMessages.Free());
        public bool Buy(int quantity) => Send(SnowMessages.Buy(quantity));
        public bool Build(int quantity) => Send(SnowMessages.Build(quantity));

        /// <param name="id"><see cref="SnowMessages.All"/>: mọi mốc nhận được của bảng.</param>
        public bool Claim(SnowTrack track, uint id) => Send(SnowMessages.Claim(track, id));

        /// <summary>Hỏi bảng xếp hạng (SnowRanking tới sau, báo bằng <see cref="Changed"/>); không giữ hộp chờ như các lệnh khác.</summary>
        public bool AskRanking() => Info.State != SnowState.Off && _send(Opcodes.C2S.Snow, SnowMessages.AskRanking());

        /// <summary>Phiên mới, mất kết nối: không có sự kiện tới khi server gửi lại.</summary>
        public void Reset()
        {
            Ranking = null;
            Limits = NoLimits;
            Set(SnowInfo.Off);
        }

        void Set(SnowInfo info)
        {
            Info = info;
            Waiting = false;
            Changed?.Invoke();
        }

        // Chỉ gửi khi đang có sự kiện: server cũ ngắt kết nối khi gặp gói lạ.
        bool Send(byte[] payload)
        {
            if (Info.State == SnowState.Off || !_send(Opcodes.C2S.Snow, payload)) return false;
            Waiting = true;
            return true;
        }
    }
}
