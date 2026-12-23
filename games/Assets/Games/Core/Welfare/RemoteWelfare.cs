using System;
using System.Collections.Generic;
using Games.Core.GiftCode;
using Games.Core.Net;

namespace Games.Core.Welfare
{
    /// <summary>
    /// Phần Phúc lợi của chế độ Online (bước 6 của docs/remake/client-server-plan.md; game-server/docs/rules/welfare.md):
    /// <list type="bullet">
    /// <item>mã quà tặng (GiftCode 123, GiftCodeResult 123), và GiftCodeOpen (124): Hương Lão bảo mở tab Giftcode;</item>
    /// <item>bảng Phúc lợi: gửi WelfareOpen (120), WelfareCheckIn (121), WelfareClaim (122); giữ WelfareInfo (120) và mặt nạ chấm đỏ
    /// WelfareDots (122) mới nhất; WelfareResult (121) tới khi không ai nghe (màn bản đồ đang ẩn) thì giữ lại cho
    /// <see cref="TakeResults"/>.</item>
    /// </list>
    /// Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteWelfare
    {
        readonly Func<int, byte[], bool> _send;
        (bool ok, string text)? _unclaimed;
        readonly List<WelfareResult> _results = new List<WelfareResult>();
        DateTime _openSince = DateTime.MinValue;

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
            r.On(Opcodes.S2C.GiftCodeOpen, f =>
            {
                GiftMessages.GiftCodeOpen(f.Payload);
                GiftCodeOpened?.Invoke();
            });
            r.On(Opcodes.S2C.WelfareInfo, f =>
            {
                Info = WelfareMessages.Info(f.Payload);
                _openSince = DateTime.MinValue;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.WelfareResult, f =>
            {
                WelfareResult v = WelfareMessages.Result(f.Payload);
                if (Result != null) Result(v);
                else _results.Add(v);
            });
            r.On(Opcodes.S2C.WelfareDots, f =>
            {
                Dots = WelfareMessages.Dots(f.Payload);
                Changed?.Invoke();
            });
        }

        /// <summary>Kết quả nhập mã: được hay không, lời của server.</summary>
        public event Action<bool, string>? GiftCodeResult;

        /// <summary>Server bảo mở cửa sổ Phúc lợi ở tab Giftcode (GiftCodeOpen, sau dòng "Mã quà tặng" của Hương Lão).</summary>
        public event Action? GiftCodeOpened;

        /// <summary>WelfareInfo hay WelfareDots vừa tới (<see cref="Info"/>, <see cref="Dots"/> đã đổi).</summary>
        public event Action? Changed;

        /// <summary>Kết quả một lần điểm danh hay nhận.</summary>
        public event Action<WelfareResult>? Result;

        /// <summary>Bảng Phúc lợi mới nhất của server; null khi phiên này chưa nhận.</summary>
        public WelfareInfo? Info { get; private set; }

        /// <summary>Mặt nạ chấm đỏ mới nhất. Server chỉ gửi lúc vào game khi khác 0, rồi mỗi khi đổi; chưa nhận là 0.</summary>
        public int Dots { get; private set; }

        /// <summary>Thôi chờ WelfareInfo của một lần mở sau bao lâu (trả lời bị mất thì lần mở sau gửi lại).</summary>
        public static readonly TimeSpan OpenLimit = TimeSpan.FromSeconds(15);

        /// <summary>Đã gửi WelfareOpen, chưa có WelfareInfo.</summary>
        public bool Opening => DateTime.UtcNow - _openSince < OpenLimit;

        /// <summary>Gửi mã đã chuẩn hoá (<see cref="World.GiftCodeBox.Normalize"/>).</summary>
        public bool SendGiftCode(string code) => _send(Opcodes.C2S.GiftCode, GiftMessages.GiftCode(code));

        /// <summary>Xin bảng Phúc lợi (WelfareOpen). Đang chờ lần trước thì không gửi lại; trả false chỉ khi không gửi được.</summary>
        public bool Open()
        {
            if (Opening) return true;
            if (!_send(Opcodes.C2S.WelfareOpen, WelfareMessages.Empty())) return false;
            _openSince = DateTime.UtcNow;
            return true;
        }

        /// <summary>Điểm danh hôm nay (WelfareCheckIn).</summary>
        public bool CheckIn() => _send(Opcodes.C2S.WelfareCheckIn, WelfareMessages.Empty());

        /// <summary>Nhận mốc <paramref name="id"/> của phần <paramref name="part"/> (<see cref="WelfareMessages.All"/>: mọi mốc nhận được).</summary>
        public bool Claim(int part, uint id) => _send(Opcodes.C2S.WelfareClaim, WelfareMessages.Claim(part, id));

        /// <summary>Lấy và xoá kết quả tới lúc chưa ai nghe; null nếu không có.</summary>
        public (bool ok, string text)? TakeGiftResult()
        {
            (bool ok, string text)? v = _unclaimed;
            _unclaimed = null;
            return v;
        }

        /// <summary>Lấy và xoá các WelfareResult tới lúc chưa ai nghe, theo thứ tự tới.</summary>
        public List<WelfareResult> TakeResults()
        {
            var v = new List<WelfareResult>(_results);
            _results.Clear();
            return v;
        }

        /// <summary>Đăng xuất, mất kết nối: quên kết quả, bảng và chấm đỏ của phiên cũ.</summary>
        public void Reset()
        {
            _unclaimed = null;
            _results.Clear();
            Info = null;
            Dots = 0;
            _openSince = DateTime.MinValue;
            Generation++;
        }

        /// <summary>Tăng mỗi lần <see cref="Reset"/>: màn chơi biết phiên đã đổi để bỏ trạng thái chờ cũ.</summary>
        public int Generation { get; private set; }
    }
}
