using System;
using System.Collections.Generic;

namespace Games.Core.Net
{
    /// <summary>
    /// Chuyển gói tới handler theo mã gói. Mỗi nguồn dữ liệu Online (đăng nhập, bản đồ, trận…) đăng ký các gói của
    /// mình. Gói chưa ai nhận thì gọi <see cref="Unhandled"/> (mặc định bỏ qua): nối dần từng phần không làm lỗi phần khác.
    /// </summary>
    public sealed class PacketRouter
    {
        /// <summary>
        /// Handler của từng mã gói. Mảng không bao giờ sửa tại chỗ: đăng ký hay gỡ thay mảng mới, nên <see cref="Dispatch"/> duyệt
        /// mảng lấy lúc bắt đầu mà không chép mỗi gói; handler đăng ký hay gỡ trong lúc chạy chỉ có tác dụng từ gói sau.
        /// </summary>
        readonly Dictionary<int, Action<Frame>[]> _handlers = new Dictionary<int, Action<Frame>[]>();

        public event Action<Frame>? Unhandled;

        /// <summary>Lỗi trong handler (gói sai bố cục…): không làm dừng các gói sau.</summary>
        public event Action<Frame, Exception>? Failed;

        public IDisposable On(int opcode, Action<Frame> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            Action<Frame>[] next;
            if (_handlers.TryGetValue(opcode, out Action<Frame>[] old))
            {
                next = new Action<Frame>[old.Length + 1];
                Array.Copy(old, next, old.Length);
            }
            else
            {
                next = new Action<Frame>[1];
            }
            next[next.Length - 1] = handler;
            _handlers[opcode] = next;
            return new Subscription(() => Remove(opcode, handler));
        }

        /// <summary>Gỡ một lần đăng ký của <paramref name="handler"/> (lần đầu tiên, như List.Remove).</summary>
        void Remove(int opcode, Action<Frame> handler)
        {
            if (!_handlers.TryGetValue(opcode, out Action<Frame>[] old)) return;
            int i = Array.IndexOf(old, handler);
            if (i < 0) return;
            var next = new Action<Frame>[old.Length - 1];
            Array.Copy(old, 0, next, 0, i);
            Array.Copy(old, i + 1, next, i, old.Length - i - 1);
            _handlers[opcode] = next;
        }

        public void Dispatch(Frame frame)
        {
            if (!_handlers.TryGetValue(frame.Opcode, out Action<Frame>[] list) || list.Length == 0)
            {
                Unhandled?.Invoke(frame);
                return;
            }
            foreach (Action<Frame> h in list)
            {
                try
                {
                    h(frame);
                }
                catch (Exception e)
                {
                    if (Failed == null) throw;
                    Failed(frame, e);
                }
            }
        }

        sealed class Subscription : IDisposable
        {
            Action? _undo;
            public Subscription(Action? undo) => _undo = undo;
            public void Dispose()
            {
                _undo?.Invoke();
                _undo = null;
            }
        }
    }
}
