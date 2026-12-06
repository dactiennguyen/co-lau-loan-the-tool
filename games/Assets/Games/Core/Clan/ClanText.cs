using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Text;

namespace Games.Core.Clan
{
    /// <summary>
    /// Chữ ghép từ số của bảng Sứ quân (các hàm <c>com.mh.ah.sql</c> của game gốc; docs/app/events/22-su-quan.md#cửa-sổ). Mốc thời
    /// gian ngoài "N phút / giờ / ngày trước" là chữ của project.
    /// </summary>
    public static class ClanText
    {
        const long MinuteMs = 60_000, HourMs = 60 * MinuteMs, DayMs = 24 * HourMs;

        static readonly IReadOnlyList<string> Admissions = new TextList("clan.admission.auto", "clan.admission.review", "clan.admission.closed");

        static readonly TextMap Goals = new TextMap
        {
            { (int)ClanGoalKind.MobWins, "clan.goal.mob_wins" },
            { (int)ClanGoalKind.Activity, "clan.goal.activity" },
            { (int)ClanGoalKind.Raid, "clan.goal.raid" },
        };

        /// <summary>Số kiểu game: 20.062.</summary>
        public static string Money(long v) => GameText.Grouped(v, ".");

        public static string Money(ulong v) => Money((long)Math.Min(v, long.MaxValue));

        /// <summary>Tên chức (<c>sqy.a(I)</c>); chức lạ là "".</summary>
        public static string Role(ClanRole r) => r >= ClanRole.Soldier && (int)r < ClanTag.RoleNames.Count ? ClanTag.RoleNames[(int)r] : "";

        /// <summary>Tên cách nhận người (<c>sql.a(I)</c>).</summary>
        public static string Admission(ClanAdmission a) => a >= ClanAdmission.Auto && (int)a < Admissions.Count ? Admissions[(int)a] : "";

        /// <summary>Tên mục tiêu tuần (<c>sqac.b</c>).</summary>
        public static string Goal(ClanGoalKind k) => Goals.TryGetValue((int)k, out string name) ? name : "";

        /// <summary>"a / b" của thanh (<c>sql.b(JJ)</c>).</summary>
        public static string Ratio(ulong a, ulong b) => Money(a) + " / " + Money(b);

        /// <summary>Phần đã đầy của thanh (<c>sql.c(JJ)</c>), 0…1; mốc 0 là đầy.</summary>
        public static float Fill(ulong a, ulong b) => b == 0 ? 1f : (float)Math.Min(1.0, (double)a / b);

        /// <summary>Giờ tương đối (<c>sql.a(JJ)</c>): "vừa xong", "N phút trước", "N giờ trước", "hôm qua", "N ngày trước".</summary>
        public static string Ago(ulong atMs, long nowMs)
        {
            long d = Math.Max(0, nowMs - (long)atMs);
            if (d < MinuteMs) return L.T("clan.time.just_now");
            if (d < HourMs) return L.F("clan.time.minutes_ago", ("n", d / MinuteMs));
            if (d < DayMs) return L.F("clan.time.hours_ago", ("n", d / HourMs));
            if (d < 2 * DayMs) return L.T("clan.time.yesterday");
            return L.F("clan.time.days_ago", ("n", d / DayMs));
        }

        /// <summary>Thời gian còn lại tới <paramref name="untilMs"/> cho "Giải tán sau …", "còn chờ …": "N giờ M phút", "M phút",
        /// "dưới 1 phút".</summary>
        public static string Remaining(ulong untilMs, long nowMs)
        {
            long d = Math.Max(0, (long)untilMs - nowMs);
            long h = d / HourMs, m = d % HourMs / MinuteMs;
            if (h > 0) return L.F("clan.time.hours_minutes", ("h", h), ("m", m));
            if (m > 0) return L.F("clan.time.minutes", ("m", m));
            return L.T("clan.time.under_minute");
        }

        /// <summary>Giờ của dòng nhật ký "HH:mm dd/MM" theo giờ máy, như ảnh tab Nhật ký (<c>sq-tab5.png</c>).</summary>
        public static string LogTime(ulong atMs, TimeSpan utcOffset)
        {
            DateTime t = DateTimeOffset.FromUnixTimeMilliseconds((long)Math.Min(atMs, long.MaxValue)).UtcDateTime + utcOffset;
            return t.ToString("HH:mm dd/MM", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Dòng trạng thái Tổng quan (<c>sqi.a(sqad, J)</c>): thiếu lương, đang giải tán; "" khi không có gì.</summary>
        public static string Status(ClanMine m, long nowMs)
        {
            var parts = new List<string>();
            if (m.UnpaidWeeks > 0) parts.Add(L.F("clan.overview.unpaid", ("weeks", m.UnpaidWeeks)));
            if (m.Disbanding) parts.Add(L.F("clan.overview.disband_in", ("time", Remaining(m.DisbandAtMs, nowMs))));
            return string.Join("  ", parts);
        }

        /// <summary>Dòng "Bạn vừa rời sứ quân, còn chờ …" của danh sách khi chưa vào; "" khi được vào ngay.</summary>
        public static string RejoinWait(ClanMine m, long nowMs) =>
            !m.Joined && m.RejoinAtMs > (ulong)Math.Max(0, nowMs) ? L.F("clan.list.rejoin_wait", ("time", Remaining(m.RejoinAtMs, nowMs))) : "";
    }
}
