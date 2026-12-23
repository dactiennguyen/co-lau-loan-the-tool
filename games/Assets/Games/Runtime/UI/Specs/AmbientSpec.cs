using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Hạt bay trên bản đồ (không có ở game gốc, docs/remake/map-art.md#hạt-bay): chỉ bản đồ có dòng ở đây mới có lớp hạt.
    /// Lớp nằm sau nền gần, trước đất (MapView). Đơn vị: stage (1068 × 500 ngang), giây.
    /// </summary>
    public static class AmbientSpec
    {
        public sealed class Group
        {
            /// <summary>Số hạt trên 1000 × 1000 đơn vị màn.</summary>
            public float Density;
            /// <summary>Hai màu, mỗi hạt lấy một màu giữa hai màu này.</summary>
            public Color32 ColorA, ColorB;
            /// <summary>Đường kính (đơn vị stage).</summary>
            public float SizeMin, SizeMax;
            /// <summary>Tốc độ rơi (dương: xuống; âm: bay lên), đơn vị/giây.</summary>
            public float FallMin, FallMax;
            /// <summary>Gió ngang đều, đơn vị/giây (âm: sang trái).</summary>
            public float Wind;
            /// <summary>Đung đưa ngang: biên độ (đơn vị) và tần số (vòng/giây).</summary>
            public float Sway, SwayHz;
            /// <summary>Hạt trôi theo camera: 0 = dính màn, 1 = dính đất (nền gần là 0.29).</summary>
            public float Parallax;
            /// <summary>Nhấp nháy độ đậm (0 = không), tần số vòng/giây.</summary>
            public float Flicker, FlickerHz;
            /// <summary>Mép chấm: từ 0.5 trở lên dùng chấm mờ dần từ tâm, dưới 0.5 dùng chấm mép gọn.</summary>
            public float Soft;
        }

        /// <summary>Tràn ra ngoài màn mỗi phía để hạt quấn vòng không hiện ra giữa màn.</summary>
        public const float Margin = 24;
        public const int DotTexture = 32;
        public const int MaxPerGroup = 300;

        static readonly IReadOnlyList<Group> Snow = new[]
        {
            // tuyết nhỏ ở xa: chậm, trôi ít
            new Group { Density = 240, ColorA = new Color32(255, 255, 255, 200), ColorB = new Color32(226, 240, 255, 180),
                SizeMin = 6f, SizeMax = 9f, FallMin = 14, FallMax = 22, Wind = -4, Sway = 6, SwayHz = 0.22f,
                Parallax = 0.38f, Soft = 0.55f },
            // bông to gần hơn: nhanh hơn, trôi nhiều hơn
            new Group { Density = 80, ColorA = new Color32(255, 255, 255, 240), ColorB = new Color32(236, 246, 255, 225),
                SizeMin = 11f, SizeMax = 15f, FallMin = 26, FallMax = 38, Wind = -7, Sway = 10, SwayHz = 0.16f,
                Parallax = 0.55f, Soft = 0.45f },
        };

        static readonly IReadOnlyList<Group> Ash = new[]
        {
            // tàn lửa: chấm cam vàng bay lên, nhấp nháy
            new Group { Density = 110, ColorA = new Color32(255, 214, 90, 245), ColorB = new Color32(255, 128, 40, 235),
                SizeMin = 7f, SizeMax = 11f, FallMin = -30, FallMax = -16, Wind = 5, Sway = 9, SwayHz = 0.3f,
                Parallax = 0.5f, Flicker = 0.45f, FlickerHz = 0.9f, Soft = 0.35f },
            // tro: chấm xám nâu rơi chậm
            new Group { Density = 130, ColorA = new Color32(96, 80, 82, 200), ColorB = new Color32(150, 132, 128, 185),
                SizeMin = 6f, SizeMax = 9f, FallMin = 8, FallMax = 15, Wind = 4, Sway = 8, SwayHz = 0.18f,
                Parallax = 0.4f, Soft = 0.5f },
        };

        /// <summary>Các nhóm hạt của bản đồ, null: bản đồ không có hạt bay.</summary>
        public static IReadOnlyList<Group> For(int mapId) => mapId switch
        {
            30 => Snow,   // M30 Tuyết Lĩnh
            31 => Ash,    // M31 Hỏa Diệm Sơn
            _ => null,
        };
    }
}
