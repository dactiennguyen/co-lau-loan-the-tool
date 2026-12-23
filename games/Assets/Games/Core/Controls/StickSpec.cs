using System.Collections.Generic;

namespace Games.Core.Controls
{
    // docs/app/events/06-map-mobs.md#toạ-độ-và-di-chuyển
    public static class StickSpec
    {
        public const int Up = 1, Down = 2, Left = 4, Right = 8;
        public const float DeadZone = 0.2f;
        public const float Hysteresis = 8f;
        public const int SectorCount = 8;
        public static readonly IReadOnlyList<float> Start = new float[] { 330, 30, 70, 110, 150, 210, 250, 290 };
        public static readonly IReadOnlyList<float> Width = new float[] { 60, 40, 40, 40, 60, 40, 40, 40 };
        public static readonly IReadOnlyList<int> Keys = new int[] { Right, Right | Up, Up, Left | Up, Left, Left | Down, Down, Right | Down };

        public const float DefaultDeadZone = 0.15f;
        public const float Diagonal = 0.70710678f;
    }
}
