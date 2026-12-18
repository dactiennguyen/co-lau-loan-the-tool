using System;
using System.Collections.Generic;
using Games.Core.Lucky;
using Games.Core.Spend;
using Games.Core.Text;

namespace Games.Core.Snow
{
    /// <summary>Chữ, số hộp chế được và tiến độ mốc của cửa sổ Sự kiện Noel, tính từ SnowInfo (docs/app/hud-windows.md#sự-kiện-noel).</summary>
    public static class SnowBoard
    {
        /// <summary>Số hộp nhiều nhất của một lần chế, cùng số với server (<c>snow::config::CRAFT_MAX</c>).</summary>
        public const int CraftMax = 1000;

        /// <summary>Người Tuyết có 5 hình, từ đống tuyết (0) tới lúc xong (4).</summary>
        public const int LastStage = 4;

        /// <summary>Có mốc nhận được: chấm đỏ của thẻ và nút Nhận tất cả.</summary>
        public static bool Ready(IReadOnlyList<SpendMilestone> rows)
        {
            foreach (SpendMilestone m in rows)
                if (m.Status == 1) return true;
            return false;
        }

        /// <summary>Có mốc hộp nhận được ở bảng nào đó.</summary>
        public static bool Ready(IReadOnlyList<SnowBoxTable> tables)
        {
            foreach (SnowBoxTable t in tables)
                if (Ready(t.Rows)) return true;
            return false;
        }

        /// <summary>Tên bảng mốc hộp: tên hộp theo công thức, 0 là mọi hộp.</summary>
        public static string BoxName(SnowInfo i, uint item)
        {
            if (item == 0) return L.T("snow.text.all_boxes");
            foreach (SnowRecipe r in i.Recipes)
                if (r.ItemId == item) return r.Name;
            return L.F("snow.text.box_id", ("id", item));
        }

        /// <summary>Số hộp chế được từ túi, nhiều nhất <see cref="CraftMax"/>; <paramref name="have"/>: số món (mã server) đang có,
        /// <paramref name="money"/>: tiền đang có theo loại của phí, <paramref name="limit"/>: giới hạn cả đợt của hộp này (null: không có).</summary>
        public static int Craftable(SnowRecipe r, Func<uint, long> have, Func<int, long> money, SnowLimit? limit = null)
        {
            long n = limit is SnowLimit l ? Math.Min(CraftMax, l.Left) : CraftMax;
            foreach (LuckyCard m in r.Materials)
                if (m.Quantity > 0) n = Math.Min(n, have(m.ItemId) / m.Quantity);
            if (r.Fee > 0) n = Math.Min(n, money(r.Currency) / Long(r.Fee));
            return (int)Math.Max(0, n);
        }

        /// <summary>Giới hạn chế cả đợt của hộp <paramref name="item"/>; null khi không giới hạn.</summary>
        public static SnowLimit? Limit(IReadOnlyList<SnowLimit> limits, uint item)
        {
            foreach (SnowLimit l in limits)
                if (l.ItemId == item) return l;
            return null;
        }

        /// <summary>Hình Người Tuyết theo số mốc đắp đã đạt: chưa đạt mốc nào là 0, đạt hết là <see cref="LastStage"/>.</summary>
        public static int Stage(SnowInfo i)
        {
            int n = i.BuildRows.Count, reached = 0;
            foreach (SpendMilestone m in i.BuildRows)
                if (i.Built >= m.Need) reached++;
            if (reached == 0) return 0;
            return reached == n ? LastStage : Math.Min(LastStage - 1, (reached * LastStage + n - 1) / n);
        }

        /// <summary>Mốc thấp nhất chưa đủ; null khi đã đạt mọi mốc.</summary>
        static SpendMilestone? Next(IReadOnlyList<SpendMilestone> rows, uint total)
        {
            foreach (SpendMilestone m in rows)
                if (total < m.Need) return m;
            return null;
        }

        /// <summary>Phần đầy của thanh tiến độ (0–1) tới mốc kế tiếp.</summary>
        public static float Progress(IReadOnlyList<SpendMilestone> rows, uint total)
        {
            SpendMilestone? next = Next(rows, total);
            return next == null ? 1 : (float)((double)total / next.Need);
        }

        /// <summary>"120 / 200", hay đã đạt mọi mốc.</summary>
        public static string BarLine(IReadOnlyList<SpendMilestone> rows, uint total)
        {
            SpendMilestone? next = Next(rows, total);
            return next == null ? L.T("snow.text.all_reached") : L.F("snow.text.progress", ("n", LuckyBoard.Amount(total)), ("need", LuckyBoard.Amount(next.Need)));
        }

        /// <summary>Giờ hết sự kiện (giờ Việt Nam) và còn bao lâu; đã hết thì giờ đóng hẳn.</summary>
        public static string TimeLine(SnowInfo i, DateTimeOffset now)
        {
            long at = Long(i.Running ? i.EndMs : i.CloseMs);
            return L.F(i.Running ? "snow.text.ends" : "snow.text.cleanup", ("time", LuckyBoard.VnTime(at)), ("left", SpendBoard.Left(at - now.ToUnixTimeMilliseconds())));
        }

        /// <summary>Món nhặt để dùng trong sự kiện (nguyên liệu của mọi công thức, Hoa Tuyết, Khối Tuyết): tự nhặt luôn lấy.</summary>
        public static bool Collects(SnowInfo i, uint item)
        {
            if (!i.Running || item == 0) return false;
            if (item == i.SnowItem || item == i.Token.ItemId) return true;
            foreach (SnowRecipe r in i.Recipes)
                foreach (LuckyCard m in r.Materials)
                    if (m.ItemId == item) return true;
            return false;
        }

        static long Long(ulong v) => (long)Math.Min(v, long.MaxValue);
    }
}
