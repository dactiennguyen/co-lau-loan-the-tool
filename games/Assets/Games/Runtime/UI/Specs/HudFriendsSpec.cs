using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#bạn-bè-comgesqbe
    public static class HudFriendsSpec
    {
        public static readonly Rect Box = new Rect(300, 70, 468, 354);
        public const float ListX = 20, ListY = 44, ListW = 428, ListH = 290;
        public static readonly Rect Empty = new Rect(14, 14, 400, 262);

        // docs/remake/portrait-mode.md#cửa-sổ: e.sqbf khi dọc (Frida P-friends.tw.log 03/12): khung 500 × 624 (bảng 0,219), ScrollPane
        // (20, 44) 460 × 560 (hằng sqbe.c = 560, 1.1.2), danh sách v.sqbn (34, 277) 432 × 532 lùi 14. Dòng bạn com.g.a.sqc.a1 (1.1.2 0x26d1738)
        // vẽ theo bề rộng dòng: chấm ở x = rộng − 10 (0x26d3324), chữ ở x + 10 (0x26d20c0), nên dòng dọc rộng thêm 32 và chấm dời theo mép phải.
        public static class Portrait
        {
            public const float W = 500, H = 624;
            public const float ListW = 460, ListH = 560;
            public static readonly Rect Empty = new Rect(14, 14, 432, 532);
            public const float RowW = 432;
            public const float RowGrow = RowW - Row.W;
        }

        // docs/app/hud-windows.md#bạn-bè-comgesqbe
        public static class Row
        {
            public const float Height = 46, Top = 14, X = 14, W = 400;
            public const float TextX = 24, TextW = 340, NameH = 22, LevelDy = 22, LevelH = 20;
            public const float DotX = 389.5f, DotDy = 15.5f, DotSize = 13;
            public const float ContentPad = 28;
        }

        // docs/app/hud-windows.md#bạn-bè-comgesqbe
        public static class Popup
        {
            public const float Right = 230, Drop = 40, MinY = 40, BottomPad = 110, W = 200, H = 104;
            public const string Panel = "ui/popup_panel";
            public static readonly Vector4 Slice = new Vector4(20, 20, 20, 20);
            public const string Item = "ui/popup_item_normal";
            public const float ItemX = 8, ItemW = 184, ItemH = 44, ItemSize = 15;
            public const float ChatY = 8, DeleteY = 52;
        }

        // Hộp "Chat với X" (ô chữ, OK, Đóng) [Đo PL1, docs/app/events/18-players-checkin.md#bạn-bè-và-chat-riêng]. Kích thước,
        // chỗ đặt chưa REA: tạm theo khung Notice (ui/x1/window_bg) và nút xanh/xám của cửa sổ HUD.
        public static class Whisper
        {
            public static string Ok => L.T("common.button.ok");
            public static string Close => L.T("common.button.close");
            public const float W = 520, H = 170, Pad = 20, TitleH = 30, TitleSize = 18;
            public const float FieldY = 62, FieldH = 38;
            public const float ButtonW = 100, ButtonH = 36, ButtonY = 116, ButtonGap = 20;
            /// <summary>Server cắt 120 ký tự (game-server/docs/rules/chat.md).</summary>
            public const int Max = 120;
        }
    }
}
