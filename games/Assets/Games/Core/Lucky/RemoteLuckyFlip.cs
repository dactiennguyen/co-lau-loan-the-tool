using System;
using Games.Core.Net;

namespace Games.Core.Lucky
{
    /// <summary>
    /// Lật hình may mắn của chế độ Online (bước 6 của docs/remake/client-server-plan.md; game-server/docs/rules/lucky.md):
    /// gửi LuckyFlip (C2S 200), nhận LuckyResult (S2C 200). Kết quả tới khi không ai nghe (màn bản đồ đang ẩn) thì giữ lại cho
    /// <see cref="TakeResult"/>. Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteLuckyFlip
    {
        readonly Func<int, byte[], bool> _send;
        LuckyResult? _unclaimed;

        public RemoteLuckyFlip(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteLuckyFlip(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.LuckyResult, f =>
            {
                LuckyResult v = LuckyMessages.Result(f.Payload);
                if (Result != null) Result(v);
                else _unclaimed = v;
            });
        }

        /// <summary>Server trả lời một lần bấm (được hay không).</summary>
        public event Action<LuckyResult>? Result;

        /// <summary>Gửi một lần bấm: <paramref name="mode"/> <see cref="LuckyMessages.Single"/> hay <see cref="LuckyMessages.Batch"/>,
        /// ô 0–8. False khi không gửi được (mất kết nối).</summary>
        public bool Send(int mode, int cell) => _send(Opcodes.C2S.LuckyFlip, LuckyMessages.Flip(mode, cell));

        /// <summary>Lấy và xoá kết quả tới lúc chưa ai nghe; null nếu không có.</summary>
        public LuckyResult? TakeResult()
        {
            LuckyResult? v = _unclaimed;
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
