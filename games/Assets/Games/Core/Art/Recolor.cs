using System;

namespace Games.Core.Art
{
    /// <summary>Kênh đổi màu, đánh số như game (trường <c>a</c> của com.mh.ac.sqb): 1 da, 2 tóc.</summary>
    public enum RecolorChannel
    {
        Skin = 1,
        Hair = 2,
    }

    /// <summary>
    /// Đổi màu tóc và da như game: shader lấy độ sáng Rec.601 của điểm ảnh tra vào một dải 256 màu, chỉ ở vùng trắng
    /// của mặt nạ <c>mN.png</c> (docs/app/character-sprites.md#đổi-màu).
    /// <para>
    /// Dải màu của game: mỗi kênh có 5 màu gốc xếp từ tối đến sáng (<see cref="HairSource"/>, <see cref="SkinSource"/>,
    /// bảng tĩnh của com.mh.ac.sqk) và một mốc chính là màu thứ 4 (chỉ số 3). Màu đích nằm đúng ở độ sáng của mốc chính,
    /// tối dần về đen bên dưới, sáng dần về trắng bên trên. Màu đích trùng mốc chính thì game không đổi màu.
    /// </para>
    /// <para>
    /// Với các màu trong bộ lựa chọn, <see cref="Ramp"/> trả đúng dải do game dựng (đọc bằng Frida, Recolor.GameRamps.cs).
    /// Màu khác dùng bản xấp xỉ: nội suy tuyến tính đen → màu đích (ở mốc chính) → trắng. Bản xấp xỉ cùng mốc với game
    /// nhưng chưa có sắc nhẹ của màu gốc mà game giữ lại ở vùng tối.
    /// </para>
    /// </summary>
    public static partial class Recolor
    {
        public const int RampSize = 256;

        /// <summary>5 màu gốc của tóc, tối đến sáng (com.mh.ac.sqk.a(2)).</summary>
        public static readonly uint[] HairSource = { 0x262640, 0x3A3B59, 0x56566C, 0x77778D, 0xBDC3FF };

        /// <summary>5 màu gốc của da, tối đến sáng (com.mh.ac.sqk.a(1)).</summary>
        public static readonly uint[] SkinSource = { 0x963903, 0xFB650E, 0xFC9255, 0xFED3BA, 0xF2F2F2 };

        /// <summary>Chỉ số mốc chính trong bảng màu gốc (com.mh.ac.sqk.b(kênh) = 3 ở cả hai kênh).</summary>
        public const int MainIndex = 3;

        public static uint[] Source(RecolorChannel channel) => channel == RecolorChannel.Hair ? HairSource : SkinSource;

        /// <summary>Màu gốc chính của kênh: tóc 77778D, da FED3BA.</summary>
        public static uint MainColor(RecolorChannel channel) => Source(channel)[MainIndex];

        /// <summary>Độ sáng (0–1) nơi game đặt màu đích: độ sáng của màu gốc chính.</summary>
        public static float Anchor(RecolorChannel channel) => Luma(MainColor(channel));

        /// <summary>Độ sáng Rec. 601 (0–1) của một màu (A bị bỏ qua), như trong shader.</summary>
        public static float Luma(uint rgb) =>
            (0.299f * ((rgb >> 16) & 0xFF) + 0.587f * ((rgb >> 8) & 0xFF) + 0.114f * (rgb & 0xFF)) / 255f;

        /// <summary>Có cần đổi màu không: game bỏ qua khi màu đích trùng màu gốc chính.</summary>
        public static bool Changes(RecolorChannel channel, uint target) => (target & 0xFFFFFF) != MainColor(channel);

        /// <summary>Có dải màu chính xác do game dựng cho màu này không.</summary>
        public static bool IsExact(RecolorChannel channel, uint target) => GameRamps.ContainsKey(Key(channel, target & 0xFFFFFF));

        /// <summary>Dải 256 màu ARGB (đục) cho màu đích <paramref name="target"/> trên kênh <paramref name="channel"/>.</summary>
        public static uint[] Ramp(RecolorChannel channel, uint target)
        {
            target &= 0xFFFFFF;
            var ramp = new uint[RampSize];
            if (GameRamps.TryGetValue(Key(channel, target), out uint[] exact))
            {
                for (int i = 0; i < RampSize; i++) ramp[i] = 0xFF000000u | exact[i];
                return ramp;
            }
            return Approximate(target, Anchor(channel));
        }

        /// <summary>Đen → màu đích ở độ sáng <paramref name="anchor"/> → trắng, nội suy tuyến tính trên RGB.</summary>
        public static uint[] Approximate(uint target, float anchor)
        {
            anchor = Math.Max(0.01f, Math.Min(0.99f, anchor));
            float r = (target >> 16) & 0xFF, g = (target >> 8) & 0xFF, b = target & 0xFF;
            var ramp = new uint[RampSize];
            for (int i = 0; i < RampSize; i++)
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
                ramp[i] = 0xFF000000u | (Byte(cr) << 16) | (Byte(cg) << 8) | Byte(cb);
            }
            return ramp;
        }

        static long Key(RecolorChannel channel, uint rgb) => ((long)channel << 32) | rgb;

        static uint Byte(float v) => (uint)Math.Max(0, Math.Min(255, (int)Math.Round(v)));
    }
}
