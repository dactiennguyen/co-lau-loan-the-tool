using System;
using System.Collections.Generic;
using System.Globalization;

namespace Games.Core.Art
{
    // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U12)
    /// <summary>
    /// Rộng một dòng chữ như <c>GlyphLayout.setText</c> của libGDX đo bằng phông BMFont (<c>.fnt</c> dạng chữ, như
    /// <c>msdf/chelthm.fnt</c>): ký tự đầu <c>−xoffset·s − padLeft·s</c>, giữa <c>xadvance·s</c>, cuối
    /// <c>(width + xoffset)·s − padRight·s</c>, với <c>s = cỡ / size</c> của dòng <c>info</c>. Ký tự không có trong phông bị bỏ qua.
    /// Cùng cách tính với <c>captures/evidence-auto-original/ui/fontw.py</c>.
    /// </summary>
    public sealed class BmFontWidth
    {
        struct Glyph
        {
            public int XOffset, XAdvance, Width;
        }

        readonly Dictionary<int, Glyph> _glyphs = new Dictionary<int, Glyph>();
        int _size = 1, _padRight, _padLeft;

        public int Size => _size;

        public static BmFontWidth Parse(string fnt)
        {
            var f = new BmFontWidth();
            if (string.IsNullOrEmpty(fnt)) return f;
            foreach (string raw in fnt.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.StartsWith("info ", StringComparison.Ordinal))
                {
                    if (Field(line, "size") is string size && int.TryParse(size, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n != 0)
                        f._size = Math.Abs(n);
                    if (Field(line, "padding") is string pad)
                    {
                        string[] p = pad.Split(',');
                        if (p.Length == 4)
                        {
                            int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out f._padRight);
                            int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out f._padLeft);
                        }
                    }
                }
                else if (line.StartsWith("char ", StringComparison.Ordinal))
                {
                    int id = Int(line, "id");
                    f._glyphs[id] = new Glyph { XOffset = Int(line, "xoffset"), XAdvance = Int(line, "xadvance"), Width = Int(line, "width") };
                }
            }
            return f;
        }

        /// <summary>Rộng (đơn vị stage) của <paramref name="text"/> ở cỡ <paramref name="fontSize"/>.</summary>
        public float Width(string text, float fontSize)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            float s = fontSize / _size;
            float w = 0;
            bool first = true;
            Glyph last = default;
            foreach (char ch in text)
            {
                if (!_glyphs.TryGetValue(ch, out Glyph g)) continue;
                w += first ? -g.XOffset * s - _padLeft * s : last.XAdvance * s;
                first = false;
                last = g;
            }
            if (!first) w += (last.Width + last.XOffset) * s - _padRight * s;
            return w;
        }

        public bool Has(char ch) => _glyphs.ContainsKey(ch);

        static int Int(string line, string key) =>
            Field(line, key) is string v && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0;

        static string? Field(string line, string key)
        {
            string k = " " + key + "=";
            int at = line.IndexOf(k, StringComparison.Ordinal);
            if (at < 0) return null;
            int start = at + k.Length, end = line.IndexOf(' ', start);
            string v = end < 0 ? line.Substring(start) : line.Substring(start, end - start);
            return v.Trim('"');
        }
    }
}
