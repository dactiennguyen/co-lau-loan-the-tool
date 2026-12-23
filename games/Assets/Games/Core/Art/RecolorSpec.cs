using System.Collections.Generic;

namespace Games.Core.Art
{
    // docs/app/character-sprites.md#đổi-màu
    public static class RecolorSpec
    {
        public const int RampSize = 256;
        public static readonly IReadOnlyList<uint> HairSource = new uint[] { 0x262640, 0x3A3B59, 0x56566C, 0x77778D, 0xBDC3FF };
        public static readonly IReadOnlyList<uint> SkinSource = new uint[] { 0x963903, 0xFB650E, 0xFC9255, 0xFED3BA, 0xF2F2F2 };
        public const int MainIndex = 3;
        public const float LumaR = 0.299f, LumaG = 0.587f, LumaB = 0.114f;
        public const float AnchorMin = 0.01f, AnchorMax = 0.99f;
    }
}
