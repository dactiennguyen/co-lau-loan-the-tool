using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>Màu và cách vẽ hiệu ứng vũ khí +17…+20. docs/app/character-sprites.md#vũ-khí-17-20</summary>
    public static class WeaponBlazeViewSpec
    {
        public const string ArtResource = "WeaponBlazeArt";
        public const string RimColorProperty = "_RimColor", WideColorProperty = "_WideColor", BandColorProperty = "_BandColor";

        /// <summary>Một mức nóng của lửa: vẽ mọi lưỡi ở mức này rồi mới tới mức sau.</summary>
        public readonly struct HeatBand
        {
            public readonly float From, Soft;
            public readonly Color Color;
            public HeatBand(float from, float soft, Color color) => (From, Soft, Color) = (from, soft, color);
        }

        public sealed class Palette
        {
            public IReadOnlyList<HeatBand> Flame;
            public Color Halo, Rim, Wide, Band, Ember, Impact;
        }

        static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);

        /// <summary>Theo thứ tự <see cref="Games.Core.Art.WeaponFxSpec.Elements"/>: lửa, sét, băng.</summary>
        public static readonly IReadOnlyList<Palette> Palettes = new[]
        {
            new Palette
            {
                Flame = new[] { new HeatBand(.10f, .10f, C(1, .30f, .03f, .94f)), new HeatBand(.27f, .09f, C(1, .54f, .06f)), new HeatBand(.46f, .10f, C(1, .81f, .22f)), new HeatBand(.67f, .11f, C(1, .97f, .68f)) },
                Halo = C(1, .50f, .10f, .34f), Rim = C(1, .90f, .55f, .95f), Wide = C(1, .40f, .10f, .80f), Band = C(1, .95f, .78f, .9f), Ember = C(1, .62f, .14f), Impact = C(1, .56f, .16f),
            },
            new Palette
            {
                Flame = new[] { new HeatBand(.10f, .10f, C(.30f, .13f, .95f, .94f)), new HeatBand(.27f, .09f, C(.44f, .34f, 1)), new HeatBand(.46f, .10f, C(.66f, .64f, 1)), new HeatBand(.67f, .11f, C(.93f, .95f, 1)) },
                Halo = C(.42f, .24f, 1, .34f), Rim = C(.86f, .86f, 1, .95f), Wide = C(.40f, .24f, 1, .80f), Band = C(.94f, .94f, 1, .9f), Ember = C(.66f, .58f, 1), Impact = C(.55f, .40f, 1),
            },
            new Palette
            {
                Flame = new[] { new HeatBand(.10f, .10f, C(.04f, .46f, .90f, .94f)), new HeatBand(.27f, .09f, C(.12f, .68f, .98f)), new HeatBand(.46f, .10f, C(.45f, .86f, 1)), new HeatBand(.67f, .11f, C(.90f, .99f, 1)) },
                Halo = C(.12f, .62f, 1, .32f), Rim = C(.84f, .97f, 1, .95f), Wide = C(.10f, .58f, 1, .80f), Band = C(.94f, 1, 1, .9f), Ember = C(.55f, .90f, 1), Impact = C(.35f, .80f, 1),
            },
        };

        public static readonly Color Bolt = C(.36f, .17f, .96f), BoltGlow = C(.38f, .17f, 1, .78f), BodyLight = C(.46f, .30f, 1);
        public const float BoltEdge = 4.2f, BoltEdgeFloor = 0.35f, BoltFullWidth = 2.2f, BoltGlowRadius = 19;
        public const int BoltGlowStep = 4;
        public const float BodyLightX = 78, BodyLightY = 106, BodyLightRest = 0.14f, BodyLightFlash = 0.56f;

        public static readonly IReadOnlyList<float> TongueRows = new float[] { -1, -0.7f, 0, 0.12f, 0.26f, 0.42f, 0.58f, 0.74f, 0.88f, 1 };
        public const int HaloBlobs = 4, Embers = 12, SlashEmbers = 22, ImpactRays = 9, CrescentStrips = 14;
        public const float HaloRadius = 66;
        public const float SoftMiddle = 0.5f, SoftHalf = 0.5f;
    }
}
