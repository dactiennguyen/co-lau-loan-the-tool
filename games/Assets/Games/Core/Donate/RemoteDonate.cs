using System;
using Games.Core.Net;

namespace Games.Core.Donate
{
    /// <summary>Nền tảng của nút Nạp Kim, đúng bit của gói DonateButton (S2C 261).</summary>
    [Flags]
    public enum DonatePlatforms : byte
    {
        None = 0,
        Android = 1,
        Ios = 2,
        /// <summary>Bản máy tính: Windows, macOS, Linux.</summary>
        Pc = 4,
    }

    /// <summary>
    /// Nút và cửa sổ Nạp Kim (game-server/docs/rules/donate.md#nút-nạp-kim-trong-game): giữ các nền tảng server đang cho hiện nút và thông
    /// tin chuyển khoản. Server gửi DonateButton lúc vào game khi khác 0 và mỗi lần quản trị lưu cấu hình Donate; chưa nhận (server cũ,
    /// đang tắt) là ẩn. Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteDonate
    {
        readonly Func<int, byte[], bool> _send;

        public RemoteDonate(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteDonate(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.DonateButton, f => Set(Read(f.Payload)));
            r.On(Opcodes.S2C.DonateInfo, f => InfoArrived?.Invoke(DonateInfo.Read(f.Payload)));
        }

        /// <summary>Đọc DonateButton: <c>u8 nền tảng</c>; byte thêm phía sau (server mới hơn) bỏ qua.</summary>
        public static DonatePlatforms Read(byte[] payload) => (DonatePlatforms)new PacketReader(payload).U8();

        public DonatePlatforms Shown { get; private set; }

        /// <summary>Vừa nhận DonateButton (kể cả khi <see cref="Shown"/> giữ nguyên: ngân hàng hay mức tiền có thể đã đổi) hay vừa <see cref="Reset"/>.</summary>
        public event Action? Changed;

        /// <summary>Trả lời của <see cref="Ask"/>; null khi donate đang đóng.</summary>
        public event Action<DonateInfo?>? InfoArrived;

        /// <summary>
        /// Hỏi thông tin chuyển khoản. Chưa nhận DonateButton khác 0 thì không gửi: server cũ ngắt kết nối khi gặp gói lạ. Trả false khi
        /// không gửi được.
        /// </summary>
        public bool Ask() => Shown != DonatePlatforms.None && _send(Opcodes.C2S.DonateInfo, Array.Empty<byte>());

        /// <summary>Phiên mới: ẩn tới khi server gửi lại.</summary>
        public void Reset()
        {
            if (Shown != DonatePlatforms.None) Set(DonatePlatforms.None);
        }

        void Set(DonatePlatforms shown)
        {
            Shown = shown;
            Changed?.Invoke();
        }
    }
}
