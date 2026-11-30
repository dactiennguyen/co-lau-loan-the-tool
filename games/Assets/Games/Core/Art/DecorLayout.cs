using System;
using Games.Core.Specs;

namespace Games.Core.Art
{
    public static class DecorLayout
    {
        public static int Scaled(int n) => (int)Math.Floor(n * AuraSpec.ScaledNumerator / AuraSpec.ScaledDenominator);

        public static (int x, int y) AuraOffset(bool flipped, int sheetScale)
        {
            int half = SpriteSpec.CanvasHeight / sheetScale;
            return (Scaled(flipped ? AuraSpec.OffsetXFlipped : AuraSpec.OffsetX) * sheetScale, half / AuraSpec.OffsetYDivisor * sheetScale);
        }
    }
}
