using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Cửa sổ Kho đồ: hàm dựng <c>com.g.u.sqa</c> (jadx 1.2.1) trên khung <c>com.g.f.sqax</c> (docs/app/hud-windows.md#kho-đồ). Toạ độ tính từ
    /// góc khung.
    /// </summary>
    public static class HudStashSpec
    {
        /// <summary>Bảng nội dung lùi trong khung: <c>pad(4, 16, 0, 16)</c> của <c>sqa</c>, hàng cuối cao 12 của <c>sqax</c>.</summary>
        const float PadTop = 4, PadX = 16, BottomRow = 12;
        /// <summary>Chữ tên khung và số ô: <c>lb-white-16</c> (cao 20), cách khung 4; số ô lùi phải 4.</summary>
        public const float LabelSize = 16, CountRight = 4;
        const float LabelH = 20, LabelGap = 4;
        const float PanelGapX = 12, PanelGapY = 8, ButtonW = 120, ButtonH = 40, ButtonGap = 8;

        /// <summary>Lưới <c>com.g.z.sqbt</c>: ô 48, cách 2, lề 14, hàng đầu xuống 3.</summary>
        public const float Cell = 48, Step = 50;
        const float Inset = 14, GridTop = 3;

        /// <summary>Một khung ô: dòng tên, số ô (neo phải), khung, vùng cuộn và chỗ ô đầu tiên trong vùng cuộn.</summary>
        public readonly struct Pane
        {
            public readonly Rect Title, Count, Panel, View;
            public readonly int Cols;
            public readonly float CellX, CellY;

            public Pane(float x, float y, float w, float h)
            {
                Title = new Rect(x, y, w, LabelH);
                Count = new Rect(x, y, w - CountRight, LabelH);
                Panel = new Rect(x, y + LabelH + LabelGap, w, h);
                View = new Rect(Panel.x + Inset, Panel.y + Inset, w - 2 * Inset, h - 2 * Inset);
                Cols = (int)((View.width + Step - Cell) / Step);
                CellX = (View.width - (Cols * Step - (Step - Cell))) / 2;
                CellY = GridTop;
            }
        }

        public sealed class Layout
        {
            public float W, H;
            public Pane Stash, Bag;
            public Rect Sort;
            /// <summary>Khoá đồ (của project): nút ngay trước nút Sắp xếp.</summary>
            public Rect Lock;

            public static Layout Now => StageMode.Portrait ? Portrait : Landscape;

            const float X = HudPortraitDialogSpec.PadX + PadX, Y = HudPortraitDialogSpec.PadTop + PadTop, PaneTop = LabelH + LabelGap;

            static Layout Make(Pane stash, Pane bag)
            {
                float right = bag.Panel.xMax, sortY = bag.Panel.yMax + ButtonGap;
                var sort = new Rect(right - ButtonW, sortY, ButtonW, ButtonH);
                return new Layout
                {
                    Stash = stash, Bag = bag, Sort = sort, Lock = HudPinLockSpec.Row.Button(sort),
                    W = right + X, H = sortY + ButtonH + BottomRow + HudPortraitDialogSpec.PadBottom,
                };
            }

            // Ngang: Kho 328 × 270, Hành trang 378 × 270 cạnh nhau. Dọc: cả hai 428 × 214, Kho ở trên.
            internal static readonly Layout Landscape = Make(new Pane(X, Y, 328, 270), new Pane(X + 328 + PanelGapX, Y, 378, 270));
            internal static readonly Layout Portrait = Make(new Pane(X, Y, 428, 214), new Pane(X, Y + PaneTop + 214 + PanelGapY, 428, 214));
        }
    }
}
