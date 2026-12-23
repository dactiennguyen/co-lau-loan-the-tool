using System;
using System.Globalization;
using Games.Core.Common;
using Games.Core.Text;

namespace Games.Core.ClanWar
{
    /// <summary>Chữ của khung Tranh Bá trên bản đồ và cửa sổ xếp hạng (khoá <c>clan_war.*</c>).</summary>
    public static class ClanWarText
    {
        public static string Title => L.T("clan_war.title");

        public static string PhaseName(ClanWarPhase p) => p switch
        {
            ClanWarPhase.Open => L.T("clan_war.phase.open"),
            ClanWarPhase.Boss => L.T("clan_war.phase.boss"),
            ClanWarPhase.Slaughter => L.T("clan_war.phase.slaughter"),
            ClanWarPhase.Over => L.T("clan_war.phase.over"),
            _ => L.T("clan_war.phase.closed"),
        };

        /// <summary>Đồng hồ "mm:ss" (từ một giờ: "h:mm:ss").</summary>
        public static string Countdown(long seconds)
        {
            seconds = Math.Max(0, seconds);
            long h = seconds / 3600, m = seconds / 60 % 60, s = seconds % 60;
            return h > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", h, m, s)
                : string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", m, s);
        }

        /// <summary>Số nhóm nghìn bằng dấu chấm như các bảng khác của game.</summary>
        public static string Number(ulong v) => GameText.Grouped((long)Math.Min(v, long.MaxValue), ".");

        /// <summary>Nhãn dòng sứ quân của khung: "Sứ quân", có hạng thì "Sứ quân (hạng 2)" (hạng của bảng đang đếm).</summary>
        public static string ClanLabel(ClanWarStatus s, long nowMs)
        {
            int rank = ClanWarRules.Counting(ClanWarRules.PhaseAt(s, nowMs)) == ClanWarBoardKind.Pk ? s.ClanPkRank : s.ClanBossRank;
            return rank > 0 ? L.F("clan_war.hud.clan_ranked", ("rank", rank)) : L.T("clan_war.hud.clan");
        }

        public static string MineLabel => L.T("clan_war.hud.mine");

        /// <summary>Số của sứ quân mình: sát thương boss trước Tàn Sát, điểm PK từ Tàn Sát.</summary>
        public static string ClanValue(ClanWarStatus s, long nowMs) =>
            Number(ClanWarRules.Counting(ClanWarRules.PhaseAt(s, nowMs)) == ClanWarBoardKind.Pk ? s.ClanPoints : s.ClanDamage);

        /// <summary>Số của mình: sát thương boss trước Tàn Sát, điểm PK từ Tàn Sát.</summary>
        public static string MineValue(ClanWarStatus s, long nowMs) =>
            Number(ClanWarRules.Counting(ClanWarRules.PhaseAt(s, nowMs)) == ClanWarBoardKind.Pk ? s.MyPoints : s.MyDamage);

        /// <summary>"Liên Trảm 6" khi đang có chuỗi ở Tàn Sát; "" khi không.</summary>
        public static string StreakLine(ClanWarStatus s, long nowMs) =>
            ClanWarRules.PhaseAt(s, nowMs) == ClanWarPhase.Slaughter && s.Streak > 0 ? L.F("clan_war.hud.streak", ("n", s.Streak)) : "";

        /// <summary>"Bảo vệ 12 giây" khi đang miễn PK; "" khi không.</summary>
        public static string ProtectionLine(long seconds) => seconds > 0 ? L.F("clan_war.hud.protected", ("secs", seconds)) : "";

        /// <summary>Dòng thay đồng hồ khi giai đoạn không có giờ hết (Đã kết thúc).</summary>
        public static string Clock(ClanWarStatus s, long nowMs)
        {
            ClanWarPhase p = ClanWarRules.PhaseAt(s, nowMs);
            return p == ClanWarPhase.Closed || p == ClanWarPhase.Over ? "" : Countdown(ClanWarRules.PhaseSecondsLeft(s, nowMs));
        }

        /// <summary>
        /// Chữ hộp khu ở chiến trường (thay "Khu N", như "Công thành" ở khu Công thành): "Tranh Bá · Khu 3" theo khu của ClanWarState. Số khu
        /// là số của gói (từ 0), cùng số với hộp khu ở bản đồ thường và lời "Đã vào chiến trường Tranh Bá, khu N" của server. Chưa có trạng
        /// thái, hay gói báo không ở khu nào (<see cref="ClanWarSpec.NoZone"/>): "Tranh Bá".
        /// </summary>
        public static string ZoneBox(ClanWarStatus? s) =>
            s == null || s.Zone == ClanWarSpec.NoZone ? L.T("clan_war.zone") : L.F("clan_war.zone_numbered", ("zone", s.Zone));

        public static string Board(ClanWarBoardKind k) => L.T(k == ClanWarBoardKind.Pk ? "clan_war.ranking.tab_pk" : "clan_war.ranking.tab_boss");

        /// <summary>Đầu cột số của bảng.</summary>
        public static string Column(ClanWarBoardKind k) => L.T(k == ClanWarBoardKind.Pk ? "clan_war.ranking.head_points" : "clan_war.ranking.head_damage");

        /// <summary>Hàng của mình khi sứ quân mình không có hạng (hay chưa vào sứ quân).</summary>
        public static string NotRanked(ClanWarBoard b) =>
            L.T(b.MyClanId == 0 ? "clan_war.ranking.no_clan" : "clan_war.ranking.not_ranked");
    }
}
