using System;
using Games.Core.Specs;

namespace Games.Core.Controls
{
    public static class Stick
    {
        public const float DefaultDeadZone = StickSpec.DefaultDeadZone;

        public static (float x, float y) Value(float dx, float dy, float radius, float deadZone = StickSpec.DefaultDeadZone)
        {
            if (radius <= 0) return (0, 0);
            float x = dx / radius, y = dy / radius;
            float m = (float)Math.Sqrt(x * x + y * y);
            if (m <= deadZone || m == 0) return (0, 0);
            float scaled = (Math.Min(m, 1) - deadZone) / (1 - deadZone);
            return (x / m * scaled, y / m * scaled);
        }

        public static (float x, float y) Keys(bool left, bool right, bool down, bool up)
        {
            float x = (right ? 1 : 0) - (left ? 1 : 0);
            float y = (up ? 1 : 0) - (down ? 1 : 0);
            if (x != 0 && y != 0)
            {
                return (x * StickSpec.Diagonal, y * StickSpec.Diagonal);
            }
            return (x, y);
        }

        public static (float x, float y) Clamp(float dx, float dy, float radius)
        {
            float m = (float)Math.Sqrt(dx * dx + dy * dy);
            if (m <= radius || m == 0) return (dx, dy);
            return (dx / m * radius, dy / m * radius);
        }
    }

    public sealed class ActionLatch
    {
        int pending, current, held;
        int frame = int.MinValue;

        static int Bit(int action)
        {
            if (action < 0 || action > 31) throw new ArgumentOutOfRangeException(nameof(action));
            return 1 << action;
        }

        public void Down(int action)
        {
            int b = Bit(action);
            pending |= b;
            held |= b;
        }

        public void Up(int action) => held &= ~Bit(action);

        void Sync(int now)
        {
            if (now == frame) return;
            frame = now;
            current = pending;
            pending = 0;
        }

        public bool Pressed(int action, int now)
        {
            Sync(now);
            return (current & Bit(action)) != 0;
        }

        public bool Held(int action) => (held & Bit(action)) != 0;

        public void Clear() => pending = current = held = 0;
    }
}
