using System;
using Games.Core.Controls;

namespace Games.Core.Map
{
    // docs/app/events/06-map-mobs.md#phím-ảo
    public sealed class KeyFeed
    {
        public Func<int, bool>? Down;
        public Action<int>? Up;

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

        /// <summary>Bit hướng đang giữ (lần <see cref="Stick"/> cuối).</summary>
        public int Bits => _stick;

        // docs/app/quest-pathfind.md#bộ-tìm-đường-của-remake
        /// <summary>Bản sao cùng trạng thái phím, gửi phím vào <paramref name="down"/> / <paramref name="up"/> (bản sao nhân vật
        /// khi tìm đường).</summary>
        public KeyFeed Copy(Func<int, bool> down, Action<int> up)
        {
            var c = new KeyFeed { Down = down, Up = up, _stick = _stick, _jump = _jump };
            Array.Copy(_down, c._down, _down.Length);
            return c;
        }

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
