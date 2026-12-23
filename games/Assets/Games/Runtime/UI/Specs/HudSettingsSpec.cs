using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudsettingswindowcs
    public static class HudSettingsSpec
    {
        public static readonly Rect Box = new Rect(274, 22, 520, 450);
        public static readonly Rect Body = new Rect(20, 50, 480, 370);
        // Mục "TỰ ĐỘNG" của game gốc (y 531…744, cao 213) thay bằng mục NHẶT ĐỒ của bản làm lại (cao PickBlock khi mở lọc trang bị: ô "Tự nhặt
        // rương", ô Đồ, hai hàng lọc trang bị, hai hàng loại khác; chủ game chọn): mọi dòng từ ÂM THANH dời xuống PickShift, thu lọc trang bị
        // thì dời lên Check.GearH; game gốc nội dung 1112.
        public const float PickBlock = 246;
        public const float PickShift = PickBlock - 213;
        /// <summary>Mục "TREO MÁY" của bản làm lại (docs/app/auto-power-saver.md) chèn trước TÀI KHOẢN: các dòng TÀI KHOẢN dời xuống chừng này.</summary>
        public const float IdleBlock = 102;
        public const float ContentHeight = 1112 + PickShift + IdleBlock;

        public const float LabelSize = 14, LabelH = 16;

        /// <summary>Tiêu đề mục (ĐIỀU KHIỂN, ÂM THANH…): bản làm lại tự chỉnh màu (docs/app/sound-settings.md#màu-cửa-sổ-cài-đặt), game gốc
        /// viết cùng cỡ, cùng màu xanh đậm với chữ thường. Chữ đậm nâu vàng, kẻ mảnh vàng nhạt chạy từ sau chữ tới mép phải.</summary>
        public static class Header
        {
            public const uint Ink = 0x8C5A10, Line = 0xD2A94E;
            public const float Size = 15, LineAlpha = 0.75f, LineH = 2, LineGap = 8, LineRightPad = 12;
            /// <summary>Đường kẻ nằm giữa chiều cao chữ (tính từ đỉnh ô chữ).</summary>
            public const float LineDy = 8;
        }
        public const float SectionX = 0, SectionW = 300;
        public const float RowX = 12, RowW = 110;

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudsettingswindowcs
        public static class Check
        {
            public const float Size = 32, LabelDx = 38, LabelDy = 8, LabelW = 300;
            public const string On = HudCommonSpec.Check.On, Off = HudCommonSpec.Check.Off;
            public static readonly Vector2 WeaponFx = new Vector2(12, 214);
            public static readonly Vector2 Vibrate = new Vector2(12, 485);
            /// <summary>Mục NHẶT ĐỒ: ô "Tự nhặt rương" như ô đầu mục ÂM THANH (đầu mục + 20), các loại đồ lùi vào như Nhạc nền (+ 36): Đồ một
            /// hàng, rồi Nguyên liệu, Đá; Xu, Xu khóa.</summary>
            public static readonly Vector2 PickChest = new Vector2(12, RowY.PickSection + 20);
            public const float PickRowStep = 36, PickKindX = 40, PickKindStep = 140;
            public const int PickKindColumns = 2;
            public static readonly Vector2 PickItem = new Vector2(PickKindX, RowY.PickSection + 56);
            /// <summary>Lọc trang bị, mục con của ô Đồ: lùi vào thêm 28 như các loại đồ so với ô đầu, hai hàng (đồ nam, đồ nữ; bốn phẩm chất).</summary>
            public const float GearX = 68, GearY = RowY.PickSection + 92, GearH = 2 * PickRowStep, GearStep = 97;
            public const float PickOtherY = GearY + GearH;
            public static readonly Vector2 Sound = new Vector2(12, 764 + PickShift);
            public static readonly Vector2 Music = new Vector2(40, 800 + PickShift);
            public static readonly Vector2 Effects = new Vector2(40, 836 + PickShift);
            public static readonly Vector2 BossNotice = new Vector2(12, 946 + PickShift);
            public static readonly Vector2 KeepAwake = new Vector2(12, RowY.IdleSection + 20);
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudsettingswindowcs
        public static class RowY
        {
            public const float ControlSection = 0, Move = 32;
            public const float ScreenSection = 68, Orientation = 100;
            public const float SceneSection = 136, Time = 156;
            public const float BattleSection = 260, Board = 292, Character = 345, Notice = 398;
            public const float PickSection = 531;
            public const float SoundSection = 744 + PickShift, Volume = 888 + PickShift;
            public const float NoticeSection = 926 + PickShift;
            public const float IdleSection = 990 + PickShift, PowerSaver = IdleSection + 68;
            public const float AccountSection = 990 + PickShift + IdleBlock, Id = 1012 + PickShift + IdleBlock;
        }

        public static readonly Rect MoveSegments = new Rect(128, 20, 236, 34);
        public static readonly Rect OrientationSegments = new Rect(128, 88, 236, 34);
        // Ảnh máy 03/12 (captures/portrait-2026-12-03/L-orient-prompt.png, P-orient-back.png); chữ trong binary bị mã hoá.
        public static string RestartPortrait => L.T("settings.restart.portrait");
        public static string RestartLandscape => L.T("settings.restart.landscape");
        public static string RestartQuit => L.T("common.button.quit");
        public static string RestartCancel => L.T("common.button.cancel");
        public static readonly Rect TimeSegments = new Rect(12, 174, 468, 34);
        public static readonly Rect PowerSaverSegments = new Rect(128, RowY.PowerSaver - 12, 300, 34);

        // docs/remake/portrait-mode.md#cửa-sổ: e.sqgr khi dọc (Frida P-settings.tw.log 03/12, stage 500×1068): khung 0,22 500×1018,
        // cuộn 20,72 460×938 (nội dung 1111), "Thời gian" 4 nút 110 rộng (448), Bảng ghép "tối đa 110 %" (ngang 120 %).
        public static class Portrait
        {
            public const float Top = 22, Bottom = 28, W = 500;
            public const float BodyX = 20, BodyY = 50, BodyW = 460, BodyBottom = 30;
            public static readonly Rect TimeSegments = new Rect(12, 174, 448, 34);
            public const int BoardMax = 110;
            public static string BoardMark => L.T("settings.battle.board_mark_portrait");
            public const float SliderNarrow = 20;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudsettingswindowcs
        public static class Slider
        {
            public static readonly Vector2 Board = new Vector2(122, 280);
            public const int BoardMin = 50, BoardMax = 120;
            public const float BoardMarkY = 318, BoardMarkW = 77;
            public static readonly Vector2 Character = new Vector2(122, 333);
            public const int CharacterMin = 50, CharacterMax = 200;
            public const float CharacterMarkY = 371, CharacterMarkW = 37;
            public static readonly Vector2 Notice = new Vector2(122, 386);
            public const int NoticeMin = 25, NoticeMax = 100;
            public const float NoticeMarkY = 424, NoticeMarkW = 37;
            public static readonly Vector2 Volume = new Vector2(128, 874 + PickShift);
            public const int VolumeMin = Games.Core.Sound.SoundLevels.VolumeMin, VolumeMax = Games.Core.Sound.SoundLevels.VolumeMax;

            public const string Minus = "ui/x1/icon_minus";
            public const string Trough = "unclassified/set_slider_trough", Fill = "unclassified/set_slider_fill", Knob = "unclassified/set_slider_knob";
            public const float ButtonSize = 32, ButtonDy = 6, PlusDx = 258;
            public const float TroughDx = 36, TroughW = 218, TroughDy = 14, TroughH = 16;
            public const float FillInset = 4, FillDy = 17, FillH = 10;
            public const float KnobDy = 8, KnobSize = 28;
            public const float ValueSize = 14, ValueDx = 290, ValueDy = 14, ValueW = 56, ValueH = 16;
            public const int Step = 10;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudsettingswindowcs
        public static class Mark
        {
            public const float Size = 14, H = 15;
            public const float MinX = 158, MinW = 80;
            public const float MaxRight = 376, MaxPad = 20;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudsettingswindowcs
        public static class Segment
        {
            public const string Track = "unclassified/set_seg_track", On = "unclassified/set_seg_on";
            public static readonly Vector4 TrackSlice = new Vector4(17, 17, 0, 0);
            public static readonly Vector4 OnSlice = new Vector4(14, 14, 0, 0);
            public const float Inset = 4, OnInset = 3;
            public const float FontSize = 16;
        }

        public static readonly Rect DefaultButton = new Rect(164, 445, 140, 36);
        /// <summary>"Mặc định": Bảng ghép, Nhân vật, Chữ thông báo về 100 % (như hộp cài đặt trong trận).</summary>
        public const int DefaultPercent = 100;
        public static readonly Rect IdValue = new Rect(122, 1012 + PickShift + IdleBlock, 120, 16);
        public static readonly Rect CopyRect = new Rect(198, 1010 + PickShift + IdleBlock, 20, 20);
        public static readonly Rect BlockButton = new Rect(12, 1040 + PickShift + IdleBlock, 208, 32);
        public const string Delete = "ui/x1/btn_red";
        public static readonly Vector4 DeleteSlice = new Vector4(14, 14, 14, 14);
        public static readonly Rect DeleteRect = new Rect(12, 1080 + PickShift + IdleBlock, 156, 32);
        public const float DeleteSize = 16;

        public const float SectionHeadSize = 14, SectionHeadX = 16.6f, SectionHeadW = 300, SectionHeadH = 18;
        public const float RowLabelX = 27.7f, RowLabelW = 120;
    }
}
