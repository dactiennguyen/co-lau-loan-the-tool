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

        /// <summary>Đang chạy hay tạm dừng: hai nút 130 cách 16 (<c>padLeft(16)</c>), hàng rộng 276 giữa cửa sổ nên nút trái lùi 73
        /// (docs/app/auto-fight-original.md#hàng-nút-sqak-0x27b4104-gọi-mỗi-khung-hình-từ-act).</summary>
        public static readonly Rect StartPair = new Rect(Start.x - 73, Start.y, 130, 40);
        public static readonly Rect StopPair = new Rect(Start.x - 73 + 130 + 16, Start.y, 130, 40);
        public const string StartText = "Bắt đầu", ResumeText = "Tiếp tục", StopText = "Dừng";
        public const string StartDisabled = "ui/x1/btn_blue_disabled";

        // docs/app/hud-windows.md#ô-quân-comgbsqv
        public static class Pieces
        {
            public const float HelpY = 442, HelpH = 31, RowY = 477, RowH = 62, StateY = 539, StateH = 16;
            public const int Column = 50, Gap = 4, Step = Column + Gap;
            public const float ImageSize = 44, ImageDx = (Column - ImageSize) / 2;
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
            public const float TitleY = 714, ChoiceY = 734, HintY = 772, HintH = 70;
            public static readonly float[] ChoiceX = { 0, 140 };
            public const float LabelW = 90;
            public const float Shift = 136;
            /// <summary>Mock hud-auto-level: cuộn để hàng này ở giữa vùng cuộn.</summary>
            public const float ScrollTo = 560;
        }
    }
}
