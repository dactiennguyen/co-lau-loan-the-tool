using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;
using WelfarePortrait = Games.UI.Specs.HudWelfareSpec.Portrait;
using PageC = Games.UI.Specs.HudWelfarePageSpec.Common;
using PageFirst = Games.UI.Specs.HudWelfarePageSpec.FirstCharge;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class FirstChargeWindow : HudWindowBase
    {
        public FirstChargeWindow(HudWindows host) : base(host) { }

        public void Open()
        {
            if (StageMode.Portrait)
            {
                OpenPortrait();
                return;
            }
            HudState s = Hud.State;
            RectTransform root = Begin("FirstCharge", false);
            RectTransform fit = UiKit.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
            RectTransform w = UiKit.Node(fit, "Window", 0, 0, HudStageSpec.Width, HudStageSpec.Height, Edge.C);
            DialogFrame(w, WelfareSpec.FirstCharge.FrameRect, L.T("welfare.title.first_charge"), Close);
            const int perRow = WelfareSpec.Card.CellsPerRow;
            const float step = WelfareSpec.Card.CellStep, gap = WelfareSpec.Card.CellGap, cardW = WelfareSpec.FirstCharge.CardW;
            for (int i = 0; i < s.Welfare.FirstChargeMilestones.Count && i < WelfareSpec.FirstCharge.MaxCards; i++)
            {
                WelfareState.Milestone m = s.Welfare.FirstChargeMilestones[i];
                float x = WelfareSpec.FirstCharge.CardX + WelfareSpec.FirstCharge.CardStep * i, y = WelfareSpec.FirstCharge.CardY;
                Image card = GiftFrame(w, "Card " + i, WelfareSpec.Frames.FirstChargeColumn, x, y, cardW, WelfareSpec.FirstCharge.CardH);
                Image tab = GiftFrame(card.transform, "Price", WelfareSpec.Frames.FirstChargePrice, WelfareSpec.FirstCharge.Price);
                PlateText(tab.transform, "Text", ShortQty(m.Need), WelfareSpec.FirstCharge.PriceSize, 0, 0, WelfareSpec.FirstCharge.Price.width,
                    WelfareSpec.FirstCharge.Price.height);
                int n = m.Rewards.Count, rows = (n + perRow - 1) / perRow;
                float top = WelfareSpec.FirstCharge.CellsMid - (rows * step - gap) / 2f;
                for (int r = 0; r < n; r++)
                {
                    int inRow = Mathf.Min(perRow, n - (r / perRow) * perRow);
                    float cx = (cardW - (inRow * step - gap)) / 2 + step * (r % perRow);
                    GiftCell(card.transform, "Reward " + r, m.Rewards[r], false, cx, top + step * (r / perRow));
                }
                Transform host = root;
                GiftBtn(card.transform, L.T("welfare.first_charge.button"), true, WelfareSpec.FirstCharge.Button, () => UiKit.Toast(host, Offline));
            }
        }

        // com.g.g.sqb khi dọc: khung sqf toàn màn không tab, các mốc chồng nhau trong ScrollPane (22, 86, W − 44, H − 112).
        void OpenPortrait()
        {
            HudState s = Hud.State;
            RectTransform root = Begin("FirstCharge", false);
            (int sw, int sh) = StageSize.Current();
            RectTransform w = UiKit.Node(root, "Window", 0, 0, sw, sh);
            DialogFrame(w, WelfarePortrait.Frame(sw, sh), L.T("welfare.title.first_charge"), Close);

            float pw = sw - WelfarePortrait.ScrollTrim, mid = pw / 2;
            Rect view = new Rect(WelfarePortrait.ScrollX, PageFirst.ViewTop, pw, sh - PageFirst.ViewTop - PageFirst.ViewBottom);
            int n = Mathf.Min(s.Welfare.FirstChargeMilestones.Count, WelfareSpec.FirstCharge.MaxCards);
            RectTransform c = Scroll(w, "Scroll", view, out _);
            ContentHeight(c, Mathf.Max(view.height, PageFirst.Height(n)));
            Transform host = root;
            for (int i = 0; i < n; i++)
            {
                WelfareState.Milestone m = s.Welfare.FirstChargeMilestones[i];
                float y = PageFirst.ColumnTop + PageFirst.ColumnStep * i;
                GiftFrame(c, "Card " + i, WelfareSpec.Frames.FirstChargeColumn, PageFirst.ColumnX, y, pw - 2 * PageFirst.ColumnX, PageFirst.ColumnH);
                Image tab = GiftFrame(c, "Price " + i, WelfareSpec.Frames.FirstChargePrice, mid - PageFirst.PriceW / 2, y - PageFirst.PriceH / 2, PageFirst.PriceW,
                    PageFirst.PriceH);
                PlateText(tab.transform, "Text", ShortQty(m.Need), WelfareSpec.FirstCharge.PriceSize, 0, 0, PageFirst.PriceW, PageFirst.PriceH);
                int cells = Mathf.Min(m.Rewards.Count, PageFirst.MaxCells);
                for (int r = 0; r < cells; r++)
                {
                    float cx = mid + (r - (cells - 1) / 2f) * PageFirst.CellStep;
                    GiftCell(c, $"Reward {i} {r}", m.Rewards[r], false, cx - PageC.CellSize / 2, y + PageFirst.CellMidDy - PageC.CellSize / 2,
                        PageC.CellSize);
                }
                GiftBtn(c, L.T("welfare.first_charge.button"), true, mid - PageFirst.ButtonW / 2, y + PageFirst.ButtonDy, PageFirst.ButtonW, PageFirst.ButtonH,
                    () => UiKit.Toast(host, Offline));
            }
        }
    }
}
