using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CardSpec = Games.UI.Specs.HudTopUpSpec.Card;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using TopUpSpec = Games.UI.Specs.HudTopUpSpec;
using TopUpPortrait = Games.UI.Specs.HudTopUpSpec.Portrait;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void TopUp()
        {
            HudState s = _hud.State;
            RectTransform root = Begin("TopUp", false);
            if (StageMode.Portrait)
            {
                TopUpPortraitPage(root, s);
                return;
            }
            RectTransform fit = HudUi.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
            RectTransform w = HudUi.Node(fit, "Window", 0, 0, HudStageSpec.Width, HudStageSpec.Height, Edge.C);
            Image frame = HudUi.Nine(w, "Frame", HudWelfareSpec.Frame, HudWelfareSpec.FrameSlice, TopUpSpec.FrameBox);
            frame.raycastTarget = true;
            Image plate = HudUi.Img(w, "TitlePlate", HudWelfareSpec.TitleOrange, TopUpSpec.PlateBox);
            HudUi.Txt(plate.transform, "Title", "Nạp Lượng", TopUpSpec.TitleSize, Color.white, true, TextAnchor.MiddleCenter, TopUpSpec.Title, Edge.TL,
                HudFontSpec.Outline, Color.black);
            HudUi.Click(HudUi.Img(w, "Close", HudWelfareSpec.Close, TopUpSpec.CloseBox), Close);

            Image have = HudUi.Img(w, "HaveLabel", HudWelfareSpec.Header.Gold, TopUpSpec.HaveLabelBox);
            HudUi.Txt(w, "HaveText", "Lượng hiện có:", HudFontSpec.Size16, GiftInk, false, TextAnchor.UpperCenter, TopUpSpec.HaveText);
            Text value = HudUi.Txt(w, "Have", Dots(s.Luong), HudFontSpec.Size18, GiftAccent, false, TextAnchor.UpperLeft, TopUpSpec.HaveValue);
            HudUi.Img(w, "HaveIcon", CommonSpec.Gold, TopUpSpec.HaveIconX + TextWidth(value) + TopUpSpec.HaveIconGap, TopUpSpec.HaveIconY,
                TopUpSpec.GoldW, TopUpSpec.GoldH);
            string note = s.TopUpPending > 0 ? s.TopUpPending + " giao dịch đang xử lý, Lượng sẽ về hộp thư."
                : "Lượng được gửi vào hộp thư sau khi thanh toán.";
            HudUi.Txt(w, "Note", note, HudFontSpec.Size16, GiftAccent, false, TextAnchor.MiddleRight, TopUpSpec.Note);

            const float tx = TopUpSpec.TroughX, ty = TopUpSpec.TroughY, tw = TopUpSpec.TroughW, th = TopUpSpec.TroughH;
            HudUi.Nine(w, "Trough", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, tx, ty, tw, th);
            if (!s.TopUpOpen || s.TopUpPacks.Count == 0)
            {
                HudUi.Txt(w, "Closed", s.TopUpOpen ? "Đang tải danh sách gói..." : "Cửa hàng nạp tạm đóng, vui lòng quay lại sau.", HudFontSpec.Size16,
                    GiftInk, true, TextAnchor.MiddleCenter, tx, ty + th / 2 - TopUpSpec.ClosedH / 2, tw, TopUpSpec.ClosedH);
                return;
            }
            int n = s.TopUpPacks.Count;
            for (int i = 0; i < n; i++)
                TopUpCard(w, s.TopUpPacks[i], i, TopUpSpec.SlotX + TopUpSpec.SlotStep * i, TopUpSpec.SlotY, TopUpSpec.SlotW, TopUpSpec.SlotH);
        }

        /// <summary>Nạp Lượng khi dọc (<see cref="TopUpPortrait"/>): khung <c>sqf.d(FF)</c> co theo nội dung, đầu hai dòng, thẻ 3 cột.</summary>
        void TopUpPortraitPage(RectTransform root, HudState s)
        {
            (int sw, int sh) = StageSize.Current();
            RectTransform fit = HudUi.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = sw;
            RectTransform w = HudUi.Node(fit, "Window", 0, 0, sw, sh);
            int n = s.TopUpOpen ? s.TopUpPacks.Count : 0;
            Rect frameRect = TopUpPortrait.Frame(sw, sh, n), scroll = TopUpPortrait.Scroll(frameRect);
            Image frame = HudUi.Nine(w, "Frame", HudWelfareSpec.Frame, HudWelfareSpec.Portrait.FrameSlice, frameRect);
            frame.raycastTarget = true;
            Rect plateRect = TopUpPortrait.Plate(frameRect);
            Image plate = HudUi.Img(w, "TitlePlate", HudWelfareSpec.TitleOrange, plateRect);
            HudUi.Txt(plate.transform, "Title", "Nạp Lượng", TopUpSpec.TitleSize, Color.white, true, TextAnchor.MiddleCenter,
                0, HudWelfareSpec.Portrait.TitleMid - HudWelfareSpec.Portrait.PlateTop - HudWelfareSpec.Portrait.TitleH / 2, plateRect.width,
                HudWelfareSpec.Portrait.TitleH, Edge.TL, HudFontSpec.Outline, Color.black);
            HudUi.Click(HudUi.Img(w, "Close", HudWelfareSpec.Close, TopUpPortrait.Close(frameRect)), Close);

            RectTransform page = Scroll(w, "Page", scroll, out _);
            float cw = scroll.width, ch = scroll.height;
            Rect label = TopUpPortrait.HaveLabel;
            HudUi.Img(page, "HaveLabel", HudWelfareSpec.Header.Gold, label);
            float dy = TopUpSpec.HaveText.y - TopUpSpec.HaveLabelBox.y;
            HudUi.Txt(page, "HaveText", TopUpPortrait.Have, HudFontSpec.Size16, GiftInk, false, TextAnchor.UpperCenter,
                label.x + label.width / 2 - TopUpSpec.HaveText.width / 2, label.y + dy, TopUpSpec.HaveText.width, TopUpSpec.HaveText.height);
            float vy = label.y + TopUpSpec.HaveValue.y - TopUpSpec.HaveLabelBox.y;
            Text value = HudUi.Txt(page, "Have", Dots(s.Luong), HudFontSpec.Size18, GiftAccent, false, TextAnchor.UpperLeft, TopUpPortrait.HaveValueX, vy,
                TopUpSpec.HaveValue.width, TopUpSpec.HaveValue.height);
            HudUi.Img(page, "HaveIcon", CommonSpec.Gold, TopUpPortrait.HaveValueX + TextWidth(value) + TopUpSpec.HaveIconGap,
                label.y + TopUpSpec.HaveIconY - TopUpSpec.HaveLabelBox.y, TopUpSpec.GoldW, TopUpSpec.GoldH);
            string note = s.TopUpPending > 0 ? s.TopUpPending + " giao dịch đang xử lý, Lượng sẽ về hộp thư."
                : "Lượng được gửi vào hộp thư sau khi thanh toán.";
            HudUi.Txt(page, "Note", note, HudFontSpec.Size16, GiftAccent, false, TextAnchor.MiddleCenter, 0, TopUpPortrait.NoteMid - TopUpSpec.Note.height / 2,
                cw, TopUpSpec.Note.height);

            float cardsTop = TopUpPortrait.Head, cardsH = TopUpPortrait.ContentH(ch, n) - TopUpPortrait.Head - 4;
            const float tx = TopUpPortrait.TroughInset;
            HudUi.Nine(page, "Trough", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, tx, cardsTop, cw - 2 * tx, cardsH - 3);
            if (!s.TopUpOpen || n == 0)
            {
                HudUi.Txt(page, "Closed", s.TopUpOpen ? "Đang tải danh sách gói..." : "Cửa hàng nạp tạm đóng, vui lòng quay lại sau.", HudFontSpec.Size16,
                    GiftInk, true, TextAnchor.MiddleCenter, 0, cardsTop + (cardsH - 3) / 2 - TopUpSpec.ClosedH / 2, cw, TopUpSpec.ClosedH);
                ContentHeight(page, Mathf.Max(ch, TopUpPortrait.ContentH(ch, n)));
                return;
            }
            float cardW = TopUpPortrait.CardW(cw), cardH = TopUpPortrait.CardH(ch, n);
            for (int i = 0; i < n; i++)
            {
                Vector2 slot = TopUpPortrait.Slot(i, cw, ch, n);
                TopUpCard(page, s.TopUpPacks[i], i, slot.x, slot.y - TopUpPortrait.CardTop, cardW, cardH, true);
            }
            ContentHeight(page, Mathf.Max(ch, TopUpPortrait.ContentH(ch, n)));
        }

        /// <param name="portrait">dọc: thẻ thấp hơn (316), số Lượng và nút giá dời theo <c>sqai.a(F)</c>, <c>b(F)</c>, <c>c(F)</c>.</param>
        static void TopUpCard(RectTransform page, HudState.TopUpPack p, int i, float slotX, float slotY, float slotW, float slotH, bool portrait = false)
        {
            float amountShift = portrait ? TopUpPortrait.AmountMid(slotH) - TopUpPortrait.AmountMid(TopUpSpec.SlotH) : 0;
            float priceShift = portrait ? TopUpPortrait.PriceTop(slotH) - TopUpPortrait.PriceTop(TopUpSpec.SlotH) : 0;
            float priceGrow = portrait ? TopUpPortrait.PriceH(slotH) - TopUpPortrait.PriceH(TopUpSpec.SlotH) : 0;
            float x = slotX + CardSpec.InsetX, y = slotY + CardSpec.InsetY, w = slotW - CardSpec.ShrinkW, h = slotH - CardSpec.ShrinkH;
            string key = p.Bought ? CardSpec.Off : p.Hot ? CardSpec.Hot : CardSpec.Normal;
            Image card = HudUi.Nine(page, "Card " + i, key, CardSpec.Slice, x, y, w, h);
            HudUi.Click(card, null);
            Transform c = card.transform;
            bool hot = p.Hot && !p.Bought;
            float ox = slotX - x, oy = slotY - y;
            HudUi.Txt(c, "Title", p.Title, HudFontSpec.Size14, hot ? Color.white : GiftCardInk, false, TextAnchor.UpperCenter, ox, oy + CardSpec.TitleY, slotW,
                CardSpec.TitleH);
            float pileW = Mathf.Min(w - CardSpec.PilePad, CardSpec.PileW), pileH = pileW * CardSpec.PileH / CardSpec.PileW;
            HudUi.Img(c, "Pile", CardSpec.PilePrefix + Mathf.Clamp(i + 1, 1, CardSpec.PileCount), (w - pileW) / 2, CardSpec.PileCenterY - pileH / 2, pileW, pileH);
            Text amount = HudUi.Txt(c, "Amount", p.Luong.ToString(), HudFontSpec.Size18, hot ? Color.white : GiftInk, false, TextAnchor.UpperLeft, 0,
                oy + CardSpec.AmountY + amountShift, CardSpec.AmountW, CardSpec.AmountH);
            float aw = TextWidth(amount), gx = ox + (slotW - (aw + CardSpec.AmountGap + TopUpSpec.GoldW)) / 2;
            HudUi.Put(amount.rectTransform, gx, oy + CardSpec.AmountY + amountShift, aw + CardSpec.AmountGap, CardSpec.AmountH);
            HudUi.Img(c, "AmountIcon", CommonSpec.Gold, gx + aw + CardSpec.AmountGap, oy + CardSpec.AmountIconY + amountShift, TopUpSpec.GoldW, TopUpSpec.GoldH);
            if (p.Bonus > 0)
            {
                float bw = Mathf.Min(w - CardSpec.BonusPad, CardSpec.BonusMaxW);
                Image bonus = HudUi.Img(c, "Bonus", CardSpec.Bonus, (w - bw) / 2, CardSpec.BonusY + amountShift, bw, CardSpec.BonusH);
                HudUi.Txt(bonus.transform, "Text", "Tặng thêm " + p.Bonus, HudFontSpec.Size13, Color.white, true, TextAnchor.MiddleCenter, 0, 0, bw,
                    CardSpec.BonusH, Edge.TL, HudFontSpec.Outline, Color.black);
            }
            string price = p.Bought ? "Đã mua" : string.IsNullOrEmpty(p.Price) ? "Chưa có giá" : p.Price;
            float bwid = Mathf.Min(CardSpec.PriceMaxW, w - CardSpec.PricePad);
            Image btn = HudUi.Nine(c, "Price", p.Bought ? HudFrameSpec.Button.Gray : HudFrameSpec.Button.Yellow, HudFrameSpec.Button.Slice, (w - bwid) / 2,
                CardSpec.PriceY + priceShift, bwid, CardSpec.PriceH + priceGrow);
            HudUi.Txt(c, "PriceText", price, HudFontSpec.Size16, Color.white, true, TextAnchor.UpperCenter, ox, oy + CardSpec.PriceTextY + priceShift + priceGrow / 2, slotW,
                CardSpec.PriceTextH, Edge.TL, HudFontSpec.Outline, Color.black);
            if (hot)
            {
                Image ribbon = HudUi.Img(c, "Ribbon", CardSpec.Ribbon, CardSpec.RibbonBox);
                HudUi.Txt(ribbon.transform, "Text", "HOT", HudFontSpec.Size13, Color.white, true, TextAnchor.MiddleCenter, CardSpec.RibbonText, Edge.TL,
                    HudFontSpec.Outline, Color.black);
            }
        }
    }
}
