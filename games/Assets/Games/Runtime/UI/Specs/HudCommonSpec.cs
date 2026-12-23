using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#khung-chung-nhóm-a
    public static class HudCommonSpec
    {
        public const long GroupFrom = 1000;

        public static class Button
        {
            public const string Prefix = "ui/x1/btn_";
            public const string Blue = "blue", Red = "red", Yellow = "yellow", Green = "green", Gray = "gray", BlueDisabled = "blue_disabled", YellowDisabled = "yellow_disabled";
            public const float FontSize = 17;
        }

        public static class Check
        {
            /// <summary>Ô tích của mọi cửa sổ: ô viền xanh bo góc 64 điểm, dấu tích xanh lá vượt góc trên phải, như game gốc
            /// (docs/app/sound-settings.md, mục Ô tích). Vẽ 32 thì ô thấy 26.</summary>
            public const string On = "unclassified/checkbox-1", Off = "unclassified/checkbox-0";
            public const float FontSize = 14, Box = 32, LabelGap = 6, LabelW = 420, LabelH = 16;
        }

        public static class Field
        {
            public const string Background = "ui/x1/input_bg";
            public const float Slice = 6;
            public const float FontSize = 16, PadX = 8, PadY = 4;
        }

        public static class Time
        {
            public const long MinuteMs = 60000;
        }

        public const string RowCard = "ui/x1/row_card";
        public const string RowCardSelected = "ui/x1/row_card_selected";
        public const string RowCardDim = "ui/x1/row_card_dim";
        public static readonly Vector4 RowCardSlice = new Vector4(8, 8, 8, 8);
        public const string Trough = "ui/x1/hud_bar_trough";
        public const string BarPrestige = "ui/x1/bar_prestige";
        public const string BarExp = "ui/x1/hud_bar_exp";
        /// <summary>Icon Kim (tiền Lượng của game gốc, <c>m-gold</c>): đồng vàng chữ K của bản làm lại [project đặt, 09/12].</summary>
        public const string Gold = "unclassified/m-kim";
        public const string Xu = "unclassified/m-xu";
        public const string XuLock = "unclassified/m-xu-lock";
        public const string MoneyBox = "ui/x1/box_money";
        public static readonly Vector4 MoneyBoxSlice = new Vector4(12, 12, 12, 12);
        public const string Elements = "unclassified/elementsicon";
        public const int ElementCells = 4;
        public const string Copy = "ui/x1/ic_copy";
        public const string IconPlus = "ui/x1/icon_plus";
        public const string Online = "unclassified/online", Offline = "unclassified/stat8_offline";
        public const float LineFactor = 1.16f;
    }
}
