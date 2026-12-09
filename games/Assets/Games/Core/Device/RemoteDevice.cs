using System;
using Games.Core.Net;

namespace Games.Core.Device
{
    /// <summary>
    /// Kiểm tra thiết bị Online (game-server/docs/rules/device.md). Server gửi DeviceCheck lúc vào game: bật thì quét ngay trên luồng nền
    /// rồi mỗi <see cref="DeviceCheck.RecheckSecs"/> giây quét lại; tắt (công tắc từ xa) thì ngừng, bỏ kết quả đang chờ và chỉ gửi một
    /// báo cáo có thông tin máy (<see cref="DeviceReport.MachineOnly"/>, để server vẫn ghi máy vào lần đăng nhập). Chỉ gửi
    /// DeviceReport sau DeviceCheck nên không gửi gói lạ cho server cũ. Mỗi phiên gửi báo cáo đầu tiên, sau đó chỉ gửi khi có cờ mới.
    /// Không hiện gì: lời nhắc chung là Notice của server.
    /// <para>Luồng: <see cref="Tick"/>, handler gói và <see cref="Reset"/> chạy trên luồng chính (luồng gọi Pump); phần quét chạy qua
    /// <c>background</c> và chỉ trả kết quả vào một ô có khoá, luồng chính lấy ở Tick rồi mới gửi. Cờ "đang kiểm" của chốt chặn crash
    /// được xoá ngay trên luồng quét khi phần native xong, để app bị đưa xuống nền (luồng chính dừng) rồi bị tắt không bị tính là crash.</para>
    /// </summary>
    public sealed class RemoteDevice
    {
        readonly Func<int, byte[], bool> _send;
        readonly IDeviceProbe _probe;
        readonly IDeviceCrashGuard _guard;
        readonly Action<Action> _background;
        readonly string _appVersion;
        readonly DeviceMachine _machine;
        readonly object _gate = new object();

        /// <summary>Tăng mỗi DeviceCheck hay Reset: kết quả của lượt cũ bị bỏ.</summary>
        int _session;
        bool _on;
        long _recheckMs;
        /// <summary>Lúc quét kế (ms của Tick); -1 không quét nữa.</summary>
        long _nextAt = -1;
        bool _scanning;
        bool _sent;
        DeviceFlag _sentFlags;
        /// <summary>DeviceCheck tắt vừa tới: Tick kế gửi báo cáo chỉ có thông tin máy.</summary>
        bool _machinePending;

        // Ô kết quả luồng nền ghi, luồng chính lấy (khoá _gate).
        DeviceScan? _done;
        int _doneSession;
        bool _doneReady;

        /// <param name="background">chạy một việc trên luồng nền (test: chạy ngay hay xếp hàng).</param>
        /// <param name="appVersion">phiên bản app, đọc trên luồng chính lúc dựng.</param>
        /// <param name="machine">tên máy, hệ điều hành, mã máy đã băm; đọc trên luồng chính lúc dựng.</param>
        public RemoteDevice(PacketRouter router, Func<int, byte[], bool> send, IDeviceProbe probe, IDeviceCrashGuard guard, Action<Action> background,
            string appVersion, DeviceMachine machine)
        {
            if (router == null) throw new ArgumentNullException(nameof(router));
            _send = send ?? throw new ArgumentNullException(nameof(send));
            _probe = probe ?? throw new ArgumentNullException(nameof(probe));
            _guard = guard ?? throw new ArgumentNullException(nameof(guard));
            _background = background ?? throw new ArgumentNullException(nameof(background));
            _appVersion = appVersion ?? "";
            _machine = machine ?? DeviceMachine.Unknown;
            router.On(Opcodes.S2C.DeviceCheck, f => Take(DeviceMessages.ReadCheck(f.Payload)));
        }

        /// <summary>Đang được server cho kiểm (DeviceCheck bật gần nhất của phiên).</summary>
        public bool On => _on;

        /// <summary>Số báo cáo đã gửi trong phiên (test, log).</summary>
        public int SentCount { get; private set; }

        public void Take(DeviceCheck check)
        {
            _session++;
            _sent = false;
            _sentFlags = DeviceFlag.None;
            _on = check.On;
            _machinePending = !check.On;
            if (!check.On)
            {
                _nextAt = -1;
                return;
            }
            _recheckMs = check.RecheckSecs <= 0 ? 0 : Math.Max(check.RecheckSecs, DeviceSpec.MinRecheckSecs) * 1000L;
            _nextAt = 0;
        }

        /// <summary>Rời game, đổi nhân vật, mất kết nối: thôi kiểm tới DeviceCheck sau.</summary>
        public void Reset()
        {
            _session++;
            _on = false;
            _nextAt = -1;
            _sent = false;
            _sentFlags = DeviceFlag.None;
            _machinePending = false;
        }

        /// <summary>Mỗi khung hình trên luồng chính; <paramref name="nowMs"/> là đồng hồ đơn điệu (ms).</summary>
        public void Tick(long nowMs)
        {
            Collect();
            if (_machinePending)
            {
                // Một lần, gửi lỗi cũng thôi (thường là vừa mất kết nối; vào lại sẽ có DeviceCheck mới).
                _machinePending = false;
                if (Send(DeviceReport.MachineOnly(_probe.Platform, _appVersion, _machine))) SentCount++;
            }
            if (!_on || _scanning || _nextAt < 0 || nowMs < _nextAt) return;
            _nextAt = _recheckMs > 0 ? nowMs + _recheckMs : -1;
            Start();
        }

        void Start()
        {
            bool native = _guard.NativeAllowed;
            int session = _session;
            if (native)
            {
                try
                {
                    _guard.Begin();
                }
                catch (Exception)
                {
                    native = false;
                }
            }
            _scanning = true;
            try
            {
                _background(() => Run(session, native));
            }
            catch (Exception)
            {
                // Không tạo được luồng: lần sau thử lại, cờ "đang kiểm" phải xoá ngay vì native chưa chạy.
                _scanning = false;
                if (native) EndNative();
            }
        }

        /// <summary>Chạy trên luồng nền: không đụng trạng thái nào ngoài ô kết quả và cờ "đang kiểm" (an toàn đa luồng).</summary>
        void Run(int session, bool native)
        {
            DeviceScan scan;
            try
            {
                scan = _probe.Scan(native) ?? new DeviceScan();
            }
            catch (Exception)
            {
                scan = new DeviceScan();
            }
            if (native) EndNative();
            lock (_gate)
            {
                _done = scan;
                _doneSession = session;
                _doneReady = true;
            }
        }

        void Collect()
        {
            DeviceScan? scan;
            int session;
            lock (_gate)
            {
                if (!_doneReady) return;
                scan = _done;
                session = _doneSession;
                _done = null;
                _doneReady = false;
            }
            _scanning = false;
            if (scan == null || session != _session || !_on) return;
            if (_guard.Crashed) scan.Found(DeviceFlag.CheckCrashed, "");
            DeviceReport report = DeviceReport.From(_probe.Platform, scan, _appVersion, _machine);
            bool gained = (report.Flags & ~_sentFlags) != 0;
            if (_sent && !gained) return;
            if (!Send(report)) return;
            _sent = true;
            _sentFlags |= report.Flags;
            SentCount++;
        }

        bool Send(DeviceReport report)
        {
            try
            {
                return _send(Opcodes.C2S.DeviceReport, DeviceMessages.Write(report));
            }
            catch (Exception)
            {
                return false;
            }
        }

        void EndNative()
        {
            try
            {
                _guard.End();
            }
            catch (Exception)
            {
                // Không xoá được file cờ: lần mở sau tưởng là crash, chỉ mất phần native một phiên.
            }
        }
    }
}
