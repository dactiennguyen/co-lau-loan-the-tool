using System;
using System.Collections.Generic;
using Games.Core.Common;

namespace Games.Core.Art
{
    public enum RecolorChannel
    {
        Skin = 1,
        Hair = 2,
    }

    public static partial class Recolor
    {
        public static IReadOnlyList<uint> Source(RecolorChannel channel) => channel == RecolorChannel.Hair ? RecolorSpec.HairSource : RecolorSpec.SkinSource;

        public static uint MainColor(RecolorChannel channel) => Source(channel)[RecolorSpec.MainIndex];

        public static float Anchor(RecolorChannel channel) => Luma(MainColor(channel));

        public static float Luma(uint rgb) =>
            (RecolorSpec.LumaR * ((rgb >> 16) & 0xFF) + RecolorSpec.LumaG * ((rgb >> 8) & 0xFF) + RecolorSpec.LumaB * (rgb & 0xFF)) / 255f;

        public static bool Changes(RecolorChannel channel, uint target) => (target & Palette.RgbMask) != MainColor(channel);

        public static bool IsExact(RecolorChannel channel, uint target) => GameRamps.ContainsKey(Key(channel, target & Palette.RgbMask));

        public static uint[] Ramp(RecolorChannel channel, uint target)
        {
            target &= Palette.RgbMask;
            uint[] ramp = new uint[RecolorSpec.RampSize];
            if (GameRamps.TryGetValue(Key(channel, target), out uint[] exact))
            {
                for (int i = 0; i < RecolorSpec.RampSize; i++) ramp[i] = Palette.Opaque | exact[i];
                return ramp;
            }
            return Approximate(target, Anchor(channel));
        }

        public static uint[] Approximate(uint target, float anchor)
        {
            anchor = Math.Max(RecolorSpec.AnchorMin, Math.Min(RecolorSpec.AnchorMax, anchor));
            float r = (target >> 16) & 0xFF, g = (target >> 8) & 0xFF, b = target & 0xFF;
            uint[] ramp = new uint[RecolorSpec.RampSize];
            for (int i = 0; i < RecolorSpec.RampSize; i++)
            {
                float l = i / 255f, cr, cg, cb;
                if (l <= anchor)
                {
                    float k = l / anchor;
                    cr = r * k; cg = g * k; cb = b * k;
                }
                else
                {
                    float k = (l - anchor) / (1 - anchor);
                    cr = r + (255 - r) * k; cg = g + (255 - g) * k; cb = b + (255 - b) * k;
                }
                ramp[i] = Palette.Opaque | (Byte(cr) << 16) | (Byte(cg) << 8) | Byte(cb);
            }
            return ramp;
        }

        static long Key(RecolorChannel channel, uint rgb) => ((long)channel << 32) | rgb;

        static uint Byte(float v) => (uint)Math.Max(0, Math.Min(255, (int)Math.Round(v)));
    }
}
