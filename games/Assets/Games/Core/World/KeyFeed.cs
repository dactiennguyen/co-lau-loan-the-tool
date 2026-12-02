using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    // docs/app/events/06-map-mobs.md#phím-ảo
    public sealed class KeyFeed
    {
        public Func<int, bool> Down;
        public Action<int> Up;

        readonly bool[] _down = new bool[PhysicsSpec.Keys.Count];
        int _stick;
        bool _jump;

        public bool Stick(int bits)
        {
            int changed = bits ^ _stick;
            _stick = bits;
            bool gated = false;
            for (int bit = StickSpec.Up; bit <= StickSpec.Right; bit <<= 1)
                if ((changed & bit) != 0) gated |= Send(MapAttack.KeyCode(bit), (bits & bit) != 0);
            return gated;
        }

        public void Clear() => Array.Clear(_down, 0, _down.Length);

        public bool Jump(bool held)
        {
            if (held == _jump) return false;
            _jump = held;
            return Send(AttackSpec.Key.Up, held);
        }

        bool Send(int code, bool down)
        {
            int i = PhysicsSpec.Keys.Index(code);
            if (_down[i] == down) return false;
            _down[i] = down;
            if (down) return Down?.Invoke(code) ?? false;
            Up?.Invoke(code);
            return false;
        }
    }
}
