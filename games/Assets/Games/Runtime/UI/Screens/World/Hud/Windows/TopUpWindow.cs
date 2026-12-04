using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CardSpec = Games.UI.Specs.HudTopUpSpec.Card;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using TopUpSpec = Games.UI.Specs.HudTopUpSpec;
using TopUpPortrait = Games.UI.Specs.HudTopUpSpec.Portrait;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class TopUpWindow : HudWindowBase
    {
        public TopUpWindow(HudWindows host) : base(host) { }

        public void Open()
        {
            HudState s = Hud.State;
            RectTransform root = Begin("TopUp", false);
            if (StageMode.Portrait)
            {
                TopUpPortraitPage(root, s);
                return;
            }
            RectTransform fit = UiKit.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
            RectTransform w = UiKit.Node(fit, "Window", 0, 0, HudStageSpec.Width, HudStageSpec.Height, Edge.C);
            Image frame = UiKit.Nine(w, "Frame", HudWelfareSpec.Frame, HudWelfareSpec.FrameSlice, TopUpSpec.FrameBox);
            frame.raycastTarget = true;
            Image plate = UiKit.Img(w, "TitlePlate", HudWelfareSpec.TitleOrange, TopUpSpec.PlateBox);
            UiKit.Txt(plate.transform, "Title", L.T("topup.title"), TextStyle.Heading(TopUpSpec.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), TopUpSpec.Title);
            UiKit.Click(UiKit.Img(w, "Close", HudWelfareSpec.Close, TopUpSpec.CloseBox), Close);

            Image have = UiKit.Img(w, "HaveLabel", HudWelfareSpec.Header.Gold, TopUpSpec.HaveLabelBox);
            UiKit.Txt(w, "HaveText", L.T("topup.have"), TextStyle.Body(HudFontSpec.Size16, GiftInk, TextAnchor.UpperCenter), TopUpSpec.HaveText);
            Text value = UiKit.Txt(w, "Have", Dots(s.Money.Luong), TextStyle.Body(HudFontSpec.Size18, GiftAccent, TextAnchor.UpperLeft), TopUpSpec.HaveValue);
            UiKit.Img(w, "HaveIcon", CommonSpec.Gold, TopUpSpec.HaveIconX + TextWidth(value) + TopUpSpec.HaveIconGap, TopUpSpec.HaveIconY,
                TopUpSpec.GoldW, TopUpSpec.GoldH);
            string note = s.TopUp.Pending > 0 ? L.F("topup.pending", ("count", s.TopUp.Pending)) : L.T("topup.note");
            UiKit.Txt(w, "Note", note, TextStyle.Body(HudFontSpec.Size16, GiftAccent, TextAnchor.MiddleRight), TopUpSpec.Note);

            const float tx = TopUpSpec.TroughX, ty = TopUpSpec.TroughY, tw = TopUpSpec.TroughW, th = TopUpSpec.TroughH;
            UiKit.Nine(w, "Trough", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, tx, ty, tw, th);
            if (!s.TopUp.Open || s.TopUp.Packs.Count == 0)
            {
                UiKit.Txt(w, "Closed", s.TopUp.Open ? L.T("topup.loading") : L.T("topup.closed"), TextStyle.Heading(HudFontSpec.Size16, GiftInk, TextAnchor.MiddleCenter), tx, ty + th / 2 - TopUpSpec.ClosedH / 2, tw, TopUpSpec.ClosedH);
                return;
            }
            int n = s.TopUp.Packs.Count;
            for (int i = 0; i < n; i++)
                TopUpCard(w, s.TopUp.Packs[i], i, TopUpSpec.SlotX + TopUpSpec.SlotStep * i, TopUpSpec.SlotY, TopUpSpec.SlotW, TopUpSpec.SlotH);
        }

        /// <summary>Nạp Lượng khi dọc (<see cref="TopUpPortrait"/>): khung <c>sqf.d(FF)</c> co theo nội dung, đầu hai dòng, thẻ 3 cột.</summary>
        void TopUpPortraitPage(RectTransform root, HudState s)
        {
            (int sw, int sh) = StageSize.Current();
            RectTransform fit = UiKit.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = sw;
            RectTransform w = UiKit.Node(fit, "Window", 0, 0, sw, sh);
            int n = s.TopUp.Open ? s.TopUp.Packs.Count : 0;
            Rect frameRect = TopUpPortrait.Frame(sw, sh, n), scroll = TopUpPortrait.Scroll(frameRect);
            Image frame = UiKit.Nine(w, "Frame", HudWelfareSpec.Frame, HudWelfareSpec.Portrait.FrameSlice, frameRect);
            frame.raycastTarget = true;
            Rect plateRect = TopUpPortrait.Plate(frameRect);
            Image plate = UiKit.Img(w, "TitlePlate", HudWelfareSpec.TitleOrange, plateRect);
            UiKit.Txt(plate.transform, "Title", L.T("topup.title"), TextStyle.Heading(TopUpSpec.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                0, HudWelfareSpec.Portrait.TitleMid - HudWelfareSpec.Portrait.PlateTop - HudWelfareSpec.Portrait.TitleH / 2, plateRect.width,
                HudWelfareSpec.Portrait.TitleH);
            UiKit.Click(UiKit.Img(w, "Close", HudWelfareSpec.Close, TopUpPortrait.Close(frameRect)), Close);

            RectTransform page = Scroll(w, "Page", scroll, out _);
            float cw = scroll.width, ch = scroll.height;
            Rect label = TopUpPortrait.HaveLabel;
            UiKit.Img(page, "HaveLabel", HudWelfareSpec.Header.Gold, label);
            float dy = TopUpSpec.HaveText.y - TopUpSpec.HaveLabelBox.y;
            UiKit.Txt(page, "HaveText", TopUpPortrait.Have, TextStyle.Body(HudFontSpec.Size16, GiftInk, TextAnchor.UpperCenter),
                label.x + label.width / 2 - TopUpSpec.HaveText.width / 2, label.y + dy, TopUpSpec.HaveText.width, TopUpSpec.HaveText.height);
            float vy = label.y + TopUpSpec.HaveValue.y - TopUpSpec.HaveLabelBox.y;
            Text value = UiKit.Txt(page, "Have", Dots(s.Money.Luong), TextStyle.Body(HudFontSpec.Size18, GiftAccent, TextAnchor.UpperLeft), TopUpPortrait.HaveValueX, vy,
                TopUpSpec.HaveValue.width, TopUpSpec.HaveValue.height);
            UiKit.Img(page, "HaveIcon", CommonSpec.Gold, TopUpPortrait.HaveValueX + TextWidth(value) + TopUpSpec.HaveIconGap,
                label.y + TopUpSpec.HaveIconY - TopUpSpec.HaveLabelBox.y, TopUpSpec.GoldW, TopUpSpec.GoldH);
            string note = s.TopUp.Pending > 0 ? L.F("topup.pending", ("count", s.TopUp.Pending)) : L.T("topup.note");
            UiKit.Txt(page, "Note", note, TextStyle.Body(HudFontSpec.Size16, GiftAccent, TextAnchor.MiddleCenter), 0, TopUpPortrait.NoteMid - TopUpSpec.Note.height / 2,
                cw, TopUpSpec.Note.height);

            float cardsTop = TopUpPortrait.Head, cardsH = TopUpPortrait.ContentH(ch, n) - TopUpPortrait.Head - 4;
            const float tx = TopUpPortrait.TroughInset;
            UiKit.Nine(page, "Trough", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, tx, cardsTop, cw - 2 * tx, cardsH - 3);
            if (!s.TopUp.Open || n == 0)
            {
                UiKit.Txt(page, "Closed", s.TopUp.Open ? L.T("topup.loading") : L.T("topup.closed"), TextStyle.Heading(HudFontSpec.Size16, GiftInk, TextAnchor.MiddleCenter), 0, cardsTop + (cardsH - 3) / 2 - TopUpSpec.ClosedH / 2, cw, TopUpSpec.ClosedH);
                ContentHeight(page, Mathf.Max(ch, TopUpPortrait.ContentH(ch, n)));
                return;
            }
            float cardW = TopUpPortrait.CardW(cw), cardH = TopUpPortrait.CardH(ch, n);
            for (int i = 0; i < n; i++)
            {
                Vector2 slot = TopUpPortrait.Slot(i, cw, ch, n);
                TopUpCard(page, s.TopUp.Packs[i], i, slot.x, slot.y - TopUpPortrait.CardTop, cardW, cardH, true);
            }
            ContentHeight(page, Mathf.Max(ch, TopUpPortrait.ContentH(ch, n)));
        }

        /// <param name="portrait">dọc: thẻ thấp hơn (316), số Lượng và nút giá dời theo <c>sqai.a(F)</c>, <c>b(F)</c>, <c>c(F)</c>.</param>
        static void TopUpCard(RectTransform page, TopUpState.TopUpPack p, int i, float slotX, float slotY, float slotW, float slotH, bool portrait = false)
        {
            float amountShift = portrait ? TopUpPortrait.AmountMid(slotH) - TopUpPortrait.AmountMid(TopUpSpec.SlotH) : 0;
            float priceShift = portrait ? TopUpPortrait.PriceTop(slotH) - TopUpPortrait.PriceTop(TopUpSpec.SlotH) : 0;
            float priceGrow = portrait ? TopUpPortrait.PriceH(slotH) - TopUpPortrait.PriceH(TopUpSpec.SlotH) : 0;
            float x = slotX + CardSpec.InsetX, y = slotY + CardSpec.InsetY, w = slotW - CardSpec.ShrinkW, h = slotH - CardSpec.ShrinkH;
            string key = p.Bought ? CardSpec.Off : p.Hot ? CardSpec.Hot : CardSpec.Normal;
            Image card = UiKit.Nine(page, "Card " + i, key, CardSpec.Slice, x, y, w, h);
            UiKit.Click(card, null);
            Transform c = card.transform;
            bool hot = p.Hot && !p.Bought;
            float ox = slotX - x, oy = slotY - y;
            UiKit.Txt(c, "Title", p.Title, TextStyle.Body(HudFontSpec.Size14, hot ? Color.white : GiftCardInk, TextAnchor.UpperCenter), ox, oy + CardSpec.TitleY, slotW,
                CardSpec.TitleH);
            float pileW = Mathf.Min(w - CardSpec.PilePad, CardSpec.PileW), pileH = pileW * CardSpec.PileH / CardSpec.PileW;
            UiKit.Img(c, "Pile", CardSpec.PilePrefix + Mathf.Clamp(i + 1, 1, CardSpec.PileCount), (w - pileW) / 2, CardSpec.PileCenterY - pileH / 2, pileW, pileH);
            Text amount = UiKit.Txt(c, "Amount", p.Luong.ToString(), TextStyle.Body(HudFontSpec.Size18, hot ? Color.white : GiftInk, TextAnchor.UpperLeft), 0,
                oy + CardSpec.AmountY + amountShift, CardSpec.AmountW, CardSpec.AmountH);
            float aw = TextWidth(amount), gx = ox + (slotW - (aw + CardSpec.AmountGap + TopUpSpec.GoldW)) / 2;
            UiKit.Put(amount.rectTransform, gx, oy + CardSpec.AmountY + amountShift, aw + CardSpec.AmountGap, CardSpec.AmountH);
            UiKit.Img(c, "AmountIcon", CommonSpec.Gold, gx + aw + CardSpec.AmountGap, oy + CardSpec.AmountIconY + amountShift, TopUpSpec.GoldW, TopUpSpec.GoldH);
            if (p.Bonus > 0)
            {
                float bw = Mathf.Min(w - CardSpec.BonusPad, CardSpec.BonusMaxW);
                Image bonus = UiKit.Img(c, "Bonus", CardSpec.Bonus, (w - bw) / 2, CardSpec.BonusY + amountShift, bw, CardSpec.BonusH);
                UiKit.Txt(bonus.transform, "Text", L.F("topup.card.bonus", ("bonus", p.Bonus)), TextStyle.Heading(HudFontSpec.Size13, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, bw,
                    CardSpec.BonusH);
            }
            string price = p.Bought ? L.T("topup.card.bought") : string.IsNullOrEmpty(p.Price) ? L.T("topup.card.no_price") : p.Price;
            float bwid = Mathf.Min(CardSpec.PriceMaxW, w - CardSpec.PricePad);
            Image btn = UiKit.Nine(c, "Price", p.Bought ? HudFrameSpec.Button.Gray : HudFrameSpec.Button.Yellow, HudFrameSpec.Button.Slice, (w - bwid) / 2,
                CardSpec.PriceY + priceShift, bwid, CardSpec.PriceH + priceGrow);
            UiKit.Txt(c, "PriceText", price, TextStyle.Heading(HudFontSpec.Size16, Color.white, TextAnchor.UpperCenter).Outlined(HudFontSpec.Outline), ox, oy + CardSpec.PriceTextY + priceShift + priceGrow / 2, slotW,
                CardSpec.PriceTextH);
            if (hot)
            {
                Image ribbon = UiKit.Img(c, "Ribbon", CardSpec.Ribbon, CardSpec.RibbonBox);
                UiKit.Txt(ribbon.transform, "Text", "HOT", TextStyle.Heading(HudFontSpec.Size13, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), CardSpec.RibbonText);
            }
        }
    }
}
