using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Text;

namespace Games.Core.Clan
{
    /// <summary>
    /// Luật và chữ của bảng Tranh hùng 12 châu (<c>com.g.r.sqb</c>, các hàm của <c>com.mh.ah.sqc</c>; docs/app/events/22-su-quan.md#sqa--sqb-12-châu-lệnh-31).
    /// Server kiểm lại lệnh khởi binh; client chỉ chọn nút và chữ. Chữ nào game gốc không có thì ghi [project đặt] ở hàm đó.
    /// </summary>
    public static class ClanSiege
    {
        /// <summary>Khu Công thành: số khu từ 100 trở lên (gói Zone của server bản làm lại).</summary>
        public const int ZoneBase = 100;

        /// <summary>Tỉ lệ dòng Đá thường, trong câu "Đá rơi 25% (thường 20%)" (<c>sqc.d(id)</c>).</summary>
        public const int NormalStonePercent = 20;

        /// <summary>Lịch của game gốc khi server không gửi giờ (<c>sqc.j</c>: "Công thành Chủ nhật 19:00 đến 21:00").</summary>
        const DayOfWeek DefaultDay = DayOfWeek.Sunday;
        const string DefaultFrom = "19:00", DefaultTo = "21:00";

        static readonly IReadOnlyList<string> Days = new TextList("clan.siege.day.sun", "clan.siege.day.mon", "clan.siege.day.tue", "clan.siege.day.wed",
            "clan.siege.day.thu", "clan.siege.day.fri", "clan.siege.day.sat");

        /// <summary>Khu đang đứng là khu Công thành (hộp khu HUD ghi "Công thành" [project đặt]).</summary>
        public static bool IsSiegeZone(int zone) => zone >= ZoneBase;

        /// <summary>Chữ hộp khu ở khu Công thành: "Công thành" (chuỗi <c>sqc</c> của game gốc; dùng ở hộp khu là [project đặt]); null ở khu
        /// thường.</summary>
        public static string? ZoneLabel(int zone) => IsSiegeZone(zone) ? L.T("zone.label.siege") : null;

        /// <summary>
        /// Nút của châu <paramref name="chau"/> (<c>sqc.a(sqa, châu, Z có sứ quân, Z Chủ soái, I)</c> 0x22c06bc): chưa có sứ quân hay không là
        /// Chủ soái thì không có nút; chưa khởi binh châu nào thì Khởi binh; đúng châu đang khởi binh thì Huỷ; còn lại Đổi sang châu này.
        /// </summary>
        public static SiegeAction Action(SiegeBoard b, int chau)
        {
            // Ngoài giai đoạn Khởi binh server trả SiegeClosed: không hiện nút [project đặt] (game gốc không có giai đoạn).
            if (!b.InClan || !b.Leader || chau == 0 || b.Phase != SiegePhase.Declare) return SiegeAction.None;
            if (b.Mine == 0) return SiegeAction.Declare;
            return b.Mine == chau ? SiegeAction.Cancel : SiegeAction.Switch;
        }

        /// <summary>Lý do không có nút (<c>sqc.b(…)</c> 0x22c4ea0): "Gia nhập một sứ quân để tranh châu" / "Chỉ Chủ soái mới khởi binh được";
        /// ngoài giai đoạn Khởi binh: "Đã chốt danh sách khởi binh tuần này" [project đặt].</summary>
        public static string Reason(SiegeBoard b) =>
            L.T(!b.InClan ? "clan.siege.reason.no_clan" : !b.Leader ? "clan.siege.reason.not_leader" : "clan.siege.reason.closed");

        /// <summary>Chữ trên nút (<c>sqc.f(hành động)</c>); "" khi không có nút.</summary>
        public static string Button(SiegeAction a) => a switch
        {
            SiegeAction.Declare => L.T("clan.siege.button.declare"),
            SiegeAction.Switch => L.T("clan.siege.button.switch"),
            SiegeAction.Cancel => L.T("clan.siege.button.cancel"),
            _ => "",
        };

        /// <summary>Nút đỏ (<c>btn-red-bd-16</c>) chỉ khi Huỷ khởi binh, còn lại vàng (<c>btn-yellow-bd-16</c>) [Đo code: <c>sqb.h</c> so hành động
        /// với 3].</summary>
        public static bool RedButton(SiegeAction a) => a == SiegeAction.Cancel;

        /// <summary>Câu hỏi của hộp xác nhận (<c>sqc.a(hành động, sqa, châu, …)</c> 0x22c15dc); giờ Công thành theo gói (game gốc viết cứng).</summary>
        public static string Confirm(SiegeAction a, SiegeBoard b, int chau, TimeSpan utcOffset)
        {
            string name = b.Find(chau)?.Name ?? "";
            return a switch
            {
                SiegeAction.Declare => L.F("clan.siege.confirm.declare", ("name", name), ("war", WarTime(b, utcOffset))),
                SiegeAction.Switch => L.F("clan.siege.confirm.switch", ("from", b.Find(b.Mine)?.Name ?? ""), ("to", name)),
                SiegeAction.Cancel => L.F("clan.siege.confirm.cancel", ("name", name)),
                _ => "",
            };
        }

        /// <summary>Lệnh gửi sau khi đồng ý (<c>sqe.run</c>: <c>0x1e châu</c>; huỷ gửi châu 0 theo server bản làm lại).</summary>
        public static ClanRequest? Request(SiegeAction a, int chau) => a switch
        {
            SiegeAction.Declare or SiegeAction.Switch => ClanRequest.SiegeDeclare(chau),
            SiegeAction.Cancel => ClanRequest.SiegeCancel(),
            _ => null,
        };

        /// <summary>
        /// Châu được chọn khi bảng tới (<c>sqb.a(sqa, m)</c> 0x3329f60): giữ châu đang chọn nếu còn trong bảng, không thì châu đang khởi
        /// binh, không thì châu đầu; 0 khi bảng trống.
        /// </summary>
        public static int Selected(SiegeBoard b, int current)
        {
            if (b.Find(current) != null) return current;
            if (b.Find(b.Mine) != null) return b.Mine;
            return b.Rows.Count > 0 ? b.Rows[0].Id : 0;
        }

        /// <summary>Dòng 1 của hàng: "4. Bạch Nham" (<c>sqb.a(sqa, sqb, I)</c> 0x354e3bc: mã + ". " + <c>sqc.a(sqb)</c>).</summary>
        public static string RowTitle(SiegeChau c) => L.F("clan.siege.row.title", ("id", c.Id), ("name", c.Name));

        /// <summary>Dòng 2 (<c>sqc.b(sqb)</c> 0x22c56dc): "Cấp 50, Chủ châu: X" / "Cấp 20, Chưa có chủ".</summary>
        public static string RowInfo(SiegeChau c) => c.Holder != 0
            ? L.F("clan.siege.row.holder", ("level", c.Level), ("holder", c.HolderName))
            : L.F("clan.siege.row.free", ("level", c.Level));

        /// <summary>Dòng phải 1 (<c>sqc.c(sqb)</c> 0x22c70bc): "Khởi binh: f".</summary>
        public static string RowDeclared(SiegeChau c) => L.F("clan.siege.row.declared", ("count", c.Declared));

        /// <summary>Dòng phải 2 (<c>sqc.a(sqa, sqb, mã sứ quân mình)</c> 0x22c7a98): "Đang giữ" khi sứ quân mình là chủ châu, "Đã khởi binh"
        /// khi là châu đang khởi binh, còn lại "".</summary>
        public static string RowStatus(SiegeBoard b, SiegeChau c, uint myClanId)
        {
            if (myClanId != 0 && c.Holder == myClanId) return L.T("clan.siege.row.holding");
            return b.Mine != 0 && c.Id == b.Mine ? L.T("clan.siege.row.mine") : "";
        }

        /// <summary>Dòng 2 của đầu bảng (<c>sqc.a(sqa, Z, I)</c> 0x22c8314): "Bạn chưa ở sứ quân nào" / "Chưa khởi binh châu nào" / "Đã khởi
        /// binh châu Huyền Hồ".</summary>
        public static string Status(SiegeBoard b)
        {
            if (!b.InClan) return L.T("clan.siege.status.no_clan");
            SiegeChau? mine = b.Find(b.Mine);
            return mine == null ? L.T("clan.siege.status.none") : L.F("clan.siege.status.declared", ("name", mine.Name));
        }

        /// <summary>"Công thành Chủ nhật 19:00 đến 21:00" theo giờ server gửi (giờ máy); chưa có giờ thì lịch của game gốc.</summary>
        public static string WarTime(SiegeBoard? b, TimeSpan utcOffset)
        {
            if (b == null || b.StartAtMs == 0 || b.EndAtMs < b.StartAtMs)
                return L.F("clan.activity.war_time", ("day", Days[(int)DefaultDay]), ("from", DefaultFrom), ("to", DefaultTo));
            DateTime from = Local(b.StartAtMs, utcOffset), to = Local(b.EndAtMs, utcOffset);
            return L.F("clan.activity.war_time", ("day", Days[(int)from.DayOfWeek]), ("from", Clock(from)), ("to", Clock(to)));
        }

        /// <summary>Lịch của đầu bảng (<c>sqc.j</c>): "Khởi binh từ thứ Hai đến thứ Bảy. Công thành Chủ nhật 19:00 đến 21:00."; ngày, giờ Công
        /// thành theo gói.</summary>
        public static string Schedule(SiegeBoard? b, TimeSpan utcOffset) => L.F("clan.siege.schedule", ("war", WarTime(b, utcOffset)));

        /// <summary>
        /// Dòng 1 của đầu bảng. Giai đoạn Khởi binh: lịch như game gốc. Các giai đoạn khác (game gốc không gửi giai đoạn) [project đặt]:
        /// "Đã chốt danh sách khởi binh. …", "Đang Công thành đến 21:00.", "Công thành tuần này đã kết thúc."; đang hay đã Công thành mà
        /// sứ quân mình có khởi binh thì thêm "Điểm sứ quân: a, của bạn: b.".
        /// </summary>
        public static string PhaseLine(SiegeBoard b, TimeSpan utcOffset)
        {
            string line = b.Phase switch
            {
                SiegePhase.Waiting => L.F("clan.siege.phase.waiting", ("war", WarTime(b, utcOffset))),
                SiegePhase.Running => L.F("clan.siege.phase.running", ("to", b.EndAtMs == 0 ? DefaultTo : Clock(Local(b.EndAtMs, utcOffset)))),
                SiegePhase.Ended => L.T("clan.siege.phase.ended"),
                _ => Schedule(b, utcOffset),
            };
            if (b.Phase >= SiegePhase.Running && b.InClan && b.Mine != 0)
                line += " " + L.F("clan.siege.points", ("clan", ClanText.Money(b.ClanPoints)), ("mine", ClanText.Money(b.MyPoints)));
            return line;
        }

        /// <summary>Quyền lợi riêng của châu (<c>sqc.d(id)</c>), dựng từ số server gửi theo câu của game gốc: "+4% Xu khóa nhặt được", "Đá rơi 25%
        /// (thường 20%)", "+1 lượt Tiễu phỉ mỗi tuần", "+1 lượt Tiễu phỉ và +1 lượt Phỉ tướng mỗi tuần (sứ quân cấp 3 trở lên)"; chỉ Phỉ tướng
        /// thì "+1 lượt Phỉ tướng mỗi tuần (sứ quân cấp 3 trở lên)" [project đặt]. Nhiều quyền lợi nối bằng ", "; "" khi không có.</summary>
        public static string Perk(SiegeChau c)
        {
            var parts = new List<string>();
            if (c.XuKhoaPercent > 0) parts.Add(L.F("clan.siege.perk.xu", ("n", c.XuKhoaPercent)));
            if (c.StonePercent > 0) parts.Add(L.F("clan.siege.perk.stone", ("n", c.StonePercent), ("normal", NormalStonePercent)));
            if (c.RaidTurns > 0 && c.WarlordTurns > 0) parts.Add(L.F("clan.siege.perk.raid_warlord", ("raid", c.RaidTurns), ("warlord", c.WarlordTurns)));
            else if (c.RaidTurns > 0) parts.Add(L.F("clan.siege.perk.raid", ("n", c.RaidTurns)));
            else if (c.WarlordTurns > 0) parts.Add(L.F("clan.siege.perk.warlord", ("n", c.WarlordTurns)));
            return string.Join(", ", parts);
        }

        /// <summary>
        /// Các dòng "- …" của ô chi tiết sau "Riêng châu" (<c>sqc.e</c>): thuế châu, quà Chủ soái, điều kiện ở sứ quân, số từ gói. Thêm
        /// [project đặt]: điểm mỗi trận thắng Lính / Tướng, điểm cao nhất tuần này của châu (khi &gt; 0).
        /// </summary>
        public static IReadOnlyList<string> Benefits(SiegeBoard b, SiegeChau? c)
        {
            var lines = new List<string>
            {
                L.F("clan.siege.benefit.tax", ("xu", ClanText.Money(b.TaxXu)), ("per", ClanText.Money(b.TaxXuPerLevel)), ("prestige", ClanText.Money(b.TaxPrestige))),
            };
            if (b.LeaderGifts.Count > 0)
            {
                var gifts = new List<string>();
                foreach (SiegeGift g in b.LeaderGifts) gifts.Add(L.F("clan.siege.benefit.gift_item", ("qty", g.Quantity), ("name", g.Name)));
                lines.Add(L.F("clan.siege.benefit.gift", ("gifts", string.Join(", ", gifts))));
            }
            lines.Add(L.F("clan.siege.benefit.stay", ("days", b.StayDays)));
            lines.Add(L.F("clan.siege.benefit.points", ("soldier", b.SoldierPoints), ("general", b.GeneralPoints)));
            if (c != null && c.Best > 0) lines.Add(L.F("clan.siege.benefit.best", ("best", ClanText.Money(c.Best))));
            return lines;
        }

        static DateTime Local(ulong ms, TimeSpan utcOffset) =>
            DateTimeOffset.FromUnixTimeMilliseconds((long)Math.Min(ms, (ulong)long.MaxValue)).UtcDateTime + utcOffset;

        static string Clock(DateTime t) => t.ToString("HH:mm", CultureInfo.InvariantCulture);
    }
}
