using System;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/events/06-map-mobs.md#chờ-qua-cổng
    public sealed class GateWait
    {
        public bool Sent { get; private set; }
        public bool Waiting { get; private set; }
        public UiTimedWait Box { get; private set; }

        public Func<bool> OnGate;
        public Action Restored;

        public bool Enter(Transform parent, Func<bool> send)
        {
            if (Sent || send == null || !send()) return false;
            Waiting = true;
            Box = UiTimedWait.Show(parent, null, TimedOut);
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
            Box = null;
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
            if (Box != null && UiTimedWait.Current == Box) UiTimedWait.Hide();
            Box = null;
        }
    }
}
