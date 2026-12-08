using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs: số đo chép từ HudPanels.cs cũ, nay dùng ở BachHoWindow.cs
    public static class HudBachHoSpec
    {
        public static readonly Rect Box = new Rect(235, 13, 600, 465);
        public static readonly Vector4 Grow = new Vector4(2, 0, 0, 4);
        public static readonly Rect Status = new Rect(0, 48, 600, 20);
        public static readonly Rect Session = new Rect(0, 68, 600, 16);
        public static readonly Rect Killer = new Rect(0, 83, 600, 20);
        public static readonly Rect TierInfo = new Rect(0, 140, 600, 16);
        public const float StatusSize = 18, SessionSize = 13, KillerSize = 16.5f, TierInfoSize = 14;
        public static readonly Rect List = new Rect(18.6f, 160, 561, 218);
        public const int Tiers = 4;
        public const float TabX = 19, TabStep = 117.6f, TabY = 107, TabW = 113, TabH = 30;
        public static readonly Rect Mine = new Rect(43, 385, 300, 20);
        public static readonly Rect MineValue = new Rect(353, 385, 200, 20);
        public const float MineSize = 18;
        public static readonly Rect Refresh = new Rect(244, 410, 109, 31);

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs: số đo chép từ HudPanels.cs cũ, nay dùng ở BachHoWindow.cs
        public static class Row
        {
            public const int TopRanks = 3;
            public const float X = 3.4f, Top = 16, Step = 33.3f, W = 531, H = 31.3f;
            public const float Size = 18;
            public static readonly Rect Rank = new Rect(22, 0, 26, 31.3f);
            public static readonly Rect Name = new Rect(56.8f, 0, 220, 31.3f);
            public static readonly Rect Level = new Rect(352, 0, 80, 31.3f);
            public static readonly Rect Damage = new Rect(418, 0, 100, 31.3f);
        }

        /// <summary>
        /// Lịch sử (khác game gốc, chủ game chọn 08/12): game gốc không có, số đặt theo bố cục bảng ở trên. Nút Lịch sử nằm góc phải hàng
        /// nút (nút Làm mới gốc giữ chỗ); trên danh sách và bảng phiên cũ chỗ đó là nút Quay lại. Danh sách dùng đáy của danh sách bảng
        /// (160 + 218) và kéo lên chỗ dòng kết liễu, tab bậc; nút trang giữa hàng nút như Làm mới.
        /// </summary>
        public static class History
        {
            public static readonly Rect Button = new Rect(448, 410, 109, 31);
            public static readonly Rect Header = new Rect(18.6f, 84, 561, 18);
            public static readonly Rect List = new Rect(18.6f, 104, 561, 274);
            public const float HeaderSize = 14, PageSize = 16;
            /// <summary>Nút trang trước / sau và chữ "Trang x/y" quanh tâm nút Làm mới (244 + 109 / 2).</summary>
            public static readonly Rect Prev = new Rect(203, 410, 36, 31), Page = new Rect(243, 410, 111, 31), Next = new Rect(358, 410, 36, 31);

            /// <summary>Một phiên: khung và màu như dòng bảng (<see cref="HudBachHoSpec.Row"/>), cột trong dòng.</summary>
            public static class Row
            {
                public const float Top = 4, Size = 16;
                public static readonly Rect Time = new Rect(10, 0, 140, 31.3f);
                public static readonly Rect Result = new Rect(152, 0, 100, 31.3f);
                /// <summary>Cột co lại khi dọc (danh sách hẹp hơn); cột số người giữ khoảng cách tới mép phải.</summary>
                public static readonly Rect Killer = new Rect(256, 0, 170, 31.3f);
                public static readonly Rect Players = new Rect(426, 0, 95, 31.3f);
            }
        }

        /// <summary>Khi dọc (giả lập <c>sqjv.a</c> 0x2ddedd4, <c>sqo.g</c> đúng, <c>sqo.f()</c> = 1068 như máy thật): rộng
        /// <c>sqat.a(sqo.f()/2, nền)</c> = min(534, W − 40) = 460 cho danh sách <c>sqbn</c> và hàng của mình (ngang 534); danh sách cao 380
        /// (<c>mov w8, 0x17c</c> 0x2de0128; ngang 220 ở 0x2de04f4). <c>sqjv.a(FF)</c> 0x2e017e8 → <c>sqat.a(W, S, khung)</c> 0x28f6634: khung
        /// (460 + 28 + 40) × (469 + 160) = 528 × 629 thu 500/528 như Nhiệm vụ.</summary>
        public static class Portrait
        {
            public const float LandscapeContent = 534, ListGrow = 380 - 220, FramePad = 602 - 534;
            public static float ContentW(float stageW) => Mathf.Min(LandscapeContent, stageW - 40);
            public static float Shrink(float stageW) => ContentW(stageW) - LandscapeContent;
            public static float FrameW(float stageW) => ContentW(stageW) + FramePad;
            public const float FrameH = 469 + ListGrow;
        }
    }
}
