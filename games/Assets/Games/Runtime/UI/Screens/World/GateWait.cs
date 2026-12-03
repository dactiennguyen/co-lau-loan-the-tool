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
