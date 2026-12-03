using UnityEngine;
using G = Games.UI.Specs.HudSelfSpec.Grid;

namespace Games.UI.Specs
{
    // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
    public static class HudSkillTabSpec
    {
        public const string IconPrefix = "skill", GreySuffix = "grey", Focus = "slot-focus";
        public const int IconStrip = 9;

        public const float K = G.Shrink;
        public const float ViewBatchX = 396, ViewBatchY = 85, ViewW = 230, ViewH = 325;
        public static readonly Rect View = new Rect(ViewBatchX * K - HudSelfSpec.BoxX, HudStageSpec.Height - (ViewBatchY + ViewH) * K - HudSelfSpec.BoxY,
            ViewW * K, ViewH * K);

        public const string TreeBg = "skills/x1/skill_tree_bg";
        public const float TreeBgW = 230, TreeBgH = 277;
        public static readonly Rect Background = new Rect((ViewW - TreeBgW) / 2 * K, 0, TreeBgW * K, TreeBgH * K);

        public const float SlotBase = 42, SlotCenterX = ViewW / 2, Slot = SlotBase * K;
        public static readonly Vector2Int[] SlotTable =
        {
            new Vector2Int(-21, -45), new Vector2Int(-21, -169), new Vector2Int(-21, -239),
            new Vector2Int(-112, -134), new Vector2Int(-112, -205), new Vector2Int(-112, -275),
            new Vector2Int(69, -134), new Vector2Int(69, -205), new Vector2Int(69, -275),
        };

        public static Rect SlotRect(int i) =>
            new Rect((SlotCenterX + SlotTable[i].x) * K, (-SlotTable[i].y - SlotBase) * K, Slot, Slot);

        public static Rect SlotOnPage(int i)
        {
            Rect r = SlotRect(i);
            return new Rect(View.x + r.x, View.y + r.y, r.width, r.height);
        }

        public const float LevelInset = 1, LevelBoxH = 17, LevelSize = 14;
        public static readonly Rect Level = new Rect(0, (SlotBase - LevelInset - LevelBoxH) * K, (SlotBase - LevelInset) * K, LevelBoxH * K);

        public const float FocusImage = 28, FocusSrc = 12, FocusSize = 12 * K, FocusBounce = 3 * K;
        public const int FocusTicks = 5;

        public const float TextBatchX = 659, TextBatchY = 85, TextW = 284, TextH = 300;
        public static readonly Rect Text = new Rect(TextBatchX * K - HudSelfSpec.BoxX, HudStageSpec.Height - (TextBatchY + TextH) * K - HudSelfSpec.BoxY,
            TextW * K, TextH * K);
        public const float LineFactor = HudCommonSpec.LineFactor;

        public static readonly Rect Upgrade = new Rect(706.6f, 426.7f, 140 * K, 42 * K);
        public const string ButtonPressed = "ui/x1/btn_blue_pressed";

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static class Wait
        {
            public const string Frame = "ui/x1/window_bg";
            public static readonly Vector4 Slice = new Vector4(30, 30, 30, 30);
            public const float Pad = 10, TablePad = 6, Spinner = 45, LabelGap = 12, LabelW = 260, LabelSize = 18;
            // docs/app/checklist/09-skill-tab-layout.md#cao-nhãn-chờ
            public const float LabelH = 20;
            public const int LabelColor = 0x0b1b59;
        }
    }
}
