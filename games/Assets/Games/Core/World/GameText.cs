using System;
using System.Text;
using Games.Core.Specs;

namespace Games.Core.World
{
    public static class GameText
    {
        public static string Grouped(long value, string separator)
        {
            if (value < GameTextSpec.GroupFrom) return value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string digits = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var sb = new StringBuilder();
            int head = digits.Length % GameTextSpec.Group;
            if (head > 0) sb.Append(digits, 0, head);
            for (int i = head; i < digits.Length; i += GameTextSpec.Group)
            {
                if (sb.Length > 0) sb.Append(separator);
                sb.Append(digits, i, GameTextSpec.Group);
            }
            return sb.ToString();
        }

        public static string Shorten(string text, Func<string, int> textWidth, Func<char, int> charWidth, int maxWidth)
        {
            if (string.IsNullOrEmpty(text) || textWidth(text) <= maxWidth) return text ?? "";
            int sum = 0, n = 0;
            while (n < text.Length && sum + charWidth(text[n]) < maxWidth) sum += charWidth(text[n++]);
            char[] chars = text.Substring(0, n).ToCharArray();
            for (int i = Math.Max(0, n - GameTextSpec.Dots); i < n; i++) chars[i] = GameTextSpec.Dot;
            return new string(chars);
        }
    }
}
