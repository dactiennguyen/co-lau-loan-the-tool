using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Battle.Rules
{
    // docs/app/battle-ui.md#hộp-kết-quả-sau-trận-commhsqdn
    public static class BattleResultSpec
    {
        public const int HiddenKind = 9;
        public const int WonFlag = 1;

        public const int PanelW = 242, PanelH = 186;
        public const int TitleLine = 22, BodyLine = 20, BarLine = 17;
        public const int BarX = 30, BarW = 202, BarH = 22, BarTopGap = 12, BarGap = 4, AfterBars = 8;
        public const int LabelX = 8, LabelGap = 6;
        public const int RowX = 19, FirstRowGap = 20, RowGap = 25, TitleGap = 10, LastRowGap = 42, BottomPad = 8;
        public const int ExpIconH = 20;
        public const int LevelX = 8, LevelY = 7;
        public const int LevelSparkX = 42, LevelSparkLine = 11;

        public const int FrameOut = 15, FrameSlice = 20;
        public const int StampInset = 5, StampAction = 0, StampStep = 0, StampFallbackFrames = 3, StampDivisor = 2, StampAnchor = 40;
        public const int WinSheet = 9213, LoseSheet = 9214;

        public const int TroughW = 202, TroughH = 22, FillH = 20, FillDrop = 1;
        public const int IconX = 17, IconH = 22, HeartW = 25, StarW = 23, BeanW = 26;
        public const int TextX = 29, TextLift = 3;
        public const int RuleX = 3, RuleTrim = 6;

        public static readonly IReadOnlyList<IReadOnlyList<int>> Rule =
        new int[][] {
            new[] { 0xadb1b0, 117, 0, 117, -4 }, new[] { 0xadb1b0, 119, 0, 119, -4 }, new[] { 0xadb1b0, 117, -4, 114, -4 },
            new[] { 0xadb1b0, 119, -4, 122, -4 }, new[] { 0xadb1b0, 114, -4, 114, -2 }, new[] { 0xadb1b0, 122, -4, 122, -2 },
            new[] { 0xadb1b0, 114, -2, 115, -2 }, new[] { 0xadb1b0, 122, -2, 121, -2 }, new[] { 0xadb1b0, 117, 0, 17, 0 },
            new[] { 0xadb1b0, 119, 0, 218, 0 }, new[] { 0xbababa, 16, 0, 14, 0 }, new[] { 0xbababa, 219, 0, 221, 0 },
            new[] { 0xc6c4c2, 13, 0, 11, 0 }, new[] { 0xc6c4c2, 222, 0, 224, 0 }, new[] { 0xd1d2d2, 10, 0, 9, 0 },
            new[] { 0xd1d2d2, 225, 0, 226, 0 }, new[] { 0xcfcccb, 8, 0, 8, 0 }, new[] { 0xcfcccb, 227, 0, 227, 0 },
            new[] { 0xdfdfdf, 7, 0, 7, 0 }, new[] { 0xdfdfdf, 228, 0, 228, 0 }, new[] { 0xd0dadc, 6, 0, 5, 0 },
            new[] { 0xd0dadc, 229, 0, 230, 0 }, new[] { 0xdfdfdf, 4, 0, 2, 0 }, new[] { 0xdfdfdf, 231, 0, 233, 0 },
            new[] { 0xe9e9e9, 1, 0, 0, 0 }, new[] { 0xe9e9e9, 234, 0, 235, 0 },
        };

        public const int Delay = 25, EaseTicks = 25, PerMille = 1000;
        public const string LevelUpSound = "ui_level_up";

        public static class Spark
        {
            public const int Cell = 15, Columns = 3, Count = 8, TrigShift = 14;
            public const int LastFrame = 2, RadiusStart = 1, RadiusStep = 12, Repeats = 3;
            public static readonly IReadOnlyList<int> Cos = new int[] { 0, 11585, 16384, 11585, 0, -11585, -16384, -11585 };
            public static readonly IReadOnlyList<int> Sin = new int[] { -16384, -11585, 0, 11585, 16384, 11585, 0, -11585 };
        }

        // docs/app/battle-ui.md#đóng-hộp-commhsqlfd-113
        public static class Close
        {
            public const int Command = 113;
            public static string Label => L.T("common.button.close");
        }

        public static class Text
        {
            public static string Level => L.T("battle.result.level");
            public static string Collected => L.T("battle.result.collected");
            public static string Reward => L.T("battle.result.reward");
            public static string Penalty => L.T("battle.result.penalty");
            public const string Plus = "+", Zero = "   0", Slash = "/", Group = ".", Decimal = ",", Percent = "%";
            public const int GroupSize = 3, GroupFrom = 1000;
            public const int TitleSize = 18, BodySize = 16, BarSize = 14, BarOutline = 1;
        }

        public static class Art
        {
            public const string Frame = "panel_plain", Spark = "crystal_blue", Win = "text_win", Lose = "text_lose";
            public const string Trough = "ui/x1/hud_bar_trough", Hp = "ui/x1/hud_bar_hp", Exp = "ui/x1/hud_bar_exp", Points = "ui/x1/hud_bar_gold";
            public const string HpIcon = "unclassified/i-heart", ExpIcon = "unclassified/i-star", PointsIcon = "unclassified/i-bean";
        }
    }
}
