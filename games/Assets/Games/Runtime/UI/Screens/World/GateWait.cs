using System;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/events/06-map-mobs.md#chờ-qua-cổng
    public sealed class GateWait
    {
        public bool Sent { get; private set; }
        public bool Waiting { get; private set; }
        UiTimedWait _box;
        bool _shown;

        public UiTimedWait Box => _box != null && UiTimedWait.Current == _box ? _box : null;

        public Func<bool> OnGate;
        public Action Restored;

        public bool Enter(Transform parent, Func<bool> send)
        {
            if (Sent || send == null || !send()) return false;
            Waiting = true;
            _box = UiTimedWait.Show(parent, null, TimedOut);
            _shown = true;
            Sent = true;
            return true;
        }

        public void Left() => Sent = false;

        /// <summary>
        /// Nút "Vào" (lệnh 101, <c>sqir.d(−1, 101)</c> nhánh 0xf5f708, giả lập 04/12): gửi gói cổng mà không xét <c>q</c> và không
        /// đổi <c>q</c>, nên sau khi bị từ chối hay hết giờ mà vẫn đứng ở cổng thì bấm là gửi lại. Hộp chờ đang mở thì nút đã ẩn
        /// (<c>sqir.g()</c> chỉ ra 101 khi <c>aa</c> = 0).
        /// </summary>
        public bool Press(Transform parent, Func<bool> send)
        {
            if (Waiting) return false;
            bool sent = Sent;
            Sent = false;
            bool ok = Enter(parent, send);
            Sent = sent;
            return ok;
        }

        public void Arrived() => Drop();

        public void Noticed()
        {
            if (Waiting) Restore();
            Close();
        }

        public void Drop()
        {
            Close();
            Waiting = Sent = false;
        }

        void TimedOut()
        {
            _box = null;
            _shown = false;
            Restore();
        }

        void Restore()
        {
            Waiting = false;
            Sent = OnGate != null && OnGate();
            Restored?.Invoke();
        }

        void Close()
        {
            if (_shown && UiTimedWait.Current != null) UiTimedWait.Hide();
            _box = null;
            _shown = false;
        }
    }
}
