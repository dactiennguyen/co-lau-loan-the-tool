using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#khung-chung-nhóm-a
    public static class HudFrameSpec
    {
        public static class Dialog
        {
            public const string Frame = "ui/x1/panel_dialog_white";
            public static readonly Vector4 FrameSlice = new Vector4(20, 20, 44, 20);
            public const string Plate = "ui/x1/title_plate";
            public static readonly Vector4 PlateSlice = new Vector4(24, 24, 20, 20);
            public const float PlateW = 240, PlateH = 40, PlateTop = -5;
            public const float TitleSize = 18;
            public const string Close = "ui/x1/btn_close";
            public const float CloseSize = 36;
        }

        public static class FullScreen
        {
            public const string Background = "ui/x1/bg_fullscreen";
            public const float Aspect = 1376f / 768f;
        }

        public static class Corner
        {
            public const float Size = 36;
            public const string TL = "ui/x1/frame_corner_tl", TR = "ui/x1/frame_corner_tr", BL = "ui/x1/frame_corner_bl", BR = "ui/x1/frame_corner_br";
        }

        public static class Panel
        {
            public const string Key = "ui/x1/panel_list";
            public const string Plain = "ui/x1/panel_plain";
            public static readonly Vector4 Slice = new Vector4(14, 14, 14, 14);
        }

        public static class Button
        {
            public const string Blue = "ui/x1/btn_blue", Gray = "ui/x1/btn_gray", Yellow = "ui/x1/btn_yellow";
            public static readonly Vector4 Slice = new Vector4(14, 14, 14, 14);
            public const float FontSize = 16;
        }

        public static class Tab
        {
            public const string Active = "ui/x1/tab_active", Normal = "ui/x1/tab";
            public static readonly Vector4 Slice = new Vector4(14, 14, 14, 14);
            public const float FontSize = 16;
        }

        public static class Todo
        {
            public static readonly Rect Box = new Rect(359, 180, 350, 140);
            public static readonly Rect Text = new Rect(0, 50, 350, 40);
            public const float FontSize = 16;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudwindowscs
        public static class Menu
        {
            public static readonly Vector4 FrameSlice = new Vector4(16, 16, 16, 16);
            public static readonly Rect Box = new Rect(768, 150, 300, 342);
            public static readonly Rect Title = new Rect(0, 29, 300, 22);
            public const float TitleSize = 18;
            public static readonly Rect Items = new Rect(4, 50, 292, 262);
            public const float GroupTop = 11.7f, GroupStep = 84, GroupContentPad = 4;
            /// <summary>Lưới 4 cột (<c>com.g.t.sqcc</c>): nhóm nhiều hơn 4 mục xuống hàng, mỗi hàng thêm cao một ô 61 (game gốc 1.2.1 có 5 mục ở
            /// nhóm Nhân vật). Cùng số với <see cref="Portrait"/>.</summary>
            public const int Columns = 4;
            public const float RowStep = 61;
            public const float GroupLabelX = 6, GroupLabelRise = 10, GroupLabelW = 200, GroupLabelH = 20;
            public const float GroupSize = 15;
            public const float ColumnX = 812.5f, ColumnStep = 70, OriginX = 772;
            public const float IconSize = 44, IconDy = 31;
            public static readonly Rect ItemLabel = new Rect(-13, 44 + 1.5f, 70, 18);
            public const float ItemSize = 14;

            public const string Character = "unclassified/i-char", Titles = "unclassified/i-title-badge", Quests = "unclassified/i-task",
                BaoDien = "unclassified/i-book", Rename = "unclassified/i-rename", Look = "unclassified/i-look";
            public const string Friends = "unclassified/i-friend", Clan = "unclassified/i-clan", World = "unclassified/i-ctg",
                Community = "unclassified/i-social";
            public const string Market = "unclassified/i-market", Donate = "unclassified/i-donate", Ranking = "unclassified/i-rank";
            public const string Guide = "unclassified/i-tutorial", Settings = "unclassified/i-config",
                Security = "unclassified/i-security", Logout = "unclassified/i-logout";

            // docs/remake/portrait-mode.md#cửa-sổ: com.g.e.sqbl.a(Stage) 1.1.2 0x2956b14 (giả lập): padTop = sqfq.a() + 4, padRight = squ.f() (0 trên máy);
            // sqfq.a() 0x393d894 = stage cao − (sqfq.y + G.y) = đáy hàng sự kiện (dọc 115 + 60 = 175, HudClusterSpec.Portrait); ô cuộn cao
            // max(60, min(nội dung, H − padTop − 8 − phần khung)), phần khung 84 (Frida P-menu.tw.log: khung 300 × 485, cuộn 280 × 401 ở 54).
            // Nội dung (Frida): nhóm = nhãn 15 + 2 + hàng 61, cách nhóm 6; 1.1.2 mỗi nhóm một hàng → 4 · 78 + 3 · 6 = 330.
            public static class Portrait
            {
                public const float Top = 175 + 4, Bottom = 8, Chrome = 84, MinScroll = 60;
                const float GroupHead = 15 + 2, Row = 61, GroupGap = 6;
                /// <summary>Nội dung 1.1.2: bốn nhóm, mỗi nhóm một hàng.</summary>
                public const float Content = 4 * (GroupHead + Row) + 3 * GroupGap;
                public const float ItemsBottom = 30;

                /// <summary>Nội dung có <paramref name="groups"/> nhóm, tổng <paramref name="rows"/> hàng ô (máy 1.2.0+ có thêm Đổi tên, Ngoại hình
                /// nên nhóm Nhân vật hai hàng, khung cao hơn).</summary>
                public static float ContentOf(int groups, int rows) => groups * GroupHead + rows * Row + (groups - 1) * GroupGap;

                /// <param name="top">đỉnh khung: <see cref="Top"/>, trừ <see cref="HudClusterSpec.Portrait.RowLift"/> khi hàng sự kiện dời lên
                /// (nút Nạp ẩn, project đặt 05/12).</param>
                /// <param name="content">cao nội dung (<see cref="ContentOf"/>); mặc định <see cref="Content"/>.</param>
                public static float Height(float stageH, float top = Top, float content = Content) =>
                    Mathf.Max(MinScroll, Mathf.Min(content, stageH - top - Bottom - Chrome)) + Chrome;
            }
        }
    }
}
