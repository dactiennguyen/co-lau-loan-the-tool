using System;

namespace Games.Core.Net
{
    /// <summary>
    /// Phần Phúc lợi của chế độ Online (bước 6 của docs/remake/client-server-plan.md): hiện có mã quà tặng (GiftCode 123,
    /// GiftCodeResult 123). Kết quả tới khi không ai nghe (màn bản đồ đang ẩn) thì giữ lại cho <see cref="TakeGiftResult"/>.
    /// Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteWelfare
    {
        readonly Func<int, byte[], bool> _send;
        (bool ok, string text)? _unclaimed;

        public RemoteWelfare(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteWelfare(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.GiftCodeResult, f =>
            {
                (bool ok, string text) v = GiftMessages.GiftCodeResult(f.Payload);
                if (GiftCodeResult != null) GiftCodeResult(v.ok, v.text);
                else _unclaimed = v;
            });
        }

        /// <summary>Kết quả nhập mã: được hay không, lời của server.</summary>
        public event Action<bool, string> GiftCodeResult;

        /// <summary>Gửi mã đã chuẩn hoá (<see cref="World.GiftCodeBox.Normalize"/>).</summary>
        public bool SendGiftCode(string code) => _send(Opcodes.C2S.GiftCode, GiftMessages.GiftCode(code));

        /// <summary>Lấy và xoá kết quả tới lúc chưa ai nghe; null nếu không có.</summary>
        public (bool ok, string text)? TakeGiftResult()
        {
            (bool ok, string text)? v = _unclaimed;
            _unclaimed = null;
            return v;
        }

        /// <summary>Đăng xuất, mất kết nối: quên kết quả của phiên cũ.</summary>
        public void Reset()
        {
            _unclaimed = null;
            Generation++;
        }

        /// <summary>Tăng mỗi lần <see cref="Reset"/>: màn chơi biết phiên đã đổi để bỏ trạng thái chờ cũ.</summary>
        public int Generation { get; private set; }
    }
}
