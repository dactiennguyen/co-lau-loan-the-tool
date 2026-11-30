namespace Games.Core.World
{
    /// <summary>
    /// Ngày đêm của bản đồ, đọc trong code game 1.1.2 (docs/app/events/06-map-mobs.md#ngày-đêm):
    /// <list type="bullet">
    /// <item>Pha theo giờ máy: com.mh.sqst.b() (0x1950d6c) gọi sqst.a(System.currentTimeMillis()), sqst.a(int giờ) (0x19501a8):
    /// 6–18 giờ là 1 (ngày), 19–21 giờ là 2 (chạng vạng), còn lại là 3 (đêm).</item>
    /// <item>Độ sáng theo pha: sqst.b(int) (0x19505e4): pha 2 là −25, pha 3 là −40, còn lại 0.</item>
    /// <item>Màu nhuộm nền: sqks.a(int) (0x10978ec): ≥ 0 là −1 (không nhuộm), −25 là 0xFFD4B4, −40 là 0x4D619E, số âm khác là
    /// xám g = 255·(v + 100)/100. sqir.e(v) = sqks.a() ? sqks.a(v) : −1 (0xf8b584), gán vào sqt.s (sqt.a(int), 0x71da64) lúc
    /// vào bản đồ (sqir.J 0xee4d94) và khi đổi pha (sqir.P 0xf8a8a8).</item>
    /// <item>sqt.b(sql, int, int) (0x726218): sqt.s ≠ −1 thì sql.b(s) (đặt màu batch) rồi vẽ ảnh nền: ảnh nền bị nhân với màu
    /// này. Ảnh 10045 của Hang Bạch Hổ có đáy sáng (153, 149, 181); nhân 0x4D619E thành (46, 56, 112), đúng màu tối dưới nền
    /// trong ảnh 1.1.2 captures/ui1-2026-11-29/04-closed.png.</item>
    /// </list>
    /// Chưa làm: sqst.a(int, int) cho bản đồ có pha cố định (sqlr.h() 1–3), cờ bật tắt sqks.a() (sqk.b(sqk.b())), màu nhuộm lớp ô
    /// (sqss.b(sqks.c(…))) và nhân vật (squ.a(sqks.b(…))).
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

        /// <summary>Màu nhuộm ảnh nền theo giờ máy, −1 là không nhuộm.</summary>
        public static int BackdropTint(int hour) => Tint(Light(Period(hour)));
    }
}
