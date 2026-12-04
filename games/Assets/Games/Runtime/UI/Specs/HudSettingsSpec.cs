using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudsettingswindowcs
    public static class HudSettingsSpec
    {
        public static readonly Rect Box = new Rect(274, 22, 520, 450);
        public static readonly Rect Body = new Rect(20, 50, 480, 370);
        public const float ContentHeight = 1112;

        public const float LabelSize = 14, LabelH = 16;
        public const float SectionX = 0, SectionW = 300;
        public const float RowX = 12, RowW = 110;

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudsettingswindowcs
        public static class Check
        {
            public const float Size = 32, LabelDx = 38, LabelDy = 8, LabelW = 300;
            public static readonly Vector2 WeaponFx = new Vector2(12, 214);
            public static readonly Vector2 Vibrate = new Vector2(12, 485);
            public static readonly Vector2 PickChest = new Vector2(12, 586);
            public static readonly Vector2 Repair = new Vector2(12, 622);
            public static readonly Vector2 Sound = new Vector2(12, 764);
            public static readonly Vector2 Music = new Vector2(40, 800);
            public static readonly Vector2 Effects = new Vector2(40, 836);
            public static readonly Vector2 BossNotice = new Vector2(12, 946);
            public static readonly float[] PartX = { 40, 119, 195, 318 };
            public const int PartY = 658, PartRowStep = 36, PartsPerRow = 4;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudsettingswindowcs
        public static class RowY
        {
            public const float ControlSection = 0, Move = 32;
            public const float ScreenSection = 68, Orientation = 100;
            public const float SceneSection = 136, Time = 156;
            public const float BattleSection = 260, Board = 292, Character = 345, Notice = 398;
            public const float AutoSection = 531;
            public const float SoundSection = 744, Volume = 888;
            public const float NoticeSection = 926;
            public const float AccountSection = 990, Id = 1012;
        }

        public static readonly Rect MoveSegments = new Rect(128, 20, 236, 34);
        public static readonly Rect OrientationSegments = new Rect(128, 88, 236, 34);
        // Ảnh máy 03/12 (captures/portrait-2026-12-03/L-orient-prompt.png, P-orient-back.png); chữ trong binary bị mã hoá.
        public static string RestartPortrait => L.T("settings.restart.portrait");
        public static string RestartLandscape => L.T("settings.restart.landscape");
        public static string RestartQuit => L.T("common.button.quit");
        public static string RestartCancel => L.T("common.button.cancel");
        public static readonly Rect TimeSegments = new Rect(12, 174, 468, 34);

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
            public const int NoticeMin = 25, NoticeMax = 100, NoticeValue = 100;
            public const float NoticeMarkY = 424, NoticeMarkW = 37;
            public static readonly Vector2 Volume = new Vector2(128, 874);
            public const int VolumeMin = 0, VolumeMax = 100, VolumeValue = 50;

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
        public static readonly Rect AutoNote = new Rect(12, 551, 468, 31);
        public static readonly Rect IdValue = new Rect(122, 1012, 120, 16);
        public static readonly Rect CopyRect = new Rect(198, 1010, 20, 20);
        public static readonly Rect BlockButton = new Rect(12, 1040, 208, 32);
        public const string Delete = "ui/x1/btn_red";
        public static readonly Vector4 DeleteSlice = new Vector4(14, 14, 14, 14);
        public static readonly Rect DeleteRect = new Rect(12, 1080, 156, 32);
        public const float DeleteSize = 16;

        public const float SectionHeadSize = 14, SectionHeadX = 16.6f, SectionHeadW = 300, SectionHeadH = 18;
        public const float RowLabelX = 27.7f, RowLabelW = 120;
    }
}
