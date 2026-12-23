using System;
using System.Collections.Generic;
using Games.Core.Common;

namespace Games.Core.Profile
{
    /// <summary>
    /// Màu tô của một ô màu trong cửa sổ Ngoại hình, tính từ bảng màu của lựa chọn như game gốc 1.2.1 (<c>com.mh.ad.sqf.a(sqeh, loại)</c>
    /// 0x22d9104): xếp bảng theo độ sáng (299R + 587G + 114B) / 1000; tóc lấy trung bình nửa tối hơn, (n + 1) / 2 màu; da bỏ các màu sáng
    /// hơn <see cref="SkinBrightest"/> (giữ ít nhất một) rồi lấy trung bình phần còn lại. Bảng rỗng: xám <see cref="Empty"/>.
    /// </summary>
    public static class LookSwatch
    {
        public const uint Empty = 0x808080;
        public const int SkinBrightest = 225;

        public static int Luminance(uint rgb) => (int)((299 * ((rgb >> 16) & 0xFF) + 587 * ((rgb >> 8) & 0xFF) + 114 * (rgb & 0xFF)) / 1000);

        /// <summary>Màu RGB (không kèm alpha) của ô; <paramref name="hair"/>: hàng Màu tóc, ngược lại Màu da.</summary>
        public static uint Fill(IReadOnlyList<uint> palette, bool hair)
        {
            if (palette == null || palette.Count == 0) return Empty;
            var sorted = new List<uint>(palette.Count);
            foreach (uint c in palette) sorted.Add(c & Palette.RgbMask);
            sorted.Sort((a, b) => Luminance(a).CompareTo(Luminance(b)));
            int take;
            if (hair) take = (sorted.Count + 1) / 2;
            else
            {
                take = sorted.Count;
                while (take > 1 && Luminance(sorted[take - 1]) > SkinBrightest) take--;
            }
            long r = 0, g = 0, b = 0;
            for (int i = 0; i < take; i++)
            {
                r += (sorted[i] >> 16) & 0xFF;
                g += (sorted[i] >> 8) & 0xFF;
                b += sorted[i] & 0xFF;
            }
            return (uint)(r / take << 16 | g / take << 8 | b / take);
        }
    }
}
