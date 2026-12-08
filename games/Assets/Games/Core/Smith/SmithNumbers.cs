using System.Text;
using System.Text.RegularExpressions;

namespace Games.Core.Smith
{
    // docs/app/events/16-upgrade.md#màu-số-trong-bảng-chữ
    /// <summary>
    /// Tô màu số trong bảng chữ bên phải của Pháp sư và Chế tạo (bản làm lại, chủ game 08/12; game gốc để chữ đen): chỉ số đang ở màu
    /// mặc định (trước mọi "|n|" hay sau "|0|") được bọc "|n|…|0|", chữ đã có màu của server giữ nguyên. Tỉ lệ "70%" xanh lá; "đang
    /// có/cần" như "2/2" xanh lá khi đủ, đỏ khi thiếu; số khác ("+8", "Tầng 2", phí) xanh dương. Màu lấy từ <see cref="SmithSpec.TextColors"/>.
    /// </summary>
    public static class SmithNumbers
    {
        const int Default = 0, Red = 1, Forest = 2, Blue = 3;

        // Số không dính chữ/số phía trước (bỏ "M29"), có thể "+" đầu, phân cách nghìn/thập phân, rồi "%" hay "/số".
        static readonly Regex Number = new Regex(@"(?<![\p{L}\p{N}])\+?\d+(?:[.,]\d+)*(?:%|/\d+(?:[.,]\d+)*)?", RegexOptions.Compiled);

        /// <summary>Màu (chỉ số trong <see cref="SmithSpec.TextColors"/>) của một số đã tách.</summary>
        public static int ColorOf(string token)
        {
            if (token.EndsWith("%")) return Forest;
            int slash = token.IndexOf('/');
            if (slash < 0) return Blue;
            return Value(token.Substring(0, slash)) >= Value(token.Substring(slash + 1)) ? Forest : Red;
        }

        static long Value(string s)
        {
            long v = 0;
            foreach (char c in s)
                if (c >= '0' && c <= '9') v = v * 10 + (c - '0');
            return v;
        }

        /// <summary>Chèn "|n|" quanh các số đang ở màu mặc định; chữ không có số trả nguyên.</summary>
        public static string Mark(string text)
        {
            if (string.IsNullOrEmpty(text)) return text ?? "";
            var sb = new StringBuilder();
            int colour = Default, i = 0;
            while (i < text.Length)
            {
                int end = Marker(text, i, out int c);
                if (end < 0) end = NextMarker(text, i + 1);
                else
                {
                    sb.Append(text, i, end - i);
                    colour = c;
                    i = end;
                    continue;
                }
                string run = text.Substring(i, end - i);
                sb.Append(colour == Default ? Number.Replace(run, m => $"|{ColorOf(m.Value)}|{m.Value}|{Default}|") : run);
                i = end;
            }
            return sb.ToString();
        }

        /// <summary>"|n|" hợp lệ ở <paramref name="at"/>: trả chỗ ngay sau nó và màu <paramref name="c"/>; −1 nếu không phải.</summary>
        static int Marker(string text, int at, out int c)
        {
            c = Default;
            if (text[at] != '|') return -1;
            int close = text.IndexOf('|', at + 1);
            if (close <= at + 1 || !int.TryParse(text.Substring(at + 1, close - at - 1), out c) || c < 0 || c >= SmithSpec.TextColors.Count) return -1;
            return close + 1;
        }

        static int NextMarker(string text, int from)
        {
            for (int j = from; j < text.Length; j++)
                if (Marker(text, j, out _) >= 0) return j;
            return text.Length;
        }
    }
}
