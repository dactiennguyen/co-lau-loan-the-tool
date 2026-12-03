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
        public const float K = HudStageSpec.Width / 1079f;
        public const float PanelBatchX = 122, PanelBatchY = 71, PanelW = 250, PanelH = 385;
        public static readonly Rect LeftPanel = new Rect(PanelBatchX * K - BoxX, HudStageSpec.Height - (PanelBatchY + PanelH) * K - BoxY, PanelW * K, PanelH * K);

        public const float ElementBatchX = 132, ElementBatchBottom = 426, ElementSize = 23;
        public static readonly Rect ElementRect = new Rect(ElementBatchX * K - BoxX, HudStageSpec.Height - (ElementBatchBottom + ElementSize) * K - BoxY,
            ElementSize * K, ElementSize * K);

        public const float NameBatchX = 155, NameBatchTop = 446, NameBatchW = 207, TextBox = 17;
        public const float NameSize = 14 * K, IdSize = 14 * K;
        public const string Ellipsis = "...";
        public static readonly Rect Name = new Rect(NameBatchX * K - BoxX, HudStageSpec.Height - NameBatchTop * K - BoxY, NameBatchW * K, TextBox * K);
        public static readonly Rect Id = new Rect(82.1f, 73.4f, 94 * K, 16 * K);
        public static readonly Rect CopyRect = new Rect(180.1f, 71.4f, 20 * K, 20 * K);

        // docs/app/hud-windows.md#ô-vật-phẩm-bản-thân-túi-đồ
        public static class Grid
        {
            public const float Shrink = K;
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

        // docs/app/hud-windows.md#bản-thân-bố-cục-theo-dump-và-giả-lập
        public static class Bar
        {
            public const string HpIcon = "unclassified/i-heart", ExpIcon = "unclassified/i-star", StaminaIcon = "unclassified/i-bean";
            public const string HpFill = "ui/x1/hud_bar_hp", StaminaFill = "ui/x1/hud_bar_gold";
            public static readonly Vector2 HpIconSize = new Vector2(24, 22) * K, ExpIconSize = new Vector2(23, 22) * K, StaminaIconSize = new Vector2(23, 22) * K;
            public const float IconBatchX = 132, BatchX = 158, TroughBatchY = 152, BatchStep = 24, TroughBatchH = 22, FillBatchH = 20, BatchW = 202;
            public const float IconX = IconBatchX * K - BoxX, X = BatchX * K - BoxX, W = BatchW * K, TroughH = TroughBatchH * K, H = FillBatchH * K;
            public const float HpTroughY = HudStageSpec.Height - (TroughBatchY + TroughBatchH) * K - BoxY, Step = BatchStep * K;
            public const float FillDy = (TroughBatchH - FillBatchH - 1) * K, TextH = TextBox * K, TextSize = 14 * K;
        }

        // docs/app/hud-windows.md#ô-vật-phẩm-bản-thân-túi-đồ
        public static class HideHat
        {
            public static readonly Rect Box = new Rect(26.7f, 391.1f, 26 * K, 26 * K);
            public static readonly Rect Label = new Rect(56.4f, 396.0f, 47 * K, 16 * K);
            public const float LabelSize = 14 * K;
        }

        // docs/app/hud-windows.md#bản-thân-bố-cục-theo-dump-và-giả-lập
        public static class Money
        {
            public const float BoxBatchX = 122, BoxBatchY = 30, BoxBatchW = 160, BoxBatchH = 32, BatchStep = 170;
            public const float X = BoxBatchX * K - BoxX, Y = HudStageSpec.Height - (BoxBatchY + BoxBatchH) * K - BoxY;
            public const float W = BoxBatchW * K, H = BoxBatchH * K, Step = BatchStep * K;
            public static readonly Vector2 XuIcon = new Vector2(24, 23), XuLockIcon = new Vector2(26, 25), GoldIcon = new Vector2(33, 19);
            public const float IconDx = 6, ValueGap = 3, ValueDy = 6, ValueBox = 20, ValueSize = 16 * K;
            public const string Plus = "ui/btn_coin_plus";
            public const float PlusSize = 24, PlusRight = 18, PlusRaise = 2, HitSize = 40, HitRight = 26, HitRaise = 10;
        }

        public const float TabX = 385.0f, TabStep = 118 * K, TabY = 41.6f, TabW = 116 * K, TabH = 32 * K;

        public static readonly Rect PagePanel = new Rect(276.1f, 73.3f, 575 * K, 353 * K);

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
            public static readonly Rect SortButton = HudSkillTabSpec.Upgrade;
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

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static class Skills
        {
            public const float TreeW = HudSkillTabSpec.ViewW + 2 * Bag.Inset;
            public static readonly Rect Tree = new Rect(Bag.PaneBatchX * Grid.Shrink - BoxX, HudStageSpec.Height - (Bag.PaneBatchY + Bag.PaneH) * Grid.Shrink - BoxY,
                TreeW * Grid.Shrink, Bag.PaneH * Grid.Shrink);
            public static readonly Rect Detail = new Rect(537, 98.5f, 308, 323.5f);
            public const float TextSize = 16;
            public static readonly Rect Points = new Rect(536, 76, 200, 20);
            public static readonly Rect Hint = new Rect(540, 240, 302, 22);
        }
    }
}
