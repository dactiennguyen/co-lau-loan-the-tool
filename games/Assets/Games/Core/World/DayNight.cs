namespace Games.Core.World
{
    /// <summary>
    /// Ngày đêm của bản đồ, đọc trong code game 1.1.2 (docs/app/events/06-map-mobs.md#ngày-đêm):
    /// <list type="bullet">
    /// <item>Giờ: com.mh.sqst.b() (0x1950d6c) gọi sqst.a(System.currentTimeMillis()) (0x19510dc, giữ 30 s), trong đó giờ =
    /// com.mh.sqtp.c(ms) (0x1975ffc) = sqtp.g(ms)/3 600 000 với sqtp.g(ms) (0x1976aac) = ms + 25 200 000 − sqtp.f(ms)·86 400 000,
    /// sqtp.f(ms) (0x1976920) = (ms + 25 200 000)/86 400 000: giờ Việt Nam UTC+7 cố định, không theo múi giờ của máy.</item>
    /// <item>Pha: sqst.a() (0x195076c) = sqst.b(sqst.a(sqlr.h(), giờ)). sqst.a(int đặt, int giờ) (0x1950314): đặt 1–3 thì trả
    /// đặt, không thì sqst.a(giờ) (0x19501a8): 6–18 giờ là 1 (ngày), 19–21 giờ là 2 (chạng vạng), còn lại 3 (đêm). sqlr.h()
    /// (0x12a244c) là cài đặt "time_of_day" của người chơi: vị trí chuỗi trong sqlr.E = {"auto", "day", "dusk", "night"}
    /// (clinit 0x12b0cf4), không có hoặc lạ thì 0 = tự động (sqlr.d(String) 0x12a33e4).</item>
    /// <item>Độ sáng theo pha: sqst.b(int) (0x19505e4): pha 2 là −25, pha 3 là −40, còn lại 0.</item>
    /// <item>Màu nhuộm nền: sqks.a(int) (0x10978ec): ≥ 0 là −1 (không nhuộm), −25 là 0xFFD4B4, −40 là 0x4D619E, số âm khác là
    /// xám g = 255·(v + 100)/100. sqir.e(v) = sqks.a() ? sqks.a(v) : −1 (0xf8b584), gán vào sqt.s (sqt.a(int), 0x71da64) lúc
    /// vào bản đồ (sqir.J 0xee4d94) và khi đổi pha (sqir.P 0xf8a8a8).</item>
    /// <item>Cờ bật: sqks.a() (0x1097584) = com.mh.sqk.b(sqk.b()): sqk.b() (0x6f7340) là bậc tài nguyên sqk.i ("asset_tier",
    /// clinit 0), sqk.b(int t) (0x6f507c) = t ≤ 4 và bit t của 0x16 bật, tức t là 1, 2 hoặc 4; bậc 0 thì không nhuộm.</item>
    /// <item>sqt.b(sql, int, int) (0x726218): sqt.s ≠ −1 thì sql.b(s) (đặt màu batch) rồi vẽ ảnh nền: ảnh nền bị nhân với màu
    /// này. Ảnh 10045 của Hang Bạch Hổ có đáy sáng (153, 149, 181); nhân 0x4D619E thành (46, 56, 112), đúng màu tối dưới nền
    /// trong ảnh 1.1.2 captures/ui1-2026-11-29/04-closed.png.</item>
    /// </list>
    /// Chưa làm: màu nhuộm lớp ô (sqss.b(sqks.c(…))) và nhân vật (squ.a(sqks.b(…))).
    /// </summary>
    public static class DayNight
    {
        public const int Day = 1, Dusk = 2, Night = 3;

        /// <summary>sqst.a(int): pha theo giờ trong ngày (0–23).</summary>
        public static int Period(int hour)
        {
            if (hour >= 6 && hour <= 18) return Day;
            if (hour >= 19 && hour <= 21) return Dusk;
            return Night;
        }

        /// <summary>sqst.b(int): độ sáng của pha.</summary>
        public static int Light(int period) => period == Dusk ? -25 : period == Night ? -40 : 0;

        /// <summary>sqks.a(int): màu nhuộm 0xRRGGBB, −1 là không nhuộm.</summary>
        public static int Tint(int light)
        {
            if (light >= 0) return -1;
            if (light == -25) return 0xFFD4B4;
            if (light == -40) return 0x4D619E;
            int v = 255 * light + 25500;
            int g = v > -100 ? v / 100 : 0;
            return g | g << 8 | g << 16;
        }

        /// <summary>Cài đặt "time_of_day" (sqlr.E): 0 tự động theo giờ, 1 luôn ngày, 2 luôn chạng vạng, 3 luôn đêm.</summary>
        public const int Auto = 0;

        /// <summary>sqst.a(int, int): pha đặt tay 1–3 thì dùng, không thì theo giờ.</summary>
        public static int Period(int timeOfDay, int hour) => timeOfDay >= Day && timeOfDay <= Night ? timeOfDay : Period(hour);

        /// <summary>sqtp.c(long): giờ (0–23) ở UTC+7 của thời điểm Unix <paramref name="unixMillis"/> (ms).</summary>
        public static int Hour(long unixMillis)
        {
            long day = 86400000L, ms = unixMillis + 25200000L;
            long inDay = ms - (ms / day) * day;
            return (int)(inDay / 3600000L);
        }

        /// <summary>sqk.b(int): bậc tài nguyên 1, 2, 4 thì có nhuộm ngày đêm (sqks.a()).</summary>
        public static bool Enabled(int assetTier) => assetTier >= 0 && assetTier <= 4 && ((1 << assetTier) & 0x16) != 0;

        /// <summary>Màu nhuộm ảnh nền theo giờ (0–23), −1 là không nhuộm.</summary>
        public static int BackdropTint(int hour) => Tint(Light(Period(hour)));

        /// <summary>
        /// Màu nhuộm ảnh nền như sqir.e(sqst.a()) tại thời điểm Unix <paramref name="unixMillis"/>: giờ UTC+7, cài đặt
        /// <paramref name="timeOfDay"/>, cờ bậc tài nguyên <paramref name="enabled"/>. −1 là không nhuộm.
        /// </summary>
        public static int BackdropTint(long unixMillis, int timeOfDay, bool enabled) =>
            enabled ? Tint(Light(Period(timeOfDay, Hour(unixMillis)))) : -1;
    }
}
