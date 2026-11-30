using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    public static class StickSectors
    {
        public const int Up = StickSpec.Up, Down = StickSpec.Down, Left = StickSpec.Left, Right = StickSpec.Right;
        public const float DeadZone = StickSpec.DeadZone;

        public static float Angle(float dx, float dy, float dead)
        {
            if (dx * dx + dy * dy <= dead * dead) return -1;
            double a = Math.Atan2(dy, dx) * 180 / Math.PI;
            if (a < 0) a += 360;
            if (a >= 360) a -= 360;
            return (float)a;
        }

        public static int Of(float angle)
        {
            if (angle >= StickSpec.Start[0] || angle < StickSpec.Start[1]) return 0;
            for (int k = 1; k < StickSpec.SectorCount - 1; k++)
                if (angle < StickSpec.Start[k + 1]) return k;
            return StickSpec.SectorCount - 1;
        }

        public static bool Inside(float angle, int sector, float margin)
        {
            float d = angle - StickSpec.Start[sector];
            if (d < 0) d += 360;
            if (d >= 360) d -= 360;
            return d < StickSpec.Width[sector] + margin || d >= 360 - margin;
        }

        public static int Sector(float dx, float dy, int previous, float dead = StickSpec.DeadZone)
        {
            float a = Angle(dx, dy, dead);
            if (a < 0) return -1;
            if (previous >= 0 && previous < StickSpec.SectorCount && Inside(a, previous, StickSpec.Hysteresis)) return previous;
            return Of(a);
        }

        public static int Keys(int sector) => sector >= 0 && sector < StickSpec.SectorCount ? StickSpec.Keys[sector] : 0;
    }
}
