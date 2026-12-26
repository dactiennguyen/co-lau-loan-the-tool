using System;
using System.Collections.Generic;

namespace Games.Core.Net
{
    /// <summary>
    /// Các yêu cầu một tính năng đã gửi mà chưa có trả lời, theo opcode c2s (giao thức từ <see cref="Opcodes.RefusedProtocol"/>;
    /// game-server/docs/rules/protocol.md#từ-chối-một-yêu-cầu). Một yêu cầu chỉ hết chờ khi:
    /// <list type="bullet">
    /// <item>gói kết quả của nó về: tính năng gọi <see cref="Answered(int)"/> hay <see cref="Answered()"/>;</item>
    /// <item>server báo Refused đúng opcode: <see cref="Refused"/> kèm lời của Notice ngay trước đó;</item>
    /// <item>quá hạn an toàn mà không có gì về (<see cref="Expire"/>): <see cref="TimedOut"/>;</item>
    /// <item>mất kết nối, đăng xuất: <see cref="Clear"/>.</item>
    /// </list>
    /// Notice tới lúc đang chờ không bao giờ làm hết chờ: Notice cũng tới vì việc khác (thư thưởng boss, Hiệu triệu của sứ quân), và
    /// coi nó là lời từ chối khi kết quả thật về chậm thì người chơi bấm lại, việc được làm hai lần. Refused của opcode không có yêu cầu
    /// nào đang chờ ở đây là của tính năng khác, bỏ qua. Chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class PendingRequests
    {
        struct Waiting
        {
            public int Opcode;
            public double Since;
            public bool Expires;
        }

        readonly List<Waiting> _waiting = new List<Waiting>();
        readonly Func<double> _clock;
        readonly double _timeout;
        /// <summary>Lời của Notice mới nhất tới lúc đang chờ: server gửi Notice từ chối ngay trước Refused.</summary>
        string? _notice;

        /// <param name="clock">Đồng hồ của tính năng (giây, tick trận…), chỉ tăng.</param>
        /// <param name="timeout">Hạn an toàn, cùng đơn vị với <paramref name="clock"/> (hằng trong Spec của tính năng).</param>
        public PendingRequests(PacketRouter r, Func<double> clock, double timeout)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _timeout = timeout;
            r.On(Opcodes.S2C.Notice, f =>
            {
                if (_waiting.Count > 0) _notice = SessionMessages.Reason(f.Payload);
            });
            r.On(Opcodes.S2C.Refused, f => OnRefused(SessionMessages.Refused(f.Payload)));
        }

        /// <summary>Server từ chối yêu cầu cũ nhất đang chờ của opcode này: opcode, lời của Notice ngay trước (rỗng khi không có).</summary>
        public event Action<int, string>? Refused;

        /// <summary>
        /// Yêu cầu mới nhất đã quá hạn an toàn mà không có trả lời và không còn yêu cầu nào chờ: opcode của nó. Yêu cầu cũ quá hạn khi
        /// còn yêu cầu mới hơn đang chờ thì bỏ im lặng (yêu cầu mới có hạn của nó), để người nghe không nhả một lần chờ còn hạn.
        /// </summary>
        public event Action<int>? TimedOut;

        /// <summary>Số yêu cầu đang chờ.</summary>
        public int Count => _waiting.Count;

        public bool Any => _waiting.Count > 0;

        /// <summary>Đang chờ trả lời của một yêu cầu <paramref name="opcode"/>.</summary>
        public bool IsWaiting(int opcode) => IndexOf(opcode) >= 0;

        /// <summary>Vừa gửi được một yêu cầu <paramref name="opcode"/>: bắt đầu chờ.</summary>
        /// <param name="expires">
        /// false: không bao giờ quá hạn an toàn, chờ tới khi có trả lời, Refused hay <see cref="Clear"/> (mất kết nối). Dùng cho yêu cầu server
        /// luôn trả lời theo thứ tự mà trả lời trễ bị gán nhầm thì nguy hiểm (việc Bảo thạch: kết quả trễ đè món đã đổi).
        /// </param>
        public void Sent(int opcode, bool expires = true)
        {
            if (_waiting.Count == 0) _notice = null;
            _waiting.Add(new Waiting { Opcode = opcode, Since = _clock(), Expires = expires });
        }

        /// <summary>Gói kết quả của yêu cầu <paramref name="opcode"/> đã về: thôi chờ yêu cầu cũ nhất của opcode đó. False khi không có.</summary>
        public bool Answered(int opcode) => Remove(IndexOf(opcode));

        /// <summary>Gói kết quả đã về mà không biết của opcode nào (các yêu cầu của tính năng dùng chung gói trả lời): thôi chờ yêu cầu cũ nhất.</summary>
        public bool Answered() => Remove(_waiting.Count > 0 ? 0 : -1);

        /// <summary>Gọi đều (mỗi khung, mỗi tick) hay trước khi hỏi <see cref="Any"/>: bỏ các yêu cầu đã quá hạn an toàn.</summary>
        public void Expire()
        {
            if (_waiting.Count == 0) return;
            double now = _clock();
            int last = -1;
            for (int i = _waiting.Count - 1; i >= 0; i--)
            {
                if (!_waiting[i].Expires || now - _waiting[i].Since < _timeout) continue;
                if (last < 0) last = _waiting[i].Opcode;
                _waiting.RemoveAt(i);
            }
            if (last < 0 || _waiting.Count > 0) return;
            _notice = null;
            TimedOut?.Invoke(last);
        }

        /// <summary>Mất kết nối, đăng xuất: quên mọi yêu cầu đang chờ, không báo gì. Trả số yêu cầu vừa quên.</summary>
        public int Clear()
        {
            int n = _waiting.Count;
            _waiting.Clear();
            _notice = null;
            return n;
        }

        void OnRefused(int opcode)
        {
            int i = IndexOf(opcode);
            if (i < 0) return;
            string text = _notice ?? "";
            Remove(i);
            _notice = null;
            Refused?.Invoke(opcode, text);
        }

        int IndexOf(int opcode)
        {
            for (int i = 0; i < _waiting.Count; i++)
                if (_waiting[i].Opcode == opcode) return i;
            return -1;
        }

        bool Remove(int index)
        {
            if (index < 0) return false;
            _waiting.RemoveAt(index);
            if (_waiting.Count == 0) _notice = null;
            return true;
        }
    }
}
