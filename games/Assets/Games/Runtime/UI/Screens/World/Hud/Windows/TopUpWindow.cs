using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CardSpec = Games.UI.Specs.HudTopUpSpec.Card;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Frames = Games.UI.Specs.HudWelfareSpec.Frames;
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
            DialogFrame(w, TopUpSpec.FrameBox, L.T("topup.title"), Close);

            Rect haveBox = TopUpSpec.HaveLabelBox;
            GiftHeader(w, "HaveLabel", L.T("topup.have"), true, HudFontSpec.Size16, haveBox);
            Text value = UiKit.Txt(w, "Have", Dots(s.Money.Luong), TextStyle.Body(HudFontSpec.Size18, GiftAccent, TextAnchor.UpperLeft), TopUpSpec.HaveValue);
            UiKit.Img(w, "HaveIcon", CommonSpec.Gold, TopUpSpec.HaveIconX + TextWidth(value) + TopUpSpec.HaveIconGap, TopUpSpec.HaveIconY,
                TopUpSpec.GoldW, TopUpSpec.GoldH);
            string note = s.TopUp.Pending > 0 ? L.F("topup.pending", ("count", s.TopUp.Pending)) : L.T("topup.note");
            UiKit.Txt(w, "Note", note, TextStyle.Body(HudFontSpec.Size16, GiftAccent, TextAnchor.MiddleRight), TopUpSpec.Note);

            const float tx = TopUpSpec.TroughX, ty = TopUpSpec.TroughY, tw = TopUpSpec.TroughW, th = TopUpSpec.TroughH;
            Panel(w, "Trough", tx, ty, tw, th);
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
            DialogFrame(w, frameRect, L.T("topup.title"), Close);

            RectTransform page = Scroll(w, "Page", scroll, out _);
            float cw = scroll.width, ch = scroll.height;
            Rect label = TopUpPortrait.HaveLabel;
            GiftHeader(page, "HaveLabel", TopUpPortrait.Have, true, HudFontSpec.Size16, label);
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
            Panel(page, "Trough", tx, cardsTop, cw - 2 * tx, cardsH - 3);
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
            bool hot = p.Hot && !p.Bought;
            // project đặt 05/12: khung ui/x1 thay iap_card* (người dùng chọn), ảnh từng vai ở HudWelfareSpec.Frames.
            if (hot) GiftRing(page, "Card " + i + " Ring", Frames.TopUpHotRing, Frames.RingPad, x, y, w, h);
            Image card = GiftFrame(page, "Card " + i, p.Bought ? Frames.TopUpPackBought : hot ? Frames.TopUpPackHot : Frames.TopUpPack, x, y, w, h);
            UiKit.Click(card, null);
            Transform c = card.transform;
            float ox = slotX - x, oy = slotY - y;
            float lw = w - 2 * Frames.LabelInset, ly = CardSpec.LabelMid - CardSpec.LabelH / 2;
            GiftFrame(c, "Plate", Frames.TopUpLabel, Frames.LabelInset, ly, lw, CardSpec.LabelH);
            PlateText(c, "Label", p.Title, CardSpec.LabelSize, Frames.LabelInset, ly, lw, CardSpec.LabelH);
            float pileW = Mathf.Min(w - CardSpec.PilePad, CardSpec.PileW), pileH = pileW * CardSpec.PileH / CardSpec.PileW;
            UiKit.Img(c, "Pile", CardSpec.PilePrefix + Mathf.Clamp(i + 1, 1, CardSpec.PileCount), (w - pileW) / 2, CardSpec.PileCenterY - pileH / 2, pileW, pileH);
            Text amount = UiKit.Txt(c, "Amount", p.Luong.ToString(), TextStyle.Body(HudFontSpec.Size18, GiftInk, TextAnchor.UpperLeft), 0,
                oy + CardSpec.AmountY + amountShift, CardSpec.AmountW, CardSpec.AmountH);
            float aw = TextWidth(amount), gx = ox + (slotW - (aw + CardSpec.AmountGap + TopUpSpec.GoldW)) / 2;
            UiKit.Put(amount.rectTransform, gx, oy + CardSpec.AmountY + amountShift, aw + CardSpec.AmountGap, CardSpec.AmountH);
            UiKit.Img(c, "AmountIcon", CommonSpec.Gold, gx + aw + CardSpec.AmountGap, oy + CardSpec.AmountIconY + amountShift, TopUpSpec.GoldW, TopUpSpec.GoldH);
            if (p.Bonus > 0)
            {
                float bw = Mathf.Min(w - CardSpec.BonusPad, CardSpec.BonusMaxW);
                Image bonus = GiftFrame(c, "Bonus", Frames.TopUpBonus, (w - bw) / 2, CardSpec.BonusY + amountShift, bw, CardSpec.BonusH);
                PlateText(bonus.transform, "Text", L.F("topup.card.bonus", ("bonus", p.Bonus)), HudFontSpec.Size13, 0, 0, bw, CardSpec.BonusH);
            }
            string price = p.Bought ? L.T("topup.card.bought") : string.IsNullOrEmpty(p.Price) ? L.T("topup.card.no_price") : p.Price;
            float bwid = Mathf.Min(CardSpec.PriceMaxW, w - CardSpec.PricePad);
            Image btn = UiKit.Nine(c, "Price", p.Bought ? HudFrameSpec.Button.Gray : HudFrameSpec.Button.Yellow, HudFrameSpec.Button.Slice, (w - bwid) / 2,
                CardSpec.PriceY + priceShift, bwid, CardSpec.PriceH + priceGrow);
            UiKit.Txt(c, "PriceText", price, TextStyle.Heading(HudFontSpec.Size16, Color.white, TextAnchor.UpperCenter).Outlined(HudFontSpec.Outline), ox, oy + CardSpec.PriceTextY + priceShift + priceGrow / 2, slotW,
                CardSpec.PriceTextH);
            if (hot)
            {
                Image ribbon = GiftFrame(c, "Ribbon", Frames.TopUpRibbon, CardSpec.RibbonBox);
                Rect t = CardSpec.RibbonText;
                PlateText(ribbon.transform, "Text", "HOT", HudFontSpec.Size13, t.x, t.y, t.width, t.height);
            }
        }
    }
}
