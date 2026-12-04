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
        readonly Dictionary<int, List<Action<Frame>>> _handlers = new Dictionary<int, List<Action<Frame>>>();

        public event Action<Frame>? Unhandled;

        /// <summary>Lỗi trong handler (gói sai bố cục…): không làm dừng các gói sau.</summary>
        public event Action<Frame, Exception>? Failed;

        public IDisposable On(int opcode, Action<Frame> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!_handlers.TryGetValue(opcode, out var list)) _handlers[opcode] = list = new List<Action<Frame>>();
            list.Add(handler);
            return new Subscription(() => list.Remove(handler));
        }

        public void Dispatch(Frame frame)
        {
            if (!_handlers.TryGetValue(frame.Opcode, out var list) || list.Count == 0)
            {
                Unhandled?.Invoke(frame);
                return;
            }
            foreach (Action<Frame> h in list.ToArray())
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
