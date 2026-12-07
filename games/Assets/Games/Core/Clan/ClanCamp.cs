namespace Games.Core.Clan
{
    /// <summary>
    /// Luật phía client của Doanh Trại và bảng Hậu cần, đúng các hàm <c>com.mh.ah.sqac</c> và <c>sqai</c> của game gốc
    /// (docs/app/events/21-doanh-trai.md#bảng-hậu-cần). Server kiểm lại mọi lệnh; client chỉ ẩn, khoá nút và chọn chữ.
    /// </summary>
    public static class ClanCamp
    {
        /// <summary>Chưa mở: chưa học và sứ quân dưới cấp cần (<c>sqac.a(ah, lv)</c>).</summary>
        public static bool NotOpen(ClanTactic t, int clanLevel) => t.Level == 0 && clanLevel < t.Need;

        /// <summary>Icon hàng "mờ" (<c>sqac.b(ah, lv)</c>): không có tác dụng hay chưa mở.</summary>
        public static bool Dimmed(ClanTactic t, int clanLevel) => !t.Active || NotOpen(t, clanLevel);

        /// <summary>Được nghiên cứu (<c>sqac.c(ah, lv)</c>): sứ quân đủ cấp và chưa tối đa; false thì nút Nghiên cứu khoá.</summary>
        public static bool CanResearch(ClanTactic t, int clanLevel) => clanLevel >= t.Need && t.Level < t.Max;

        /// <summary>Tạm ngưng vì sứ quân thiếu lương (<c>sqac.b(ah)</c>): đã học mà server báo không có tác dụng.</summary>
        public static bool Suspended(ClanTactic t) => t.Level > 0 && !t.Active;

        /// <summary>Có nút Nghiên cứu (<c>sqac.e(A)</c>: chức ≥ 3, tức Quân sư, Chủ soái).</summary>
        public static bool ShowsResearch(ClanRole role) => role >= ClanRole.Strategist;

        /// <summary>Dòng 2 của hàng (<c>sqac.d(ah, lv)</c>), xét theo thứ tự: chưa đủ cấp sứ quân, đã tối đa, còn lại giá lên cấp kế.</summary>
        public static TacticLine Line(ClanTactic t, int clanLevel) =>
            clanLevel < t.Need ? TacticLine.Locked : t.Level >= t.Max ? TacticLine.Max : TacticLine.Next;

        /// <summary>Trạng thái mục Quân nhu (<c>sqac.a(sqab, J)</c>) với <paramref name="merit"/> quân công đang có. Client không kiểm điều
        /// kiện ở sứ quân đủ số ngày: chỉ server kiểm.</summary>
        public static SupplyStatus Status(ClanSupply s, ulong merit)
        {
            if (!s.Open) return SupplyStatus.Locked;
            if (s.Bought >= s.Week) return SupplyStatus.WeekLimit;
            if (merit < s.Price) return SupplyStatus.NeedMerit;
            return SupplyStatus.Ready;
        }

        /// <summary>Không đổi khu được ở bản đồ <paramref name="map"/> (<c>sqai.a(sqm, map)</c> = <c>sqm.p</c> có bản đồ này).</summary>
        public static bool ZoneFixed(ClanConfig config, int map) => map == config.CampMap && map != 0 || config.FixedMaps.Contains(map);

        /// <summary>Loại chữ trong hộp khu (<c>sqai.a(sqm, map, zone, name)</c>): doanh trại ghi tên sứ quân, bản đồ cố định khác ghi
        /// "Ải", còn lại số khu.</summary>
        public static ZoneLabel Label(ClanConfig config, int map) =>
            map != 0 && map == config.CampMap ? ZoneLabel.Camp : ZoneFixed(config, map) ? ZoneLabel.Pass : ZoneLabel.Zone;
    }
}
