using System;

namespace Games.Core.Map
{
    // docs/app/events/06-map-mobs.md#cờ-phím
    public sealed partial class PlatformBody
    {
        readonly bool[] _keys = new bool[PhysicsSpec.Keys.Count];
        readonly bool[] _held = new bool[PhysicsSpec.Keys.Count];
        readonly bool[] _sideHeld = new bool[PhysicsSpec.Keys.Count];
        int _sideLast = -1;

        public Action? KeyTableCleared;

        public bool KeyFlag(int code)
        {
            int i = PhysicsSpec.Keys.Index(code);
            return i >= 0 && i < PhysicsSpec.Keys.Count && _keys[i];
        }

        public void KeyDown(int code)
        {
            int i = PhysicsSpec.Keys.Index(code);
            if (i < 0 || i >= PhysicsSpec.Keys.Count) return;
            _keys[i] = true;
            _keys[PhysicsSpec.Keys.Opposite(i)] = false;
            if (i == PhysicsSpec.Keys.Up) JumpBuffer = PhysicsSpec.Buffer.JumpTicks;
            if (!IsSide(i)) return;
            _sideHeld[i] = true;
            _sideLast = i;
        }

        public void KeyUp(int code)
        {
            int i = PhysicsSpec.Keys.Index(code);
            if (i < 0 || i >= PhysicsSpec.Keys.Count) return;
            _keys[i] = false;
            if (!IsSide(i)) return;
            _sideHeld[i] = false;
            ReassertSide();
        }

        static bool IsSide(int i) => i == PhysicsSpec.Keys.Left || i == PhysicsSpec.Keys.Right;

        // docs/app/events/06-map-mobs.md#cờ-phím
        void ReassertSide()
        {
            if (_sideLast < 0) return;
            int i = _sideHeld[_sideLast] ? _sideLast : _sideHeld[PhysicsSpec.Keys.Opposite(_sideLast)] ? PhysicsSpec.Keys.Opposite(_sideLast) : -1;
            if (i < 0) return;
            _keys[i] = true;
            _keys[PhysicsSpec.Keys.Opposite(i)] = false;
        }

        void ClearKeyTable()
        {
            Array.Clear(_sideHeld, 0, _sideHeld.Length);
            KeyTableCleared?.Invoke();
        }

        public void PressJump() => KeyDown(AttackSpec.Key.Up);

        // docs/app/events/06-map-mobs.md#nút-chém-khi-chọn-npc
        public bool WalkingTo { get; private set; }

        /// <summary>Mỗi tick chạy khi đang tự đi: true thì dừng (tới nơi, mất mục tiêu, kẹt). Chưa gán thì dừng ngay.</summary>
        public Func<bool>? WalkDone;

        public void WalkToward(int code)
        {
            WalkingTo = true;
            int i = PhysicsSpec.Keys.Index(code);
            if (i < 0 || i >= PhysicsSpec.Keys.Count) return;
            _keys[i] = true;
            _keys[PhysicsSpec.Keys.Opposite(i)] = false;
        }

        bool WalkStopped()
        {
            if (!WalkingTo || State != MoveState.Run) return false;
            if (WalkDone != null && !WalkDone()) return false;
            WalkingTo = false;
            ClearKeys();
            Set(MoveState.Stand);
            return true;
        }

        // docs/app/battle-ui.md#đóng-hộp-commhsqlfd-113
        public void ReleaseKeys()
        {
            ClearKeys();
            ClearKeyTable();
        }

        // docs/app/events/06-map-mobs.md#chờ-qua-cổng
        public void DropKeyFlags() => ClearKeys();

        void ClearKeys()
        {
            Array.Clear(_keys, 0, _keys.Length);
            JumpBuffer = 0;
            AttackBuffer = 0;
        }

        int KeyDir => _keys[PhysicsSpec.Keys.Right] ? 1 : _keys[PhysicsSpec.Keys.Left] ? -1 : 0;
        int KeyVertical => _keys[PhysicsSpec.Keys.Up] ? -1 : _keys[PhysicsSpec.Keys.Down] ? 1 : 0;

        public void Hold(int dir, int vertical, bool press, bool upHeld)
        {
            bool[] want = { upHeld, vertical > 0, dir < 0, dir > 0 };
            if (press && _held[PhysicsSpec.Keys.Up]) Send(PhysicsSpec.Keys.Up, false);
            for (int i = 0; i < want.Length; i++)
            {
                if (i == PhysicsSpec.Keys.Up && press && !upHeld)
                {
                    Send(i, true);
                    Send(i, false);
                    continue;
                }
                if (want[i] != _held[i]) Send(i, want[i]);
            }
        }

        void Send(int index, bool down)
        {
            _held[index] = down;
            int code = AttackSpec.Key.Up - index;
            if (down) KeyDown(code);
            else KeyUp(code);
        }
    }
}
