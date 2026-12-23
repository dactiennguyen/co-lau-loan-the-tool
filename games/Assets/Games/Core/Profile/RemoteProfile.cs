using System;
using System.Diagnostics;
using Games.Core.Common;
using Games.Core.Net;

namespace Games.Core.Profile
{
    /// <summary>Đổi tên, đổi ngoại hình trả tiền: cửa sổ HUD chỉ nói chuyện với dịch vụ này (Online: <see cref="RemoteProfile"/>; Offline: không có).</summary>
    public interface IProfileService
    {
        /// <summary>Giá của lần hỏi gần nhất; null từ lúc hỏi tới khi server trả lời.</summary>
        ProfileInfo? Info { get; }

        /// <summary>Đã gửi câu hỏi giá, chưa có trả lời. Không hỏi được, hay mất kết nối lúc đang hỏi, thì false: cửa sổ báo mất kết nối thay vì
        /// "Đang tải..." mãi.</summary>
        bool Asking { get; }

        /// <summary>Đã gửi đổi tên / ngoại hình, chưa có kết quả hay lời từ chối.</summary>
        bool Waiting { get; }

        /// <summary>Có ProfileInfo mới.</summary>
        event Action? InfoChanged;

        /// <summary>Server đã đổi xong.</summary>
        event Action<ProfileDone>? Done;

        /// <summary>Hỏi giá (mỗi lần mở cửa sổ); false khi không gửi được.</summary>
        bool Ask();

        bool Rename(string name);

        /// <summary>Gửi khuôn mặt, kiểu tóc, màu da, màu tóc của <paramref name="look"/>.</summary>
        bool Look(Appearance look);

        /// <summary>Thôi chờ kết quả (hết giờ chờ mà server không trả lời): bấm lại được.</summary>
        void Cancel();
    }

    /// <summary>
    /// Đổi tên, Ngoại hình ở chế độ Online. Được thì server trả ProfileDone, bị từ chối (tên trùng, thiếu tiền, tính năng tắt) thì chỉ một
    /// Notice. Như <see cref="Open.RemoteOpen"/>: Notice cũng tới vì việc khác, nên Notice tới lúc chờ chỉ là lời từ chối khi ProfileDone không về
    /// trong <see cref="ProfileSpec.RejectWait"/> giây. Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteProfile : IProfileService
    {
        readonly Func<int, byte[], bool> _send;
        readonly Func<double> _clock;
        bool _waiting;
        /// <summary>Lúc (giây của <see cref="_clock"/>) nhận Notice đầu tiên trong lần chờ; âm khi chưa có.</summary>
        double _noticeAt = -1;

        public RemoteProfile(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test); <paramref name="clock"/> là giây đơn điệu (null: đồng hồ máy).</summary>
        public RemoteProfile(PacketRouter r, Func<int, byte[], bool> send, Func<double>? clock = null)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            if (clock == null)
            {
                Stopwatch watch = Stopwatch.StartNew();
                clock = () => watch.Elapsed.TotalSeconds;
            }
            _clock = clock;
            r.On(Opcodes.S2C.ProfileInfo, f =>
            {
                Info = ProfileMessages.Info(f.Payload);
                Asking = false;
                InfoChanged?.Invoke();
            });
            r.On(Opcodes.S2C.ProfileDone, f =>
            {
                ProfileDone done = ProfileMessages.Done(f.Payload);
                _waiting = false;
                _noticeAt = -1;
                Done?.Invoke(done);
            });
            r.On(Opcodes.S2C.Notice, f =>
            {
                if (_waiting && _noticeAt < 0) _noticeAt = _clock();
            });
        }

        public ProfileInfo? Info { get; private set; }

        public bool Waiting => _waiting && (_noticeAt < 0 || _clock() - _noticeAt < ProfileSpec.RejectWait);

        public event Action? InfoChanged;
        public event Action<ProfileDone>? Done;

        public bool Asking { get; private set; }

        public bool Ask()
        {
            Info = null;
            Asking = _send(Opcodes.C2S.Profile, ProfileMessages.Ask());
            return Asking;
        }

        public void Cancel()
        {
            _waiting = false;
            _noticeAt = -1;
        }

        public bool Rename(string name) => Change(ProfileMessages.Rename(name));

        public bool Look(Appearance look) => Change(ProfileMessages.Look(look ?? throw new ArgumentNullException(nameof(look))));

        bool Change(byte[] body)
        {
            _noticeAt = -1;
            _waiting = _send(Opcodes.C2S.Profile, body);
            return _waiting;
        }

        /// <summary>Đăng xuất, mất kết nối: quên giá và lần chờ của phiên cũ.</summary>
        public void Reset()
        {
            Info = null;
            Asking = false;
            _waiting = false;
            _noticeAt = -1;
            InfoChanged?.Invoke();
        }
    }
}
