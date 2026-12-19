using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Menu người chơi (chạm khung mục tiêu), hộp Báo cáo, bảng Xem thông tin. Số đo và địa chỉ: docs/app/player-menu-ui.md.
    /// Toạ độ sân khấu 1068 × 500, y xuống.
    /// </summary>
    public static class HudPlayerMenuSpec
    {
        /// <summary>Đỉnh hộp cao <paramref name="h"/> giữa vùng cao <c>H − 6</c> như cửa hàng (<c>sqau</c>): <c>H − 6 − floor((H − 6 − h) / 2) − h</c>.</summary>
        public static float CenteredTop(float stageH, float h) => stageH - 6 - Mathf.Floor((stageH - 6 - h) / 2) - h;

        // docs/app/player-menu-ui.md#bố-cục-menu: sqi (R, U, V, W, X, Y, o, r, aa, ad), sqbe.draw 0x32793cc.
        public static class Menu
        {
            /// <summary>Neo menu so với góc trên trái khung mục tiêu: <c>sqq(fx + 24, fy + 99)</c>.</summary>
            public const float AnchorDx = 24, AnchorDy = 99;
            public const float W = 200, BaseH = 26, RowStep = 50, EmptyH = 32;
            public const string Panel = "ui/popup_panel";
            public static readonly Vector4 PanelSlice = new Vector4(20, 20, 20, 20);
            public const string Nub = "ui/popup_nub";
            public const float NubW = 35, NubH = 21, NubDy = -12.8f;
            public const string Row = "ui/popup_item_normal", RowPressed = "ui/popup_item_pressed", RowDisabled = "ui/popup_item_disabled";
            public const float RowX = 8, RowTop = 16, RowW = 184, RowH = 44;
            public const float IconDx = 12, IconDy = 8, IconSize = 28;
            public const float TextDx = 48, TextSize = 14, TextOutline = 1;
            /// <summary>Màu chữ nút xám (clinit <c>sqbe</c> 0x32827fc).</summary>
            public static readonly Color Disabled = new Color(0.82f, 0.84f, 0.88f, 1);
            public const string IconChallenge = "ui/ic_action_challenge", IconFriend = "ui/ic_action_friend", IconInfo = "ui/ic_action_info";
            public const string IconChat = "unclassified/iconchat";

            /// <summary>Cao nền cho <paramref name="rows"/> dòng (<c>sqi.a(n)</c> 0x1d3d6a4).</summary>
            public static float Height(int rows) => rows > 0 ? BaseH + RowStep * rows : EmptyH;
        }

        // docs/app/player-menu-ui.md#hộp-báo-cáo-comgdsql: bảng của sql (pad, rộng) đọc từ jadx; cao từng dòng chữ và ô chưa đo.
        public static class Report
        {
            /// <summary>Lề của khung <c>sqbb</c> (trái, trên, phải, dưới) như bảng Thông tin.</summary>
            public const float PadLeft = 20, PadTop = 44, PadRight = 20, PadBottom = 20;
            public const float ContentW = 420, TextW = 364;
            public const float AskTop = 14, AskH = 20;
            public const float ChecksLeft = 28, ChecksTop = 12, CheckStep = 8, CheckBox = 32, CheckSize = 14;
            public const float WarningTop = 12, WarningH = 18, WarningSize = 14;
            public const float ButtonsTop = 16, ButtonW = 130, ButtonH = 40, ButtonGap = 16;
            /// <summary>Hàng trống cao 12 dưới nội dung của <c>sqbb</c>.</summary>
            public const float BottomRow = 12;
            /// <summary>Lời cảnh báo màu <c>sqb.p</c>.</summary>
            public const uint WarningInk = 0x0b1b59;

            public static float ContentH =>
                AskTop + AskH + ChecksTop + 4 * CheckBox + 3 * CheckStep + WarningTop + WarningH + ButtonsTop + ButtonH + BottomRow;

            public static float W => PadLeft + ContentW + PadRight;
            public static float H => PadTop + ContentH + PadBottom;
        }

        // docs/app/player-menu-ui.md#xem-thông-tin-comgesqfe: sqfe.b() 0x2c7489c, layout 0x2c8748c, sqp.draw (r = true), sqax.draw.
        public static class Info
        {
            public const float W = 680, H = 425;
            public const float PadLeft = 20, PadTop = 44;
            /// <summary>Cột trái (<c>sqp</c> chỉ xem) và cột phải (tab, dòng sứ quân, ScrollPane chứa <c>sqax</c>).</summary>
            public const float LeftW = 250, ColumnH = 345, Gap = 10, RightW = 380;
            public const float RightX = PadLeft + LeftW + Gap;
            /// <summary>Tab "Chỉ số" cao 32; rộng lấy như tab của Bản thân (chưa đo ở sqfe).</summary>
            public const float TabH = 32, TabW = 116 * HudSelfSpec.BatchScale;
            /// <summary>Dòng sứ quân cao 28 khi có sứ quân, 0 khi không (bản làm lại chưa có sứ quân).</summary>
            public const float FactionH = 0;
            /// <summary>Lề trong của ScrollPane <c>inventory-detail</c>: chưa đo, lấy như <c>inventory</c> (14) của Bản thân.</summary>
            public const float PaneInset = 14;
            /// <summary>Nhãn <c>r</c> "Đang tải thông tin...": rộng = rộng cột phải − 40 (340 ngang, 420 dọc).</summary>
            public const float LoadingInset = 40, LoadingSize = 16, LoadingH = 22;
            /// <summary>Hẹn giờ của <c>com.mh.p.sqp.b</c>.</summary>
            public const float TimeoutSeconds = 5;

            public static float Top(float stageH) => CenteredTop(stageH, H);

            // docs/app/player-menu-ui.md#bố-cục-dọc: sqfe.b() 0x2c7489c khi sqo.g, hai khối xếp dọc, Dialog lấp stage thu 1 (sqau.a(…, true)).
            public static class Portrait
            {
                public const float SheetH = 290, BlockGap = 8, BlockH = 360, BottomRow = 16, PadBottom = 20;
                public const float H = PadTop + SheetH + BlockGap + BlockH + BottomRow + PadBottom;

                /// <summary>Rộng khung = min(sqo.h, 680).</summary>
                public static float W(float stageW) => Mathf.Min(stageW, Info.W);
            }
        }

        // docs/app/player-menu-ui.md#cột-trái-sqp-chỉ-xem: sqp.draw 0x31f2880 khi r = true, chữ chelthm14 cao 17; y xuống trong cột trái.
        public static class Sheet
        {
            public static readonly Rect Element = new Rect(10, 7, 23, 23);
            public const float NameX = 33, TextTop = 10, TextH = 17, TextSize = 14, LevelInset = 10, NameRightPad = 16;
            public const float SlotSize = 48, SlotLeftX = 10, SlotRightInset = 58, SlotTop = 29, SlotStep = 50;
            /// <summary>Ngang: chân nhân vật trong cột trái rộng 250 (sqfa.draw, docs/app/hud-windows.md#chỗ-nhân-vật-trong-hồ-sơ).</summary>
            public static readonly Vector2 CharacterFoot = HudSelfSpec.Figure.Foot((int)Info.LeftW);
            /// <summary>Rãnh <c>hud_bar_trough</c> 202 × 22, phần đầy 20 cao lùi 1, chữ 17 cao từ đỉnh phần đầy, bước 24.</summary>
            public const float BarW = 202, TroughH = 22, BarH = 20, FillDy = 1, BarTextH = 17, BarTextSize = 14, BarStep = 24;
            /// <summary>Ngang: thanh dưới hai cột ô, icon ở x 10, rãnh ở x 36, đỉnh rãnh HP 282.</summary>
            public const float IconX = 10, BarX = 36, HpTop = 282;
            /// <summary>Dọc: <c>s</c> = rộng nội dung − <c>sqp.a()</c> 0x31e5fb4 (rãnh 202 + 44); thanh bên phải ô, icon s + 8, rãnh s + 34, đỉnh = đỉnh ô.</summary>
            public const float BarSlot = BarW + 44, IconDx = 8, BarDx = 34;
            /// <summary>Câu "Người chơi đang ẩn chỉ số" thay rãnh và số máu (1.2.1 <c>com.g.i.sqp.draw</c> 0x33703bc): chelthm14, giữa rãnh.</summary>
            public const uint HiddenInk = 0x666666;
        }

        // docs/app/player-menu-ui.md#bảng-chỉ-số-sqax: theo rộng W của sqax (thẻ (W − 6) / 2, cột phải ở W − thẻ). Người khác: không
        // dấu cộng, không số điểm cạnh "ĐIỂM TIỀM NĂNG", số của thẻ căn phải cách mép thẻ 8 [Đo ảnh 05/12].
        public static class Stats
        {
            public const float LineH = 20, TitleSize = 16, TextSize = 16;
            public const float CardTop = 25, CardStep = 45, CardH = 40, CardGap = 6;
            public const float NameDx = 5, TextDy = 10, OtherValueInset = 8, RowValueInset = 10;
            public const float LineTop = 119, StatsTop = 125, RowTop = 150, RowStep = 20, NameW = 160, ValueW = 100;
        }
    }
}
