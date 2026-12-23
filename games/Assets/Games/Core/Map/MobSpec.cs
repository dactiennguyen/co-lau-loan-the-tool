using System.Collections.Generic;
using Games.Core.Common;

namespace Games.Core.Map
{
    // docs/app/map-entities.md#quái-sqkf-sqkg
    public static class MobSpec
    {
        // docs/app/battle-transition.md#quái-khi-trúng
        public static class Fight
        {
            public const int Action = 1;
        }

        // docs/app/events/06-map-mobs.md
        public static class Walker
        {
            public static readonly IReadOnlyList<int> DirX = new int[] { 0, 0, -1, 1 };
            public const int DirLeft = 2, DirRight = 3;
            public const int HitboxTrim = 18;
            public const int RowLift = 7;
            public const int SpeedMin = 2, SpeedMax = 4;
            /// <summary>Đường ngắn hơn chừng này ô thì quái (hộp rộng tới hơn một ô) không đi qua lại được.</summary>
            public const int MinRun = 2;
        }

        // docs/app/map-entities.md#quái-sqkf-sqkg
        public static class Label
        {
            public const int SpriteDrop = 3;
            public const int IconSize = 15, IconGap = 2;
            public const int Line = 15;
            public const int LinePad = 2;
            public const int Height = Line + LinePad;
            public const int LabelLift = 3;
            public const int LabelOffset = SpriteDrop - (LabelLift + Height / 2);
            public const string BoxImage = "ui/x1/dim_plate.png";
            public const int BoxInset = 4;
            public const float BoxAlpha = 77 / 255f;
            public const int MaxElement = 5;
            public const int BlobSheet = 9000;
            public const int BlobMaxIcon = 2;
        }

        // docs/app/map-entities.md#quái-sqkf-sqkg
        public static class NameColor
        {
            public const uint White = Palette.Opaque | Palette.Name.White;
            public const uint Red = Palette.Opaque | Palette.Name.Red;
            public const uint Gold = Palette.Opaque | Palette.Name.Gold;
            public const uint Cyan = Palette.Opaque | Palette.Name.Cyan;
            public const int RedKind = 1, GoldKind = 2;
            public const int CyanLevelGap = 5;
        }
    }
}
