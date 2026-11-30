using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CardSpec = Games.UI.Specs.HudTopUpSpec.Card;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using TopUpSpec = Games.UI.Specs.HudTopUpSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void TopUp()
        {
            HudState s = _hud.State;
            RectTransform root = Begin("TopUp", false);
            RectTransform fit = Hu.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
            RectTransform w = Hu.Node(fit, "Window", 0, 0, HudStageSpec.Width, HudStageSpec.Height, Edge.C);
            Image frame = Hu.Nine(w, "Frame", HudWelfareSpec.Frame, HudWelfareSpec.FrameSlice, TopUpSpec.FrameBox);
            frame.raycastTarget = true;
            Image plate = Hu.Img(w, "TitlePlate", HudWelfareSpec.TitleOrange, TopUpSpec.PlateBox);
            Hu.Txt(plate.transform, "Title", "Nạp Lượng", TopUpSpec.TitleSize, Color.white, true, TextAnchor.MiddleCenter, TopUpSpec.Title, Edge.TL,
                HudFontSpec.Outline, Color.black);
            Hu.Click(Hu.Img(w, "Close", HudWelfareSpec.Close, TopUpSpec.CloseBox), Close);

            Image have = Hu.Img(w, "HaveLabel", HudWelfareSpec.Header.Gold, TopUpSpec.HaveLabelBox);
            Hu.Txt(w, "HaveText", "Lượng hiện có:", HudFontSpec.Size16, GiftInk, false, TextAnchor.UpperCenter, TopUpSpec.HaveText);
            Text value = Hu.Txt(w, "Have", Dots(s.Luong), HudFontSpec.Size18, GiftAccent, false, TextAnchor.UpperLeft, TopUpSpec.HaveValue);
            Hu.Img(w, "HaveIcon", CommonSpec.Gold, TopUpSpec.HaveIconX + TextWidth(value) + TopUpSpec.HaveIconGap, TopUpSpec.HaveIconY,
                TopUpSpec.GoldW, TopUpSpec.GoldH);
            string note = s.TopUpPending > 0 ? s.TopUpPending + " giao dịch đang xử lý, Lượng sẽ về hộp thư."
                : "Lượng được gửi vào hộp thư sau khi thanh toán.";
            Hu.Txt(w, "Note", note, HudFontSpec.Size16, GiftAccent, false, TextAnchor.MiddleRight, TopUpSpec.Note);

            const float tx = TopUpSpec.TroughX, ty = TopUpSpec.TroughY, tw = TopUpSpec.TroughW, th = TopUpSpec.TroughH;
            Hu.Nine(w, "Trough", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, tx, ty, tw, th);
            if (!s.TopUpOpen || s.TopUpPacks.Count == 0)
            {
                Hu.Txt(w, "Closed", s.TopUpOpen ? "Đang tải danh sách gói..." : "Cửa hàng nạp tạm đóng, vui lòng quay lại sau.", HudFontSpec.Size16,
                    GiftInk, true, TextAnchor.MiddleCenter, tx, ty + th / 2 - TopUpSpec.ClosedH / 2, tw, TopUpSpec.ClosedH);
                return;
            }
            int n = s.TopUpPacks.Count;
            for (int i = 0; i < n; i++)
                TopUpCard(w, s.TopUpPacks[i], i, TopUpSpec.SlotX + TopUpSpec.SlotStep * i, TopUpSpec.SlotY, TopUpSpec.SlotW, TopUpSpec.SlotH);
        }

        static void TopUpCard(RectTransform page, HudState.TopUpPack p, int i, float slotX, float slotY, float slotW, float slotH)
        {
            float x = slotX + CardSpec.InsetX, y = slotY + CardSpec.InsetY, w = slotW - CardSpec.ShrinkW, h = slotH - CardSpec.ShrinkH;
            string key = p.Bought ? CardSpec.Off : p.Hot ? CardSpec.Hot : CardSpec.Normal;
            Image card = Hu.Nine(page, "Card " + i, key, CardSpec.Slice, x, y, w, h);
            Hu.Click(card, null);
            Transform c = card.transform;
            bool hot = p.Hot && !p.Bought;
            float ox = slotX - x, oy = slotY - y;
            Hu.Txt(c, "Title", p.Title, HudFontSpec.Size14, hot ? Color.white : GiftCardInk, false, TextAnchor.UpperCenter, ox, oy + CardSpec.TitleY, slotW,
                CardSpec.TitleH);
            float pileW = Mathf.Min(w - CardSpec.PilePad, CardSpec.PileW), pileH = pileW * CardSpec.PileH / CardSpec.PileW;
            Hu.Img(c, "Pile", CardSpec.PilePrefix + Mathf.Clamp(i + 1, 1, CardSpec.PileCount), (w - pileW) / 2, CardSpec.PileCenterY - pileH / 2, pileW, pileH);
            Text amount = Hu.Txt(c, "Amount", p.Luong.ToString(), HudFontSpec.Size18, hot ? Color.white : GiftInk, false, TextAnchor.UpperLeft, 0,
                oy + CardSpec.AmountY, CardSpec.AmountW, CardSpec.AmountH);
            float aw = TextWidth(amount), gx = ox + (slotW - (aw + CardSpec.AmountGap + TopUpSpec.GoldW)) / 2;
            Hu.Put(amount.rectTransform, gx, oy + CardSpec.AmountY, aw + CardSpec.AmountGap, CardSpec.AmountH);
            Hu.Img(c, "AmountIcon", CommonSpec.Gold, gx + aw + CardSpec.AmountGap, oy + CardSpec.AmountIconY, TopUpSpec.GoldW, TopUpSpec.GoldH);
            if (p.Bonus > 0)
            {
                float bw = Mathf.Min(w - CardSpec.BonusPad, CardSpec.BonusMaxW);
                Image bonus = Hu.Img(c, "Bonus", CardSpec.Bonus, (w - bw) / 2, CardSpec.BonusY, bw, CardSpec.BonusH);
                Hu.Txt(bonus.transform, "Text", "Tặng thêm " + p.Bonus, HudFontSpec.Size13, Color.white, true, TextAnchor.MiddleCenter, 0, 0, bw,
                    CardSpec.BonusH, Edge.TL, HudFontSpec.Outline, Color.black);
            }
            string price = p.Bought ? "Đã mua" : string.IsNullOrEmpty(p.Price) ? "Chưa có giá" : p.Price;
            float bwid = Mathf.Min(CardSpec.PriceMaxW, w - CardSpec.PricePad);
            Image btn = Hu.Nine(c, "Price", p.Bought ? HudFrameSpec.Button.Gray : HudFrameSpec.Button.Yellow, HudFrameSpec.Button.Slice, (w - bwid) / 2, CardSpec.PriceY, bwid,
                CardSpec.PriceH);
            Hu.Txt(c, "PriceText", price, HudFontSpec.Size16, Color.white, true, TextAnchor.UpperCenter, ox, oy + CardSpec.PriceTextY, slotW,
                CardSpec.PriceTextH, Edge.TL, HudFontSpec.Outline, Color.black);
            if (hot)
            {
                Image ribbon = Hu.Img(c, "Ribbon", CardSpec.Ribbon, CardSpec.RibbonBox);
                Hu.Txt(ribbon.transform, "Text", "HOT", HudFontSpec.Size13, Color.white, true, TextAnchor.MiddleCenter, CardSpec.RibbonText, Edge.TL,
                    HudFontSpec.Outline, Color.black);
            }
        }
    }
}
