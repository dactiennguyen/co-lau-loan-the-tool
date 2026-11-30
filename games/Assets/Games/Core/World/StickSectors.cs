using System;

namespace Games.Core.World
{
    /// <summary>
    /// Joystick của game (com.g.t.sqct, game 1.1.2) là joystick số: hướng đẩy rơi vào một trong 8 cung, mỗi cung bật một nhóm
    /// trong bốn phím lên, xuống, trái, phải (docs/app/events/06-map-mobs.md#joystick). Đọc trong code:
    /// <list type="bullet">
    /// <item>sqct.a(float) (0x37b67c0) với cỡ 175 (hàm dựng): s = 0,3 × cỡ là bán kính núm đi tối đa, t = 0,5 × cỡ, vùng chết
    /// u = 0,2 × s. sqct.a(float, float) (0x37b8ff8) kẹp độ lệch núm (y, z) trong bán kính s.</item>
    /// <item>Mỗi khung sqct.f13 (0x37b981c): C = sqct.a(y, z, u, C) (0x37bc94c). sqct.b(dx, dy, chết) (0x37bbb8c): dx² + dy² ≤
    /// chết² thì −1, không thì góc = toDegrees(atan2(dy, dx)), âm thì + 360. Có cung cũ và sqct.a(góc, cung cũ, 8) (0x37bc32c)
    /// đúng (góc nằm trong cung cũ nới 8° mỗi bên) thì giữ cung cũ; không thì sqct.d(góc) (0x37bc060).</item>
    /// <item>Cung (clinit 0x37c3ccc): bắt đầu i = {330, 30, 70, 110, 150, 210, 250, 290}, rộng j = {60, 40, 40, 40, 60, 40, 40,
    /// 40}; phím của cung k = {8, 9, 1, 5, 4, 6, 2, 10} (1 lên, 2 xuống, 4 trái, 8 phải). Bốn phím đổi trạng thái thì gọi phím
    /// ảo D = {−1, −2, −3, −4} (com.mh.sqla.d(int) nhấn, c(int) nhả).</item>
    /// </list>
    /// Vậy ngang rộng 60°, chéo và dọc 40°; lên chéo (30°–70°, 110°–150°) là lên + trái/phải, tức nhảy chéo.
    /// </summary>
    public static class StickSectors
    {
        public const int Up = 1, Down = 2, Left = 4, Right = 8;
        /// <summary>Vùng chết u = 0,2 × s (sqct.a(float) 0x37b67c0: s = 0,3 × cỡ, u = s × 0,2), tính theo bán kính núm đi tối đa.</summary>
        public const float DeadZone = 0.2f;
        /// <summary>Nới cung cũ 8° mỗi bên trước khi đổi cung (hằng 8.0 truyền cho sqct.a(float, int, float) ở 0x37bccc4).</summary>
        public const float Hysteresis = 8f;

        static readonly float[] start = { 330, 30, 70, 110, 150, 210, 250, 290 };
        static readonly float[] width = { 60, 40, 40, 40, 60, 40, 40, 40 };
        static readonly int[] keys = { Right, Right | Up, Up, Left | Up, Left, Left | Down, Down, Right | Down };

        /// <summary>sqct.b(dx, dy, chết): góc 0–360 (0 phải, 90 lên), −1 khi trong vùng chết.</summary>
        public static float Angle(float dx, float dy, float dead)
        {
            if (dx * dx + dy * dy <= dead * dead) return -1;
            double a = Math.Atan2(dy, dx) * 180 / Math.PI;
            if (a < 0) a += 360;
            if (a >= 360) a -= 360;
            return (float)a;
        }

        /// <summary>sqct.d(góc): cung chứa góc.</summary>
        public static int Of(float angle)
        {
            if (angle >= 330 || angle < 30) return 0;
            if (angle < 70) return 1;
            if (angle < 110) return 2;
            if (angle < 150) return 3;
            if (angle < 210) return 4;
            if (angle < 250) return 5;
            if (angle < 290) return 6;
            return 7;
        }

        /// <summary>sqct.a(góc, cung, nới): góc nằm trong cung nới thêm <paramref name="margin"/> độ mỗi bên.</summary>
        public static bool Inside(float angle, int sector, float margin)
        {
            float d = angle - start[sector];
            if (d < 0) d += 360;
            if (d >= 360) d -= 360;
            return d < width[sector] + margin || d >= 360 - margin;
        }

        /// <summary>
        /// sqct.a(dx, dy, chết, cũ): cung mới (−1 là không đẩy). <paramref name="dx"/>, <paramref name="dy"/> là độ lệch núm
        /// (y lên), tính theo bán kính đi tối đa 1; <paramref name="previous"/> là cung của khung trước.
        /// </summary>
        public static int Sector(float dx, float dy, int previous, float dead = DeadZone)
        {
            float a = Angle(dx, dy, dead);
            if (a < 0) return -1;
            if (previous >= 0 && previous < 8 && Inside(a, previous, Hysteresis)) return previous;
            return Of(a);
        }

        /// <summary>Phím của cung (sqct.k): tổ hợp <see cref="Up"/>, <see cref="Down"/>, <see cref="Left"/>, <see cref="Right"/>; 0 khi không đẩy.</summary>
        public static int Keys(int sector) => sector >= 0 && sector < 8 ? keys[sector] : 0;
    }
}
