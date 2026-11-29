using System;

namespace Games.Core.Controls
{
    /// <summary>Tính hướng di chuyển từ joystick ảo hoặc phím, ra vector trong vòng tròn đơn vị.</summary>
    public static class Stick
    {
        public const float DefaultDeadZone = 0.15f;

        /// <summary>
        /// Núm lệch (<paramref name="dx"/>, <paramref name="dy"/>) so với tâm, joystick bán kính <paramref name="radius"/>.
        /// Lệch dưới vùng chết thì đứng yên; vượt bán kính thì giữ độ dài 1; ở giữa thì tăng đều từ 0 tới 1.
        /// </summary>
        public static (float x, float y) Value(float dx, float dy, float radius, float deadZone = DefaultDeadZone)
        {
            if (radius <= 0) return (0, 0);
            float x = dx / radius, y = dy / radius;
            float m = (float)Math.Sqrt(x * x + y * y);
            if (m <= deadZone || m == 0) return (0, 0);
            float scaled = (Math.Min(m, 1) - deadZone) / (1 - deadZone);
            return (x / m * scaled, y / m * scaled);
        }

        /// <summary>Hướng từ phím (mũi tên/WASD): bấm chéo hai phím thì vẫn dài 1, bấm hai phím ngược nhau thì triệt tiêu.</summary>
        public static (float x, float y) Keys(bool left, bool right, bool down, bool up)
        {
            float x = (right ? 1 : 0) - (left ? 1 : 0);
            float y = (up ? 1 : 0) - (down ? 1 : 0);
            if (x != 0 && y != 0)
            {
                const float d = 0.70710678f;
                return (x * d, y * d);
            }
            return (x, y);
        }

        /// <summary>Giới hạn vị trí núm trong vòng bán kính <paramref name="radius"/> (để vẽ núm).</summary>
        public static (float x, float y) Clamp(float dx, float dy, float radius)
        {
            float m = (float)Math.Sqrt(dx * dx + dy * dy);
            if (m <= radius || m == 0) return (dx, dy);
            return (dx / m * radius, dy / m * radius);
        }
    }

    /// <summary>
    /// Gom nút bấm từ nhiều nguồn (nút ảo, tay cầm) và chốt theo khung hình: một lần nhấn được thấy ở đúng một khung,
    /// dù sự kiện chạm tới trước hay sau script đọc nó trong cùng khung. Tối đa 32 nút (chỉ số 0–31).
    /// </summary>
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

        /// <summary>Sang khung mới: các lần nhấn chờ trở thành "vừa nhấn" của khung này.</summary>
        void Sync(int now)
        {
            if (now == frame) return;
            frame = now;
            current = pending;
            pending = 0;
        }

        /// <summary>Vừa nhấn trong khung <paramref name="now"/>.</summary>
        public bool Pressed(int action, int now)
        {
            Sync(now);
            return (current & Bit(action)) != 0;
        }

        public bool Held(int action) => (held & Bit(action)) != 0;

        public void Clear() => pending = current = held = 0;
    }
}
