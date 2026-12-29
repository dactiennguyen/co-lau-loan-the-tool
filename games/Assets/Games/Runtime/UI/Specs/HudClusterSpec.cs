using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
    public static class HudClusterSpec
    {
        public const string DimOverlay = "ui/x1/dim_overlay";
        public static readonly Vector4 DimSlice = new Vector4(4, 4, 4, 4);
        public const string BadgeDot = "ui/x1/badge_dot_red";
        public const float BadgeSize = 14;
        public static readonly Rect NameBacking = new Rect(918, 22, 150, 28);
        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs: com.g.t.sqfr.touchDown 0x390d584, x.contains → com.g.sqa.a(false) → sqkm (bản đồ thế giới), như nút z
        public static readonly Rect MapTap = NameBacking;

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
        public static class Round
        {
            public const string Mail = "ui/btn_mail", Topup = "ui/btn_topup", Menu = "unclassified/iconmenu", Map = "ui/btn_map";
            // Project đặt 14/12 (chủ game chọn): nút Nạp Kim, docs/app/hud-windows.md#nút-nạp-kim
            public const string Donate = "ui/btn_donate";
            public const float MailX = 718, TopupX = 768, MenuX = 818, MapX = 868;
            public const float Y = 14, Size = 44;
            public const float Step = MapX - MenuX;
            public static readonly Rect MailDot = new Rect(750, 12, BadgeSize, BadgeSize);

            // docs/app/hud-windows.md#nút-nạp-ẩn
            public const float MailXNoTopup = 768;
            public const float DotDx = Size - BadgeSize + 2, DotDy = -2;
        }

        public const float MapNameSize = 16;
        public static readonly Rect MapName = new Rect(922, 24, 142, 22);
        public const string MapNameEllipsis = "...";

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
        public static class Zone
        {
            public static readonly Rect Box = new Rect(918, 52, 150, 26);
            public static readonly Rect Top = new Rect(0, 0, 150, 13);
            public static readonly Rect Bottom = new Rect(0, 26, 150, 13);
            public const float TextSize = 14;
            public static readonly Rect Text = new Rect(42.5f, 2, 51, 23);
            public const string Arrow = "unclassified/menu-tamgiac2";
            public static readonly Rect ArrowRect = new Rect(124, 10, 14, 10);
            public static readonly Rect TextNoArrow = new Rect(49.5f, 2, 51, 23);
            public static readonly Rect Tap = new Rect(0, 0, 150, 26);
            // Chữ dài hơn "Khu N" ("Tranh Bá · Khu 3" trong hộp dọc rộng 112, tên sứ quân ở doanh trại) thu cỡ cho cách hai đầu bo tròn
            // của hộp TextPad, không nhỏ hơn MinTextSize; có mũi tên thì chừa thêm ArrowRoom [project đặt].
            public const float TextPad = 8, ArrowRoom = 14, MinTextSize = 10;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs
        public static class Row
        {
            public const float Height = 150;
            public const float Right = 1068, Top = 82, BackingH = 64, WidthPad = 10;
            public const float ToggleW = 26, ToggleH = 40;
            // Ô thứ ba: game gốc là Bảo điển (sqfq.m), project đặt BXH; Bảo điển còn trong Menu (docs/app/hud-windows.md#đặc-quyền-comgesqfn).
            public static readonly string[] Icons = { "unclassified/i-event", "unclassified/icon10", HudFrameSpec.Menu.Ranking, "unclassified/i-tiger", "unclassified/i-auto" };
            public const int RightIconX = 1014, IconStep = 54;
            public const float IconY = 88, IconSize = 44;
            public const float LabelSize = 12;
            public const float LabelDx = 13, LabelY = 128, LabelW = 70, LabelH = 15;
            public const float ShadowOffset = 1;
            public const int WelfareIndex = 1, ShortCount = 4, FullCount = 5;

            public static float Width(int n) => IconStep * n + WidthPad;

            public static float IconX(int n, int i) => RightIconX - (n - 1 - i) * IconStep;

            public static Rect Backing(int n) => new Rect(Right - Width(n), Top, Width(n), BackingH);

            public static Rect Toggle(int n) => new Rect(Right - Width(n) - ToggleW, Top, ToggleW, ToggleH);
            public const float WelfareDotDx = 32, WelfareDotY = 86;
        }

        // docs/remake/portrait-mode.md#cụm-trên-phải: nhánh dọc của com.g.t.sqfq.a(float w, float h, boolean dọc) (1.1.2 0x393bd68)
        // đặt W = 36, X = 38, Y = 4, Z = 112, U = 40, V = 14; layout 0x39198f0, draw 0x39248e0, a11 0x3930da4 (ô Khu),
        // a12 0x393544c (chấm), a13 0x3936114 (nút tròn), a14 0x3936b3c (icon + chữ). Giả lập 03/12 ở 500 × 1068: cụm ở
        // (W − 300, H − 160) y lên = (200, 10) y xuống, đúng Frida v.sqfu P-map.tw.log. Toạ độ khung dọc 500 × 1068, y xuống, neo phải.
        public static class Portrait
        {
            public const float RoundSize = 38;
            public static readonly Rect Mail = new Rect(262, 50, RoundSize, RoundSize);   // D (62, 72) trong cụm; ẩn nút nạp thì dời lên NoTopupLift
            // Bên trái Thư là khung máu (tới x ≈ 252) nên dọc đặt nút Nạp Kim ngay dưới Thư (hàng icon bắt đầu y 85); có nút Nạp thì
            // cụm không dời lên, dưới Thư hết chỗ: đứng bên phải nút Nạp ở tầng trên.
            public static readonly Rect Donate = new Rect(262, 44, RoundSize, RoundSize), DonateWithTopup = new Rect(331, 4, RoundSize, RoundSize);
            public static readonly Rect Topup = new Rect(289, 4, RoundSize, RoundSize);   // E (89, 118): tầng trên
            public static readonly Rect Menu = new Rect(304, 50, RoundSize, RoundSize);   // F (104, 72)
            public static readonly Rect Map = new Rect(346, 50, RoundSize, RoundSize);    // z (146, 72)
            public const float DotDx = RoundSize - BadgeSize + 2, DotDy = -2;               // a12: (nút.x + rộng − 14 + 2, nút.y − 2)
            public static readonly Rect MailDot = new Rect(Mail.x + DotDx, Mail.y + DotDy, BadgeSize, BadgeSize);

            // Project đặt 05/12 (người dùng chọn, không phải game gốc): ẩn nút Nạp (tầng trên) thì tầng dưới (Thư, Chức năng, Bản đồ,
            // tên bản đồ, ô Khu) dời lên đúng một tầng cho sát góc trên phải. Hàng icon dời ít hơn: đỉnh nền hàng 115 − 36 = 79, vẫn
            // dưới đáy khung máu / kinh nghiệm góc trên trái (~75,5 trên mock 1080 × 2376) vì nút mũi tên hàng nằm ngang chỗ khung đó.
            public const float NoTopupLift = 46;   // Mail.y − Topup.y
            public const float RowLift = 36;

            public static readonly Rect NameBacking = new Rect(388, 55, 112, 28);          // x (188, 77, 112, 28)
            public static readonly Rect MapTap = NameBacking;                               // x.contains → bản đồ thế giới (sqfr.touchDown 0x390d584)
            public const float MapNameSize = 14;                                           // sqey.y regular14 khi X == 38
            // sqd.a(…, rộng Z − 8, x + 4, …, "..."). Dọc: đỉnh chữ y lên = đáy nền + (28 + com.a.sqd.b()) / 2 (fqdraw, b() = 17 ở
            // regular14 theo gdx_layout), chữ vẽ thấp hơn 4 → đỉnh chữ hoa = đỉnh nền + 10 = 65 (máy P-map.png: 65,3). Ô 22 đặt ở 58 để
            // chữ hoa Unity rơi vào 65,3 (mock 04/12; ở 57 thì 64,4).
            public static readonly Rect MapName = new Rect(392, 58, 104, 22);
            public const float MapNameCapTop = 65;

            public static class Zone
            {
                public static readonly Rect Box = new Rect(388, 85, 112, 26);              // y (188, 49, 112, 26)
                public static readonly Rect Top = new Rect(0, 0, 112, 13);
                public static readonly Rect Bottom = new Rect(0, 26, 112, 13);
                public static readonly Rect Text = new Rect(23.5f, 2, 51, 23);             // tâm (rộng − 14) / 2 = 49 khi có mũi tên
                public static readonly Rect TextNoArrow = new Rect(30.5f, 2, 51, 23);      // tâm rộng / 2 = 56
                public static readonly Rect ArrowRect = new Rect(86, 10, 14, 10);          // rộng − 26
                public static readonly Rect Tap = new Rect(0, 0, 112, 26);
            }

            public static class Row
            {
                public const float Right = 500, Top = 115, BackingH = 60, WidthPad = 14;   // G (W − rộng, −15, rộng, 60) trong cụm
                public const float IconY = 121, IconSize = 40;                             // O[i] (…, −1, 40, 40)
                public const float LabelDx = 15, LabelY = 157;                             // chữ tâm icon.x + 20, y lên = icon + 4
                public const float WelfareDotDx = IconSize - BadgeSize + 2, WelfareDotY = IconY - 2;

                public static float Width(int n) => HudClusterSpec.Row.IconStep * n + WidthPad;

                public static float IconX(int n, int i) => Right - (n - i) * HudClusterSpec.Row.IconStep;

                public static Rect Backing(int n) => new Rect(Right - Width(n), Top, Width(n), BackingH);

                public static Rect Toggle(int n) => new Rect(Right - Width(n) - HudClusterSpec.Row.ToggleW, Top, HudClusterSpec.Row.ToggleW, HudClusterSpec.Row.ToggleH);
            }
        }
    }
}
