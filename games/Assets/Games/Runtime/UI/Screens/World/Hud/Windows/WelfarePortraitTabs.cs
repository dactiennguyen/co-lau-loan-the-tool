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
using PageGift = Games.UI.Specs.HudWelfarePageSpec.Giftcode;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    // docs/remake/portrait-mode.md#phúc-lợi: các tab ngoài Điểm danh khi dọc (HudWelfarePageSpec, giả lập com.g.g.sqv/sqn/sqb).
    sealed partial class WelfareWindow
    {
        /// <summary>Rộng trang Phúc lợi khi dọc (ScrollPane rộng W − 44 của sqf.d(FF)).</summary>
        float _welfarePageW = CheckinP.W;

        void ShowPagePortrait(WelfareTab tab, RectTransform page, HudState s, int level)
        {
            switch (tab)
            {
                case WelfareTab.Online: WelfareOnlinePortrait(page, s, level); break;
                case WelfareTab.Giftcode: WelfareGiftcodePortrait(page, s); break;
                case WelfareTab.Spend: WelfareSpendPortrait(page, s); break;
                case WelfareTab.FirstCharge: Host.FirstCharge(); break;
            }
        }

        RectTransform WelfarePortraitScroll(RectTransform page, float height)
        {
            Rect view = new Rect(0, _welfareScroll.y, _welfarePageW, _welfareScroll.height);
            RectTransform c = Scroll(page, "Scroll", view, out _pageScroll);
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

        static Image PortraitPlate(Transform parent, string name, string label, bool plum, float x, float y, float w)
        {
            return GiftHeader(parent, name, label, !plum, WelfareSpec.Header.TextSize, x, y, w, PageC.PlateH);
        }

        /// <summary>Hàng đầu một phần khi dọc (sqab.a(Batch, Z, S, S, Z, I, Z, F) 0x2fdb700): nhãn (8, đỉnh + 4), chữ tiến độ trái ở
        /// (12, đỉnh + 56), nút "Nhận quà" (rộng − 148, đỉnh + 2).</summary>
        /// <param name="claimable">có mốc nhận được (nút sáng); đọc lại khi nút dựng lại.</param>
        /// <returns>chữ tiến độ (cập nhật tại chỗ) và nút "Nhận quà" (dựng lại khi <paramref name="claimable"/> đổi).</returns>
        (Text progress, HudRun button) PortraitHeader(Transform c, string name, string label, bool plum, string progress, string btnKey,
            Func<bool> claimable, float top, Func<string> press, string button = null)
        {
            PortraitPlate(c, name + " Label", label, plum, PageC.PlateX, top + PageC.PlateDy, PageC.PlateW);
            Text progressText = PortraitSay(c, name + " Progress", progress, WelfareSpec.Header.TextSize, GiftAccent, true, TextAnchor.MiddleLeft,
                PageC.ProgressX, top + PageC.ProgressDy);
            Transform host = c;
            float pageW = _welfarePageW;
            var run = new HudRun(c, () => claimable(), () =>
            {
                bool ready = claimable();
                GiftBtn(c, button ?? L.T("welfare.button.claim"), btnKey, !ready, pageW - PageC.ButtonRight, top + PageC.ButtonDy, PageC.ButtonW, PageC.ButtonH, () =>
                {
                    string text = press != null ? press() : ready ? Offline : WelfareBox.NothingReady;
                    if (!string.IsNullOrEmpty(text)) UiKit.Toast(host, text);
                });
            });
            return (progressText, run);
        }

        static int PortraitFocus(List<WelfareState.Milestone> list)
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
        RectTransform PortraitCard(Transform row, string name, WelfareState.Milestone m, string label, int i, int n, float cardW, float cardH, CardFoot foot)
        {
            float rowW = _welfarePageW - PageC.RowTrim;
            RectTransform card = GiftCardFrame(row, name, CardState(m.State), label, WelfareSpec.Card.LabelSize, PageC.CardX(i, n, cardW, rowW), PageC.RowPad, cardW,
                cardH + (foot?.Height ?? 0),
                cardH * PageC.LabelRatio);
            bool dim = m.State == 2;
            Rect local = new Rect(0, 0, cardW, cardH);
            for (int k = 0; k < m.Rewards.Count; k++)
            {
                Vector2 c = PageC.CellCenter(k, m.Rewards.Count, local);
                GiftCellInfo(card.transform, k, m.Rewards[k], dim, c.x - PageC.CellSize / 2, c.y - PageC.CellSize / 2, PageC.CellSize);
            }
            foot?.Draw(card, m, cardW, cardH);
            return card;
        }

        static void PortraitBar(Transform c, string name, float x, float y, float w, float frac, string text)
        {
            GiftFrame(c, name, WelfareSpec.Frames.BarTrack, x, y, w, PageC.BarH);
            float fill = (w - 2 * PageC.BarInset) * Mathf.Clamp01(frac);
            if (fill > 0) GiftFrame(c, name + " Fill", WelfareSpec.Frames.BarFill, x + PageC.BarInset, y + PageC.BarInset, fill, PageC.BarFillH);
            PortraitSay(c, name + " Text", text, HudCheckinSpec.CanSize, GiftInk, true, TextAnchor.MiddleCenter, x + w / 2, y + PageC.BarTextDy);
        }

        // com.g.g.sqv khi dọc: hai phần chồng nhau, chữ tiến độ dưới nhãn, thanh phút dưới hàng thẻ online.
        void WelfareOnlinePortrait(RectTransform page, HudState s, int level)
        {
            RectTransform c = WelfarePortraitScroll(page, PageOnline.Height);
            float pw = _welfarePageW;

            (Text levelNow, HudRun levelClaim) = PortraitHeader(c, "LevelUp", L.T("welfare.online.level_title"), false, LevelNowLine(level),
                WelfareSpec.Button.Red,
                () => s.Welfare.LevelUpMilestones.Exists(m => m.State == 1), 0, WelfareClaim(LevelPart, s.Welfare.LevelUpMilestones));
            Panel(c, "LevelUpCards Bg", 0, PageC.HeaderH, pw, PageOnline.LevelTrough);
            Action levelCards = PortraitRowRun(c, "LevelUpCards", PageOnline.LevelRowY, s.Welfare.LevelUpMilestones, m => "Lv." + m.Need, PageOnline.LevelCardW,
                PageOnline.LevelCardH);

            float top = PageOnline.OnlineTop, trough = top + PageC.HeaderH;
            (Text today, HudRun onlineClaim) = PortraitHeader(c, "Online", L.T("welfare.online.title"), true, TodayLine(s),
                WelfareSpec.Button.Plum,
                () => s.Welfare.OnlineMilestones.Exists(m => m.State == 1), top, WelfareClaim(OnlinePart, s.Welfare.OnlineMilestones));
            Panel(c, "OnlineCards Bg", 0, trough, pw, PageOnline.OnlineTrough);
            Action onlineCards = PortraitRowRun(c, "OnlineCards", trough + PageOnline.OnlineRowDy, s.Welfare.OnlineMilestones, m => m.Need + "'", PageOnline.OnlineCardW,
                PageOnline.OnlineCardH);
            // Cuối trang (nhóm rỗng khi chưa có mốc online dựng lại ở cuối).
            int MaxNeed()
            {
                int max = 0;
                foreach (WelfareState.Milestone m in s.Welfare.OnlineMilestones) max = Mathf.Max(max, m.Need);
                return max;
            }
            var bar = new HudRun(c, () => OnlineBarLine(s), () =>
            {
                int maxNeed = MaxNeed();
                if (maxNeed <= 0) return;
                float bw = Mathf.Min(PageOnline.BarMax, pw - PageOnline.BarTrim);
                PortraitBar(c, "OnlineBar", (pw - bw) / 2, trough + PageOnline.BarDy, bw, (float)Mathf.Min(s.Welfare.OnlineMinutes, maxNeed) / maxNeed,
                    OnlineBarLine(s));
            });
            _bindPage = () =>
            {
                levelNow.text = LevelNowLine(Hud.Character != null ? Hud.Character.level : 0);
                levelClaim.Refresh();
                levelCards();
                today.text = TodayLine(s);
                onlineClaim.Refresh();
                onlineCards();
                bar.Refresh();
            };
        }

        /// <summary>
        /// Hàng thẻ mốc khi dọc (<see cref="PortraitRow"/> + <see cref="PortraitCard"/>). Cập nhật tại chỗ: cùng số thẻ thì chỉ thẻ đổi dựng
        /// lại (giữ chỗ cuộn ngang), khác số thẻ thì dựng lại cả hàng (chỗ thẻ theo số thẻ).
        /// </summary>
        Action PortraitRowRun(RectTransform c, string name, float rowY, List<WelfareState.Milestone> list, Func<WelfareState.Milestone, string> label, float cardW, float cardH,
            CardFoot foot = null)
        {
            List<HudRun> cards = null;
            var row = new HudRun(c, () => list.Count, () =>
            {
                int n = list.Count;
                RectTransform content = PortraitRow(c, name, rowY, cardW, cardH + (foot?.Height ?? 0), n, PortraitFocus(list));
                cards = new List<HudRun>(n);
                for (int i = 0; i < n; i++)
                {
                    int k = i;
                    cards.Add(new HudRun(content, () => MilestoneKey(list[k]), () =>
                        PortraitCard(content, "Card " + k, list[k], label(list[k]), k, n, cardW, cardH, foot)));
                }
            });
            return () =>
            {
                if (row.Refresh()) return;
                foreach (HudRun card in cards) card.Refresh();
            };
        }

        // com.g.g.sqn khi dọc: máng nhập mã ở trên, danh sách mã ở dưới (3 dòng một trang).
        void WelfareGiftcodePortrait(RectTransform page, HudState s)
        {
            float pw = _welfarePageW, mid = pw / 2;
            RectTransform c = WelfarePortraitScroll(page, PageGift.Height);
            Panel(c, "Left", 0, 0, pw, PageGift.TopH);
            Panel(c, "Right", 0, PageGift.ListTop, pw, PageGift.ListH);
            UiKit.Img(c, "Ticket", WelfareSpec.Giftcode.Ticket, mid - PageGift.TicketSize / 2, PageGift.TicketTop, PageGift.TicketSize, PageGift.TicketSize);
            PortraitSay(c, "Prompt", L.T("welfare.giftcode.prompt"), WelfareSpec.Giftcode.PromptSize, GiftInk, true, TextAnchor.MiddleCenter, mid,
                PageGift.PromptMid);
            Image box = GiftFrame(c, "InputBg", WelfareSpec.Frames.CodeInput, mid - PageGift.InputW / 2, PageGift.InputTop, PageGift.InputW, PageGift.InputH);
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
            GiftCodeBox gift = s.Welfare.Gift;
            Button confirm = GiftBtn(c, L.T("common.button.confirm"), true, mid - PageGift.ButtonW / 2, PageGift.ButtonTop, PageGift.ButtonW, PageGift.ButtonH,
                () => gift.Submit(input.text, code => Hud.GiftHandler != null ? Hud.GiftHandler(code) : GiftCodeSpec.NotConnected));
            GiftCodeView view = input.gameObject.AddComponent<GiftCodeView>();
            (view.box, view.input, view.mail, view.message, view.confirm) = (gift, input, mail, message, confirm);
            UiKit.EnterSubmits(input, confirm);
            view.Sync();

            PortraitPlate(c, "ListHeader", L.T("welfare.giftcode.list"), false, mid - PageGift.PlateW / 2, PageGift.ListTop + PageGift.PlateDy, PageGift.PlateW);
            if (s.Welfare.GiftCodes.Count == 0)
                PortraitSay(c, "Empty", L.T("welfare.giftcode.empty"), WelfareSpec.Giftcode.EmptySize, GiftMuted, false, TextAnchor.MiddleCenter, mid,
                    PageGift.EmptyMid);
            float rw = pw - 2 * PageGift.RowX;
            for (int i = 0; i < s.Welfare.GiftCodes.Count && i < PageGift.RowsPerPage; i++)
            {
                WelfareState.GiftCode code = s.Welfare.GiftCodes[i];
                float y = PageGift.ListTop + PageGift.RowDy + PageGift.RowStep * i;
                Image row = GiftFrame(c, "Code " + i, code.Used ? WelfareSpec.Frames.CodeRowUsed : WelfareSpec.Frames.CodeRow, PageGift.RowX, y, rw, PageGift.RowH);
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
    }
}
