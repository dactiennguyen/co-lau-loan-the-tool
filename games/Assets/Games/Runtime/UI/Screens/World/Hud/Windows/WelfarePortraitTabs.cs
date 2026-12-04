using System;
using System.Collections.Generic;
using Games.Core.GiftCode;
using Games.Core.Text;
using Games.Core.Welfare;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;
using WelfarePortrait = Games.UI.Specs.HudWelfareSpec.Portrait;
using CheckinP = Games.UI.Specs.HudCheckinSpec.Portrait;
using PageC = Games.UI.Specs.HudWelfarePageSpec.Common;
using PageOnline = Games.UI.Specs.HudWelfarePageSpec.Online;
using PageThanks = Games.UI.Specs.HudWelfarePageSpec.Thanks;
using PageGroup = Games.UI.Specs.HudWelfarePageSpec.GroupBuy;
using PageGift = Games.UI.Specs.HudWelfarePageSpec.Giftcode;
using PageFirst = Games.UI.Specs.HudWelfarePageSpec.FirstCharge;

namespace Games.UI.Screens
{
    // docs/remake/portrait-mode.md#phúc-lợi: các tab ngoài Điểm danh khi dọc (HudWelfarePageSpec, giả lập com.g.g.sqv/sqae/sqs/sqn/sqb).
    sealed partial class HudWindows
    {
        /// <summary>Rộng trang Phúc lợi khi dọc (ScrollPane rộng W − 44 của sqf.d(FF)).</summary>
        float _welfarePageW = CheckinP.W;

        void WelfareTabPortrait(int tab, RectTransform page, HudState s, int level)
        {
            switch (tab)
            {
                case 0: WelfareOnlinePortrait(page, s, level); break;
                case 1: WelfareThanksPortrait(page, s); break;
                case 2: WelfareGroupBuyPortrait(page, s); break;
                case 4: WelfareGiftcodePortrait(page, s); break;
                case 5: FirstCharge(); break;
            }
        }

        RectTransform WelfarePortraitScroll(RectTransform page, float height)
        {
            Rect view = new Rect(0, _welfareScroll.y, _welfarePageW, _welfareScroll.height);
            RectTransform c = Scroll(page, "Scroll", view, out _);
            ContentHeight(c, Mathf.Max(view.height, height));
            return c;
        }

        /// <summary>Chữ đặt theo tâm (neo 1) hay mép trái (neo 8) như sqd.a(Batch, Font, S, C, x, y, neo).</summary>
        static Text PortraitSay(Transform parent, string name, string text, float size, Color color, bool bold, TextAnchor align, float x, float mid,
            float outline = 0)
        {
            const float tw = WelfareSpec.Calendar.TextW, th = WelfareSpec.Calendar.TextH;
            float left = align == TextAnchor.MiddleLeft ? x : align == TextAnchor.MiddleRight ? x - tw : x - tw / 2;
            return UiKit.Txt(parent, name, text, new TextStyle(size, color, bold, align).Outlined(outline), left, mid - th / 2, tw, th);
        }

        /// <summary>Chữ + thỏi vàng (sqd.a(Batch, Font, S, C, FFF, Z) 0x2ee9a48): giữa thì canh cả cụm, không thì chữ trái ở x.
        /// Trả rộng cả cụm.</summary>
        static float PortraitGoldText(Transform parent, string name, string text, float size, Color color, float x, float mid, bool center)
        {
            Text t = PortraitSay(parent, name, text, size, color, true, TextAnchor.MiddleLeft, x, mid);
            float total = TextWidth(t) + PageC.GoldGap + PageC.GoldW;
            float left = center ? x - total / 2 : x;
            UiKit.Put(t.rectTransform, Edge.TL, left, mid - WelfareSpec.Calendar.TextH / 2, WelfareSpec.Calendar.TextW, WelfareSpec.Calendar.TextH);
            UiKit.Img(parent, name + " Gold", HudCommonSpec.Gold, left + TextWidth(t) + PageC.GoldGap, mid - PageC.GoldH / 2, PageC.GoldW, PageC.GoldH);
            return total;
        }

        static Image PortraitPlate(Transform parent, string name, string label, bool plum, float x, float y, float w)
        {
            Image plate = UiKit.Nine(parent, name, plum ? WelfareSpec.Header.Plum : WelfareSpec.Header.Gold, CheckinP.LabelSlice, x, y, w, PageC.PlateH);
            UiKit.Txt(plate.transform, "Text", label, TextStyle.Heading(WelfareSpec.Header.TextSize, plum ? GiftCream : GiftInk, TextAnchor.MiddleCenter), 0, 0, w,
                PageC.PlateH);
            return plate;
        }

        /// <summary>Hàng đầu một phần khi dọc (sqab.a(Batch, Z, S, S, Z, I, Z, F) 0x2fdb700): nhãn (8, đỉnh + 4), chữ tiến độ trái ở
        /// (12, đỉnh + 56), chữ thêm sau nó 18, nút "Nhận quà" (rộng − 148, đỉnh + 2).</summary>
        void PortraitHeader(Transform c, string name, string label, bool plum, string progress, bool gold, string extra, string btnKey,
            bool claimable, float top, Func<string> press)
        {
            PortraitPlate(c, name + " Label", label, plum, PageC.PlateX, top + PageC.PlateDy, PageC.PlateW);
            float mid = top + PageC.ProgressDy, width;
            if (gold) width = PortraitGoldText(c, name + " Progress", progress, WelfareSpec.Header.TextSize, GiftAccent, PageC.ProgressX, mid, false);
            else width = TextWidth(PortraitSay(c, name + " Progress", progress, WelfareSpec.Header.TextSize, GiftAccent, true, TextAnchor.MiddleLeft,
                PageC.ProgressX, mid));
            if (!string.IsNullOrEmpty(extra))
                PortraitSay(c, name + " Extra", extra, WelfareSpec.Header.TextSize, GiftRed, true, TextAnchor.MiddleLeft,
                    PageC.ProgressX + width + PageC.ExtraGap, mid);
            Transform host = c;
            GiftBtn(c, L.T("welfare.button.claim"), btnKey, !claimable, _welfarePageW - PageC.ButtonRight, top + PageC.ButtonDy, PageC.ButtonW, PageC.ButtonH, () =>
            {
                string text = press != null ? press() : claimable ? Offline : WelfareBox.NothingReady;
                if (!string.IsNullOrEmpty(text)) UiKit.Toast(host, text);
            });
        }

        static int PortraitFocus(List<HudState.Milestone> list)
        {
            int i = list.FindIndex(m => m.State != 2);
            return i < 0 ? list.Count - 1 : i;
        }

        /// <summary>Hàng thẻ sqad: vùng cắt (4, y − 4, rộng − 8, cao thẻ + 8), cuộn ngang, cuộn sẵn tới thẻ đầu chưa nhận.</summary>
        RectTransform PortraitRow(Transform c, string name, float rowY, float cardW, float cardH, int n, int focus)
        {
            float rowW = _welfarePageW - PageC.RowTrim, content = PageC.RowContent(n, cardW);
            RectTransform view = UiKit.Node(c, name, PageC.RowX, rowY - PageC.RowPad, rowW, cardH + 2 * PageC.RowPad);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform inner = UiKit.Node("Content", view);
            inner.anchorMin = inner.anchorMax = new Vector2(0, 1);
            inner.pivot = new Vector2(0, 1);
            inner.sizeDelta = new Vector2(Mathf.Max(rowW, content) * HudStageSpec.Scale, (cardH + 2 * PageC.RowPad) * HudStageSpec.Scale);
            inner.anchoredPosition = new Vector2(-PageC.Scroll(focus, n, cardW, rowW) * HudStageSpec.Scale, 0);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = inner;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = content > rowW;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return inner;
        }

        /// <summary>Thẻ mốc (sqd.a(Batch, I, S, Z, Array, FFFF) 0x2ee5ef0): ảnh theo trạng thái, nhãn giữa ở cao · 27/202, ô quà 48 bước 52.</summary>
        Image PortraitCard(Transform row, string name, HudState.Milestone m, string label, bool locked, int i, int n, float cardW, float cardH,
            bool goldLabel = false, float labelSize = WelfareSpec.Card.LabelSize)
        {
            float rowW = _welfarePageW - PageC.RowTrim;
            string key = locked ? WelfareSpec.Card.Lock : m.State == 2 ? WelfareSpec.Card.Done : m.State == 1 ? WelfareSpec.Card.On : WelfareSpec.Card.Off;
            Image card = UiKit.Img(row, name, key, PageC.CardX(i, n, cardW, rowW), PageC.RowPad, cardW, cardH);
            Color ink = !locked && m.State == 1 ? GiftDark : GiftCardInk;
            float labelMid = cardH * PageC.LabelRatio;
            if (goldLabel) PortraitGoldText(card.transform, "Label", label, labelSize, ink, cardW / 2, labelMid, true);
            else PortraitSay(card.transform, "Label", label, labelSize, ink, true, TextAnchor.MiddleCenter, cardW / 2, labelMid);
            bool dim = locked || m.State == 2;
            Rect local = new Rect(0, 0, cardW, cardH);
            for (int k = 0; k < m.Rewards.Count; k++)
            {
                Vector2 c = PageC.CellCenter(k, m.Rewards.Count, local);
                GiftCell(card.transform, "Reward " + k, m.Rewards[k], dim, c.x - PageC.CellSize / 2, c.y - PageC.CellSize / 2, PageC.CellSize);
            }
            return card;
        }

        static void PortraitBar(Transform c, string name, float x, float y, float w, float frac, string text)
        {
            UiKit.Nine(c, name, CheckinP.BarTrack, CheckinP.BarSlice, x, y, w, PageC.BarH);
            float fill = (w - 2 * PageC.BarInset) * Mathf.Clamp01(frac);
            if (fill > 0) UiKit.Nine(c, name + " Fill", CheckinP.BarFill, CheckinP.FillSlice, x + PageC.BarInset, y + PageC.BarInset, fill, PageC.BarFillH);
            PortraitSay(c, name + " Text", text, HudCheckinSpec.CanSize, Color.white, true, TextAnchor.MiddleCenter, x + w / 2, y + PageC.BarTextDy,
                HudFontSpec.Outline);
        }

        // com.g.g.sqv khi dọc: hai phần chồng nhau, chữ tiến độ dưới nhãn, thanh phút dưới hàng thẻ online.
        void WelfareOnlinePortrait(RectTransform page, HudState s, int level)
        {
            int maxNeed = 0;
            foreach (HudState.Milestone m in s.OnlineMilestones) maxNeed = Mathf.Max(maxNeed, m.Need);
            RectTransform c = WelfarePortraitScroll(page, PageOnline.Height);
            float pw = _welfarePageW;

            PortraitHeader(c, "LevelUp", L.T("welfare.online.level_title"), false, L.F("welfare.online.level_now", ("level", level)), false, null,
                WelfareSpec.Button.Red,
                s.LevelUpMilestones.Exists(m => m.State == 1), 0, WelfareClaim(LevelPart, s.LevelUpMilestones));
            UiKit.Nine(c, "LevelUpCards Bg", WelfareSpec.Trough, WelfareSpec.TroughSlice, 0, PageC.HeaderH, pw, PageOnline.LevelTrough);
            int n = s.LevelUpMilestones.Count;
            RectTransform row = PortraitRow(c, "LevelUpCards", PageOnline.LevelRowY, PageOnline.LevelCardW, PageOnline.LevelCardH, n,
                PortraitFocus(s.LevelUpMilestones));
            for (int i = 0; i < n; i++)
                PortraitCard(row, "Card " + i, s.LevelUpMilestones[i], "Lv." + s.LevelUpMilestones[i].Need, false, i, n, PageOnline.LevelCardW,
                    PageOnline.LevelCardH);

            float top = PageOnline.OnlineTop, trough = top + PageC.HeaderH;
            PortraitHeader(c, "Online", L.T("welfare.online.title"), true, L.F("welfare.online.today", ("minutes", s.OnlineMinutes)), false, null,
                WelfareSpec.Button.Plum,
                s.OnlineMilestones.Exists(m => m.State == 1), top, WelfareClaim(OnlinePart, s.OnlineMilestones));
            UiKit.Nine(c, "OnlineCards Bg", WelfareSpec.Trough, WelfareSpec.TroughSlice, 0, trough, pw, PageOnline.OnlineTrough);
            n = s.OnlineMilestones.Count;
            row = PortraitRow(c, "OnlineCards", trough + PageOnline.OnlineRowDy, PageOnline.OnlineCardW, PageOnline.OnlineCardH, n,
                PortraitFocus(s.OnlineMilestones));
            for (int i = 0; i < n; i++)
                PortraitCard(row, "Card " + i, s.OnlineMilestones[i], s.OnlineMilestones[i].Need + "'", false, i, n, PageOnline.OnlineCardW,
                    PageOnline.OnlineCardH);
            if (maxNeed > 0)
            {
                float bw = Mathf.Min(PageOnline.BarMax, pw - PageOnline.BarTrim);
                PortraitBar(c, "OnlineBar", (pw - bw) / 2, trough + PageOnline.BarDy, bw, (float)Mathf.Min(s.OnlineMinutes, maxNeed) / maxNeed,
                    L.F("welfare.online.bar", ("done", Mathf.Min(s.OnlineMinutes, maxNeed)), ("max", maxNeed)));
            }
        }

        // com.g.g.sqae khi dọc: "Quà nạp" rồi "Quà tiêu", nhãn thẻ là số + thỏi vàng, hai dòng thưởng dưới quà.
        void WelfareThanksPortrait(RectTransform page, HudState s)
        {
            RectTransform c = WelfarePortraitScroll(page, PageThanks.Height);
            bool reached = s.RechargeMilestones.Exists(m => m.State > 0);
            ThanksSection(c, 0, "Recharge", L.T("welfare.thanks.recharge_title"), L.F("welfare.thanks.recharged", ("amount", Dots(s.RechargeTotal))),
                reached ? null : L.T("welfare.thanks.not_reached"), s.RechargeMilestones);
            ThanksSection(c, 1, "Spend", L.T("welfare.thanks.spend_title"), L.F("welfare.thanks.spent", ("amount", Dots(s.SpendTotal))), null,
                s.SpendMilestones);
        }

        void ThanksSection(RectTransform c, int k, string name, string label, string progress, string extra, List<HudState.Milestone> list)
        {
            float top = PageThanks.SectionTop(k), trough = top + PageC.HeaderH;
            PortraitHeader(c, name, label, false, progress, true, extra, WelfareSpec.Button.Red, list.Exists(m => m.State == 1), top, null);
            UiKit.Nine(c, name + "Cards Bg", WelfareSpec.Trough, WelfareSpec.TroughSlice, 0, trough, _welfarePageW, PageThanks.Trough);
            int n = list.Count;
            RectTransform row = PortraitRow(c, name + "Cards", trough + PageThanks.RowDy, PageThanks.CardW, PageThanks.CardH, n, PortraitFocus(list));
            for (int i = 0; i < n; i++)
            {
                Image card = PortraitCard(row, "Card " + i, list[i], Dots(list[i].Need), false, i, n, PageThanks.CardW, PageThanks.CardH, true,
                    PageThanks.LabelSize);
                if (string.IsNullOrEmpty(list[i].Note)) continue;
                // Hộp xám lấy từ bản ngang (Card.NoteRatio, NoteH) đặt giữa hai dòng; chữ ở hai dòng của sqae.a(Batch, sqy, F).
                float bw = PageThanks.CardW * WelfareSpec.Card.NoteRatio, mid = (PageThanks.NoteLine1 + PageThanks.NoteLine2) / 2;
                Image box = UiKit.Image("Note", card.transform, WelfareSpec.Colors.NoteBox);
                box.raycastTarget = false;
                UiKit.Put(box.rectTransform, (PageThanks.CardW - bw) / 2, mid - WelfareSpec.Card.NoteH / 2, bw, WelfareSpec.Card.NoteH);
                string[] lines = list[i].Note.Split('\n');
                float[] ys = { PageThanks.NoteLine1, PageThanks.NoteLine2 };
                for (int l = 0; l < lines.Length && l < ys.Length; l++)
                    PortraitSay(card.transform, "Note " + l, lines[l], WelfareSpec.Card.NoteSize, Color.white, true, TextAnchor.MiddleCenter,
                        PageThanks.CardW / 2, ys[l]);
            }
        }

        // com.g.g.sqs khi dọc: hai dòng chữ trái, huy hiệu + thanh, mỗi gói một máng: thẻ gói giữa ở trên, hàng thẻ mốc ở dưới.
        void WelfareGroupBuyPortrait(RectTransform page, HudState s)
        {
            int packs = s.GroupPacks.Count;
            float pw = _welfarePageW;
            RectTransform c = WelfarePortraitScroll(page, PageGroup.Height(packs));
            string until = string.IsNullOrEmpty(s.GroupBuyUntil) ? L.T("welfare.group_buy.closed") : L.F("welfare.group_buy.until", ("date", s.GroupBuyUntil));
            PortraitSay(c, "Until", until, WelfareSpec.GroupBuy.UntilSize, GiftInk, true, TextAnchor.MiddleLeft, PageGroup.TextX, PageGroup.UntilMid);
            PortraitSay(c, "Hint", L.T("welfare.group_buy.hint"), WelfareSpec.GroupBuy.HintSize, GiftAccent, true, TextAnchor.MiddleLeft,
                PageGroup.TextX, PageGroup.HintMid);
            int max = 1;
            foreach (HudState.GroupPack p in s.GroupPacks)
                foreach (HudState.Milestone m in p.Milestones) max = Mathf.Max(max, m.Need);
            PortraitBar(c, "Bar", PageGroup.BarX, PageGroup.MedalTop + PageGroup.BarDy, pw - PageGroup.BarTrim, s.GroupBuyers / (float)max,
                s.GroupBuyers + "/" + max);
            UiKit.Img(c, "Medal", WelfareSpec.GroupBuy.Medal, PageGroup.MedalX, PageGroup.MedalTop, PageGroup.MedalSize, PageGroup.MedalSize);
            Transform host = page;
            bool open = !string.IsNullOrEmpty(s.GroupBuyUntil);
            for (int pi = 0; pi < packs; pi++)
            {
                HudState.GroupPack pack = s.GroupPacks[pi];
                float top = PageGroup.PackTop(pi), trough = top + PageGroup.PlateToTrough;
                PortraitPlate(c, $"Pack {pi} Label", pack.Name + ":", false, PageC.PlateX, top + PageC.PlateDy, PageC.PlateW);
                UiKit.Nine(c, $"Pack {pi} Bg", WelfareSpec.Trough, WelfareSpec.TroughSlice, 0, trough, pw, PageGroup.Trough);
                Image card = UiKit.Img(c, $"Pack {pi}", pi % 2 == 0 ? WelfareSpec.GroupBuy.PackGold : WelfareSpec.GroupBuy.PackPlum,
                    (pw - PageGroup.PackW) / 2, trough + PageGroup.PackDy, PageGroup.PackW, PageGroup.PackH);
                PortraitSay(card.transform, "Name", pack.Name, WelfareSpec.GroupBuy.PackNameSize, GiftCream, true, TextAnchor.MiddleCenter,
                    PageGroup.PackW / 2, PageGroup.NameDy, HudFontSpec.Outline);
                int nr = Mathf.Min(pack.Rewards.Count, WelfareSpec.GroupBuy.MaxPackRewards);
                for (int r = 0; r < nr; r++)
                {
                    float cx = PageGroup.PackW / 2 + (r - (nr - 1) / 2f) * PageC.CellStep;
                    GiftCell(card.transform, "Reward " + r, pack.Rewards[r], false, cx - PageC.CellSize / 2, PageGroup.CellMidDy - PageC.CellSize / 2,
                        PageC.CellSize);
                }
                GiftBtn(card.transform, pack.Unlocked ? L.T("welfare.group_buy.buy_more") : L.T("welfare.group_buy.unlock"), WelfareSpec.Button.Yellow, !open, PageGroup.ButtonDx, PageGroup.ButtonDy,
                    PageGroup.ButtonW, PageGroup.ButtonH, () => UiKit.Toast(host, Offline));
                int n = pack.Milestones.Count;
                RectTransform row = PortraitRow(c, $"Pack {pi} Cards", trough + PageGroup.RowDy, PageGroup.CardW, PageGroup.CardH, n,
                    PortraitFocus(pack.Milestones));
                for (int i = 0; i < n; i++)
                    PortraitCard(row, "Card " + i, pack.Milestones[i], pack.Milestones[i].Need.ToString(), !pack.Unlocked, i, n, PageGroup.CardW,
                        PageGroup.CardH);
            }
        }

        // com.g.g.sqn khi dọc: máng nhập mã ở trên, danh sách mã ở dưới (3 dòng một trang).
        void WelfareGiftcodePortrait(RectTransform page, HudState s)
        {
            float pw = _welfarePageW, mid = pw / 2;
            RectTransform c = WelfarePortraitScroll(page, PageGift.Height);
            UiKit.Nine(c, "Left", WelfareSpec.Trough, WelfareSpec.TroughSlice, 0, 0, pw, PageGift.TopH);
            UiKit.Nine(c, "Right", WelfareSpec.Trough, WelfareSpec.TroughSlice, 0, PageGift.ListTop, pw, PageGift.ListH);
            UiKit.Img(c, "Ticket", WelfareSpec.Giftcode.Ticket, mid - PageGift.TicketSize / 2, PageGift.TicketTop, PageGift.TicketSize, PageGift.TicketSize);
            PortraitSay(c, "Prompt", L.T("welfare.giftcode.prompt"), WelfareSpec.Giftcode.PromptSize, GiftInk, true, TextAnchor.MiddleCenter, mid,
                PageGift.PromptMid);
            Image box = UiKit.Nine(c, "InputBg", WelfareSpec.Giftcode.Input, WelfareSpec.TroughSlice, mid - PageGift.InputW / 2, PageGift.InputTop,
                PageGift.InputW, PageGift.InputH);
            var style = new InputStyle
            {
                Sprite = null,
                Background = new Color(0, 0, 0, 0),
                Font = HudArt.Current != null ? HudArt.Current.body : null,
                FontSize = Mathf.RoundToInt(WelfareSpec.Giftcode.InputSize * HudStageSpec.Scale),
                Text = GiftInk,
                Placeholder = GiftMuted,
                Caret = GiftInk,
                Padding = new Vector2(WelfareSpec.Giftcode.InputPadX * HudStageSpec.Scale, WelfareSpec.Giftcode.InputPadY * HudStageSpec.Scale),
                Transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input("Code", box.transform, L.T("welfare.giftcode.input_hint"), InputKind.Text, WelfareSpec.Giftcode.InputMax, style);
            input.textComponent.alignment = TextAnchor.MiddleCenter;
            if (input.placeholder is Text ph) ph.alignment = TextAnchor.MiddleCenter;
            UiKit.Put((RectTransform)input.transform, 0, 0, PageGift.InputW, PageGift.InputH);
            PortraitSay(c, "Warn1", L.T("welfare.giftcode.warn_line1"), WelfareSpec.Giftcode.NoteSize, GiftAccent, true, TextAnchor.MiddleCenter,
                mid, PageGift.Warn1Mid);
            PortraitSay(c, "Warn2", L.T("welfare.giftcode.warn_line2"), WelfareSpec.Giftcode.NoteSize, GiftAccent, true, TextAnchor.MiddleCenter,
                mid, PageGift.Warn2Mid);
            Text mail = PortraitSay(c, "Mail", L.T("welfare.giftcode.mail_note"), WelfareSpec.Giftcode.NoteSize, GiftMuted, true,
                TextAnchor.MiddleCenter, mid, PageGift.MailMid);
            Text message = UiKit.Txt(c, "Message", "", TextStyle.Heading(WelfareSpec.Giftcode.NoteSize, GiftMuted, TextAnchor.UpperCenter).Wrapped(), PageGift.MessageInset,
                PageGift.MailMid - WelfareSpec.Giftcode.Mail.height / 2, pw - 2 * PageGift.MessageInset, WelfareSpec.Giftcode.Message.height);
            GiftCodeBox gift = s.Gift;
            Button confirm = GiftBtn(c, L.T("common.button.confirm"), true, mid - PageGift.ButtonW / 2, PageGift.ButtonTop, PageGift.ButtonW, PageGift.ButtonH,
                () => gift.Submit(input.text, code => _hud.GiftHandler != null ? _hud.GiftHandler(code) : GiftCodeSpec.NotConnected));
            GiftCodeView view = input.gameObject.AddComponent<GiftCodeView>();
            (view.box, view.input, view.mail, view.message, view.confirm) = (gift, input, mail, message, confirm);
            view.Sync();

            PortraitPlate(c, "ListHeader", L.T("welfare.giftcode.list"), false, mid - PageGift.PlateW / 2, PageGift.ListTop + PageGift.PlateDy, PageGift.PlateW);
            if (s.GiftCodes.Count == 0)
                PortraitSay(c, "Empty", L.T("welfare.giftcode.empty"), WelfareSpec.Giftcode.EmptySize, GiftMuted, false, TextAnchor.MiddleCenter, mid,
                    PageGift.EmptyMid);
            float rw = pw - 2 * PageGift.RowX;
            for (int i = 0; i < s.GiftCodes.Count && i < PageGift.RowsPerPage; i++)
            {
                HudState.GiftCode code = s.GiftCodes[i];
                float y = PageGift.ListTop + PageGift.RowDy + PageGift.RowStep * i;
                Image row = UiKit.Nine(c, "Code " + i, code.Used ? WelfareSpec.Giftcode.RowDim : WelfareSpec.Giftcode.Row, WelfareSpec.TroughSlice,
                    PageGift.RowX, y, rw, PageGift.RowH);
                Color ink = code.Used ? GiftGray : GiftInk;
                PortraitSay(row.transform, "Code", code.Code, WelfareSpec.Giftcode.CodeSize, ink, true, TextAnchor.MiddleLeft, PageGift.TextDx,
                    PageGift.CodeDy);
                PortraitSay(row.transform, "Note", code.Note, WelfareSpec.Giftcode.NoteSize, ink, true, TextAnchor.MiddleLeft, PageGift.TextDx,
                    PageGift.NoteDy);
                if (code.Used)
                    PortraitSay(row.transform, "Used", L.T("welfare.giftcode.used"), WelfareSpec.Giftcode.NoteSize, GiftGray, true, TextAnchor.MiddleRight,
                        rw - PageGift.TextDx, PageGift.UsedDy);
            }
        }

        // com.g.g.sqb khi dọc: khung sqf toàn màn không tab, các mốc chồng nhau trong ScrollPane (22, 86, W − 44, H − 112).
        void FirstChargePortrait()
        {
            HudState s = _hud.State;
            RectTransform root = Begin("FirstCharge", false);
            (int sw, int sh) = StageSize.Current();
            RectTransform w = UiKit.Node(root, "Window", 0, 0, sw, sh);
            Image frame = UiKit.Nine(w, "Frame", HudWelfareSpec.Frame, WelfarePortrait.FrameSlice, WelfarePortrait.Frame(sw, sh));
            frame.raycastTarget = true;
            Rect plateRect = WelfarePortrait.Plate(sw);
            Image plate = UiKit.Img(w, "TitlePlate", WelfareSpec.FirstCharge.Plate, plateRect);
            UiKit.Txt(plate.transform, "Title", L.T("welfare.title.first_charge"), TextStyle.Heading(WelfareSpec.FirstCharge.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                new Rect(0, WelfarePortrait.TitleMid - WelfarePortrait.PlateTop - WelfarePortrait.TitleH / 2, plateRect.width, WelfarePortrait.TitleH));
            Image close = UiKit.Img(w, "Close", HudWelfareSpec.Close, WelfarePortrait.Close(sw));
            UiKit.Click(close, Close);

            float pw = sw - WelfarePortrait.ScrollTrim, mid = pw / 2;
            Rect view = new Rect(WelfarePortrait.ScrollX, PageFirst.ViewTop, pw, sh - PageFirst.ViewTop - PageFirst.ViewBottom);
            int n = Mathf.Min(s.FirstChargeMilestones.Count, WelfareSpec.FirstCharge.MaxCards);
            RectTransform c = Scroll(w, "Scroll", view, out _);
            ContentHeight(c, Mathf.Max(view.height, PageFirst.Height(n)));
            Transform host = root;
            for (int i = 0; i < n; i++)
            {
                HudState.Milestone m = s.FirstChargeMilestones[i];
                float y = PageFirst.ColumnTop + PageFirst.ColumnStep * i;
                UiKit.Nine(c, "Card " + i, WelfareSpec.FirstCharge.Column, WelfareSpec.FirstCharge.ColumnSlice, PageFirst.ColumnX, y, pw - 2 * PageFirst.ColumnX,
                    PageFirst.ColumnH);
                Image tab = UiKit.Img(c, "Price " + i, WelfareSpec.FirstCharge.PriceTab, mid - PageFirst.PriceW / 2, y - PageFirst.PriceH / 2, PageFirst.PriceW,
                    PageFirst.PriceH);
                UiKit.Txt(tab.transform, "Text", ShortQty(m.Need), TextStyle.Heading(WelfareSpec.FirstCharge.PriceSize, GiftDark, TextAnchor.MiddleCenter), 0, 0,
                    PageFirst.PriceW, PageFirst.PriceH);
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
