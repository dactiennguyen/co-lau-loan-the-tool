using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void FirstCharge()
        {
            if (StageMode.Portrait)
            {
                FirstChargePortrait();
                return;
            }
            HudState s = _hud.State;
            RectTransform root = Begin("FirstCharge", false);
            RectTransform fit = UiKit.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
            RectTransform w = UiKit.Node(fit, "Window", 0, 0, HudStageSpec.Width, HudStageSpec.Height, Edge.C);
            Image frame = UiKit.Nine(w, "Frame", HudWelfareSpec.Frame, HudWelfareSpec.FrameSlice, WelfareSpec.FirstCharge.FrameRect);
            frame.raycastTarget = true;
            Image plate = UiKit.Img(w, "TitlePlate", WelfareSpec.FirstCharge.Plate, WelfareSpec.FirstCharge.PlateRect);
            UiKit.Txt(plate.transform, "Title", L.T("welfare.title.first_charge"), TextStyle.Heading(WelfareSpec.FirstCharge.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                WelfareSpec.FirstCharge.Title);
            Image close = UiKit.Img(w, "Close", HudWelfareSpec.Close, WelfareSpec.FirstCharge.CloseRect);
            UiKit.Click(close, Close);
            const int perRow = WelfareSpec.Card.CellsPerRow;
            const float step = WelfareSpec.Card.CellStep, gap = WelfareSpec.Card.CellGap, cardW = WelfareSpec.FirstCharge.CardW;
            for (int i = 0; i < s.FirstChargeMilestones.Count && i < WelfareSpec.FirstCharge.MaxCards; i++)
            {
                HudState.Milestone m = s.FirstChargeMilestones[i];
                float x = WelfareSpec.FirstCharge.CardX + WelfareSpec.FirstCharge.CardStep * i, y = WelfareSpec.FirstCharge.CardY;
                Image card = UiKit.Nine(w, "Card " + i, WelfareSpec.FirstCharge.Column, WelfareSpec.FirstCharge.ColumnSlice, x, y, cardW,
                    WelfareSpec.FirstCharge.CardH);
                Image tab = UiKit.Img(card.transform, "Price", WelfareSpec.FirstCharge.PriceTab, WelfareSpec.FirstCharge.Price);
                UiKit.Txt(tab.transform, "Text", ShortQty(m.Need), TextStyle.Heading(WelfareSpec.FirstCharge.PriceSize, GiftDark, TextAnchor.MiddleCenter), 0, 0,
                    WelfareSpec.FirstCharge.Price.width, WelfareSpec.FirstCharge.Price.height);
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
    }
}
