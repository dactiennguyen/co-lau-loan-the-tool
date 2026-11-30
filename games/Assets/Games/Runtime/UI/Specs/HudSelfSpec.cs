using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudselfwindowcs
    public static class HudSelfSpec
    {
        public const float BoxX = 102, BoxY = 7;
        public static readonly Rect Box = new Rect(BoxX, BoxY, 864, 481);
        public static readonly Vector4 Grow = new Vector4(1, 2, 1.5f, 1);
        public static readonly Rect Page = new Rect(0, 0, 864, 481);
        public static readonly Rect LeftPanel = new Rect(20, 42, 246, 380);

        public static readonly Rect ElementRect = new Rect(31, 48.5f, 21, 21);

        public const float NameSize = 16, IdSize = 15;
        public static readonly Rect Name = new Rect(50.5f, 50, 160, 20);
        public static readonly Rect Id = new Rect(81, 72, 120, 18);
        public static readonly Rect CopyRect = new Rect(182.7f, 73.6f, 16, 16);

        // docs/app/hud-windows.md#ô-vật-phẩm-bản-thân-túi-đồ
        public static class Grid
        {
            public const float Shrink = HudStageSpec.Width / 1079f;
            public const float Cell = 48, Step = 50;
        }

        // docs/app/hud-windows.md#ô-vật-phẩm-bản-thân-túi-đồ
        public static class Equip
        {
            public static readonly int[] Left = { 0, 1, 8, 2, 3 }, Right = { 4, 5, 9, 6, 7 };
            public const float BatchLeft = 132, BatchRight = 314, BatchBottom = 379;
            public const float Size = Grid.Cell * Grid.Shrink, Step = Grid.Step * Grid.Shrink;
            public const float LeftX = BatchLeft * Grid.Shrink - BoxX, RightX = BatchRight * Grid.Shrink - BoxX;
            public const float Top = HudStageSpec.Height - (BatchBottom + Grid.Cell) * Grid.Shrink - BoxY;
            public const string Placeholders = "ui/x1/equip_slot_placeholders";
            public const int PlaceholderCells = 10;
        }

        public static readonly Rect CharacterFoot = new Rect(146, 253, 0, 0);
        public const float CharacterScale = 0.5f;

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudselfwindowcs
        public static class Bar
        {
            public const string HpIcon = "unclassified/i-heart", ExpIcon = "unclassified/i-star", StaminaIcon = "unclassified/i-bean";
            public const string HpFill = "ui/x1/hud_bar_hp", StaminaFill = "ui/x1/hud_bar_gold";
            public static readonly Vector2 HpIconSize = new Vector2(24, 22), ExpIconSize = new Vector2(23, 22), StaminaIconSize = new Vector2(24, 23);
            public const float HpY = 322, ExpY = 345.5f, StaminaY = 369;
            public const float IconCenterX = 40.5f, IconCenterDy = 10;
            public const float X = 55, W = 200, H = 20, TroughRaise = 0.5f, TroughH = 21;
            public const float TextSize = 14;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudselfwindowcs
        public static class HideHat
        {
            public static readonly Rect Box = new Rect(29, 394, 20, 20);
            public static readonly Rect Label = new Rect(56, 393, 100, 22);
            public const float LabelSize = 15;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudselfwindowcs
        public static class Money
        {
            public const string GoldSuffix = "m-gold", XuLockSuffix = "m-xu-lock";
            public const float XuX = 20, XuW = 159, XuLockX = 188, XuLockW = 161, GoldX = 356.6f, GoldW = 155.4f;
            public const float Y = 432, H = 31;
            public static readonly Vector2 GoldIcon = new Vector2(29, 18), XuLockIcon = new Vector2(24, 20), XuIcon = new Vector2(21, 20);
            public const float IconScale = 1.25f, IconCenterDx = 18, IconCenterY = 447.5f;
            public const float ValueDx = 34, ValuePad = 60, ValueSize = 16;
            public const string Plus = "ui/btn_coin_plus";
            public const float PlusInset = 31, PlusY = 435.5f, PlusSize = 24;
        }

        public const float TabX = 386.6f, TabStep = 116.4f, TabY = 43, TabW = 112, TabH = 31;

        public static readonly Rect PagePanel = new Rect(277, 74, 568, 348);

        // docs/app/hud-windows.md#lưới-túi-sqck
        public static class Bag
        {
            public const int Cols = 10;
            public const float PaneBatchX = 382, PaneBatchY = 71, PaneW = 575, PaneH = 353, Inset = 14;
            public const float CellBatchX = 38, CellBatchBottom = 288;
            public const float Cell = Grid.Cell * Grid.Shrink, Step = Grid.Step * Grid.Shrink;
            public const float ViewX = (PaneBatchX + Inset) * Grid.Shrink - BoxX;
            public const float ViewY = HudStageSpec.Height - (PaneBatchY + PaneH - Inset) * Grid.Shrink - BoxY;
            public const float ViewW = (PaneW - 2 * Inset) * Grid.Shrink, ViewH = (PaneH - 2 * Inset) * Grid.Shrink;
            public const float X = (PaneBatchX + CellBatchX) * Grid.Shrink - BoxX;
            public const float Y = HudStageSpec.Height - (PaneBatchY + CellBatchBottom + Grid.Cell) * Grid.Shrink - BoxY;
            public static readonly Rect SortButton = new Rect(707.7f, 429, 136.3f, 38);
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudselfwindowcs
        public static class Stats
        {
            public const float TitleSize = 15;
            public static readonly Rect PotentialTitle = new Rect(289.3f, 88, 220, 18);
            public static readonly Rect Potential = new Rect(730.5f, 88, 100, 18);
            public const float LeftX = 289.3f, RightX = 563.8f, TopY = 113, BottomY = 157.4f, LeftW = 267.7f, RightW = 265.5f, CardH = 36.7f;
            public const float NameDx = 6, NameW = 140, ValueInset = 140, ValueW = 104, TextSize = 16;
            public const float PlusInset = 29, PlusDy = 6.7f, PlusSize = 23.4f;
            public const string Line = "ui/x1/list_row_bg";
            public static readonly Rect LineRect = new Rect(289.3f, 205, 541, 1.2f);
            public static readonly Rect StatsTitle = new Rect(289.3f, 213, 220, 18);
            public const int RowTop = 236, RowStep = 20;
            public const float RowLeftX = 289.3f, RowRightX = 562.6f, ValueLeftX = 449.3f, ValueRightX = 721.6f;
            public const float RowNameW = 160, RowValueW = 100, RowH = 18;

            public static readonly List<KeyValuePair<string, string>> Defaults = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Cường Lực", "0"), new KeyValuePair<string, string>("Thân Pháp", "0"),
                new KeyValuePair<string, string>("Tấn Công", "0"), new KeyValuePair<string, string>("Chính Xác", "0"),
                new KeyValuePair<string, string>("Sinh Lực", "0"), new KeyValuePair<string, string>("Nội Lực", "0"),
                new KeyValuePair<string, string>("Thể Lực", "0"), new KeyValuePair<string, string>("P.Thủ", "0"),
                new KeyValuePair<string, string>("Né Tránh", "0"), new KeyValuePair<string, string>("Chí Mạng", "0%"),
            };
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudselfwindowcs
        public static class Skills
        {
            public static readonly Rect Tree = new Rect(277, 74, 253.5f, 348);
            public static readonly Rect Detail = new Rect(537, 98.5f, 308, 323.5f);
            public const float TextSize = 16;
            public static readonly Rect Points = new Rect(536, 76, 200, 20);
            public static readonly Rect Hint = new Rect(540, 240, 302, 22);
            public static readonly float[] Cols = { 312.7f, 403.8f, 493.8f };
            public static readonly float[][] Rows = { new[] { 198.6f, 265, 337 }, new[] { 109.7f, 230.8f, 301.9f }, new[] { 198.6f, 265, 337 } };
            public static readonly Rect[] Links =
            {
                new Rect(403.8f - 1.5f, 131, 3, 30),
                new Rect(312.7f, 159.7f, 181.1f, 3),
                new Rect(312.7f - 1.5f, 159.7f, 3, 18),
                new Rect(493.8f - 1.5f, 159.7f, 3, 18),
                new Rect(403.8f - 1.5f, 159.7f, 3, 49),
            };
            public const float LinkW = 3, SlotSize = 44;
        }
    }
}
