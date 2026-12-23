using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Skills
{
    // docs/app/checklist/05-skill-select-logic.md#danh-sách--cuối-cùng-sẵn-để-sửa
    public static class SkillTreeSpec
    {
        public const string Resource = "SkillTree";
        public const int Slots = 9, MaxLevel = 20;
        public static readonly IReadOnlyList<int> Prerequisite = new int[] { -1, 0, 1, 0, 3, 4, 0, 6, 7 };
        public static readonly IReadOnlyList<int> CharLevelFirst = new int[] { 2, 10, 32, 10, 32, 60, 10, 32, 60 };
        public const int CharLevelStep = 5;
        public static readonly IReadOnlyList<int> PointsFirst = new int[] { 1, 2, 3, 2, 3, 4, 2, 3, 4 };
        public const int PointsBonusFrom = 11, PointsBonus = 1;
        public const int NoPrerequisite = -1;

        public static int CharLevel(int index, int level) => CharLevelFirst[index] + CharLevelStep * (level - 1);
        public static int Points(int index, int level) => PointsFirst[index] + (level >= PointsBonusFrom ? PointsBonus : 0);

        // docs/app/checklist/05-skill-select-logic.md#a-ngoài-trận-tab-kỹ-năng-bản-thân--kỹ-năng
        public static class Check
        {
            public const int Ok = 0, BadSlot = 1, NeedPrerequisite = 2, Maxed = 3, NeedLevel = 4, NeedPoints = 5;
            public static string MaxedText => L.T("skill.check.maxed");
            public static string PrerequisiteHead => L.T("skill.check.prerequisite_head");
            public static string PrerequisiteTail => L.T("skill.check.prerequisite_tail");
            public static string LevelHead => L.T("skill.check.level_head");
            public static string PointsHead => L.T("skill.check.points_head");
            public static string PointsTail => L.T("skill.check.points_tail");
            public const int UpgradeCount = 1;
        }

        // docs/app/events/12-skills-items.md#bảng-chi-tiết-kỹ-năng
        public static class Detail
        {
            public static string MaxLevel => L.T("skill.detail.max_level");
            public static string Current => L.T("skill.detail.current");
            public static string Next => L.T("skill.detail.next");
            public static string NotLearned => L.T("skill.detail.not_learned");
            public static string Maxed => L.T("skill.detail.maxed");
            public static string ManaHead => L.T("skill.detail.mana_head");
            public static string ManaTail => L.T("skill.detail.mana_tail");
            public static string Conditions => L.T("skill.detail.conditions");
            public static string NeedLevel => L.T("skill.detail.need_level");
            public static string NeedSkill => L.T("skill.detail.need_skill");
            public static string NeedPointsHead => L.T("skill.detail.need_points_head");
            public static string NeedPointsTail => L.T("skill.detail.need_points_tail");
            public static string Points => L.T("skill.detail.points");
            public static string Hint => L.T("skill.detail.hint");
            public static string Upgrade => L.T("skill.detail.upgrade");
            public static string Waiting => L.T("common.text.please_wait");
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static class Line
        {
            public const int Regular18 = 0, Regular16 = 1, Regular14 = 2;
            public static readonly IReadOnlyList<int> FontSize = new int[] { 18, 16, 14 };
            public static readonly IReadOnlyList<int> Height = new int[] { 22, 20, 17 };
            public const int Learned = 0x0b1b59, Red = 0xff0000, Black = 0x000000, Blue = 0x0000ff, Forest = 0x228b22;
            public const int CurrentGap = 11, NextGap = 4;
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static class Tab
        {
            public const int NoSelection = -1;
        }

        // docs/app/checklist/05-skill-select-logic.md#b-ngoài-trận-cửa-sổ-tự-động-kỹ-năng-tự-dùng-khi-đủ-nội-lực
        public static class Auto
        {
            public const int None = -1;
            public static string Picked => L.T("skill.auto.picked");
            public static string NeedHead => L.T("skill.auto.need_head");
            public static string NeedTail => L.T("skill.auto.need_tail");
            public const string End = ".";
            public static string NotUsed => L.T("skill.auto.not_used");
            public static string NoneLearned => L.T("skill.auto.none_learned");
            public const int DefaultPotionPct = 30;
            // docs/app/auto-fight-levels.md#ngưỡng-bình-máu
            /// <summary>Ngưỡng % mặc định của bình máu (game gốc 30).</summary>
            public const int DefaultHpPct = 50;
            public const int Percent = 100;
        }
    }
}
