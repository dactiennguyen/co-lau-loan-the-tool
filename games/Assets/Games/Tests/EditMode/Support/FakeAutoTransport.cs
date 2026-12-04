using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Net;

namespace Games.Tests
{
    /// <summary>
    /// Phía ngoài giả của <see cref="AutoFarmController"/>: ghi gói Auto đã gửi (<see cref="Payloads"/>; <see cref="Sent"/> đọc lại
    /// bằng <see cref="AutoMessages.Read"/>), lời báo (<see cref="Toasts"/>); phím, đường đi do test đặt.
    /// </summary>
    internal sealed class FakeAutoTransport : IAutoTransport
    {
        public readonly List<byte[]> Payloads = new List<byte[]>();
        public readonly List<string> Toasts = new List<string>();

        /// <summary>Gửi được (mặc định); false: như chưa nối, gói không đi.</summary>
        public bool Connected = true;

        /// <summary>Gói vừa gửi (sau khi đã ghi); null: không làm gì thêm.</summary>
        public Func<byte[], bool> OnSend { get; set; }

        /// <summary>Lời vừa báo (sau khi đã ghi).</summary>
        public Action<string> OnToast { get; set; }

        public Action<int> OnKeyUp;
        public Func<bool> Walking;
        public Action OnStopWalk;

        public bool Send(byte[] payload)
        {
            if (!Connected) return false;
            Payloads.Add(payload);
            return OnSend == null || OnSend(payload);
        }

        /// <summary>Các gói đã gửi, đọc lại (loại, quái, cờ).</summary>
        public List<(int kind, List<int> mobs, int extra)> Sent => Payloads.ConvertAll(AutoMessages.Read);

        public void Toast(string text)
        {
            Toasts.Add(text);
            OnToast?.Invoke(text);
        }

        public void KeyUp(int key) => OnKeyUp?.Invoke(key);

        public bool PathWalking => Walking != null && Walking();

        public void StopPathWalk() => OnStopWalk?.Invoke();
    }
}
