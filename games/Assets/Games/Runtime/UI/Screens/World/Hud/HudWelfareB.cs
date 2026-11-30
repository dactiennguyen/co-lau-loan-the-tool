using Games.Core.Specs;
using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        static readonly Color GiftInk = UiColor.Of(Palette.Gift.Ink), GiftAccent = UiColor.Of(Palette.Gift.Accent),
            GiftMuted = UiColor.Of(Palette.Gift.Muted), GiftCream = UiColor.Of(Palette.Gift.Cream),
            GiftDark = UiColor.Of(Palette.Gift.Dark), GiftCardInk = UiColor.Of(Palette.Gift.CardInk),
            GiftYellow = UiColor.Of(Palette.Gift.Yellow), GiftRed = UiColor.Of(Palette.Gift.Red),
            GiftBrown = UiColor.Of(Palette.Gift.Brown), GiftGray = UiColor.Of(Palette.Gift.Gray), GiftRust = UiColor.Of(Palette.Gift.Rust);

        static string WelfareTitle(int tab, string[] names, Transform plateHost = null)
        {
            if (plateHost != null && plateHost.GetComponent<Image>() is Image plate)
                Hu.SetSprite(plate, tab == 0 ? WelfareSpec.TitleOrange : WelfareSpec.TitlePlum);
            return tab switch
            {
                0 => "Quà Online",
                1 => "Quà Tri Ân",
                2 => "Quà Mua Chung",
                3 => "Điểm Danh",
                5 => "Quà Nạp Đầu",
                _ => names[tab],
            };
        }

        static void WelfareTabLabel(Image tab, bool active)
        {
            Text t = tab.transform.Find("Label")?.GetComponent<Text>();
            if (t == null) return;
            t.color = active ? GiftRust : Color.white;
            foreach (Shadow sh in t.GetComponents<Shadow>()) UnityEngine.Object.DestroyImmediate(sh);
            if (!active)
            {
                var shadow = t.gameObject.AddComponent<Shadow>();
                shadow.effectColor = HudColorSpec.TextShadow;
                shadow.effectDistance = new Vector2(WelfareSpec.TabShadowOffset * HudStageSpec.Scale, -WelfareSpec.TabShadowOffset * HudStageSpec.Scale);
            }
        }

        void WelfareTab(int tab, RectTransform page, HudState s, int level)
        {
            switch (tab)
            {
                case 0: WelfareOnline(page, s, level); break;
                case 1: WelfareThanks(page, s); break;
                case 2: WelfareGroupBuy(page, s); break;
                case 4: WelfareGiftcode(page, s); break;
                case 5: FirstCharge(); break;
            }
        }

        static Button GiftBtn(Transform parent, string label, string key, bool dim, float x, float y, float w, float h, Action click)
        {
            Image bg = Hu.Nine(parent, label, key, WelfareSpec.Button.Slice, x, y, w, h);
            if (dim) bg.color = HudColorSpec.Gdx.Gray;
            Hu.Txt(bg.transform, "Label", label, WelfareSpec.Button.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL,
                HudFontSpec.Outline, Color.black);
            return Hu.Click(bg, click);
        }

        static Button GiftBtn(Transform parent, string label, bool enabled, float x, float y, float w, float h, Action click) =>
            GiftBtn(parent, label, WelfareSpec.Button.Yellow, !enabled, x, y, w, h, click);

        static Button GiftBtn(Transform parent, string label, bool enabled, Rect r, Action click) =>
            GiftBtn(parent, label, WelfareSpec.Button.Yellow, !enabled, r.x, r.y, r.width, r.height, click);

        static string ShortQty(int q) =>
            q >= WelfareSpec.Million
                ? (q / (float)WelfareSpec.Million).ToString(WelfareSpec.MillionFormat, System.Globalization.CultureInfo.InvariantCulture) + WelfareSpec.MillionSuffix
                : q >= WelfareSpec.KiloFrom ? (q / WelfareSpec.Kilo) + WelfareSpec.KiloSuffix : q.ToString();

        static void GiftCell(Transform parent, string name, HudState.Reward r, bool dim, float x, float y, float size = WelfareSpec.Cell.Size)
        {
            Image cell = Card(parent, name, HudGroupASpec.RowCard, x, y, size, size);
            Image icon = null;
            if (r.icon >= 0)
                icon = Hu.Img(cell.transform, "Icon", ItemArtSpec.KeyPrefix + r.icon, size * WelfareSpec.Cell.IconInset,
                    size * WelfareSpec.Cell.IconInset, size * WelfareSpec.Cell.IconScale, size * WelfareSpec.Cell.IconScale);
            else
                Hu.Para(cell.transform, "Name", r.name, HudGroupBSpec.ItemCell.NameSize, Muted, false, TextAnchor.MiddleCenter, HudGroupBSpec.ItemCell.NamePad,
                    HudGroupBSpec.ItemCell.NamePad, size - 2 * HudGroupBSpec.ItemCell.NamePad, size - 2 * HudGroupBSpec.ItemCell.NamePad);
            if (dim)
            {
                cell.color = UiColor.Of(HudColorSpec.GiftLockedCell);
                if (icon != null) icon.color = WelfareSpec.Colors.DimIcon;
            }
            Hu.Txt(cell.transform, "Qty", ShortQty(r.quantity), HudGroupBSpec.ItemCell.QuantitySize, dim ? UiColor.Of(HudColorSpec.GiftDimQuantity) : Color.white,
                true, TextAnchor.LowerRight, 0, 0, size - WelfareSpec.Cell.QuantityInsetX, size, Edge.TL, HudFontSpec.Outline, Color.black);
            if (r.locked) Hu.Img(cell.transform, "Lock", HudGroupBSpec.ItemCell.Lock, HudGroupBSpec.ItemCell.LockRect);
        }

        static Image GiftCard(Transform parent, string name, HudState.Milestone m, string label, bool locked, float x, float y, float w, float h,
            float cellTop, bool goldLabel = false)
        {
            string key = locked ? WelfareSpec.Card.Lock : m.state == 2 ? WelfareSpec.Card.Done : m.state == 1 ? WelfareSpec.Card.On : WelfareSpec.Card.Off;
            Image card = Hu.Img(parent, name, key, x, y, w, h);
            float ly = h * WelfareSpec.Card.LabelRatio;
            Color labelInk = !locked && m.state == 1 ? GiftDark : GiftCardInk;
            if (goldLabel)
            {
                Hu.Txt(card.transform, "Label", label, WelfareSpec.Card.LabelSize, labelInk, true, TextAnchor.MiddleRight, 0, ly - WelfareSpec.Card.LabelRise,
                    w / 2 + WelfareSpec.Card.GoldLabelPad, WelfareSpec.Card.LabelH);
                Hu.Img(card.transform, "Gold", HudGroupASpec.Gold, w / 2 + WelfareSpec.Card.GoldX, ly - WelfareSpec.Card.GoldRise, WelfareSpec.Card.GoldW,
                    WelfareSpec.Card.GoldH);
            }
            else
                Hu.Txt(card.transform, "Label", label, WelfareSpec.Card.LabelSize, labelInk, true, TextAnchor.MiddleCenter, 0, ly - WelfareSpec.Card.LabelRise,
                    w, WelfareSpec.Card.LabelH);
            bool dim = locked || m.state == 2;
            int n = m.rewards.Count;
            const int perRow = WelfareSpec.Card.CellsPerRow;
            const float step = WelfareSpec.Card.CellStep, gap = WelfareSpec.Card.CellGap;
            for (int i = 0; i < n; i++)
            {
                int row = i / perRow, inRow = Mathf.Min(perRow, n - row * perRow);
                float cx = (w - (inRow * step - gap)) / 2 + step * (i % perRow);
                GiftCell(card.transform, "Reward " + i, m.rewards[i], dim, cx, cellTop + step * row);
            }
            if (!string.IsNullOrEmpty(m.note))
            {
                float bw = w * WelfareSpec.Card.NoteRatio, by = cellTop + step * ((n + perRow - 1) / perRow) + WelfareSpec.Card.NoteGap;
                Image box = UiKit.Image("Note", card.transform, WelfareSpec.Colors.NoteBox);
                box.raycastTarget = false;
                Hu.Put(box.rectTransform, (w - bw) / 2, by, bw, WelfareSpec.Card.NoteH);
                Hu.Para(box.transform, "Text", m.note, WelfareSpec.Card.NoteSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, bw, WelfareSpec.Card.NoteH);
            }
            return card;
        }

        static RectTransform WelfareScroll(RectTransform page, float height)
        {
            RectTransform content = Scroll(page, "Scroll", WelfareSpec.Scroll, out _);
            ContentHeight(content, Mathf.Max(WelfareSpec.Scroll.height, height));
            return content;
        }

        static RectTransform CardRow(Transform parent, string name, float x, float y, float w, float h, float contentW)
        {
            const float inset = WelfareSpec.RowInset;
            Hu.Nine(parent, name + " Bg", WelfareSpec.Trough, WelfareSpec.TroughSlice, x, y, w, h);
            RectTransform view = Hu.Node(parent, name, x + inset, y, w - 2 * inset, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(Mathf.Max(w - 2 * inset, contentW) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = contentW > w - 2 * inset;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        static void FocusRow(RectTransform row, List<HudState.Milestone> list, float x0, float step, float cardW, float viewW = WelfareSpec.FocusViewW)
        {
            if (list.Count == 0) return;
            int idx = list.FindIndex(m => m.state != 2);
            if (idx < 0) idx = list.Count - 1;
            float contentW = row.sizeDelta.x / HudStageSpec.Scale;
            float offset = Mathf.Clamp(x0 + step * idx + cardW + WelfareSpec.FocusPad - viewW, 0, Mathf.Max(0, contentW - viewW));
            row.anchoredPosition = new Vector2(-offset * HudStageSpec.Scale, 0);
        }

        static void SectionHeader(Transform parent, string name, string label, bool plum, string progress, string extra, string btnKey,
            bool claimable, float y, bool goldIcon = false)
        {
            Image plate = Hu.Img(parent, name + " Label", plum ? WelfareSpec.Header.Plum : WelfareSpec.Header.Gold, WelfareSpec.Header.PlateX, y,
                WelfareSpec.Header.PlateW, WelfareSpec.Header.PlateH);
            Hu.Txt(plate.transform, "Text", label, WelfareSpec.Header.TextSize, plum ? GiftCream : GiftInk, true, TextAnchor.MiddleCenter, 0, 0,
                WelfareSpec.Header.PlateW, WelfareSpec.Header.PlateH);
            Text p = Hu.Txt(parent, name + " Progress", progress, WelfareSpec.Header.TextSize, GiftAccent, true, TextAnchor.MiddleLeft,
                WelfareSpec.Header.ProgressX, y, WelfareSpec.Header.ProgressW, WelfareSpec.Header.PlateH);
            float px = WelfareSpec.Header.ProgressX + p.preferredWidth / HudStageSpec.Scale;
            if (goldIcon)
            {
                Hu.Img(parent, name + " Gold", HudGroupASpec.Gold, px + WelfareSpec.Header.GoldGap, y + WelfareSpec.Header.GoldDy,
                    WelfareSpec.Header.GoldW, WelfareSpec.Header.GoldH);
                px += WelfareSpec.Header.GoldAdvance;
            }
            if (!string.IsNullOrEmpty(extra))
                Hu.Txt(parent, name + " Extra", extra, WelfareSpec.Header.TextSize, GiftRed, true, TextAnchor.MiddleLeft, px + WelfareSpec.Header.ExtraGap, y,
                    WelfareSpec.Header.ExtraW, WelfareSpec.Header.PlateH);
            Transform host = parent;
            GiftBtn(parent, "Nhận quà", btnKey, !claimable, WelfareSpec.Header.ButtonX, y - WelfareSpec.Header.ButtonRise, WelfareSpec.Header.ButtonW,
                WelfareSpec.Header.ButtonH, () => UiKit.Toast(host, claimable ? Offline : "Chưa có mốc nào nhận được."));
        }

        static void CheckinCells(RectTransform page, HudState s)
        {
            const int cols = WelfareSpec.Checkin.Columns;
            const float size = WelfareSpec.Checkin.CellSize, pad = WelfareSpec.Checkin.TodayPad;
            for (int i = 0; i < WelfareSpec.Checkin.Rewards; i++)
            {
                float x = WelfareSpec.Checkin.CellX + WelfareSpec.Checkin.CellStepX * (i % cols),
                    y = WelfareSpec.Checkin.CellY + WelfareSpec.Checkin.CellStepY * (i / cols);
                if (i < s.checkinRewards.Count) GiftCell(page, "Reward " + i, s.checkinRewards[i], false, x, y, size);
                else Card(page, "Reward " + i, HudGroupASpec.RowCard, x, y, size, size);
                if (i == s.checkinRewardIndex)
                    Hu.Nine(page, "Today " + i, WelfareSpec.Checkin.TodayFrame, WelfareSpec.Checkin.TodaySlice, x - pad, y - pad,
                        WelfareSpec.Checkin.TodaySize, WelfareSpec.Checkin.TodaySize);
            }
        }

        static RectTransform CheckinScroll(RectTransform page)
        {
            const float height = WelfareSpec.Checkin.Height;
            Rect view = WelfareSpec.Scroll;
            RectTransform content = Scroll(page, "Scroll", view, out _);
            ContentHeight(content, height - view.y);
            return Hu.Node(content, "Inner", 0, -view.y, view.width, height);
        }

        static void CheckinCalendar(RectTransform page, HudState s)
        {
            void At(string name, string text, float size, Color color, bool bold, TextAnchor align, float x, float y, float outline = 0)
            {
                float w = WelfareSpec.Calendar.TextW, left = align == TextAnchor.MiddleLeft ? x : align == TextAnchor.MiddleRight ? x - w : x - w / 2;
                Hu.Txt(page, name, text, size, color, bold, align, left, y - WelfareSpec.Calendar.TextH / 2, w, WelfareSpec.Calendar.TextH, Edge.TL,
                    outline, Color.black);
            }
            const float textSize = WelfareSpec.Calendar.TextSize, step = WelfareSpec.Calendar.Step;
            Vector2 title = WelfareSpec.Calendar.Title;
            At("MonthTitle", $"Tháng {s.checkinMonth} / {s.checkinYear}", WelfareSpec.Calendar.TitleSize, GiftInk, true, TextAnchor.MiddleCenter,
                title.x, title.y);
            string[] week = { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };
            for (int k = 0; k < 7; k++)
                At("Week " + k, week[k], textSize, GiftBrown, true, TextAnchor.MiddleCenter, WelfareSpec.Calendar.WeekX + step * k, WelfareSpec.Calendar.WeekY);
            int first = ((int)new DateTime(s.checkinYear, s.checkinMonth, 1).DayOfWeek + 6) % 7;
            int done = 0;
            for (int d = 1; d <= s.checkinDaysInMonth; d++)
            {
                int cell = first + d - 1, col = cell % 7, row = cell / 7;
                bool checkedDay = (s.checkinMask & (1 << (d - 1))) != 0;
                if (checkedDay) done++;
                bool bright = checkedDay || d == s.checkinDay;
                At("Day " + d, d.ToString(), textSize, bright ? GiftInk : GiftGray, true, TextAnchor.MiddleLeft, WelfareSpec.Calendar.DayX + step * col,
                    WelfareSpec.Calendar.DayY + step * row);
            }
            Vector2 summary = WelfareSpec.Calendar.Summary, monthBar = WelfareSpec.Calendar.MonthBar;
            At("Summary", $"Đã điểm danh {done} / {s.checkinDaysInMonth} ngày", textSize, GiftInk, true, TextAnchor.MiddleLeft, summary.x, summary.y);
            At("MonthBar", $"{done} / {WelfareSpec.Calendar.MonthGoal} ngày", textSize, Color.white, true, TextAnchor.MiddleCenter, monthBar.x, monthBar.y,
                HudFontSpec.Outline);
            float[] mx = WelfareSpec.Calendar.MarkX;
            for (int i = 0; i < mx.Length; i++)
                At("Mark " + i, (WelfareSpec.Calendar.MarkStep * (i + 1)) + " ngày", textSize, GiftBrown, true, TextAnchor.MiddleCenter, mx[i],
                    WelfareSpec.Calendar.MarkY);
        }

        static void WelfareOnline(RectTransform page, HudState s, int level)
        {
            RectTransform c = WelfareScroll(page, WelfareSpec.Online.ScrollH);
            SectionHeader(c, "LevelUp", "Quà thăng cấp:", false, "Cấp hiện tại: " + level, null, WelfareSpec.Button.Red,
                s.levelUpMilestones.Exists(m => m.state == 1), WelfareSpec.Online.LevelHeaderY);
            RectTransform row = CardRow(c, "LevelUpCards", WelfareSpec.Online.RowX, WelfareSpec.Online.LevelRowY, WelfareSpec.Online.RowW,
                WelfareSpec.Online.RowH, WelfareSpec.Online.RowPad + WelfareSpec.Online.LevelStep * s.levelUpMilestones.Count);
            for (int i = 0; i < s.levelUpMilestones.Count; i++)
            {
                HudState.Milestone m = s.levelUpMilestones[i];
                GiftCard(row, "Card " + i, m, "Lv." + m.need, false, WelfareSpec.Online.LevelX + WelfareSpec.Online.LevelStep * i, WelfareSpec.Online.LevelY,
                    WelfareSpec.Online.LevelW, WelfareSpec.Online.LevelH, WelfareSpec.Online.LevelCellTop);
            }
            FocusRow(row, s.levelUpMilestones, WelfareSpec.Online.LevelX, WelfareSpec.Online.LevelStep, WelfareSpec.Online.LevelW);
            SectionHeader(c, "Online", "Quà online:", true, "Hôm nay đã online " + s.onlineMinutes + " phút", null, WelfareSpec.Button.Plum,
                s.onlineMilestones.Exists(m => m.state == 1), WelfareSpec.Online.OnlineHeaderY);
            row = CardRow(c, "OnlineCards", WelfareSpec.Online.RowX, WelfareSpec.Online.OnlineRowY, WelfareSpec.Online.RowW, WelfareSpec.Online.RowH,
                WelfareSpec.Online.RowPad + WelfareSpec.Online.OnlineStep * s.onlineMilestones.Count);
            for (int i = 0; i < s.onlineMilestones.Count; i++)
            {
                HudState.Milestone m = s.onlineMilestones[i];
                GiftCard(row, "Card " + i, m, m.need + "'", false, WelfareSpec.Online.OnlineX + WelfareSpec.Online.OnlineStep * i, WelfareSpec.Online.OnlineY,
                    WelfareSpec.Online.OnlineW, WelfareSpec.Online.OnlineH, WelfareSpec.Online.OnlineCellTop);
            }
            FocusRow(row, s.onlineMilestones, WelfareSpec.Online.OnlineX, WelfareSpec.Online.OnlineStep, WelfareSpec.Online.OnlineW);
            int maxNeed = 0; foreach (HudState.Milestone m in s.onlineMilestones) maxNeed = Mathf.Max(maxNeed, m.need);
            if (maxNeed > 0)
                Hu.Txt(c, "OnlineBar", $"{Mathf.Min(s.onlineMinutes, maxNeed)} / {maxNeed} phút", WelfareSpec.Online.BarSize, Color.white, true,
                    TextAnchor.MiddleCenter, WelfareSpec.Online.BarX, WelfareSpec.Online.BarY - WelfareSpec.Scroll.y - WelfareSpec.Online.BarRise,
                    WelfareSpec.Online.BarW, WelfareSpec.Online.BarH, Edge.TL, HudFontSpec.Outline, Color.black);
        }

        static void WelfareThanks(RectTransform page, HudState s)
        {
            RectTransform c = WelfareScroll(page, WelfareSpec.Thanks.ScrollH);
            bool reached = s.rechargeMilestones.Exists(m => m.state > 0);
            SectionHeader(c, "Recharge", "Quà nạp:", false, "Đã nạp " + Dots(s.rechargeTotal), reached ? null : "Chưa đạt mốc", WelfareSpec.Button.Red,
                s.rechargeMilestones.Exists(m => m.state == 1), WelfareSpec.Thanks.RechargeHeaderY, true);
            RectTransform row = CardRow(c, "RechargeCards", WelfareSpec.Thanks.RowX, WelfareSpec.Thanks.RechargeRowY, WelfareSpec.Thanks.RowW,
                WelfareSpec.Thanks.RowH, WelfareSpec.Thanks.RowPad + WelfareSpec.Thanks.CardStep * s.rechargeMilestones.Count);
            for (int i = 0; i < s.rechargeMilestones.Count; i++)
                GiftCard(row, "Card " + i, s.rechargeMilestones[i], Dots(s.rechargeMilestones[i].need), false,
                    WelfareSpec.Thanks.CardX + WelfareSpec.Thanks.CardStep * i, WelfareSpec.Thanks.CardY, WelfareSpec.Thanks.CardW, WelfareSpec.Thanks.CardH,
                    WelfareSpec.Thanks.CellTop, true);
            SectionHeader(c, "Spend", "Quà tiêu:", false, "Đã tiêu " + Dots(s.spendTotal), null, WelfareSpec.Button.Red,
                s.spendMilestones.Exists(m => m.state == 1), WelfareSpec.Thanks.SpendHeaderY, true);
            row = CardRow(c, "SpendCards", WelfareSpec.Thanks.RowX, WelfareSpec.Thanks.SpendRowY, WelfareSpec.Thanks.RowW, WelfareSpec.Thanks.RowH,
                WelfareSpec.Thanks.RowPad + WelfareSpec.Thanks.CardStep * s.spendMilestones.Count);
            for (int i = 0; i < s.spendMilestones.Count; i++)
                GiftCard(row, "Card " + i, s.spendMilestones[i], Dots(s.spendMilestones[i].need), false,
                    WelfareSpec.Thanks.CardX + WelfareSpec.Thanks.CardStep * i, WelfareSpec.Thanks.CardY, WelfareSpec.Thanks.CardW, WelfareSpec.Thanks.CardH,
                    WelfareSpec.Thanks.CellTop, true);
        }

        static void WelfareGroupBuy(RectTransform page, HudState s)
        {
            int packs = s.groupPacks.Count;
            RectTransform c = WelfareScroll(page, WelfareSpec.GroupBuy.ScrollTop + WelfareSpec.GroupBuy.PackStep * Mathf.Max(1, packs));
            string until = string.IsNullOrEmpty(s.groupBuyUntil) ? "Chương trình chưa mở" : "Mở bán đến hết ngày " + s.groupBuyUntil;
            Hu.Txt(c, "Until", until, WelfareSpec.GroupBuy.UntilSize, GiftInk, true, TextAnchor.MiddleLeft, WelfareSpec.GroupBuy.Until);
            Hu.Txt(c, "Hint", "Càng nhiều người mua, quà càng nhiều.", WelfareSpec.GroupBuy.HintSize, GiftAccent, true, TextAnchor.MiddleRight,
                WelfareSpec.GroupBuy.Hint);
            int max = 1;
            foreach (HudState.GroupPack p in s.groupPacks)
                foreach (HudState.Milestone m in p.milestones) max = Mathf.Max(max, m.need);
            Image track = Hu.Nine(c, "BarTrack", WelfareSpec.GroupBuy.BarTrack, WelfareSpec.GroupBuy.TrackSlice, WelfareSpec.GroupBuy.Track);
            float frac = Mathf.Clamp01(s.groupBuyers / (float)max);
            if (frac > 0)
                Hu.Nine(track.transform, "Fill", WelfareSpec.GroupBuy.BarFill, WelfareSpec.GroupBuy.FillSlice, WelfareSpec.GroupBuy.FillX,
                    WelfareSpec.GroupBuy.FillY, Mathf.Max(WelfareSpec.GroupBuy.FillMinW, WelfareSpec.GroupBuy.FillW * frac), WelfareSpec.GroupBuy.FillH);
            Hu.Txt(track.transform, "Text", s.groupBuyers + "/" + max, WelfareSpec.GroupBuy.BarTextSize, Color.white, true, TextAnchor.MiddleCenter,
                WelfareSpec.GroupBuy.BarText, Edge.TL, HudFontSpec.Outline, Color.black);
            Hu.Img(c, "Medal", WelfareSpec.GroupBuy.Medal, WelfareSpec.GroupBuy.MedalRect);
            for (int pi = 0; pi < packs; pi++)
            {
                HudState.GroupPack pack = s.groupPacks[pi];
                float top = WelfareSpec.GroupBuy.PackTop + WelfareSpec.GroupBuy.PackStep * pi;
                Image plate = Hu.Img(c, $"Pack {pi} Label", WelfareSpec.Header.Gold, WelfareSpec.Header.PlateX, top, WelfareSpec.Header.PlateW,
                    WelfareSpec.Header.PlateH);
                Hu.Txt(plate.transform, "Text", pack.name + ":", WelfareSpec.Header.TextSize, GiftInk, true, TextAnchor.MiddleCenter, 0, 0,
                    WelfareSpec.Header.PlateW, WelfareSpec.Header.PlateH);
                RectTransform row = CardRow(c, $"Pack {pi} Cards", WelfareSpec.GroupBuy.RowX, top + WelfareSpec.GroupBuy.RowDy, WelfareSpec.GroupBuy.RowW,
                    WelfareSpec.GroupBuy.RowH, WelfareSpec.GroupBuy.RowPad + WelfareSpec.GroupBuy.CardStep * pack.milestones.Count);
                Image card = Hu.Img(row, "Pack", pi % 2 == 0 ? WelfareSpec.GroupBuy.PackGold : WelfareSpec.GroupBuy.PackPlum, WelfareSpec.GroupBuy.Pack);
                Hu.Txt(card.transform, "Name", pack.name, WelfareSpec.GroupBuy.PackNameSize, GiftCream, true, TextAnchor.MiddleCenter,
                    WelfareSpec.GroupBuy.PackName, Edge.TL, HudFontSpec.Outline, Color.black);
                for (int r = 0; r < pack.rewards.Count && r < WelfareSpec.GroupBuy.MaxPackRewards; r++)
                    GiftCell(card.transform, "Reward " + r, pack.rewards[r], false, WelfareSpec.GroupBuy.PackCellX + WelfareSpec.Card.CellStep * r,
                        WelfareSpec.GroupBuy.PackCellY);
                bool open = !string.IsNullOrEmpty(s.groupBuyUntil);
                Transform host = page;
                GiftBtn(card.transform, pack.unlocked ? "Mua thêm" : "Mở khoá", open, WelfareSpec.GroupBuy.PackButton, () => UiKit.Toast(host, Offline));
                for (int i = 0; i < pack.milestones.Count; i++)
                {
                    HudState.Milestone m = pack.milestones[i];
                    GiftCard(row, "Card " + i, m, m.need.ToString(), !pack.unlocked, WelfareSpec.GroupBuy.CardX + WelfareSpec.GroupBuy.CardStep * i,
                        WelfareSpec.GroupBuy.CardY, WelfareSpec.GroupBuy.CardW, WelfareSpec.GroupBuy.CardH, WelfareSpec.GroupBuy.CellTop);
                }
            }
        }

        static void WelfareGiftcode(RectTransform page, HudState s)
        {
            Hu.Nine(page, "Left", WelfareSpec.Trough, WelfareSpec.TroughSlice, WelfareSpec.Giftcode.Left);
            Hu.Nine(page, "Right", WelfareSpec.Trough, WelfareSpec.TroughSlice, WelfareSpec.Giftcode.Right);
            Hu.Img(page, "Ticket", WelfareSpec.Giftcode.Ticket, WelfareSpec.Giftcode.TicketRect);
            Hu.Txt(page, "Prompt", "Nhập mã quà tặng của bạn:", WelfareSpec.Giftcode.PromptSize, GiftInk, true, TextAnchor.MiddleCenter,
                WelfareSpec.Giftcode.Prompt);
            Image box = Hu.Nine(page, "InputBg", WelfareSpec.Giftcode.Input, WelfareSpec.TroughSlice, WelfareSpec.Giftcode.InputBg);
            var style = new InputStyle
            {
                sprite = null,
                background = new Color(0, 0, 0, 0),
                font = Hu.Art != null ? Hu.Art.body : null,
                fontSize = Mathf.RoundToInt(WelfareSpec.Giftcode.InputSize * HudStageSpec.Scale),
                text = GiftInk,
                placeholder = GiftMuted,
                caret = GiftInk,
                padding = new Vector2(WelfareSpec.Giftcode.InputPadX * HudStageSpec.Scale, WelfareSpec.Giftcode.InputPadY * HudStageSpec.Scale),
                transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input("Code", box.transform, "Nhập mã tại đây", InputKind.Text, WelfareSpec.Giftcode.InputMax, style);
            input.textComponent.alignment = TextAnchor.MiddleCenter;
            if (input.placeholder is Text ph) ph.alignment = TextAnchor.MiddleCenter;
            Hu.Put((RectTransform)input.transform, WelfareSpec.Giftcode.InputRect);
            Hu.Txt(page, "Warn1", "Lưu ý: Nếu nhập sai quá 5 lần, bạn sẽ", WelfareSpec.Giftcode.NoteSize, GiftAccent, true, TextAnchor.MiddleCenter,
                WelfareSpec.Giftcode.Warn1);
            Hu.Txt(page, "Warn2", "không thể nhập tiếp trong vòng 24h.", WelfareSpec.Giftcode.NoteSize, GiftAccent, true, TextAnchor.MiddleCenter,
                WelfareSpec.Giftcode.Warn2);
            Hu.Txt(page, "Mail", "Phần thưởng sẽ được gửi vào hộp thư.", WelfareSpec.Giftcode.NoteSize, GiftMuted, true, TextAnchor.MiddleCenter,
                WelfareSpec.Giftcode.Mail);
            Transform host = page;
            GiftBtn(page, "Xác nhận", true, WelfareSpec.Giftcode.Confirm,
                () => UiKit.Toast(host, input.text.Trim().Length == 0 ? "Bạn chưa nhập mã quà tặng." : Offline));

            Image plate = Hu.Img(page, "ListHeader", WelfareSpec.Header.Gold, WelfareSpec.Giftcode.ListHeader);
            Hu.Txt(plate.transform, "Text", "Danh sách mã quà", WelfareSpec.Giftcode.ListHeaderSize, GiftInk, true, TextAnchor.MiddleCenter, 0, 0,
                WelfareSpec.Giftcode.ListHeader.width, WelfareSpec.Giftcode.ListHeader.height);
            if (s.giftCodes.Count == 0)
                Hu.Txt(page, "Empty", "Chưa có danh sách mã quà tặng.", WelfareSpec.Giftcode.EmptySize, GiftMuted, false, TextAnchor.MiddleCenter,
                    WelfareSpec.Giftcode.Empty);
            for (int i = 0; i < s.giftCodes.Count && i < WelfareSpec.Giftcode.MaxCodes; i++)
            {
                HudState.GiftCode code = s.giftCodes[i];
                float y = WelfareSpec.Giftcode.CodeY + WelfareSpec.Giftcode.CodeStep * i;
                Image row = Hu.Nine(page, "Code " + i, code.used ? WelfareSpec.Giftcode.RowDim : WelfareSpec.Giftcode.Row, WelfareSpec.TroughSlice,
                    WelfareSpec.Giftcode.RowX, y, WelfareSpec.Giftcode.RowW, WelfareSpec.Giftcode.RowH);
                Color ink = code.used ? GiftGray : GiftInk;
                Hu.Txt(row.transform, "Code", code.code, WelfareSpec.Giftcode.CodeSize, ink, true, TextAnchor.MiddleLeft, WelfareSpec.Giftcode.Code);
                Hu.Txt(row.transform, "Note", code.note, WelfareSpec.Giftcode.NoteSize, ink, true, TextAnchor.MiddleLeft, WelfareSpec.Giftcode.Note);
                if (code.used)
                    Hu.Txt(row.transform, "Used", "Đã nhập", WelfareSpec.Giftcode.NoteSize, GiftGray, true, TextAnchor.MiddleRight, WelfareSpec.Giftcode.Used);
            }
        }

        public void FirstCharge()
        {
            HudState s = hud.State;
            RectTransform root = Begin("FirstCharge", false);
            RectTransform fit = Hu.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
            RectTransform w = Hu.Node(fit, "Window", 0, 0, HudStageSpec.Width, HudStageSpec.Height, Edge.C);
            Image frame = Hu.Nine(w, "Frame", HudWelfareSpec.Frame, HudWelfareSpec.FrameSlice, WelfareSpec.FirstCharge.FrameRect);
            frame.raycastTarget = true;
            Image plate = Hu.Img(w, "TitlePlate", WelfareSpec.FirstCharge.Plate, WelfareSpec.FirstCharge.PlateRect);
            Hu.Txt(plate.transform, "Title", "Quà Nạp Đầu", WelfareSpec.FirstCharge.TitleSize, Color.white, true, TextAnchor.MiddleCenter,
                WelfareSpec.FirstCharge.Title, Edge.TL, HudFontSpec.Outline, Color.black);
            Image close = Hu.Img(w, "Close", HudWelfareSpec.Close, WelfareSpec.FirstCharge.CloseRect);
            Hu.Click(close, Close);
            const int perRow = WelfareSpec.Card.CellsPerRow;
            const float step = WelfareSpec.Card.CellStep, gap = WelfareSpec.Card.CellGap, cardW = WelfareSpec.FirstCharge.CardW;
            for (int i = 0; i < s.firstChargeMilestones.Count && i < WelfareSpec.FirstCharge.MaxCards; i++)
            {
                HudState.Milestone m = s.firstChargeMilestones[i];
                float x = WelfareSpec.FirstCharge.CardX + WelfareSpec.FirstCharge.CardStep * i, y = WelfareSpec.FirstCharge.CardY;
                Image card = Hu.Nine(w, "Card " + i, WelfareSpec.FirstCharge.Column, WelfareSpec.FirstCharge.ColumnSlice, x, y, cardW,
                    WelfareSpec.FirstCharge.CardH);
                Image tab = Hu.Img(card.transform, "Price", WelfareSpec.FirstCharge.PriceTab, WelfareSpec.FirstCharge.Price);
                Hu.Txt(tab.transform, "Text", ShortQty(m.need), WelfareSpec.FirstCharge.PriceSize, GiftDark, true, TextAnchor.MiddleCenter, 0, 0,
                    WelfareSpec.FirstCharge.Price.width, WelfareSpec.FirstCharge.Price.height);
                int n = m.rewards.Count, rows = (n + perRow - 1) / perRow;
                float top = WelfareSpec.FirstCharge.CellsMid - (rows * step - gap) / 2f;
                for (int r = 0; r < n; r++)
                {
                    int inRow = Mathf.Min(perRow, n - (r / perRow) * perRow);
                    float cx = (cardW - (inRow * step - gap)) / 2 + step * (r % perRow);
                    GiftCell(card.transform, "Reward " + r, m.rewards[r], false, cx, top + step * (r / perRow));
                }
                Transform host = root;
                GiftBtn(card.transform, "Nạp", true, WelfareSpec.FirstCharge.Button, () => UiKit.Toast(host, Offline));
            }
        }
    }
}
