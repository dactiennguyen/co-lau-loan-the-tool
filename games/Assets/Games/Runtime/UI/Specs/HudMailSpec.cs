using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs: số đo chép từ HudPanels.cs cũ, nay dùng ở MailWindow.cs, MailSendWindow.cs
    public static class HudMailSpec
    {
        public static readonly Rect Box = new Rect(170, 24, 726, 443);
        public static readonly Vector4 Grow = new Vector4(4, 1, 6, 4);
        public static readonly float[] TabX = { 178, 314.7f, 431 }, TabW = { 133, 113.3f, 116 };
        public const float TabY = 45, TabH = 29;
        public static readonly Rect List = new Rect(17, 81.5f, 345.5f, 294.5f);
        public static readonly Rect Detail = new Rect(371.4f, 81.5f, 338.6f, 294.5f);
        public const float RowX = 13, RowTop = 13.5f, RowStep = 54;
        public static readonly Rect Pick = new Rect(371.4f, 187, 338.6f, 22);
        public static readonly Rect Line = new Rect(385, 309, 310, 1);
        public static readonly Rect NoItem = new Rect(371.4f, 327, 338.6f, 22);
        public const float HintSize = 14;
        public static readonly Rect DeleteAll = new Rect(18, 387, 105.6f, 38);
        public static readonly Rect Delete = new Rect(133.6f, 387, 106.4f, 38);
        public static readonly Rect Claim = new Rect(487, 387, 105.5f, 38);
        public static readonly Rect ClaimAll = new Rect(603.5f, 387, 106.5f, 38);

        /// <summary>Các ô của cửa sổ theo hướng đang chạy (ngang: các số trên, dọc: <see cref="Portrait"/>).</summary>
        public sealed class Layout
        {
            public Rect List, Detail, Pick, Line, NoItem, DeleteAll, Delete, Claim, ClaimAll;
            public float[] TabX, TabW;
            public float TabY, TabH;
            /// <summary>Dòng thư rộng thêm (sqdf.draw: rộng dòng = j − 48, các chữ bên phải neo ở rộng − 8).</summary>
            public float RowGrow;
            /// <summary>Chữ trong ô nội dung rộng thêm (khung chi tiết sqcy rộng L − 12).</summary>
            public float ContentGrow;

            public static Layout Now => Games.UI.StageMode.Portrait ? Portrait.Box : Landscape;

            static Layout _landscape;
            static Layout Landscape => _landscape ??= new Layout
            {
                List = HudMailSpec.List, Detail = HudMailSpec.Detail, Pick = HudMailSpec.Pick, Line = HudMailSpec.Line, NoItem = HudMailSpec.NoItem,
                DeleteAll = HudMailSpec.DeleteAll, Delete = HudMailSpec.Delete, Claim = HudMailSpec.Claim, ClaimAll = HudMailSpec.ClaimAll,
                TabX = HudMailSpec.TabX, TabW = HudMailSpec.TabW, TabY = HudMailSpec.TabY, TabH = HudMailSpec.TabH,
            };
        }

        // docs/remake/portrait-mode.md#cửa-sổ: com.g.e.sqcx (jadx 1.1.2) khi sqo.g: K = L = sqo.h − 28 = 472; danh sách ScrollPane (K − 12) × 250,
        // chi tiết sqcy (L − 12) × 300 padTop 6, hàng nút 48 (Xóa hết, Xóa trái; Nhận, Nhận hết phải; 110 × 42, cách 6, padTop 6),
        // Stack (K − 12) × 604, hàng tab cao 32 padBottom 4. Khung 500 × 704 (Frida P-mail.tw.log: bảng 0, 179). Toạ độ tính từ góc khung.
        public static class Portrait
        {
            public const float W = 500, H = 44 + 32 + 4 + 556 + 48 + 20;
            public const float RowW = 460 - 48;

            public static readonly Layout Box = new Layout
            {
                List = new Rect(20, 80, 460, 250),
                Detail = new Rect(20, 336, 460, 300),
                // Lời nhắc, gạch, "(Không có vật phẩm)" giữ khoảng cách tới đỉnh khung chi tiết như bản ngang (khung cùng cao 300).
                Pick = new Rect(20, 336 + (187 - 81.5f), 460, 22),
                Line = new Rect(34, 336 + (309 - 81.5f), 432, 1),
                NoItem = new Rect(20, 336 + (327 - 81.5f), 460, 22),
                // Frida P-mail.tw.log: (20, 821), (136, 821), (254, 821), (370, 821) 110 × 42.
                DeleteAll = new Rect(20, 642, 110, 42), Delete = new Rect(136, 642, 110, 42),
                Claim = new Rect(254, 642, 110, 42), ClaimAll = new Rect(370, 642, 110, 42),
                // Frida v.sqfn (20, 223) 460 × 32: TextButton x 63 / 200 / 318, rộng 135 / 116 / 116.
                TabX = new[] { 63f, 200f, 318f }, TabW = new[] { 135f, 116f, 116f }, TabY = 44, TabH = 32,
                RowGrow = RowW - Row.W,
                ContentGrow = 432 - 310,
            };
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs: số đo chép từ HudPanels.cs cũ, nay dùng ở MailWindow.cs, MailSendWindow.cs
        public static class Row
        {
            public const float W = 300, H = 49;
            public const string IconOpen = "ui/x1/icon_mail_open", IconClosed = "ui/x1/icon_mail_closed";
            public const string Stamp = "unclassified/stamp_claimed";
            public static readonly Rect Icon = new Rect(8, 7.5f, 35, 33);
            public static readonly Rect DotRect = new Rect(33, 4, 12, 12);
            public static readonly Rect Title = new Rect(51.4f, 6, 200, 20);
            public static readonly Rect From = new Rect(51.4f, 24, 120, 18);
            public const float TimeX = 172, TimeClaimedX = 106, TimeY = 24, TimeW = 120, TimeH = 18;
            public static readonly Rect StampRect = new Rect(233, 9, 57, 25);
            public const float StampAngle = 8;
            public static readonly Rect Gift = new Rect(232, 6, 60, 18);
            public const float TitleSize = 14, SmallSize = 13;
        }

        // docs/app/hud-windows.md#bảng-vật-phẩm-màu-và-bố-cục-theo-code-3011
        public static class Content
        {
            public static readonly Rect Title = new Rect(14, 10, 310, 22);
            public static readonly Rect From = new Rect(14, 34, 310, 18);
            public static readonly Rect Body = new Rect(14, 58, 310, 150);
            public static readonly Rect Claimed = new Rect(14, 200, 310, 20);
            public const float TitleSize = 16, TextSize = 14;
            public const float GiftX = 14, GiftStep = 50, GiftY = 236, GiftSize = 48;
            public const float ClaimedTint = 0.45f;
        }
    }
}
