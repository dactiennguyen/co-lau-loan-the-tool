using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#tự-động-comgbsqa
    public static class HudAutoSpec
    {
        public static readonly Rect Box = new Rect(284, 14, 500, 466);
        public const float W = 460, ScrollH = 348, ScrollX = 20, ScrollY = 44;
        public const float TextH = 16;
        public const float StatusY = 10, SecondY = 28, MobsTitleY = 54;
        public const float MobsY = 74, MobsH = 180;
        public const float NoMobsX = 18, NoMobsY = 90, NoMobsPad = 30;
        public const int MobX = 18, MobTop = 90, MobStep = 34;
        public const float SkillTitleY = 262;
        public const string SkillSheet = "skills/skill";
        public const int SkillSheetDivisor = 1000, SkillSheetCount = 4, SkillCells = 9;
        public const int SkillStep = 52, SkillCheckDx = 12;
        public const float SkillY = 282, SkillSize = 42, SkillCheckY = 331, SkillCheckSize = 17;
        public const float NoSkillY = 292, SkillNoteY = 354;
        public const float PotionY = 376;
        public const int PercentMax = 3;
        public static readonly Rect Percent = new Rect(224, 374, 64, 36);
        public const float PercentSignX = 294, PercentSignY = 384;
        public const float PieceTitleY = 422;
        public const float StopNoteY = 714, PickTitleY = 742, PickNoteY = 762, PickNoteH = 31;
        public const float PickChestY = 797, RepairY = 833;
        public static readonly float[] RepairX = { 24, 103, 179, 302 };
        public const int RepairColumns = 4, RepairTop = 869, RepairStep = 36, RepairRows = 2, ContentPad = 4;
        public static readonly Rect Start = new Rect(185, 400, 130, 40);

        // docs/app/hud-windows.md#tự-động-comgbsqa
        public static class Pieces
        {
            public const float HelpY = 442, HelpH = 31, RowY = 477, RowH = 62, StateY = 539, StateH = 16;
            public const int Step = 54, FocusDx = 4, ImageDx = 7;
            public const float FocusY = -3, FocusSize = 42, ImageSize = 36;
            public const string Prefix = "unclassified/chess_piece_";
            public const int Cells = 7;
            public const float NumberY = 44, NumberW = 50, NumberH = 16;
            public static readonly Rect Prev = new Rect(0, 561, 100, 36);
            public static readonly Rect Next = new Rect(108, 561, 100, 36);
            public static readonly Rect Default = new Rect(216, 561, 110, 36);
            public const float Rows45Y = 603;
            public const float Rows45NoteX = 24, Rows45NoteY = 637, Rows45NoteH = 31;
            public const float HeartY = 674;
        }

        /// <summary>Hàng "Mức tự đánh:" (phần thêm của bản làm lại, không có trong game gốc): chen dưới khối thứ tự ăn quân, đẩy mọi
        /// thứ bên dưới xuống <see cref="Shift"/>.</summary>
        // docs/app/auto-fight-levels.md#cửa-sổ-tự-động
        public static class Level
        {
            public const float TitleY = 714, ChoiceY = 734, HintY = 772, HintH = 86;
            public static readonly float[] ChoiceX = { 0, 140, 250 };
            public const float LabelW = 90;
            public const float Shift = 152;
            /// <summary>Mock hud-auto-level: cuộn để hàng này ở giữa vùng cuộn.</summary>
            public const float ScrollTo = 560;
        }
    }
}
