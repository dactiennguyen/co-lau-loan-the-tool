using System.Collections.Generic;
using Games.Core.Text;

namespace Games.UI.Specs
{
    public static class BattleUiSpec
    {
        // docs/app/battle-ui.md#khung-hộp-kỹ-năng-và-túi-đồ
        public static class Frame
        {
            public const float TitleRise = 14;
        }

        // docs/app/battle-ui.md#túi-đồ-trong-trận-comgesqm
        public static class Bag
        {
            public static string Title => L.T("battle.bag.title");
            public const float PaneW = 323, PaneH = 200;
            public const float TitleW = 240, TitleH = 24;
            public const float CloseSize = 36, CornerSize = 36;
            public const int Columns = 6, Cell = 48, Pitch = 53, Gap = 5, TextRoom = 60;
            public const float NameGap = 5, NameX = 0;
            public const float NameFont = 18, InfoFont = 16, NameLine = 22, InfoLine = 20;
            public const uint NameColor = 0x0b1b59;
            public const int FirstSelected = 0;
            public const int UseCode = 1008;
            public const string Focus = "slot-focus";
            public const float FocusImage = 28, FocusSrc = 12, FocusSize = 12, FocusBounce = 3;
            public const int FocusTicks = 5;
        }

        // docs/app/battle-ui.md#cài-đặt-trận-comgesqeu
        public static class Settings
        {
            public static string Title => L.T("battle.settings.title");
            public const float Width = 296, TitleW = 200, TitleLift = 10;
            public const float Right = 8, Top = 48, MinY = 8;
            public const float CornerSize = 30;
            public const float BodyTop = 4, BodyBottom = 6;
            public const float Button = 32, SliderW = 200, SliderH = 44, SliderPad = 4, ValueW = 56;
            public const float DefaultW = 140, DefaultH = 36, DefaultTop = 6;
            public static string Default => L.T("battle.settings.default");
            public static readonly IReadOnlyList<string> Rows = new TextList(
                "battle.settings.row.board", "battle.settings.row.character", "battle.settings.row.notice");
            public static readonly int[] Min = { 50, 50, 25 };
            public static readonly int[] Max = { 120, 200, 100 };
            public static readonly string[] MinMark = { "50 %", "50 %", "25 %" };
            public static readonly IReadOnlyList<string> MaxMark = new TextList(
                "battle.settings.max_mark.board", "battle.settings.max_mark.character", "battle.settings.max_mark.notice");
            public const int Default100 = 100;
            public static string Vibrate => L.T("battle.settings.vibrate");
            public static string MaxPrefix => L.T("battle.settings.max_prefix");
            public const string Percent = " %";
            public const float CheckGap = 6, CheckBottom = 8;
            public const float HeaderH = 16, MarkH = 15, MarkFont = 14, MarkTop = -6, MarkBottom = 4, MarkW = 200;

            // docs/app/sound-settings.md#trong-trận: phần âm thanh dưới ô rung máy (bản làm lại tự thiết kế), cùng tệp với mục ÂM THANH
            // của Cài đặt (HudPrefs sound_*): đổi ở đây thì Cài đặt thấy ngay và ngược lại.
            public static string Volume => L.T("settings.row.volume");
            public static string SoundOn => L.T("settings.sound.on");
            public static string Music => L.T("settings.sound.music");
            public static string Effects => L.T("settings.sound.effects");
            public const string VolumeMinMark = "0 %", VolumeMaxMark = "100 %";
            /// <summary>Khoảng cách từ ô rung máy xuống phần âm thanh, và giữa hai hàng ô tích.</summary>
            public const float SoundTop = 10, CheckRowGap = 6;
            /// <summary>Không đủ chỗ hiện hết (màn ngang, stage cao ~500) thì chia hai tab "Hiển thị" | "Âm thanh": hàng tab cao
            /// <see cref="TabH"/>, cách phần dưới <see cref="TabGap"/>.</summary>
            public const float TabH = 34, TabGap = 8;
            public static string TabView => L.T("battle.settings.tab.view");
            public static string TabSound => L.T("battle.settings.tab.sound");
        }

        // docs/app/battle-ui.md#bong-bóng-chat-commhsqch
        public static class Bubble
        {
            public const string Box = "bubble_chat", Tail = "bubble_chat_tail";
            public const float Slice = 10, Font = 16;
        }

        // docs/app/battle-ui.md#chat-trong-trận-comgesqbq
        public static class Chat
        {
            public static string Label => L.T("battle.chat.label");
            public static string Ok => L.T("common.button.ok");
            public static string Close => L.T("common.button.close");
            public const int MaxLength = 100;
            public const float LabelFont = 18, LabelH = 20;
            public const float FieldH = 36, FieldTop = 5, FieldFont = 16;
            public const float ButtonW = 100, ButtonH = 36, ButtonGap = 10, ButtonTop = 10;
            public const float TablePad = 5, DialogPad = 10;
            public const uint FieldInk = 0x0b1b59;
            public const string Field = "unclassified/khung-12";
            public static readonly UnityEngine.Vector4 FieldSlice = new UnityEngine.Vector4(18, 18, 18, 18);
        }

        // docs/app/battle-ui.md#còn-mở
        public static class Open
        {
            public const float ChatBoxH = 120;
        }
    }
}
