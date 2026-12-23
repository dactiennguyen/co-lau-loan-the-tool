using System;
using System.Globalization;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Text;
using FarmWindow = Games.Core.AutoFarm.AutoFarmSpec.Window;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác
    /// <summary>
    /// Phần "Thứ tự ưu tiên ăn quân" của cửa sổ Tự động (<c>com.g.b.sqp</c>, <c>com.mh.a.sqs</c>) và ô % bình máu: chạm chọn,
    /// dời, mặc định, dòng trạng thái, chuỗi lưu <c>auto_piece_priority</c>.
    /// </summary>
    public static class AutoPieces
    {
        /// <summary>Bản chép của <see cref="AutoPlaySpec.DefaultPieceOrder"/>.</summary>
        public static int[] Default() => AutoPlaySpec.DefaultPieceOrder.Copy();

        /// <summary><c>com.g.b.sqt</c> 0x27d6644: <c>f = (f == i) ? −1 : i</c>, chạm lại quân đang chọn thì bỏ chọn.</summary>
        public static int Tap(int chosen, int i) => chosen == i ? -1 : i;

        /// <summary><c>sqs.a(f, ±1)</c> 0x1a16854: đổi chỗ với ô kề, trả vị trí mới; ở đầu/cuối thì không đổi (trả lại <paramref name="chosen"/>).
        /// Chưa chọn (<c>−1</c>) thì không làm gì, cửa sổ báo <see cref="W.PickPieceFirst"/>.</summary>
        public static int Move(int[] order, int chosen, int d)
        {
            if (order == null || chosen < 0 || chosen >= order.Length) return chosen;
            int to = chosen + d;
            if (to < 0 || to >= order.Length) return chosen;
            (order[chosen], order[to]) = (order[to], order[chosen]);
            return to;
        }

        /// <summary><c>sqs.b()</c> 0x1a181f4 (1.2.0 <c>sqt.b()</c> 0x1a8ead8): thứ tự bằng <c>h</c>, hai ô đầu đang tích và ô "Ăn hàng 4, 5
        /// trước khi dùng kỹ năng" (<c>m</c>) không tích.</summary>
        public static bool IsDefault(int[] order, bool rows45, bool heart, bool beforeSkill = false)
        {
            if (!rows45 || !heart || beforeSkill || order == null || order.Length != AutoPlaySpec.DefaultPieceOrder.Count) return false;
            for (int i = 0; i < order.Length; i++)
                if (order[i] != AutoPlaySpec.DefaultPieceOrder[i]) return false;
            return true;
        }

        /// <summary><c>sqs.reset()</c> 0x1a1771c: thứ tự = <c>h</c>, <c>k = l = true</c>.</summary>
        public static void Reset(int[] order, out bool rows45, out bool heart) => Reset(order, out rows45, out heart, out _);

        /// <summary>1.2.0 <c>sqt.reset()</c> 0x1a8de78: thêm <c>m = false</c>.</summary>
        public static void Reset(int[] order, out bool rows45, out bool heart, out bool beforeSkill)
        {
            AutoPlaySpec.DefaultPieceOrder.CopyTo(order, Math.Min(order.Length, AutoPlaySpec.DefaultPieceOrder.Count));
            rows45 = heart = true;
            beforeSkill = false;
        }

        /// <summary>Dòng trạng thái (<c>sqp.c()</c> 0x27db9ec).</summary>
        public static string State(int[] order, int chosen, bool rows45, bool heart, string[] names, bool beforeSkill = false) =>
            chosen >= 0 ? L.F("auto.pieces.chosen", ("name", names[order[chosen]]), ("rank", chosen + 1))
            : IsDefault(order, rows45, heart, beforeSkill) ? FarmWindow.DefaultOrderText : FarmWindow.CustomOrderText;

        /// <summary><c>sqs.d()</c> 0x1a19d44: <c>o=0,1,2,3,5,4,70;e=1;h=1</c> (bản làm lại ghi mã quân 0…6).</summary>
        public static string Write(int[] order, bool rows45, bool heart) =>
            "o=" + string.Join(",", order) + ";e=" + (rows45 ? "1" : "0") + ";h=" + (heart ? "1" : "0");

        /// <summary>1.2.0 <c>sqt.d()</c> 0x1a907bc: thêm <c>;s=</c> + ô "Ăn hàng 4, 5 trước khi dùng kỹ năng".</summary>
        public static string Write(int[] order, bool rows45, bool heart, bool beforeSkill) =>
            Write(order, rows45, heart) + ";s=" + (beforeSkill ? "1" : "0");

        /// <summary><c>sqs.a(String)</c>: từng khoá riêng, khoá thiếu giữ mặc định (<c>"e=0"</c> → thứ tự mặc định, <c>k</c> tắt,
        /// <c>l</c> bật; rỗng hay <c>"zzz"</c> → mặc định cả ba, <c>ui/prefs2.out</c>); <c>o</c> sai (thiếu, lặp, mã lạ) thì thứ tự
        /// mặc định. Trả true khi đọc được thứ tự.</summary>
        public static bool Read(string text, int[] order, out bool rows45, out bool heart) => Read(text, order, out rows45, out heart, out _);

        /// <summary>1.2.0 <c>sqt.a(String)</c> 0x1a92518: thêm khoá <c>s=</c> (<c>"1"</c> là tích); thiếu thì tắt (chuỗi của 1.1.2).</summary>
        public static bool Read(string text, int[] order, out bool rows45, out bool heart, out bool beforeSkill)
        {
            Reset(order, out rows45, out heart, out beforeSkill);
            if (string.IsNullOrEmpty(text)) return false;
            bool read = false;
            foreach (string part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq < 0) continue;
                string k = part.Substring(0, eq), v = part.Substring(eq + 1);
                if (k == "o" && Order(v, order.Length) is int[] o)
                {
                    Array.Copy(o, order, o.Length);
                    read = true;
                }
                else if (k == "e") rows45 = v == "1";
                else if (k == "h") heart = v == "1";
                else if (k == "s") beforeSkill = v == "1";
            }
            return read;
        }

        static int[]? Order(string v, int n)
        {
            string[] p = v.Split(',');
            if (p.Length != n) return null;
            var o = new int[n];
            var seen = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (!int.TryParse(p[i], NumberStyles.None, CultureInfo.InvariantCulture, out int k) || k >= n || seen[k]) return null;
                seen[k] = true;
                o[i] = k;
            }
            return o;
        }

        /// <summary>Ô % chỉ nhận chữ số (<c>com.g.b.sqb.acceptChar</c> 0x27948b8).</summary>
        public static bool PotionChar(char c) => c >= '0' && c <= '9';

        /// <summary><c>sqa.a(String, 30)</c> 0x27b33b4 rồi <c>sqc.a(int)</c> 0x19d1b64: trim, rỗng thì <paramref name="empty"/> (game gốc 30), còn lại kẹp 1…100.</summary>
        public static int PotionPct(string text, int empty = FarmWindow.PotionEmpty)
        {
            string? t = text?.Trim();
            if (string.IsNullOrEmpty(t)) return empty;
            if (!long.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out long v)) return empty;
            return (int)Math.Max(FarmWindow.PotionMin, Math.Min(FarmWindow.PotionMax, v));
        }

        /// <summary>Hai ô "tối thiểu", "tối đa" số bình mỗi trận: rỗng thì mặc định (tối đa: <paramref name="emptyMax"/>), rồi kẹp
        /// (<see cref="AutoPlaySpec.PotionCount.Clamp"/>).</summary>
        public static (int min, int max) PotionCount(string min, string max, int emptyMax = AutoPlaySpec.PotionCount.DefaultMax)
        {
            int Read(string text, int empty) =>
                int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int v) ? v : empty;
            return AutoPlaySpec.PotionCount.Clamp(Read(min, AutoPlaySpec.PotionCount.DefaultMin), Read(max, emptyMax));
        }
    }
}
