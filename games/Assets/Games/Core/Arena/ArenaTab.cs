using System;
using System.Globalization;
using Games.Core.Text;

namespace Games.Core.Arena
{
    /// <summary>Trạng thái vẽ của tab "Đấu" (docs/app/hud-windows.md#tab-đấu, bảng Trạng thái).</summary>
    public enum ArenaTabState
    {
        /// <summary>Chưa có ArenaStatus (<c>com.g.m.sqe.b</c> null).</summary>
        Loading,
        /// <summary>Bậc 0: dưới cấp 30.</summary>
        UnderLevel,
        /// <summary>Ngoài [giờ mở, giờ đóng).</summary>
        Closed,
        /// <summary>Đang mở, chưa vào hàng chờ.</summary>
        Open,
        /// <summary>Đang mở, trong hàng chờ.</summary>
        Queued,
    }

    /// <summary>
    /// Luật chữ và trạng thái của tab "Đấu" (<c>com.mh.u.sqb</c> 1.2.0, giả lập từng hàm; docs/app/hud-windows.md#tab-đấu). Mọi đồng hồ
    /// tính từ giờ máy <c>nowMs</c> lúc vẽ, không cần server gửi mỗi giây; giờ máy lệch tới mức trái với cờ "đang mở" của gói thì
    /// chỉnh theo gói (<see cref="ServerNow"/>).
    /// </summary>
    public static class ArenaTab
    {
        public static ArenaTabState StateOf(ArenaStatus? s, long nowMs)
        {
            if (s == null) return ArenaTabState.Loading;
            if (UnderLevel(s)) return ArenaTabState.UnderLevel;
            if (!IsOpen(s, nowMs)) return ArenaTabState.Closed;
            return s.InQueue ? ArenaTabState.Queued : ArenaTabState.Open;
        }

        /// <summary><c>sqb.a(sqa)</c>: bậc 0.</summary>
        public static bool UnderLevel(ArenaStatus s) => s.Bracket == ArenaBracket.None;

        /// <summary><c>sqb.a(sqa, J)</c>: giờ mở ≤ giờ (<see cref="ServerNow"/>) &lt; giờ đóng.</summary>
        public static bool IsOpen(ArenaStatus s, long nowMs)
        {
            long now = ServerNow(s, nowMs);
            return s.OpenMs <= now && now < s.CloseMs;
        }

        /// <summary>
        /// Giờ server ước lúc giờ máy là <paramref name="nowMs"/>: giờ máy cộng <see cref="ClockOffset"/>. Game gốc tin hẳn giờ máy; remake
        /// không để máy chỉnh sai giờ làm tab báo đóng (mất nút Báo danh) khi server đang mở hay ngược lại [project đặt].
        /// </summary>
        public static long ServerNow(ArenaStatus s, long nowMs) => nowMs + ClockOffset(s);

        /// <summary>
        /// Lệch giờ máy so với server, ước từ gói (gói không mang giờ server): giờ máy lúc nhận (<see cref="ArenaStatus.ReceivedMs"/>)
        /// khớp cờ "đang mở" (<see cref="ArenaStatus.OpenNow"/>) thì 0. Không khớp thì dời giờ máy tới lúc gần nhất khớp cờ: server báo
        /// mở mà giờ máy trước giờ mở → giờ mở; sau giờ đóng → ngay trước giờ đóng; server báo đóng (giờ là của phiên kế) mà giờ máy
        /// trong phiên → ngay trước giờ mở. Đồng hồ "còn m:ss" đếm từ mốc đó, theo giờ máy trôi từ lúc nhận [Suy luận]. Chưa có giờ nhận
        /// hay chưa có lịch: 0.
        /// </summary>
        public static long ClockOffset(ArenaStatus s)
        {
            long at = s.ReceivedMs;
            if (at <= 0 || NoSchedule(s)) return 0;
            bool deviceOpen = s.OpenMs <= at && at < s.CloseMs;
            if (deviceOpen == s.OpenNow) return 0;
            if (!s.OpenNow) return s.OpenMs - 1 - at;
            return at < s.OpenMs ? s.OpenMs - at : s.CloseMs - 1 - at;
        }

        /// <summary>
        /// Server không có phiên nào (lịch trống: giờ mở = giờ đóng = 0). Game gốc luôn có lịch nên không có trường hợp này; remake
        /// không vẽ "mở lúc 07:00" / "Phiên kế: thứ Năm, 01/01" từ giờ 0 mà báo chưa có lịch, không có nút Báo danh [Suy luận].
        /// </summary>
        public static bool NoSchedule(ArenaStatus s) => s.OpenMs == 0 && s.CloseMs == 0;

        /// <summary>Có nút (Báo danh / Rời hàng): đang mở và bậc hợp lệ.</summary>
        public static bool HasButton(ArenaTabState state) => state == ArenaTabState.Open || state == ArenaTabState.Queued;

        /// <summary>Tiêu đề dòng 0 (<c>sqb.a(sqa, J, Z)</c>): dài "Đấu Trường đang mở" / "Đấu Trường đóng", ngắn "Đang mở" / "Đã đóng".</summary>
        public static string Title(ArenaStatus s, long nowMs, bool full) =>
            IsOpen(s, nowMs)
                ? L.T(full ? "arena.ranked.tab.title_open" : "arena.ranked.tab.title_open_short")
                : L.T(full ? "arena.ranked.tab.title_closed" : "arena.ranked.tab.title_closed_short");

        /// <summary>Chữ phải dòng 0 (<c>sqb.c(sqa, J)</c>): đóng "mở lúc HH:MM" (giờ mở), mở "còn m:ss" đếm lùi tới giờ đóng; chưa có lịch:
        /// trống [Suy luận].</summary>
        public static string RightText(ArenaStatus s, long nowMs) =>
            NoSchedule(s) ? ""
            : IsOpen(s, nowMs)
                ? L.F("arena.ranked.tab.time_left", ("time", Clock(LeftSeconds(s, nowMs))))
                : L.F("arena.ranked.tab.opens_at", ("time", HourMinute(s.OpenMs)));

        /// <summary>Giây còn tới giờ đóng, làm tròn lên (giả lập: 1 500 ms → 0:02, 600 ms → 0:01).</summary>
        public static long LeftSeconds(ArenaStatus s, long nowMs) => Math.Max(0, (s.CloseMs - ServerNow(s, nowMs) + 999) / 1000);

        /// <summary>Giây đã chờ: <c>sqa.b</c> + (giờ máy − giờ nhận)/1000, cắt phần lẻ (giả lập: 999 ms → 0:00, 1 000 ms → 0:01).</summary>
        public static long QueuedSeconds(ArenaStatus s, long nowMs) => s.QueuedSecs + Math.Max(0, nowMs - s.ReceivedMs) / 1000;

        /// <summary>"m:ss", từ một giờ "h:mm:ss"; phút không đệm số 0 (giả lập: "5:03", "10:05", "1:00:00", "2:30:30").</summary>
        public static string Clock(long seconds)
        {
            if (seconds < 0) seconds = 0;
            long h = seconds / 3600, m = seconds / 60 % 60, sec = seconds % 60;
            string ss = sec.ToString("00", CultureInfo.InvariantCulture);
            if (h > 0) return h.ToString(CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture) + ":" + ss;
            return (seconds / 60).ToString(CultureInfo.InvariantCulture) + ":" + ss;
        }

        /// <summary>Dòng bậc (<c>sqb.a(sqa, Z)</c>): "Bậc 101-150, hạng 16"; chưa có hạng: dài thêm ", chưa xếp hạng", ngắn bỏ; bậc lạ "Bậc ?".</summary>
        public static string BracketText(ArenaStatus s, bool full)
        {
            ArenaBracket b = ArenaRankedSpec.BracketOf((int)s.Bracket);
            string range = b == ArenaBracket.None ? "?" : ArenaRankedSpec.BracketRanges[(int)b - 1];
            if (s.Rank > 0) return L.F("arena.ranked.tab.bracket_rank", ("range", range), ("rank", s.Rank));
            return full ? L.F("arena.ranked.tab.bracket_unranked", ("range", range)) : L.F("arena.ranked.tab.bracket", ("range", range));
        }

        /// <summary>Điểm (<c>sqb.a(I)</c>): "1.000 điểm", nhóm nghìn bằng dấu chấm.</summary>
        public static string PointsText(uint points) => L.F("arena.ranked.tab.points", ("points", Group(points)));

        /// <summary>Nhóm nghìn bằng "." (<c>sqb.b(I)</c>).</summary>
        public static string Group(long n)
        {
            string digits = Math.Abs(n).ToString(CultureInfo.InvariantCulture);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append('.');
                sb.Append(digits[i]);
            }
            return (n < 0 ? "-" : "") + sb;
        }

        /// <summary>Ô ảnh khiên bậc (<c>sqb.c(sqa)</c>): bậc − 1, ngoài 1–4 là −1 (không vẽ).</summary>
        public static int ShieldIndex(ArenaBracket bracket) => ArenaRankedSpec.BracketOf((int)bracket) == ArenaBracket.None ? -1 : (int)bracket - 1;

        /// <summary>Số chấm (<c>sqb.b</c> = 3 ở game gốc): số trận mỗi ngày server gửi, trong 1..<see cref="ArenaRankedSpec.MaxPips"/>
        /// [Suy luận]; server gửi 0 thì 3 như game gốc.</summary>
        public static int Pips(ArenaStatus s) =>
            s.DailyNeeded <= 0 ? ArenaRankedSpec.DailyPips : Math.Min(ArenaRankedSpec.MaxPips, s.DailyNeeded);

        /// <summary>Số chấm sáng (<c>sqb.d(sqa)</c>) = clamp(trận hôm nay, 0, số chấm).</summary>
        public static int PipsOn(ArenaStatus s) => Math.Max(0, Math.Min(Pips(s), s.Today));

        /// <summary>Dòng tuần (<c>sqb.b(sqa, Z)</c>): dài "Tuần N/15 trận", ngắn "Tuần N/15" (số cần lấy từ server).</summary>
        public static string WeekText(ArenaStatus s, bool full) =>
            L.F(full ? "arena.ranked.tab.week" : "arena.ranked.tab.week_short", ("week", Math.Max(0, s.Week)), ("need", s.WeeklyNeeded));

        /// <summary>Đủ trận tuần (<c>sqb.f(sqa)</c>): chữ tuần xanh.</summary>
        public static bool WeekDone(ArenaStatus s) => s.Week >= s.WeeklyNeeded;

        /// <summary>Dòng dưới (<c>sqb.e(sqa, J)</c>): đóng "Phiên kế: …"; mở "3 trận / ngày nhận thưởng"; trong hàng "Tìm đối thủ... m:ss";
        /// dưới cấp lúc mở: trống; chưa có lịch: "Chưa có lịch mở Đấu Trường" [Suy luận].</summary>
        public static string BottomText(ArenaStatus s, long nowMs)
        {
            if (NoSchedule(s)) return L.T("arena.ranked.tab.no_schedule");
            switch (StateOf(s, nowMs))
            {
                case ArenaTabState.Queued: return L.F("arena.ranked.tab.searching", ("time", Clock(QueuedSeconds(s, nowMs))));
                case ArenaTabState.Open: return L.F("arena.ranked.tab.daily_hint", ("count", s.DailyNeeded));
                case ArenaTabState.UnderLevel when IsOpen(s, nowMs): return "";
                default: return L.F("arena.ranked.tab.next_session", ("day", Day(s.OpenMs, ServerNow(s, nowMs))));
            }
        }

        /// <summary>Ngày của phiên (<c>sqb.a(J, J)</c>): "hôm nay", "ngày mai", không thì "thứ Hai, 07/12" (giờ Việt Nam).</summary>
        public static string Day(long atMs, long nowMs)
        {
            long day = DayIndex(atMs), diff = day - DayIndex(nowMs);
            if (diff == 0) return L.T("arena.ranked.tab.today");
            if (diff == 1) return L.T("arena.ranked.tab.tomorrow");
            DateTime d = Local(atMs);
            int weekday = (int)(((day + 4) % 7 + 7) % 7); // 01/01/1970 là thứ Năm; 0 = Chủ nhật như sqb.r
            return L.F("arena.ranked.tab.weekday_date", ("weekday", Weekdays[weekday]),
                ("date", d.Day.ToString("00", CultureInfo.InvariantCulture) + "/" + d.Month.ToString("00", CultureInfo.InvariantCulture)));
        }

        /// <summary>"HH:MM" giờ Việt Nam (<c>com.mh.sqtx.b</c>).</summary>
        public static string HourMinute(long ms)
        {
            DateTime d = Local(ms);
            return d.Hour.ToString("00", CultureInfo.InvariantCulture) + ":" + d.Minute.ToString("00", CultureInfo.InvariantCulture);
        }

        static DateTime Local(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms + ArenaRankedSpec.ClockOffsetMs).UtcDateTime;

        static long DayIndex(long ms)
        {
            long t = ms + ArenaRankedSpec.ClockOffsetMs;
            return t >= 0 ? t / ArenaRankedSpec.DayMs : (t - ArenaRankedSpec.DayMs + 1) / ArenaRankedSpec.DayMs;
        }

        /// <summary>Tên thứ (<c>sqb.r</c>), 0 = Chủ nhật.</summary>
        static readonly TextList Weekdays = new TextList(
            "arena.ranked.tab.weekday.sunday", "arena.ranked.tab.weekday.monday", "arena.ranked.tab.weekday.tuesday",
            "arena.ranked.tab.weekday.wednesday", "arena.ranked.tab.weekday.thursday", "arena.ranked.tab.weekday.friday",
            "arena.ranked.tab.weekday.saturday");

        /// <summary>
        /// Chữ dưới cấp ("Đạt cấp 30 để báo danh Đấu trường") ngắt ở khoảng trắng thành hai dòng khi dài hơn <paramref name="room"/>: dòng 1
        /// giữ nhiều chữ nhất còn vừa, phần còn lại xuống dòng 2 (dòng chấm, trống khi dưới cấp). Game gốc vẽ một dòng không giới hạn ở
        /// (32, 78) nên tràn mép thân bảng; remake ngắt dòng cho vừa [Suy luận].
        /// </summary>
        public static (string First, string Second) Wrap(string text, Func<string, float> width, float room)
        {
            if (string.IsNullOrEmpty(text) || width(text) <= room) return (text ?? "", "");
            int cut = -1;
            for (int i = text.IndexOf(' '); i > 0; i = text.IndexOf(' ', i + 1))
            {
                if (width(text.Substring(0, i)) > room) break;
                cut = i;
            }
            if (cut < 0) return (text, "");
            return (text.Substring(0, cut), text.Substring(cut + 1));
        }

        /// <summary>Tiêu đề bản dài khi rộng(dài) + 8 + rộng(chữ phải) ≤ bề rộng thân − 12 (giả lập <c>sqei.draw</c>).</summary>
        public static bool TitleFits(float fullWidth, float rightWidth, float bodyWidth) => fullWidth + 8 + rightWidth <= bodyWidth - 12;

        /// <summary>Dòng bậc bản dài khi rộng(dài) + 6 + rộng(điểm) ≤ bề rộng thân − 40.</summary>
        public static bool BracketFits(float fullWidth, float pointsWidth, float bodyWidth) => fullWidth + 6 + pointsWidth <= bodyWidth - 40;

        /// <summary>Dòng tuần bản dài khi chữ "Hôm nay" + 6 + ba chấm (18 · 2 + 12) + 14 + rộng(dài) ≤ bề rộng thân − 12, tức cuối chấm thứ ba
        /// + 14 + rộng(dài) ≤ mép phải (giả lập <c>sqei.draw</c> đổi bề rộng: W("Hôm nay") 56 → dài tới 98, 40 → dài tới 114).</summary>
        public static bool WeekFits(float todayWidth, float weekWidth, float bodyWidth, int pips = ArenaRankedSpec.DailyPips) =>
            todayWidth + ArenaRankedSpec.PipGap + (pips - 1) * ArenaRankedSpec.PipStep + ArenaRankedSpec.PipSize + 14 + weekWidth <= bodyWidth - 12;
    }
}
