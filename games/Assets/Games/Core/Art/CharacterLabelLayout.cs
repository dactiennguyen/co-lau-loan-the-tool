using System;

namespace Games.Core.Art
{
    /// <summary>
    /// Sứ quân của nhân vật, hiện thành thẻ trên đầu (lớp <c>com.mh.ad.sqaf</c>, giữ ở <c>sqcc.ag</c>). Đọc bằng <c>sqaf.a(sqm)</c>
    /// 0x223a864: <c>i32 id; string tên; i8 cờ; i8 chức</c>. Có ở cuối bản ghi người chơi (<c>sqpv.a12</c> 0x18816a0, ví dụ
    /// <c>4, "WATER7"</c> trong s2c/1167) và trong gói riêng s2c/1267 (hằng 1267 của sqaf). Có sứ quân khi id &gt; 0
    /// (<c>sqaf.a()</c> 0x223a4cc). Cờ là ảnh <c>sq_tag_&lt;cờ&gt;</c> (8 ảnh 20 × 20, <c>com.mh.q.sqh.bB</c>); ô sứ quân trong
    /// giao diện (<c>com.g.p.sqcn</c>) cũng vẽ cờ này rồi "Sứ quân " + tên + " (" + tên chức + ")". Ví dụ trên ảnh chụp:
    /// sứ quân "Chiến", cờ lông vũ đỏ (sq_tag_0), cùng tên và cờ với cửa sổ Sứ quân (captures/ui2-2026-11-30/p13-suquan.png).
    /// </summary>
    [Serializable]
    public sealed class ClanTag
    {
        public int id;
        public string name = "";
        /// <summary>Chỉ số cờ 0…7: ảnh sq_tag_N trên đầu.</summary>
        public int icon;
        /// <summary>Chức trong sứ quân, tên theo <see cref="RoleNames"/> (<c>com.mh.ad.sqy.a(int)</c>).</summary>
        public int role;

        /// <summary>
        /// Tên chức (<c>com.mh.ad.sqy.f</c>, String[5] dựng ở clinit 0x220d014, phần tử 4 ở 0x220d3e4 = chuỗi pool 0x24e55):
        /// "Quân sĩ", "Tinh binh", "Thống lĩnh", "Quân sư", "Chủ soái". [Đo]
        /// </summary>
        public static readonly string[] RoleNames = { "Quân sĩ", "Tinh binh", "Thống lĩnh", "Quân sư", "Chủ soái" };

        public bool Visible => id > 0;

        public string RoleName => role >= 0 && role < RoleNames.Length ? RoleNames[role] : "";
    }

    /// <summary>
    /// Toạ độ tên và thẻ sứ quân trên đầu nhân vật, đọc trong code (đơn vị stage, y hướng xuống; docs/app/character-sprites.md#tên-và-thẻ):
    /// <c>sqlp.b(sql, x, y)</c> 0x1292fa4 vẽ nhân vật rồi tên, <c>sqlp.c(sql, cx, y)</c> 0x1296694 vẽ thẻ sứ quân, các hàm chia chỗ ở
    /// <c>com.mh.ad.sqag</c> (hằng 20, 4, 0). x, y truyền vào là góc trên-trái khung nhân vật.
    /// </summary>
    public static class CharacterLabelLayout
    {
        /// <summary>Cỡ cờ sứ quân và khoảng cách tới chữ (<c>sqag</c>: 20, 4).</summary>
        public const int IconSize = 20, IconGap = 4;
        /// <summary>Tên nằm trên đỉnh khung một khoảng 10 cộng một dòng chữ.</summary>
        public const int NameGap = 10;

        /// <summary>Tâm ngang của tên: mép trái khung + <c>sqci.C</c>/2 (C = 168/2 = 84), tức giữa khung.</summary>
        public static int CenterX(int frameLeft, int frameWidth = 84) => frameLeft + frameWidth / 2;

        /// <summary>Đỉnh dòng tên: <c>y − font.b() − 10</c>.</summary>
        public static int NameTop(int frameTop, int lineHeight) => frameTop - lineHeight - NameGap;

        /// <summary>Cao hàng thẻ: <c>sqag.a(int)</c> = Math.max(20, cao dòng).</summary>
        public static int RowHeight(int lineHeight) => Math.Max(IconSize, lineHeight);

        /// <summary>Đỉnh hàng thẻ: <c>sqag.c(y, cao dòng)</c> = y − cao hàng, với y là đỉnh dòng tên.</summary>
        public static int RowTop(int nameTop, int lineHeight) => nameTop - RowHeight(lineHeight);

        /// <summary>Mép trái biểu tượng: <c>sqag.a(cx, rộng chữ)</c> = cx − (rộng + 24)/2 (chia nguyên của Java).</summary>
        public static int IconLeft(int centerX, int textWidth) => centerX - (textWidth + IconSize + IconGap) / 2;

        /// <summary>Mép trái chữ: <c>sqag.b</c> = mép trái biểu tượng + 24.</summary>
        public static int TextLeft(int centerX, int textWidth) => IconLeft(centerX, textWidth) + IconSize + IconGap;

        /// <summary>Đỉnh biểu tượng: <c>sqag.d(đỉnh hàng, cao dòng)</c> = đỉnh + (cao hàng − 20)/2.</summary>
        public static int IconTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - IconSize) / 2;

        /// <summary>Đỉnh chữ thẻ: <c>sqag.e(đỉnh hàng, cao dòng)</c> = đỉnh + (cao hàng − cao dòng)/2.</summary>
        public static int TextTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - lineHeight) / 2;

        /// <summary>
        /// Màu tên (<c>sqlp.b</c>): <c>sqlp.u</c> = false vẽ <c>Color.CYAN</c>; u = true giữ màu đang đặt của phông (trắng, vì mỗi lần
        /// vẽ xong đều đặt lại <c>Color.WHITE</c>). Frida 30/11 đọc mọi <c>sqlp</c> trên Làng Thanh Khê: đúng một nhân vật u = false,
        /// là nhân vật của mình (tên trùng HUD); mọi người khác u = true. [Đo code + Frida]
        /// </summary>
        public static uint NameColor(bool self) => self ? 0xFF00FFFFu : 0xFFFFFFFFu;

        /// <summary>Màu chữ tên sứ quân: <c>sqlp.af</c> = Color(1, 214/255, 96/255, 1) (clinit 0x1299d28). [Đo]</summary>
        public const uint TagColor = 0xFFFFD660;

        /// <summary>
        /// Cao dòng <c>font.b()</c> của phông tên <c>sqey.p</c> = "chelthmsd14": <c>com.a.sqd.b()</c> (0x6c84fc) trả
        /// (int)(getLineHeight() × 1,2) với phông msdf <c>com.a.sqa</c> (hằng 1,2 ở 0x6c8e64). Frida 30/11: lớp com.a.sqa,
        /// getLineHeight 14,583, <c>b()</c> = 17. Khớp lệnh vẽ: tên ở y = y(sqlp.b) − 27 = − 17 − 10. [Đo code + Frida]
        /// </summary>
        public const int NameLineHeight = 17;
        public const int NameFontSize = 14;
        /// <summary>Bóng chữ của "chelthmsd14": màu <c>sqb.v</c> = (0, 0, 0, 0,75), lệch mặc định Vector2(2, 2) của com.a.sqc. [Đo]</summary>
        public const uint ShadowColor = 0xBF000000;
    }
}
