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

        /// <summary>Tên loại lượt (<c>sqac.c(f)</c>): 1 = "Phỉ tướng", số khác = "Tiễu phỉ".</summary>
        public static string RaidKind(ClanRaidKind k) => L.T(k == ClanRaidKind.Warlord ? "clan.activity.boss" : "clan.activity.raid");

        /// <summary>Dòng phụ của hàng Tiễu phỉ / Phỉ tướng (<c>sqac.a(left, total)</c>): "Còn a / b lượt tuần này", tổng 0 thì "Sứ quân cấp 3 mới
        /// đánh được Phỉ tướng" (chữ cố định của game gốc).</summary>
        public static string Turns(int left, int total) =>
            total <= 0 ? L.T("clan.activity.warlord_locked") : L.F("clan.activity.turns", ("left", left), ("total", total));

        /// <summary>Dòng đầu thẻ lượt (<c>sqar.a6</c>): "&lt;loại&gt; đang diễn ra".</summary>
        public static string RaidTitle(ClanRaid r) => L.F("clan.activity.running", ("kind", RaidKind(r.Kind)));

        /// <summary>"Khởi binh: &lt;tên&gt;" (<c>sqar.a6</c>).</summary>
        public static string RaidStarter(ClanRaid r) => L.F("clan.activity.starter", ("name", r.Starter));

        /// <summary>"Còn &lt;thời gian&gt;" (<c>sqar.a3</c>, cập nhật mỗi giây); hết giờ mà server chưa báo kết thúc thì "Còn dưới 1 phút".</summary>
        public static string RaidLeft(ClanRaid r, long nowMs) => L.F("clan.activity.left", ("time", Remaining(r.EndsAtMs, nowMs)));

        /// <summary>Dòng ải của remake (bảng <c>sqar.b/a(sqz)</c> của game gốc chưa đọc được): "Ải g / n: còn h / i quân phỉ", sào huyệt thì
        /// "Sào huyệt: còn h / i Thủ lĩnh". Phỉ tướng không có ải (số ải 0): h / i là khí lực còn / tổng của Phỉ tướng, "Phỉ tướng: còn h / i
        /// khí lực" (game-server/docs/rules/clan.md).</summary>
        public static string RaidStage(ClanRaid r)
        {
            if (r.Kind == ClanRaidKind.Warlord) return L.F("clan.activity.warlord_spirit", ("left", r.Left), ("total", r.Total));
            return r.InLair
                ? L.F("clan.activity.lair", ("left", r.Left), ("total", r.Total))
                : L.F("clan.activity.stage", ("stage", r.Stage), ("stages", r.Stages), ("left", r.Left), ("total", r.Total));
        }

        /// <summary>"Bạn đã đánh k / l trận" (<c>sqz.k</c>, <c>sqz.l</c>; chữ của remake).</summary>
        public static string RaidFought(ClanRaid r) => L.F("clan.activity.fought", ("fought", r.Fought), ("max", r.Max));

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

        /// <summary>Dòng 1 của hàng Binh pháp: tên + "  Cấp b / c" (<c>sqcp</c> dựng hàng 0x36ae544).</summary>
        public static string TacticTitle(ClanTactic t) => L.F("clan.tactics.title", ("name", t.Name), ("level", t.Level), ("max", t.Max));

        /// <summary>Dòng 2 của hàng Binh pháp (<c>sqac.d</c>), hay "Tạm ngưng: sứ quân thiếu lương" khi tạm ngưng.</summary>
        public static string TacticNote(ClanTactic t, int clanLevel)
        {
            if (ClanCamp.Suspended(t)) return L.T("clan.tactics.suspended");
            return ClanCamp.Line(t, clanLevel) switch
            {
                TacticLine.Locked => L.F("clan.tactics.locked", ("level", t.Need)),
                TacticLine.Max => L.T("clan.tactics.max"),
                _ => L.F("clan.tactics.next", ("level", t.Level + 1), ("cost", Money(t.Cost))),
            };
        }

        /// <summary>Câu hỏi của nút Nghiên cứu (<c>sqcp.a(sqah)</c> 0x36b41f8).</summary>
        public static string ResearchConfirm(ClanTactic t, ulong fund) =>
            L.F("clan.tactics.confirm", ("name", t.Name), ("level", t.Level + 1), ("cost", Money(t.Cost)), ("fund", Money(fund)));

        /// <summary>Dòng một cấp trong hộp chi tiết (<c>sqco</c>): "Cấp k: hiệu ứng", thêm " (đang có)" ở cấp hiện tại.</summary>
        public static string TacticEffect(ClanTactic t, int level)
        {
            string effect = level >= 1 && level <= t.Effects.Count ? t.Effects[level - 1] : "";
            return L.F(level == t.Level ? "clan.tactics.effect_now" : "clan.tactics.effect", ("level", level), ("effect", effect));
        }

        /// <summary>Dòng trạng thái của mục Quân nhu (<c>sqac.a(sqab, J)</c>); "" khi mua được.</summary>
        public static string SupplyLine(ClanSupply s, ulong merit) => ClanCamp.Status(s, merit) switch
        {
            SupplyStatus.Locked => L.F("clan.supplies.locked", ("level", s.Need)),
            SupplyStatus.WeekLimit => L.T("clan.supplies.week_limit"),
            SupplyStatus.NeedMerit => L.F("clan.supplies.need_merit", ("price", Money(s.Price))),
            _ => "",
        };

        /// <summary>Chữ trong hộp khu HUD (<c>sqai.a(sqm, map, zone, name)</c>): <paramref name="zoneText"/> ở bản đồ thường, tên sứ quân
        /// (hay "Doanh trại") ở doanh trại, "Ải" ở bản đồ cố định khác.</summary>
        public static string ZoneBox(ClanConfig config, int map, string zoneText, string? clanName) => ClanCamp.Label(config, map) switch
        {
            ZoneLabel.Camp => string.IsNullOrEmpty(clanName) ? L.T("zone.label.camp") : clanName!,
            ZoneLabel.Pass => L.T("zone.label.pass"),
            _ => zoneText,
        };

        /// <summary>Dòng "Bạn vừa rời sứ quân, còn chờ …" của danh sách khi chưa vào; "" khi được vào ngay.</summary>
        public static string RejoinWait(ClanMine m, long nowMs) =>
            !m.Joined && m.RejoinAtMs > (ulong)Math.Max(0, nowMs) ? L.F("clan.list.rejoin_wait", ("time", Remaining(m.RejoinAtMs, nowMs))) : "";
    }
}
