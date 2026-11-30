using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuicommoncharacterpreviewcs
    public static class CharacterPreviewSpec
    {
        public static class Parts
        {
            public static readonly Vector2 BodySize = new Vector2(150, 190), BodyPos = new Vector2(0, -110);
            public static readonly Vector2 HairBackSize = new Vector2(190, 190), HairBackPos = new Vector2(0, 70);
            public static readonly Vector2 HeadSize = new Vector2(160, 160), HeadPos = new Vector2(0, 60);
            public static readonly Vector2 HairTopSize = new Vector2(170, 60), HairTopPos = new Vector2(0, 120);
            public static readonly Vector2 EyeSize = new Vector2(18, 22);
            public static readonly Vector2 EyeLPos = new Vector2(-30, 60), EyeRPos = new Vector2(30, 60);
            public static readonly Vector2 MouthSize = new Vector2(34, 8), MouthPos = new Vector2(0, 20);
        }

        public static class Colors
        {
            public const int FemaleGender = 1;
            public static readonly Color ClothFemale = new Color(0.62f, 0.3f, 0.45f);
            public static readonly Color ClothMale = new Color(0.25f, 0.3f, 0.45f);
            public const float ClothMix = 0.75f;
            public static readonly Color Eye = new Color(0.12f, 0.1f, 0.1f);
            public static readonly Color Mouth = new Color(0.55f, 0.25f, 0.25f);
        }

        public static class Face
        {
            public const float EyeY = 60;
            public const float MouthHeight = 8;
            public static readonly float[] Spread = { 30, 26, 34, 28 };
            public static readonly Vector2[] EyeSize = { new Vector2(18, 22), new Vector2(22, 14), new Vector2(16, 26), new Vector2(20, 20) };
            public static readonly float[] MouthWidth = { 34, 24, 40, 18 };
        }

        public static class Hair
        {
            public static readonly Vector2[] BackSize = { new Vector2(190, 190), new Vector2(176, 176), new Vector2(200, 260), new Vector2(210, 150), new Vector2(0, 0) };
            public static readonly Vector2[] BackPos = { new Vector2(0, 70), new Vector2(0, 66), new Vector2(0, 30), new Vector2(0, 90), Vector2.zero };
            public static readonly Vector2[] TopSize = { new Vector2(170, 60), new Vector2(150, 40), new Vector2(176, 70), new Vector2(120, 90), new Vector2(160, 30) };
            public static readonly Vector2[] TopPos = { new Vector2(0, 120), new Vector2(0, 128), new Vector2(0, 118), new Vector2(0, 140), new Vector2(0, 134) };
        }
    }
}
