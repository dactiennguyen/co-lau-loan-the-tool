using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#cẩm-nang
    public static class HudGuideSpec
    {
        public const string Resource = "CamNang";
        public const string Background = "ui/x1/bg_fullscreen";
        public const float BackgroundAspect = 1376f / 768;
        public const string Plate = "ui/x1/title_plate";
        public static readonly Vector4 PlateSlice = new Vector4(20, 20, 8, 8);
        public const float PlateW = 234, PlateH = 34, PlateTop = 3;
        public const float TitleSize = 18;
        public const string Close = "ui/x1/btn_close";
        public static readonly Rect CloseRect = new Rect(1017, 21, 32, 32);

        public static readonly Rect Empty = new Rect(12, 52, HudStageSpec.Width - 24, HudStageSpec.Height - 64);
        public const float EmptySize = 16;

        public const float Pad = 12, Gap = 8, ContentW = HudStageSpec.Width - 24;
        public const float ListMaxW = 330, ListRatio = 0.42f;
        public const float Top = 40 + 32 + 12, BodyH = HudStageSpec.Height - 76 - 24;
        public const float BodyInset = 54, BodyBottomPad = 10;

        public const float TabStep = 118, TabGap = 5, TabW = 113, TabY = 44.4f, TabH = 29;

        // docs/app/hud-windows.md#cẩm-nang
        public static class Topic
        {
            public const string Card = "ui/x1/row_card", CardSelected = "ui/x1/row_card_selected";
            public static readonly Vector4 Slice = new Vector4(8, 8, 8, 8);
            public const float X = 31, Top = 23, Step = 52, H = 44.4f, Inset = 62;
            public const float IconX = 10.7f, IconY = 7.2f, IconSize = 30;
            public const float NameX = 52.3f, NameInset = 56, NameSize = 16;
            public const float ContentPad = 30;
        }

        // docs/app/hud-windows.md#cẩm-nang
        public static class Body
        {
            public const float X = 27;
            public const float TitleSize = 18 * 1.2222222f, TitleY = 18.2f, TitleH = 29;
            public const float RuleY = 55.4f, RuleH = 1.2f;
            public const float DiamondY = 53, DiamondSize = 6, DiamondAngle = 45;
            public const float Start = 72, TextExtra = 8, BlockGap = 4;
            public const int IconsPerRow = 4;
            public const float IconSize = 40, IconCell = 162, IconX0 = 33, IconLabelInset = 4, IconRowStep = 72, IconsTop = 6;
            public const float IconLabelDy = 39, IconLabelW = 154, IconLabelH = 20, IconLabelSize = 14;
            public const float Figure = 160, FigureGap = 4, SideGap = 16;
            public const float SideIcon = 28, SideHeadingDx = 34, SideHeadingSize = 18, SideStep = 34, FigureBottomGap = 6;
            public const float TextSize = 16, LineH = 20, WrapRatio = 0.98f, WrapPad = 2;
            public const string BoldOpen = "<color=#c45c12><b>", BoldClose = "</b></color>";
        }

        // docs/app/hud-windows.md#cẩm-nang
        public static class Icon
        {
            public const string Art = "art", Chess = "chess", Element = "element", Skill = "skill";
            public const string ArtPrefix = "unclassified/", ChessPrefix = "unclassified/chess_piece_";
            public const int ChessFrames = 7, ElementCells = 4;
            public const string Elements = "unclassified/elementsicon", BattleSkill = "unclassified/battle_skill";
        }

        // docs/app/hud-windows.md#cẩm-nang
        public static class Colors
        {
            public const uint Body = 0x3C3C3C;
        }
    }
}
