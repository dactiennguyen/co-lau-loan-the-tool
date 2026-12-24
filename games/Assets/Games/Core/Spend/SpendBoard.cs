using System;
using System.Collections.Generic;
using Games.Core.Lucky;
using Games.Core.Text;

namespace Games.Core.Spend
{
    /// <summary>Chữ và tiến độ của tab Mốc tiêu và Mốc nạp, tính từ SpendInfo, TopupInfo (docs/app/hud-windows.md#tab-mốc-tiêu,
    /// #tab-mốc-nạp). Chữ riêng của từng loại theo khoá của <see cref="SpendKind"/>, chữ chung ở <c>spend.text.*</c>.</summary>
    public static class SpendBoard
    {
        const long MinuteMs = 60_000, HourMs = 60 * MinuteMs, DayMs = 24 * HourMs;

        public static bool Shown(SpendInfo e) => e.State != SpendEventState.Off;

        /// <summary>Có mốc nhận được: chấm đỏ và nút Nhận quà sáng.</summary>
        public static bool Ready(SpendInfo e)
        {
            foreach (SpendMilestone m in e.Milestones)
                if (m.Status == 1) return true;
            return false;
        }

        /// <summary>Mốc thấp nhất chưa đủ; null khi đã đạt mọi mốc.</summary>
        public static SpendMilestone? Next(SpendInfo e)
        {
            foreach (SpendMilestone m in e.Milestones)
                if (e.Total < m.Need) return m;
            return null;
        }

        /// <summary>Phần đầy của thanh tiến độ (0–1) tới mốc kế tiếp.</summary>
        public static float Progress(SpendInfo e)
        {
            SpendMilestone? next = Next(e);
            return next == null ? 1 : (float)((double)e.Total / next.Need);
        }

        /// <summary>Nhãn đầu trang: "Mốc tiêu:", "Mốc nạp:".</summary>
        public static string Header(SpendKind k) => L.T(k.HeaderKey);

        /// <summary>"Đã tiêu 1.130 Kim", "Đã nạp 500.000 đ".</summary>
        public static string TotalLine(SpendKind k, SpendInfo e) => L.F(k.TotalKey, ("n", LuckyBoard.Amount(Long(e.Total))));

        public static string BarLine(SpendKind k, SpendInfo e)
        {
            SpendMilestone? next = Next(e);
            if (next == null) return L.T("spend.text.all_reached");
            return L.F(k.NextKey, ("left", LuckyBoard.Amount(next.Need - Long(e.Total))), ("need", LuckyBoard.Amount(next.Need)));
        }

        /// <summary>"Kết thúc: 20:00 23/12 (còn 5 ngày)", hay giờ bắt đầu khi đợt chưa mở; giờ Việt Nam.</summary>
        public static string TimeLine(SpendInfo e, DateTimeOffset now)
        {
            if (e.State == SpendEventState.Upcoming) return L.F("spend.text.starts", ("time", LuckyBoard.VnTime(Long(e.StartMs))));
            long left = Long(e.EndMs) - now.ToUnixTimeMilliseconds();
            return L.F("spend.text.ends", ("time", LuckyBoard.VnTime(Long(e.EndMs))), ("left", Left(left)));
        }

        /// <summary>"5 ngày", "3 giờ", "12 phút".</summary>
        public static string Left(long ms)
        {
            if (ms >= DayMs) return L.F("spend.text.left_days", ("n", ms / DayMs));
            if (ms >= HourMs) return L.F("spend.text.left_hours", ("n", ms / HourMs));
            return L.F("spend.text.left_minutes", ("n", Math.Max(1, ms / MinuteMs)));
        }

        /// <summary>Chữ trên thẻ mốc: "400 Kim", "500.000 đ".</summary>
        public static string CardLabel(SpendKind k, int need) => L.F(k.NeedKey, ("need", LuckyBoard.Amount(need)));

        /// <summary>(mã mốc, trạng thái) cho <c>WelfareBox.Claim</c>.</summary>
        public static List<(long id, int state)> Rows(SpendInfo e)
        {
            var rows = new List<(long, int)>(e.Milestones.Count);
            foreach (SpendMilestone m in e.Milestones) rows.Add((m.Id, m.Status));
            return rows;
        }

        static long Long(ulong v) => (long)Math.Min(v, long.MaxValue);
    }
}
