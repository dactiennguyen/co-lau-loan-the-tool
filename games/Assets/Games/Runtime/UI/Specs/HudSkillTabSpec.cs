using UnityEngine;
using SelfGrid = Games.UI.Specs.HudSelfSpec.Grid;

namespace Games.UI.Specs
{
    // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
    public static class HudSkillTabSpec
    {
        public const string IconPrefix = "skill", GreySuffix = "grey", Focus = "slot-focus";
        public const int IconStrip = 9;

        public const float BatchScale = SelfGrid.Shrink;
        public const float ViewBatchX = 396, ViewBatchY = 85, ViewW = 230, ViewH = 325;
        public static readonly Rect View = new Rect(ViewBatchX * BatchScale - HudSelfSpec.BoxX, HudStageSpec.Height - (ViewBatchY + ViewH) * BatchScale - HudSelfSpec.BoxY,
            ViewW * BatchScale, ViewH * BatchScale);

        public const string TreeBg = "skills/x1/skill_tree_bg";
        public const float TreeBgW = 230, TreeBgH = 277;
        public static readonly Rect Background = new Rect((ViewW - TreeBgW) / 2 * BatchScale, 0, TreeBgW * BatchScale, TreeBgH * BatchScale);

        public const float SlotBase = 42, SlotCenterX = ViewW / 2, Slot = SlotBase * BatchScale;
        public static readonly Vector2Int[] SlotTable =
        {
            new Vector2Int(-21, -45), new Vector2Int(-21, -169), new Vector2Int(-21, -239),
            new Vector2Int(-112, -134), new Vector2Int(-112, -205), new Vector2Int(-112, -275),
            new Vector2Int(69, -134), new Vector2Int(69, -205), new Vector2Int(69, -275),
        };

        public static Rect SlotRect(int i) =>
            new Rect((SlotCenterX + SlotTable[i].x) * BatchScale, (-SlotTable[i].y - SlotBase) * BatchScale, Slot, Slot);

        public static Rect SlotOnPage(int i)
        {
            Rect r = SlotRect(i);
            return new Rect(View.x + r.x, View.y + r.y, r.width, r.height);
        }

        public const float LevelInset = 1, LevelBoxH = 17, LevelSize = 14;
        public static readonly Rect Level = new Rect(0, (SlotBase - LevelInset - LevelBoxH) * BatchScale, (SlotBase - LevelInset) * BatchScale, LevelBoxH * BatchScale);

        /// <summary>
        /// [project đặt] Huy hiệu "+" khi kỹ năng nâng được ngay (<c>SkillRules.CanUpgrade</c>): ảnh <c>ui/skill_plus</c>, 10 ở góc trên-phải,
        /// lùi vào 1 cho nằm trên viền ngoài ô (góc dưới-phải là số cấp); ô đang chọn thì ẩn. Lý do và cách vẽ: docs/app/checklist/09-skill-tab-layout.md.
        /// </summary>
        public const string PlusIcon = "ui/skill_plus";
        public const float PlusSize = 10, PlusInset = 1;
        public static readonly Rect PlusBox = new Rect((SlotBase - PlusSize - PlusInset) * BatchScale, PlusInset * BatchScale, PlusSize * BatchScale, PlusSize * BatchScale);

        public const float FocusImage = 28, FocusSrc = 12, FocusSize = 12 * BatchScale, FocusBounce = 3 * BatchScale;
        public const int FocusTicks = 5;

        public const float TextBatchX = 659, TextBatchY = 85, TextW = 284, TextH = 300;
        public static readonly Rect Text = new Rect(TextBatchX * BatchScale - HudSelfSpec.BoxX, HudStageSpec.Height - (TextBatchY + TextH) * BatchScale - HudSelfSpec.BoxY,
            TextW * BatchScale, TextH * BatchScale);
        public const float LineFactor = HudCommonSpec.LineFactor;

        public static readonly Rect Upgrade = new Rect(706.6f, 426.7f, 140 * BatchScale, 42 * BatchScale);

        // docs/remake/portrait-mode.md#cửa-sổ: cây khi dọc. sqca.h tạo sqik(460, true) → sqfb(0,72) (jadx sqik.<init>); sqfb.draw 0x38db6e8 với
        // z < 1 không vẽ ảnh nền mà gọi sqfb.a(Batch, W/2, H, alpha) 0x38dfd4c vẽ đường; giả lập ở W 190, H 282 (Frida v.sqff 190 × 282).
        public static class Portrait
        {
            public const float Zoom = 0.72f, ViewW = 190, ViewH = 282, CenterX = ViewW / 2, BaseDx = -21;
            public const float Slot = SlotBase;
            public static readonly Rect Level = new Rect(0, SlotBase - LevelInset - LevelBoxH, SlotBase - LevelInset, LevelBoxH);
            public static readonly Rect PlusBox = new Rect(SlotBase - PlusSize - PlusInset, PlusInset, PlusSize, PlusSize);

            /// <summary>sqfb.a(IF) 0x38d7cd4: x = W/2 − 21 + Math.round((dx + 21) · z); đỉnh = −dy − 42 (y không thu).</summary>
            public static Rect SlotRect(int i) =>
                new Rect(CenterX + BaseDx + Mathf.Floor((SlotTable[i].x - BaseDx) * Zoom + 0.5f), -SlotTable[i].y - SlotBase, Slot, Slot);

            /// <summary>Màu đường sqfb.j/k/l (clinit 0x38e7564…).</summary>
            public const int ColorOuter = 0xa58550, ColorMid = 0xebd296, ColorInner = 0xfef3c6;

            /// <summary>Đường dọc a(x, đáy, đỉnh) 0x38e30ac (y lên): (x − 3, 6), (x − 2, 4), (x − 1, 2); đường ngang b(x1, x2, y) 0x38e3ab0:
            /// (x1 − 3, y − 3, x2 − x1 + 6, 6), (x1 − 2, y − 2, x2 − x1 + 4, 4), (x1 − 2, y − 1, x2 − x1 + 4, 2); mũi tên c(x, đỉnh, đáy) 0x38e448c
            /// = a(x, đáy + 10, đỉnh) + vùng (134, 141, 20, 15) của skill_tree_bg vẽ 16 × 12 ở (x − 8, đáy).</summary>
            public static readonly Vector3Int[] Vertical = { new Vector3Int(95, 220, 235) };
            public static readonly Vector3Int[] Horizontal = { new Vector3Int(29, 160, 220) };
            public static readonly Vector3Int[] Arrows =
            {
                new Vector3Int(29, 220, 192), new Vector3Int(29, 146, 121), new Vector3Int(29, 75, 51),
                new Vector3Int(95, 220, 157), new Vector3Int(95, 111, 87),
                new Vector3Int(160, 220, 192), new Vector3Int(160, 146, 121), new Vector3Int(160, 75, 51),
            };
            public static readonly Rect ArrowSrc = new Rect(134, 141, 20, 15);
            public const float ArrowW = 16, ArrowH = 12, ArrowDx = -8, ShaftGap = 10;

            /// <summary>Ba lớp của một đường dọc (x, đáy, đỉnh, y lên), đổi sang y xuống trong vùng cây.</summary>
            public static Rect[] VerticalRects(int x, int bottom, int top) => new[]
            {
                Down(x - 3, bottom, 6, top - bottom), Down(x - 2, bottom, 4, top - bottom), Down(x - 1, bottom, 2, top - bottom),
            };

            public static Rect[] HorizontalRects(int x1, int x2, int y) => new[]
            {
                Down(x1 - 3, y - 3, x2 - x1 + 6, 6), Down(x1 - 2, y - 2, x2 - x1 + 4, 4), Down(x1 - 2, y - 1, x2 - x1 + 4, 2),
            };

            public static Rect ArrowRect(int x, int bottom) => Down(x + ArrowDx, bottom, ArrowW, ArrowH);

            static Rect Down(float x, float y, float w, float h) => new Rect(x, ViewH - y - h, w, h);
        }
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
