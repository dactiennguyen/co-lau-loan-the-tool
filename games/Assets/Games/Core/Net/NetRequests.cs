using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Games.Core.Text;

namespace Games.Core.Net
{
    /// <summary>Một lần chờ gói trả lời; <see cref="Cancel"/> khi không cần nữa (ví dụ EnterResult báo chưa có nhân vật).</summary>
    public sealed class PendingReply
    {
        readonly TaskCompletionSource<Frame> _tcs = new TaskCompletionSource<Frame>(TaskCreationOptions.RunContinuationsAsynchronously);
        internal IDisposable? Subscription;

        public PendingReply(int opcode) => Opcode = opcode;

        public int Opcode { get; }
        public Task<Frame> Task => _tcs.Task;

        internal void Complete(Frame f)
        {
            Subscription?.Dispose();
            _tcs.TrySetResult(f);
        }

        internal bool Fail(Exception e) => _tcs.TrySetException(e);

        public void Cancel()
        {
            Subscription?.Dispose();
            _tcs.TrySetCanceled();
        }
    }

    /// <summary>
    /// Gửi gói rồi chờ gói trả lời theo mã (Login → LoginResult…) trên <see cref="PacketRouter"/>. Handler chạy ở luồng
    /// gọi Pump (Unity: luồng chính). Gói Error / Kicked hay mất kết nối làm mọi lần chờ thất bại với
    /// <see cref="IOException"/> mang lý do; quá <see cref="Timeout"/> thì <see cref="TimeoutException"/>.
    /// Giao diện gửi từng yêu cầu một (nút bận), nên hai lần chờ cùng mã trả lời cùng nhận gói đầu tiên. Hết giờ thì
    /// không biết server đã xử lý chưa: người gọi nên đóng kết nối (<see cref="NetClient.Disconnect"/>).
    /// </summary>
    public sealed class NetRequests
    {
        readonly Func<int, byte[], bool> _send;
        readonly PacketRouter _router;
        readonly List<PendingReply> _pending = new List<PendingReply>();
        readonly System.Collections.Concurrent.ConcurrentQueue<PendingReply> _dead = new System.Collections.Concurrent.ConcurrentQueue<PendingReply>();
        readonly object _gate = new object();

        public NetRequests(Func<int, byte[], bool> send, PacketRouter router)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            _router = router ?? throw new ArgumentNullException(nameof(router));
            _router.On(Opcodes.S2C.Error, f => FailAll(ReasonOf(f, L.T("net.error.server_error"))));
            _router.On(Opcodes.S2C.Kicked, f => FailAll(ReasonOf(f, L.T("net.error.kicked"))));
        }

        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(10);

        /// <summary>Bắt đầu chờ gói <paramref name="opcode"/> (đăng ký trước khi gửi để không lỡ gói đến cùng lượt Pump).</summary>
        public PendingReply Expect(int opcode)
        {
            var p = new PendingReply(opcode);
            p.Subscription = _router.On(opcode, f =>
            {
                Forget(p);
                p.Complete(f);
            });
            lock (_gate) _pending.Add(p);
            TimeSpan limit = Timeout;
            _ = Task.Delay(limit).ContinueWith(_ =>
            {
                Forget(p);
                if (p.Fail(new TimeoutException(L.F("net.error.request_timeout", ("seconds", limit.TotalSeconds))))) _dead.Enqueue(p);
            }, TaskScheduler.Default);
            return p;
        }

        /// <summary>Gửi gói và chờ một gói trả lời.</summary>
        public Task<Frame> Request(int opcode, byte[] payload, int reply)
        {
            PendingReply p = Expect(reply);
            if (!_send(opcode, payload ?? Array.Empty<byte>()))
            {
                p.Cancel();
                Forget(p);
                return Task.FromException<Frame>(new IOException(L.T("net.error.not_connected")));
            }
            return p.Task;
        }

        /// <summary>Gửi không chờ trả lời; false khi chưa kết nối.</summary>
        public bool Send(int opcode, byte[] payload) => _send(opcode, payload ?? Array.Empty<byte>());

        /// <summary>Làm mọi lần đang chờ thất bại (gói Error / Kicked, kết nối đóng).</summary>
        public void FailAll(string reason)
        {
            PendingReply[] all;
            lock (_gate)
            {
                all = _pending.ToArray();
                _pending.Clear();
            }
            foreach (PendingReply p in all)
                if (p.Fail(new IOException(reason))) _dead.Enqueue(p);
        }

        /// <summary>
        /// Gỡ handler của các lần chờ đã thất bại (hết giờ chạy ở luồng nền, không đụng router được). Gọi trên luồng gọi
        /// Pump; <see cref="NetClient.Pump"/> tự gọi. Không gỡ thì gói trả lời đến muộn của lần trước sẽ trả lời nhầm lần sau.
        /// </summary>
        public void Sweep()
        {
            while (_dead.TryDequeue(out PendingReply p)) p.Subscription?.Dispose();
        }

        void Forget(PendingReply p)
        {
            lock (_gate) _pending.Remove(p);
        }

        static string ReasonOf(Frame f, string fallback)
        {
            try
            {
                return SessionMessages.Reason(f.Payload);
            }
            catch (FormatException)
            {
                return fallback;
            }
        }
    }
}
