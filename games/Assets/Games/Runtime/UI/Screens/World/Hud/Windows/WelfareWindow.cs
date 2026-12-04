using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.GiftCode;
using Games.Core.Text;
using Games.Core.Welfare;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CheckinWindowSpec = Games.UI.Specs.HudCheckinSpec.Window;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;
using WelfarePortrait = Games.UI.Specs.HudWelfareSpec.Portrait;
using CheckinP = Games.UI.Specs.HudCheckinSpec.Portrait;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Welfare()
        {
            HudState s = _hud.State;
            RectTransform root = Begin("Welfare", false);
            bool portrait = StageMode.Portrait;
            (int sw, int sh) = StageSize.Current();
            _welfareScroll = WelfareSpec.Scroll;
            RectTransform w;
            Rect frameRect = CheckinWindowSpec.FrameRect, plateRect = CheckinWindowSpec.PlateRect, titleRect = CheckinWindowSpec.Title;
            Rect closeRect = CheckinWindowSpec.CloseRect;
            if (portrait)
            {
                // docs/remake/portrait-mode.md#phúc-lợi: toàn màn, toạ độ stage dọc thật (sqf.d(FF), sqf.b/c(Batch)).
                w = HudUi.Node(root, "Window", 0, 0, sw, sh);
                frameRect = WelfarePortrait.Frame(sw, sh);
                plateRect = WelfarePortrait.Plate(sw);
                titleRect = new Rect(0, WelfarePortrait.TitleMid - WelfarePortrait.PlateTop - WelfarePortrait.TitleH / 2, plateRect.width, WelfarePortrait.TitleH);
                closeRect = WelfarePortrait.Close(sw);
            }
            else
            {
                RectTransform fit = HudUi.Fill(root, "Fit");
                fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
                w = HudUi.Node(fit, "Window", CheckinWindowSpec.Box, Edge.C);
            }
            Image frame = HudUi.Nine(w, "Frame", HudWelfareSpec.Frame, portrait ? WelfarePortrait.FrameSlice : HudWelfareSpec.FrameSlice, frameRect);
            frame.raycastTarget = true;
            Image plate = HudUi.Img(w, "TitlePlate", HudWelfareSpec.TitlePlum, plateRect);
            Text title = HudUi.Txt(plate.transform, "Title", L.T("welfare.title.checkin"), CheckinWindowSpec.TitleSize, Color.white, true, TextAnchor.MiddleCenter, titleRect,
                Edge.TL, HudFontSpec.Outline, Color.black);
            Image close = HudUi.Img(w, "Close", HudWelfareSpec.Close, closeRect);
            HudUi.Click(close, Close);

            RectTransform page = portrait ? WelfarePortraitPage(w, sw, sh) : HudUi.Node(w, "Page", CheckinWindowSpec.Page);
            string[] names =
            {
                L.T("welfare.tab.online"), L.T("welfare.tab.thanks"), L.T("welfare.tab.group_buy"), L.T("welfare.tab.checkin"),
                L.T("welfare.tab.giftcode"), L.T("welfare.tab.first_charge"),
            };
            string[] icons = CheckinWindowSpec.TabIcons;
            var tabs = new Image[CheckinWindowSpec.TabCount];
            int shown = -1;
            void Show(int k, bool refill)
            {
                // Vẽ lại vì dữ liệu server đổi: giữ chỗ cuộn dọc của trang (lịch Điểm danh nằm dưới phần cuộn).
                ScrollRect old = refill ? page.Find("Scroll")?.GetComponent<ScrollRect>() : null;
                float keep = old != null ? old.verticalNormalizedPosition : 1;
                var gone = new List<Transform>();
                foreach (Transform child in page) gone.Add(child);
                foreach (Transform child in gone)
                {
                    child.SetParent(null, false); // ra khỏi trang ngay: Find bên dưới chỉ thấy phần vừa dựng
                    if (Application.isPlaying) UnityEngine.Object.Destroy(child.gameObject);
                    else UnityEngine.Object.DestroyImmediate(child.gameObject); // test EditMode, UiMock
                }
                shown = k;
                title.text = WelfareTitle(k, names, title.transform.parent);
                for (int j = 0; j < CheckinWindowSpec.TabCount; j++)
                {
                    tabs[j].sprite = HudUi.Art != null ? HudUi.Art.Get(j == k ? CheckinWindowSpec.TabOn : CheckinWindowSpec.Tab) : null;
                    if (portrait) WelfarePortraitTab(tabs[j], j, j == k, sw);
                    WelfareTabLabel(tabs[j], j == k);
                }
                if (k == CheckinWindowSpec.CheckinTab && portrait) CheckinPortrait(page, s, WelfareCheckIn(page));
                else if (k == CheckinWindowSpec.CheckinTab) Checkin(page, s, WelfareCheckIn(page));
                else if (portrait) WelfareTabPortrait(k, page, s, _hud.Character != null ? _hud.Character.level : 0);
                else WelfareTab(k, page, s, _hud.Character != null ? _hud.Character.level : 0);
                if (old != null && page.Find("Scroll")?.GetComponent<ScrollRect>() is ScrollRect now)
                {
                    Canvas.ForceUpdateCanvases();
                    now.verticalNormalizedPosition = keep;
                }
                // Hiện tab Online hay Điểm danh thì xin tiến độ (sqc.a(I,Z) 0x2eca7d4 gọi sqab.b(); sql.b() → sqy.b() → c2s/1239).
                if (!refill && (k == CheckinWindowSpec.CheckinTab || k == OnlineTab)) _hud.WelfareOpened();
            }
            for (int i = 0; i < CheckinWindowSpec.TabCount; i++)
            {
                int k = i;
                tabs[i] = HudUi.Img(w, names[i], i == CheckinWindowSpec.CheckinTab ? CheckinWindowSpec.TabOn : CheckinWindowSpec.Tab, CheckinWindowSpec.TabX,
                    CheckinWindowSpec.TabY + CheckinWindowSpec.TabStep * i, CheckinWindowSpec.TabW, CheckinWindowSpec.TabH);
                HudUi.Img(tabs[i].transform, "Icon", icons[i], CheckinWindowSpec.TabIcon);
                HudUi.Txt(tabs[i].transform, "Label", names[i], CheckinWindowSpec.TabLabelSize, Color.white, true, TextAnchor.MiddleCenter, CheckinWindowSpec.TabLabel);
                if (portrait) WelfarePortraitTab(tabs[i], i, i == CheckinWindowSpec.CheckinTab, sw);
                HudUi.Click(tabs[i], () => Show(k, false));
            }
            // Chưa có nạp (HudState.TopUpEnabled): ẩn tab "Nạp đầu", tab cuối nên các tab khác không dời.
            tabs[CheckinWindowSpec.FirstChargeTab].gameObject.SetActive(s.TopUpEnabled);
            GameObject dot;
            if (portrait)
            {
                // sqf.c(Batch): tab có chấm (sqc.a(I)Z) vẽ ảnh sqk.H 18 × 18 ở (mép phải ô tab đang vẽ − 20, đỉnh hàng + 2). Bản làm lại có
                // một cờ chấm (s2c/1279), đặt ở tab Điểm danh.
                Image tab = tabs[CheckinWindowSpec.CheckinTab];
                dot = HudUi.Img(tab.transform, "Dot", HudClusterSpec.BadgeDot, 0, 0, WelfarePortrait.DotSize, WelfarePortrait.DotSize).gameObject;
                WelfarePortraitTab(tab, CheckinWindowSpec.CheckinTab, true, sw);
            }
            else dot = HudUi.Img(w, "Dot", HudClusterSpec.BadgeDot, CheckinWindowSpec.DotRect).gameObject;
            dot.SetActive(s.WelfareDot);
            _welfareRefill = () =>
            {
                dot.SetActive(s.WelfareDot);
                // Chỉ tab có dữ liệu Phúc lợi của server; tab Giftcode đang gõ dở thì không dựng lại.
                if (shown == CheckinWindowSpec.CheckinTab || shown == OnlineTab) Show(shown, true);
            };
            Show(CheckinWindowSpec.CheckinTab, false);
        }

        const int OnlineTab = 0;

        /// <summary>Vùng cuộn của trang (khung trang ngang 922 rộng). Khi dọc kéo cao bằng ScrollPane dọc chia tỉ lệ thu trang.</summary>
        Rect _welfareScroll = WelfareSpec.Scroll;

        /// <summary>Đặt tab Phúc lợi khi dọc: ô, icon, chữ theo sqf.c(Batch) (docs/remake/portrait-mode.md#phúc-lợi).</summary>
        static void WelfarePortraitTab(Image tab, int i, bool on, float stageW)
        {
            Rect r = WelfarePortrait.Tab(i, stageW), at = on ? WelfarePortrait.On(r) : r;
            HudUi.Put(tab.rectTransform, Edge.TL, at.x, at.y, at.width, at.height);
            float dx = r.x - at.x, dy = r.y - at.y;
            if (tab.transform.Find("Icon") is RectTransform icon)
                HudUi.Put(icon, Edge.TL, dx + WelfarePortrait.IconDx, dy + (on ? WelfarePortrait.IconOnDy : WelfarePortrait.IconDy), WelfarePortrait.IconSize,
                    WelfarePortrait.IconSize);
            if (tab.transform.Find("Dot") is RectTransform dot)
                HudUi.Put(dot, Edge.TL, at.width - WelfarePortrait.DotRight, dy + WelfarePortrait.DotDy, WelfarePortrait.DotSize, WelfarePortrait.DotSize);
            if (tab.transform.Find("Label") is RectTransform label)
                HudUi.Put(label, Edge.TL, dx + WelfarePortrait.LabelDx - WelfarePortrait.LabelW / 2, dy + WelfarePortrait.LabelDy - WelfarePortrait.LabelH / 2,
                    WelfarePortrait.LabelW, WelfarePortrait.LabelH);
        }

        /// <summary>Trang khi dọc: nằm trong ScrollPane (22, 240) (W − 44) × (H − 266) của sqf.d(FF), cắt theo khung đó, tỉ lệ 1. Gốc trang
        /// lùi lên 46 để vùng cuộn của trang (y 46) trùng đỉnh ScrollPane. Mỗi tab dựng bố cục dọc riêng (<see cref="CheckinPortrait"/>,
        /// <see cref="WelfareTabPortrait"/>).</summary>
        RectTransform WelfarePortraitPage(RectTransform w, float sw, float sh)
        {
            Rect view = WelfarePortrait.View(CheckinWindowSpec.TabCount, sw, sh);
            RectTransform clip = HudUi.Node(w, "PageClip", view);
            clip.gameObject.AddComponent<RectMask2D>();
            _welfareScroll = new Rect(WelfareSpec.Scroll.x, WelfareSpec.Scroll.y, WelfareSpec.Scroll.width, view.height);
            _welfarePageW = view.width;
            return HudUi.Node(clip, "Page", 0, -WelfareSpec.Scroll.y, CheckinWindowSpec.Page.width, WelfareSpec.Scroll.y + view.height);
        }

        // docs/remake/portrait-mode.md#phúc-lợi: trang Điểm danh khi dọc (com.g.g.sql giả lập, HudCheckinSpec.Portrait).
        void CheckinPortrait(RectTransform page, HudState s, Action checkIn)
        {
            Rect view = new Rect(0, _welfareScroll.y, CheckinP.W, _welfareScroll.height);
            RectTransform c = Scroll(page, "Scroll", view, out _);
            ContentHeight(c, Mathf.Max(view.height, CheckinP.ContentH));
            void Trough(string name, Rect r) => HudUi.Nine(c, name, WelfareSpec.Trough, CheckinP.TroughSlice, r);
            void Plate(string name, string text, float y)
            {
                float x = (CheckinP.W - CheckinP.LabelW) / 2;
                Image plate = HudUi.Nine(c, name, WelfareSpec.Header.Gold, CheckinP.LabelSlice, x, y, CheckinP.LabelW, CheckinP.LabelH);
                HudUi.Txt(plate.transform, "Text", text, WelfareSpec.Header.TextSize, GiftInk, true, TextAnchor.MiddleCenter, 0, 0, CheckinP.LabelW, CheckinP.LabelH);
            }
            void Say(string name, string text, float size, Color color, TextAnchor align, float x, float mid, float outline = 0)
            {
                const float tw = WelfareSpec.Calendar.TextW, th = WelfareSpec.Calendar.TextH;
                float left = align == TextAnchor.MiddleLeft ? x : x - tw / 2;
                HudUi.Txt(c, name, text, size, color, true, align, left, mid - th / 2, tw, th, Edge.TL, outline, Color.black);
            }

            Trough("Calendar", CheckinP.Calendar);
            Trough("TodayBox", CheckinP.Today);
            Trough("MonthBox", CheckinP.Month);

            Plate("TodayLabel", L.T("welfare.checkin.today"), CheckinP.Today.y + CheckinP.LabelInset);
            Rect card = CheckinP.DayCard;
            HudUi.Img(c, "DayCard", s.CheckedIn ? WelfareSpec.Card.Done : WelfareSpec.Card.On, card);
            Say("Day", L.F("welfare.checkin.day", ("day", s.CheckinDay)), WelfareSpec.Header.TextSize, GiftDark, TextAnchor.MiddleCenter, card.x + card.width / 2, CheckinP.DayTextMid);
            HudUi.Img(c, "Chest", HudCheckinSpec.Chest, CheckinP.Chest);
            Say("Can", L.T("welfare.checkin.can_claim"), HudCheckinSpec.CanSize, GiftAccent, TextAnchor.MiddleCenter, CheckinP.Can.x, CheckinP.Can.y);
            for (int i = 0; i < WelfareSpec.Checkin.Rewards; i++)
            {
                float x = CheckinP.CellX + CheckinP.CellStepX * (i % WelfareSpec.Checkin.Columns), y = CheckinP.CellY + CheckinP.CellStepY * (i / WelfareSpec.Checkin.Columns);
                if (i < s.CheckinRewards.Count) GiftCell(c, "Reward " + i, s.CheckinRewards[i], false, x, y, CheckinP.CellSize);
                else Card(c, "Reward " + i, HudCommonSpec.RowCard, x, y, CheckinP.CellSize, CheckinP.CellSize);
            }
            GiftBtn(c, s.CheckedIn ? L.T("welfare.checkin.done") : L.T("welfare.checkin.button"), s.CheckedIn ? HudCheckinSpec.ButtonDisabled : WelfareSpec.Button.Yellow, false,
                CheckinP.Button.x, CheckinP.Button.y, CheckinP.Button.width, CheckinP.Button.height, checkIn);

            int done = 0;
            for (int d = 1; d <= s.CheckinDaysInMonth; d++)
                if ((s.CheckinMask & (1 << (d - 1))) != 0) done++;
            int goal = WelfareSpec.Calendar.MonthGoal, step = WelfareSpec.Calendar.MarkStep;
            Say("MonthTitle", L.T("welfare.checkin.month_goal"), WelfareSpec.Header.TextSize, GiftInk, TextAnchor.MiddleLeft, CheckinP.MonthTitle.x, CheckinP.MonthTitle.y);
            Rect bar = CheckinP.Bar;
            HudUi.Nine(c, "MonthBar", CheckinP.BarTrack, CheckinP.BarSlice, bar);
            float fill = (bar.width - 2 * CheckinP.FillInset) * Mathf.Clamp01((float)done / goal);
            if (fill > 0) HudUi.Nine(c, "MonthFill", CheckinP.BarFill, CheckinP.FillSlice, bar.x + CheckinP.FillInset, bar.y + CheckinP.FillInset, fill, CheckinP.FillH);
            Say("MonthBarText", L.F("welfare.checkin.month_bar", ("done", done), ("goal", goal)), HudCheckinSpec.CanSize, Color.white, TextAnchor.MiddleCenter, bar.x + bar.width / 2, CheckinP.BarTextMid,
                HudFontSpec.Outline);
            for (int days = step; days <= goal; days += step)
            {
                bool big = days == goal;
                Rect r = CheckinP.ChestAt(days, goal, big);
                HudUi.Img(c, "Mark Chest " + days, big ? CheckinP.ChestBig : CheckinP.ChestSmall, r);
                Say("Mark " + days, L.F("welfare.checkin.mark_days", ("days", days)), HudCheckinSpec.CanSize, GiftBrown, TextAnchor.MiddleCenter, r.x + r.width / 2, CheckinP.MarkMid);
            }

            Plate("MonthLabel", L.F("welfare.checkin.month_title", ("month", s.CheckinMonth), ("year", s.CheckinYear)), CheckinP.Calendar.y + CheckinP.LabelInset);
            IReadOnlyList<string> week = Weekdays;
            for (int k = 0; k < 7; k++)
                Say("Week " + k, week[k], HudCheckinSpec.CanSize, GiftBrown, TextAnchor.MiddleCenter, CheckinP.WeekX + CheckinP.DayStep * k, CheckinP.WeekMid);
            int first = ((int)new DateTime(s.CheckinYear, s.CheckinMonth, 1).DayOfWeek + 6) % 7;
            for (int d = 1; d <= s.CheckinDaysInMonth; d++)
            {
                int cell = first + d - 1;
                float x = CheckinP.DayX + CheckinP.DayStep * (cell % 7), y = CheckinP.DayY + CheckinP.DayStep * (cell / 7);
                bool checkedDay = (s.CheckinMask & (1 << (d - 1))) != 0;
                bool missed = !checkedDay && d < s.CheckinDay, today = d == s.CheckinDay;
                HudUi.Nine(c, "Cell " + d, today ? CheckinP.TodayArt : missed ? CheckinP.MissedArt : CheckinP.CellArt, CheckinP.CellSlice, x, y, CheckinP.DaySize,
                    CheckinP.DaySize);
                Say("Day " + d, d.ToString(), HudCheckinSpec.CanSize, missed ? GiftGray : GiftInk, TextAnchor.MiddleLeft, x + CheckinP.DayTextDx,
                    y + CheckinP.DayTextDy);
                if (checkedDay)
                    HudUi.Img(c, "Check " + d, CheckinP.Check, x + CheckinP.CheckDx, y + CheckinP.CheckDx, CheckinP.CheckSize, CheckinP.CheckSize);
            }
            Say("Summary", L.F("welfare.checkin.summary", ("done", done), ("days", s.CheckinDaysInMonth)), HudCheckinSpec.CanSize, GiftInk, TextAnchor.MiddleLeft, CheckinP.Summary.x,
                CheckinP.Summary.y);
        }

        /// <summary>Phần của WelfareClaim (game-server/docs/rules/welfare.md#gói): 2 Quà thăng cấp (<c>LEVEL_UP</c>), 3 Quà online
        /// (<c>ONLINE_DAILY</c>).</summary>
        const int LevelPart = 2, OnlinePart = 3;
        Action _welfareRefill;

        /// <summary>Bảng hay chấm đỏ Phúc lợi vừa đổi (gói của server): vẽ lại cửa sổ Phúc lợi đang mở ở đúng tab.</summary>
        public void WelfareChanged()
        {
            if (Current == "Welfare") _welfareRefill?.Invoke();
        }

        /// <summary>Nút Điểm danh. Online: gửi WelfareCheckIn theo <see cref="WelfareBox.CheckIn"/>; Offline: không làm gì như trước.</summary>
        Action WelfareCheckIn(Transform host)
        {
            IWelfareHandler h = _hud.WelfareHandler;
            if (h == null) return null;
            HudState s = _hud.State;
            return () =>
            {
                string error = s.Welfare.CheckIn(s.WelfareLoaded, s.CheckedIn, h.CheckIn);
                if (!string.IsNullOrEmpty(error)) UiKit.Toast(host, error);
            };
        }

        /// <summary>Nút Nhận quà của phần <paramref name="part"/>. Online: <see cref="WelfareBox.Claim"/>; Offline (null): báo như trước.</summary>
        Func<string> WelfareClaim(int part, List<HudState.Milestone> list)
        {
            IWelfareHandler h = _hud.WelfareHandler;
            if (h == null) return null;
            HudState s = _hud.State;
            return () =>
            {
                var rows = new List<(long, int)>(list.Count);
                foreach (HudState.Milestone m in list) rows.Add((m.Id, m.State));
                return s.Welfare.Claim(part, s.WelfareLoaded, rows, h.Claim);
            };
        }

        void Checkin(RectTransform page, HudState s, Action checkIn)
        {
            page = CheckinScroll(page);
            HudUi.Nine(page, "Trough", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, HudCheckinSpec.TroughRect);
            Image label = HudUi.Img(page, "Today", HudWelfareSpec.Header.Gold, HudCheckinSpec.Today);
            HudUi.Txt(label.transform, "Text", L.T("welfare.checkin.today"), HudCheckinSpec.TitleSize, UiColor.Of(Palette.Gift.Ink), true, TextAnchor.MiddleCenter,
                HudCheckinSpec.TodayText);
            HudUi.Img(page, "DayCard", s.CheckedIn ? HudWelfareSpec.Card.Done : HudWelfareSpec.Card.On, HudCheckinSpec.DayCard);
            HudUi.Txt(page, "Day", L.F("welfare.checkin.day", ("day", s.CheckinDay)), HudCheckinSpec.TitleSize, UiColor.Of(Palette.Gift.Dark), true, TextAnchor.MiddleCenter,
                HudCheckinSpec.Day);
            HudUi.Img(page, "Chest", HudCheckinSpec.Chest, HudCheckinSpec.ChestRect);
            HudUi.Txt(page, "Can", L.T("welfare.checkin.can_claim"), HudCheckinSpec.CanSize, UiColor.Of(Palette.Gift.Accent), true, TextAnchor.MiddleCenter,
                HudCheckinSpec.Can);
            CheckinCells(page, s);
            Rect b = HudCheckinSpec.ButtonRect;
            GiftBtn(page, s.CheckedIn ? L.T("welfare.checkin.done") : L.T("welfare.checkin.button"), s.CheckedIn ? HudCheckinSpec.ButtonDisabled : HudWelfareSpec.Button.Yellow, false,
                b.x, b.y, b.width, b.height, checkIn);
            HudUi.Nine(page, "Month", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, HudCheckinSpec.Month);
            HudUi.Txt(page, "MonthLabel", L.T("welfare.checkin.month_goal"), HudCheckinSpec.TitleSize, UiColor.Of(Palette.Gift.Ink), true, TextAnchor.MiddleLeft,
                HudCheckinSpec.MonthLabel);
            CheckinCalendar(page, s);
        }

        static readonly Color GiftInk = UiColor.Of(Palette.Gift.Ink), GiftAccent = UiColor.Of(Palette.Gift.Accent),
            GiftMuted = UiColor.Of(Palette.Gift.Muted), GiftCream = UiColor.Of(Palette.Gift.Cream),
            GiftDark = UiColor.Of(Palette.Gift.Dark), GiftCardInk = UiColor.Of(Palette.Gift.CardInk),
            GiftYellow = UiColor.Of(Palette.Gift.Yellow), GiftRed = UiColor.Of(Palette.Gift.Red),
            GiftBrown = UiColor.Of(Palette.Gift.Brown), GiftGray = UiColor.Of(Palette.Gift.Gray), GiftRust = UiColor.Of(Palette.Gift.Rust);

        static string WelfareTitle(int tab, string[] names, Transform plateHost = null)
        {
            if (plateHost != null && plateHost.GetComponent<Image>() is Image plate)
                HudUi.SetSprite(plate, tab == 0 ? WelfareSpec.TitleOrange : WelfareSpec.TitlePlum);
            return tab switch
            {
                0 => L.T("welfare.title.online"),
                1 => L.T("welfare.title.thanks"),
                2 => L.T("welfare.title.group_buy"),
                3 => L.T("welfare.title.checkin"),
                5 => L.T("welfare.title.first_charge"),
                _ => names[tab],
            };
        }

        /// <summary>Tên thứ trong tuần của lịch Điểm danh, Thứ Hai trước.</summary>
        static readonly IReadOnlyList<string> Weekdays = new TextList("welfare.week.mon", "welfare.week.tue", "welfare.week.wed", "welfare.week.thu",
            "welfare.week.fri", "welfare.week.sat", "welfare.week.sun");

        static void WelfareTabLabel(Image tab, bool active)
        {
            Text t = tab.transform.Find("Label")?.GetComponent<Text>();
            if (t == null) return;
            t.color = active ? GiftRust : Color.white;
            foreach (Shadow sh in t.GetComponents<Shadow>()) UnityEngine.Object.DestroyImmediate(sh);
            if (!active)
            {
                Shadow shadow = t.gameObject.AddComponent<Shadow>();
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
            Image bg = HudUi.Nine(parent, label, key, WelfareSpec.Button.Slice, x, y, w, h);
            if (dim) bg.color = HudColorSpec.Gdx.Gray;
            HudUi.Txt(bg.transform, "Label", label, WelfareSpec.Button.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL,
                HudFontSpec.Outline, Color.black);
            return HudUi.Click(bg, click);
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
            Image cell = Card(parent, name, HudCommonSpec.RowCard, x, y, size, size);
            Image icon = null;
            if (r.Icon >= 0)
                icon = HudUi.Img(cell.transform, "Icon", ItemArtSpec.KeyPrefix + r.Icon, size * WelfareSpec.Cell.IconInset,
                    size * WelfareSpec.Cell.IconInset, size * WelfareSpec.Cell.IconScale, size * WelfareSpec.Cell.IconScale);
            else
                HudUi.Para(cell.transform, "Name", r.Name, HudListSpec.ItemCell.NameSize, Muted, false, TextAnchor.MiddleCenter, HudListSpec.ItemCell.NamePad,
                    HudListSpec.ItemCell.NamePad, size - 2 * HudListSpec.ItemCell.NamePad, size - 2 * HudListSpec.ItemCell.NamePad);
            if (dim)
            {
                cell.color = UiColor.Of(HudColorSpec.GiftLockedCell);
                if (icon != null) icon.color = WelfareSpec.Colors.DimIcon;
            }
            HudUi.Txt(cell.transform, "Qty", ShortQty(r.Quantity), HudListSpec.ItemCell.QuantitySize, dim ? UiColor.Of(HudColorSpec.GiftDimQuantity) : Color.white,
                true, TextAnchor.LowerRight, 0, 0, size - WelfareSpec.Cell.QuantityInsetX, size, Edge.TL, HudFontSpec.Outline, Color.black);
            if (r.Locked) HudUi.Img(cell.transform, "Lock", HudListSpec.ItemCell.Lock, HudListSpec.ItemCell.LockRect);
        }

        static Image GiftCard(Transform parent, string name, HudState.Milestone m, string label, bool locked, float x, float y, float w, float h,
            float cellTop, bool goldLabel = false)
        {
            string key = locked ? WelfareSpec.Card.Lock : m.State == 2 ? WelfareSpec.Card.Done : m.State == 1 ? WelfareSpec.Card.On : WelfareSpec.Card.Off;
            Image card = HudUi.Img(parent, name, key, x, y, w, h);
            float ly = h * WelfareSpec.Card.LabelRatio;
            Color labelInk = !locked && m.State == 1 ? GiftDark : GiftCardInk;
            if (goldLabel)
            {
                HudUi.Txt(card.transform, "Label", label, WelfareSpec.Card.LabelSize, labelInk, true, TextAnchor.MiddleRight, 0, ly - WelfareSpec.Card.LabelRise,
                    w / 2 + WelfareSpec.Card.GoldLabelPad, WelfareSpec.Card.LabelH);
                HudUi.Img(card.transform, "Gold", HudCommonSpec.Gold, w / 2 + WelfareSpec.Card.GoldX, ly - WelfareSpec.Card.GoldRise, WelfareSpec.Card.GoldW,
                    WelfareSpec.Card.GoldH);
            }
            else
                HudUi.Txt(card.transform, "Label", label, WelfareSpec.Card.LabelSize, labelInk, true, TextAnchor.MiddleCenter, 0, ly - WelfareSpec.Card.LabelRise,
                    w, WelfareSpec.Card.LabelH);
            bool dim = locked || m.State == 2;
            int n = m.Rewards.Count;
            const int perRow = WelfareSpec.Card.CellsPerRow;
            const float step = WelfareSpec.Card.CellStep, gap = WelfareSpec.Card.CellGap;
            for (int i = 0; i < n; i++)
            {
                int row = i / perRow, inRow = Mathf.Min(perRow, n - row * perRow);
                float cx = (w - (inRow * step - gap)) / 2 + step * (i % perRow);
                GiftCell(card.transform, "Reward " + i, m.Rewards[i], dim, cx, cellTop + step * row);
            }
            if (!string.IsNullOrEmpty(m.Note))
            {
                float bw = w * WelfareSpec.Card.NoteRatio, by = cellTop + step * ((n + perRow - 1) / perRow) + WelfareSpec.Card.NoteGap;
                Image box = UiKit.Image("Note", card.transform, WelfareSpec.Colors.NoteBox);
                box.raycastTarget = false;
                HudUi.Put(box.rectTransform, (w - bw) / 2, by, bw, WelfareSpec.Card.NoteH);
                HudUi.Para(box.transform, "Text", m.Note, WelfareSpec.Card.NoteSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, bw, WelfareSpec.Card.NoteH);
            }
            return card;
        }

        RectTransform WelfareScroll(RectTransform page, float height)
        {
            RectTransform content = Scroll(page, "Scroll", _welfareScroll, out _);
            ContentHeight(content, Mathf.Max(_welfareScroll.height, height));
            return content;
        }

        static RectTransform CardRow(Transform parent, string name, float x, float y, float w, float h, float contentW)
        {
            const float inset = WelfareSpec.RowInset;
            HudUi.Nine(parent, name + " Bg", WelfareSpec.Trough, WelfareSpec.TroughSlice, x, y, w, h);
            RectTransform view = HudUi.Node(parent, name, x + inset, y, w - 2 * inset, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(Mathf.Max(w - 2 * inset, contentW) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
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
            int idx = list.FindIndex(m => m.State != 2);
            if (idx < 0) idx = list.Count - 1;
            float contentW = row.sizeDelta.x / HudStageSpec.Scale;
            float offset = Mathf.Clamp(x0 + step * idx + cardW + WelfareSpec.FocusPad - viewW, 0, Mathf.Max(0, contentW - viewW));
            row.anchoredPosition = new Vector2(-offset * HudStageSpec.Scale, 0);
        }

        static void SectionHeader(Transform parent, string name, string label, bool plum, string progress, string extra, string btnKey,
            bool claimable, float y, bool goldIcon = false, Func<string> press = null)
        {
            Image plate = HudUi.Img(parent, name + " Label", plum ? WelfareSpec.Header.Plum : WelfareSpec.Header.Gold, WelfareSpec.Header.PlateX, y,
                WelfareSpec.Header.PlateW, WelfareSpec.Header.PlateH);
            HudUi.Txt(plate.transform, "Text", label, WelfareSpec.Header.TextSize, plum ? GiftCream : GiftInk, true, TextAnchor.MiddleCenter, 0, 0,
                WelfareSpec.Header.PlateW, WelfareSpec.Header.PlateH);
            Text p = HudUi.Txt(parent, name + " Progress", progress, WelfareSpec.Header.TextSize, GiftAccent, true, TextAnchor.MiddleLeft,
                WelfareSpec.Header.ProgressX, y, WelfareSpec.Header.ProgressW, WelfareSpec.Header.PlateH);
            float px = WelfareSpec.Header.ProgressX + p.preferredWidth / HudStageSpec.Scale;
            if (goldIcon)
            {
                HudUi.Img(parent, name + " Gold", HudCommonSpec.Gold, px + WelfareSpec.Header.GoldGap, y + WelfareSpec.Header.GoldDy,
                    WelfareSpec.Header.GoldW, WelfareSpec.Header.GoldH);
                px += WelfareSpec.Header.GoldAdvance;
            }
            if (!string.IsNullOrEmpty(extra))
                HudUi.Txt(parent, name + " Extra", extra, WelfareSpec.Header.TextSize, GiftRed, true, TextAnchor.MiddleLeft, px + WelfareSpec.Header.ExtraGap, y,
                    WelfareSpec.Header.ExtraW, WelfareSpec.Header.PlateH);
            Transform host = parent;
            GiftBtn(parent, L.T("welfare.button.claim"), btnKey, !claimable, WelfareSpec.Header.ButtonX, y - WelfareSpec.Header.ButtonRise, WelfareSpec.Header.ButtonW,
                WelfareSpec.Header.ButtonH, () =>
                {
                    // Online: WelfareBox.Claim (sqy.f); Offline: báo trên máy như trước.
                    string text = press != null ? press() : claimable ? Offline : WelfareBox.NothingReady;
                    if (!string.IsNullOrEmpty(text)) UiKit.Toast(host, text);
                });
        }

        static void CheckinCells(RectTransform page, HudState s)
        {
            const int cols = WelfareSpec.Checkin.Columns;
            const float size = WelfareSpec.Checkin.CellSize, pad = WelfareSpec.Checkin.TodayPad;
            for (int i = 0; i < WelfareSpec.Checkin.Rewards; i++)
            {
                float x = WelfareSpec.Checkin.CellX + WelfareSpec.Checkin.CellStepX * (i % cols),
                    y = WelfareSpec.Checkin.CellY + WelfareSpec.Checkin.CellStepY * (i / cols);
                if (i < s.CheckinRewards.Count) GiftCell(page, "Reward " + i, s.CheckinRewards[i], false, x, y, size);
                else Card(page, "Reward " + i, HudCommonSpec.RowCard, x, y, size, size);
                if (i == s.CheckinRewardIndex)
                    HudUi.Nine(page, "Today " + i, WelfareSpec.Checkin.TodayFrame, WelfareSpec.Checkin.TodaySlice, x - pad, y - pad,
                        WelfareSpec.Checkin.TodaySize, WelfareSpec.Checkin.TodaySize);
            }
        }

        RectTransform CheckinScroll(RectTransform page)
        {
            const float height = WelfareSpec.Checkin.Height;
            Rect view = _welfareScroll;
            RectTransform content = Scroll(page, "Scroll", view, out _);
            ContentHeight(content, height - view.y);
            return HudUi.Node(content, "Inner", 0, -view.y, view.width, height);
        }

        static void CheckinCalendar(RectTransform page, HudState s)
        {
            void At(string name, string text, float size, Color color, bool bold, TextAnchor align, float x, float y, float outline = 0)
            {
                float w = WelfareSpec.Calendar.TextW, left = align == TextAnchor.MiddleLeft ? x : align == TextAnchor.MiddleRight ? x - w : x - w / 2;
                HudUi.Txt(page, name, text, size, color, bold, align, left, y - WelfareSpec.Calendar.TextH / 2, w, WelfareSpec.Calendar.TextH, Edge.TL,
                    outline, Color.black);
            }
            const float textSize = WelfareSpec.Calendar.TextSize, step = WelfareSpec.Calendar.Step;
            Vector2 title = WelfareSpec.Calendar.Title;
            At("MonthTitle", L.F("welfare.checkin.month_title", ("month", s.CheckinMonth), ("year", s.CheckinYear)), WelfareSpec.Calendar.TitleSize, GiftInk,
                true, TextAnchor.MiddleCenter, title.x, title.y);
            IReadOnlyList<string> week = Weekdays;
            for (int k = 0; k < 7; k++)
                At("Week " + k, week[k], textSize, GiftBrown, true, TextAnchor.MiddleCenter, WelfareSpec.Calendar.WeekX + step * k, WelfareSpec.Calendar.WeekY);
            int first = ((int)new DateTime(s.CheckinYear, s.CheckinMonth, 1).DayOfWeek + 6) % 7;
            int done = 0;
            for (int d = 1; d <= s.CheckinDaysInMonth; d++)
            {
                int cell = first + d - 1, col = cell % 7, row = cell / 7;
                bool checkedDay = (s.CheckinMask & (1 << (d - 1))) != 0;
                if (checkedDay) done++;
                bool bright = checkedDay || d == s.CheckinDay;
                At("Day " + d, d.ToString(), textSize, bright ? GiftInk : GiftGray, true, TextAnchor.MiddleLeft, WelfareSpec.Calendar.DayX + step * col,
                    WelfareSpec.Calendar.DayY + step * row);
            }
            Vector2 summary = WelfareSpec.Calendar.Summary, monthBar = WelfareSpec.Calendar.MonthBar;
            At("Summary", L.F("welfare.checkin.summary", ("done", done), ("days", s.CheckinDaysInMonth)), textSize, GiftInk, true, TextAnchor.MiddleLeft, summary.x, summary.y);
            At("MonthBar", L.F("welfare.checkin.month_bar", ("done", done), ("goal", WelfareSpec.Calendar.MonthGoal)), textSize, Color.white, true, TextAnchor.MiddleCenter, monthBar.x, monthBar.y,
                HudFontSpec.Outline);
            float[] mx = WelfareSpec.Calendar.MarkX;
            for (int i = 0; i < mx.Length; i++)
                At("Mark " + i, L.F("welfare.checkin.mark_days", ("days", WelfareSpec.Calendar.MarkStep * (i + 1))), textSize, GiftBrown, true, TextAnchor.MiddleCenter, mx[i],
                    WelfareSpec.Calendar.MarkY);
        }

        void WelfareOnline(RectTransform page, HudState s, int level)
        {
            RectTransform c = WelfareScroll(page, WelfareSpec.Online.ScrollH);
            SectionHeader(c, "LevelUp", L.T("welfare.online.level_title"), false, L.F("welfare.online.level_now", ("level", level)), null, WelfareSpec.Button.Red,
                s.LevelUpMilestones.Exists(m => m.State == 1), WelfareSpec.Online.LevelHeaderY, false, WelfareClaim(LevelPart, s.LevelUpMilestones));
            RectTransform row = CardRow(c, "LevelUpCards", WelfareSpec.Online.RowX, WelfareSpec.Online.LevelRowY, WelfareSpec.Online.RowW,
                WelfareSpec.Online.RowH, WelfareSpec.Online.RowPad + WelfareSpec.Online.LevelStep * s.LevelUpMilestones.Count);
            for (int i = 0; i < s.LevelUpMilestones.Count; i++)
            {
                HudState.Milestone m = s.LevelUpMilestones[i];
                GiftCard(row, "Card " + i, m, "Lv." + m.Need, false, WelfareSpec.Online.LevelX + WelfareSpec.Online.LevelStep * i, WelfareSpec.Online.LevelY,
                    WelfareSpec.Online.LevelW, WelfareSpec.Online.LevelH, WelfareSpec.Online.LevelCellTop);
            }
            FocusRow(row, s.LevelUpMilestones, WelfareSpec.Online.LevelX, WelfareSpec.Online.LevelStep, WelfareSpec.Online.LevelW);
            SectionHeader(c, "Online", L.T("welfare.online.title"), true, L.F("welfare.online.today", ("minutes", s.OnlineMinutes)), null, WelfareSpec.Button.Plum,
                s.OnlineMilestones.Exists(m => m.State == 1), WelfareSpec.Online.OnlineHeaderY, false, WelfareClaim(OnlinePart, s.OnlineMilestones));
            row = CardRow(c, "OnlineCards", WelfareSpec.Online.RowX, WelfareSpec.Online.OnlineRowY, WelfareSpec.Online.RowW, WelfareSpec.Online.RowH,
                WelfareSpec.Online.RowPad + WelfareSpec.Online.OnlineStep * s.OnlineMilestones.Count);
            for (int i = 0; i < s.OnlineMilestones.Count; i++)
            {
                HudState.Milestone m = s.OnlineMilestones[i];
                GiftCard(row, "Card " + i, m, m.Need + "'", false, WelfareSpec.Online.OnlineX + WelfareSpec.Online.OnlineStep * i, WelfareSpec.Online.OnlineY,
                    WelfareSpec.Online.OnlineW, WelfareSpec.Online.OnlineH, WelfareSpec.Online.OnlineCellTop);
            }
            FocusRow(row, s.OnlineMilestones, WelfareSpec.Online.OnlineX, WelfareSpec.Online.OnlineStep, WelfareSpec.Online.OnlineW);
            int maxNeed = 0; foreach (HudState.Milestone m in s.OnlineMilestones) maxNeed = Mathf.Max(maxNeed, m.Need);
            if (maxNeed > 0)
                HudUi.Txt(c, "OnlineBar", L.F("welfare.online.bar", ("done", Mathf.Min(s.OnlineMinutes, maxNeed)), ("max", maxNeed)), WelfareSpec.Online.BarSize, Color.white, true,
                    TextAnchor.MiddleCenter, WelfareSpec.Online.BarX, WelfareSpec.Online.BarY - WelfareSpec.Scroll.y - WelfareSpec.Online.BarRise,
                    WelfareSpec.Online.BarW, WelfareSpec.Online.BarH, Edge.TL, HudFontSpec.Outline, Color.black);
        }

        void WelfareThanks(RectTransform page, HudState s)
        {
            RectTransform c = WelfareScroll(page, WelfareSpec.Thanks.ScrollH);
            bool reached = s.RechargeMilestones.Exists(m => m.State > 0);
            SectionHeader(c, "Recharge", L.T("welfare.thanks.recharge_title"), false, L.F("welfare.thanks.recharged", ("amount", Dots(s.RechargeTotal))),
                reached ? null : L.T("welfare.thanks.not_reached"), WelfareSpec.Button.Red,
                s.RechargeMilestones.Exists(m => m.State == 1), WelfareSpec.Thanks.RechargeHeaderY, true);
            RectTransform row = CardRow(c, "RechargeCards", WelfareSpec.Thanks.RowX, WelfareSpec.Thanks.RechargeRowY, WelfareSpec.Thanks.RowW,
                WelfareSpec.Thanks.RowH, WelfareSpec.Thanks.RowPad + WelfareSpec.Thanks.CardStep * s.RechargeMilestones.Count);
            for (int i = 0; i < s.RechargeMilestones.Count; i++)
                GiftCard(row, "Card " + i, s.RechargeMilestones[i], Dots(s.RechargeMilestones[i].Need), false,
                    WelfareSpec.Thanks.CardX + WelfareSpec.Thanks.CardStep * i, WelfareSpec.Thanks.CardY, WelfareSpec.Thanks.CardW, WelfareSpec.Thanks.CardH,
                    WelfareSpec.Thanks.CellTop, true);
            SectionHeader(c, "Spend", L.T("welfare.thanks.spend_title"), false, L.F("welfare.thanks.spent", ("amount", Dots(s.SpendTotal))), null,
                WelfareSpec.Button.Red,
                s.SpendMilestones.Exists(m => m.State == 1), WelfareSpec.Thanks.SpendHeaderY, true);
            row = CardRow(c, "SpendCards", WelfareSpec.Thanks.RowX, WelfareSpec.Thanks.SpendRowY, WelfareSpec.Thanks.RowW, WelfareSpec.Thanks.RowH,
                WelfareSpec.Thanks.RowPad + WelfareSpec.Thanks.CardStep * s.SpendMilestones.Count);
            for (int i = 0; i < s.SpendMilestones.Count; i++)
                GiftCard(row, "Card " + i, s.SpendMilestones[i], Dots(s.SpendMilestones[i].Need), false,
                    WelfareSpec.Thanks.CardX + WelfareSpec.Thanks.CardStep * i, WelfareSpec.Thanks.CardY, WelfareSpec.Thanks.CardW, WelfareSpec.Thanks.CardH,
                    WelfareSpec.Thanks.CellTop, true);
        }

        void WelfareGroupBuy(RectTransform page, HudState s)
        {
            int packs = s.GroupPacks.Count;
            RectTransform c = WelfareScroll(page, WelfareSpec.GroupBuy.ScrollTop + WelfareSpec.GroupBuy.PackStep * Mathf.Max(1, packs));
            string until = string.IsNullOrEmpty(s.GroupBuyUntil) ? L.T("welfare.group_buy.closed") : L.F("welfare.group_buy.until", ("date", s.GroupBuyUntil));
            HudUi.Txt(c, "Until", until, WelfareSpec.GroupBuy.UntilSize, GiftInk, true, TextAnchor.MiddleLeft, WelfareSpec.GroupBuy.Until);
            HudUi.Txt(c, "Hint", L.T("welfare.group_buy.hint"), WelfareSpec.GroupBuy.HintSize, GiftAccent, true, TextAnchor.MiddleRight,
                WelfareSpec.GroupBuy.Hint);
            int max = 1;
            foreach (HudState.GroupPack p in s.GroupPacks)
                foreach (HudState.Milestone m in p.Milestones) max = Mathf.Max(max, m.Need);
            Image track = HudUi.Nine(c, "BarTrack", WelfareSpec.GroupBuy.BarTrack, WelfareSpec.GroupBuy.TrackSlice, WelfareSpec.GroupBuy.Track);
            float frac = Mathf.Clamp01(s.GroupBuyers / (float)max);
            if (frac > 0)
                HudUi.Nine(track.transform, "Fill", WelfareSpec.GroupBuy.BarFill, WelfareSpec.GroupBuy.FillSlice, WelfareSpec.GroupBuy.FillX,
                    WelfareSpec.GroupBuy.FillY, Mathf.Max(WelfareSpec.GroupBuy.FillMinW, WelfareSpec.GroupBuy.FillW * frac), WelfareSpec.GroupBuy.FillH);
            HudUi.Txt(track.transform, "Text", s.GroupBuyers + "/" + max, WelfareSpec.GroupBuy.BarTextSize, Color.white, true, TextAnchor.MiddleCenter,
                WelfareSpec.GroupBuy.BarText, Edge.TL, HudFontSpec.Outline, Color.black);
            HudUi.Img(c, "Medal", WelfareSpec.GroupBuy.Medal, WelfareSpec.GroupBuy.MedalRect);
            for (int pi = 0; pi < packs; pi++)
            {
                HudState.GroupPack pack = s.GroupPacks[pi];
                float top = WelfareSpec.GroupBuy.PackTop + WelfareSpec.GroupBuy.PackStep * pi;
                Image plate = HudUi.Img(c, $"Pack {pi} Label", WelfareSpec.Header.Gold, WelfareSpec.Header.PlateX, top, WelfareSpec.Header.PlateW,
                    WelfareSpec.Header.PlateH);
                HudUi.Txt(plate.transform, "Text", pack.Name + ":", WelfareSpec.Header.TextSize, GiftInk, true, TextAnchor.MiddleCenter, 0, 0,
                    WelfareSpec.Header.PlateW, WelfareSpec.Header.PlateH);
                RectTransform row = CardRow(c, $"Pack {pi} Cards", WelfareSpec.GroupBuy.RowX, top + WelfareSpec.GroupBuy.RowDy, WelfareSpec.GroupBuy.RowW,
                    WelfareSpec.GroupBuy.RowH, WelfareSpec.GroupBuy.RowPad + WelfareSpec.GroupBuy.CardStep * pack.Milestones.Count);
                Image card = HudUi.Img(row, "Pack", pi % 2 == 0 ? WelfareSpec.GroupBuy.PackGold : WelfareSpec.GroupBuy.PackPlum, WelfareSpec.GroupBuy.Pack);
                HudUi.Txt(card.transform, "Name", pack.Name, WelfareSpec.GroupBuy.PackNameSize, GiftCream, true, TextAnchor.MiddleCenter,
                    WelfareSpec.GroupBuy.PackName, Edge.TL, HudFontSpec.Outline, Color.black);
                for (int r = 0; r < pack.Rewards.Count && r < WelfareSpec.GroupBuy.MaxPackRewards; r++)
                    GiftCell(card.transform, "Reward " + r, pack.Rewards[r], false, WelfareSpec.GroupBuy.PackCellX + WelfareSpec.Card.CellStep * r,
                        WelfareSpec.GroupBuy.PackCellY);
                bool open = !string.IsNullOrEmpty(s.GroupBuyUntil);
                Transform host = page;
                GiftBtn(card.transform, pack.Unlocked ? L.T("welfare.group_buy.buy_more") : L.T("welfare.group_buy.unlock"), open, WelfareSpec.GroupBuy.PackButton, () => UiKit.Toast(host, Offline));
                for (int i = 0; i < pack.Milestones.Count; i++)
                {
                    HudState.Milestone m = pack.Milestones[i];
                    GiftCard(row, "Card " + i, m, m.Need.ToString(), !pack.Unlocked, WelfareSpec.GroupBuy.CardX + WelfareSpec.GroupBuy.CardStep * i,
                        WelfareSpec.GroupBuy.CardY, WelfareSpec.GroupBuy.CardW, WelfareSpec.GroupBuy.CardH, WelfareSpec.GroupBuy.CellTop);
                }
            }
        }

        // docs/app/hud-windows.md#giftcode-nhập-mã
        void WelfareGiftcode(RectTransform page, HudState s)
        {
            HudUi.Nine(page, "Left", WelfareSpec.Trough, WelfareSpec.TroughSlice, WelfareSpec.Giftcode.Left);
            HudUi.Nine(page, "Right", WelfareSpec.Trough, WelfareSpec.TroughSlice, WelfareSpec.Giftcode.Right);
            HudUi.Img(page, "Ticket", WelfareSpec.Giftcode.Ticket, WelfareSpec.Giftcode.TicketRect);
            HudUi.Txt(page, "Prompt", L.T("welfare.giftcode.prompt"), WelfareSpec.Giftcode.PromptSize, GiftInk, true, TextAnchor.MiddleCenter,
                WelfareSpec.Giftcode.Prompt);
            Image box = HudUi.Nine(page, "InputBg", WelfareSpec.Giftcode.Input, WelfareSpec.TroughSlice, WelfareSpec.Giftcode.InputBg);
            var style = new InputStyle
            {
                Sprite = null,
                Background = new Color(0, 0, 0, 0),
                Font = HudUi.Art != null ? HudUi.Art.body : null,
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
            HudUi.Put((RectTransform)input.transform, WelfareSpec.Giftcode.InputRect);
            HudUi.Txt(page, "Warn1", L.T("welfare.giftcode.warn_line1"), WelfareSpec.Giftcode.NoteSize, GiftAccent, true, TextAnchor.MiddleCenter,
                WelfareSpec.Giftcode.Warn1);
            HudUi.Txt(page, "Warn2", L.T("welfare.giftcode.warn_line2"), WelfareSpec.Giftcode.NoteSize, GiftAccent, true, TextAnchor.MiddleCenter,
                WelfareSpec.Giftcode.Warn2);
            Text mail = HudUi.Txt(page, "Mail", L.T("welfare.giftcode.mail_note"), WelfareSpec.Giftcode.NoteSize, GiftMuted, true,
                TextAnchor.MiddleCenter, WelfareSpec.Giftcode.Mail);
            // Lời kết quả thay dòng trên, cùng chữ, lùi 12 mỗi bên và xuống dòng khi dài (sqn.draw).
            Text message = HudUi.Para(page, "Message", "", WelfareSpec.Giftcode.NoteSize, GiftMuted, true, TextAnchor.UpperCenter,
                WelfareSpec.Giftcode.Message);
            GiftCodeBox gift = s.Gift;
            Button confirm = GiftBtn(page, L.T("common.button.confirm"), true, WelfareSpec.Giftcode.Confirm,
                () => gift.Submit(input.text, code => _hud.GiftHandler != null ? _hud.GiftHandler(code) : GiftCodeSpec.NotConnected));
            GiftCodeView view = input.gameObject.AddComponent<GiftCodeView>(); // trên ô (trang giữ qua các tab, ô thì không)
            (view.box, view.input, view.mail, view.message, view.confirm) = (gift, input, mail, message, confirm);
            view.Sync();

            Image plate = HudUi.Img(page, "ListHeader", WelfareSpec.Header.Gold, WelfareSpec.Giftcode.ListHeader);
            HudUi.Txt(plate.transform, "Text", L.T("welfare.giftcode.list"), WelfareSpec.Giftcode.ListHeaderSize, GiftInk, true, TextAnchor.MiddleCenter, 0, 0,
                WelfareSpec.Giftcode.ListHeader.width, WelfareSpec.Giftcode.ListHeader.height);
            if (s.GiftCodes.Count == 0)
                HudUi.Txt(page, "Empty", L.T("welfare.giftcode.empty"), WelfareSpec.Giftcode.EmptySize, GiftMuted, false, TextAnchor.MiddleCenter,
                    WelfareSpec.Giftcode.Empty);
            for (int i = 0; i < s.GiftCodes.Count && i < WelfareSpec.Giftcode.MaxCodes; i++)
            {
                HudState.GiftCode code = s.GiftCodes[i];
                float y = WelfareSpec.Giftcode.CodeY + WelfareSpec.Giftcode.CodeStep * i;
                Image row = HudUi.Nine(page, "Code " + i, code.Used ? WelfareSpec.Giftcode.RowDim : WelfareSpec.Giftcode.Row, WelfareSpec.TroughSlice,
                    WelfareSpec.Giftcode.RowX, y, WelfareSpec.Giftcode.RowW, WelfareSpec.Giftcode.RowH);
                Color ink = code.Used ? GiftGray : GiftInk;
                HudUi.Txt(row.transform, "Code", code.Code, WelfareSpec.Giftcode.CodeSize, ink, true, TextAnchor.MiddleLeft, WelfareSpec.Giftcode.Code);
                HudUi.Txt(row.transform, "Note", code.Note, WelfareSpec.Giftcode.NoteSize, ink, true, TextAnchor.MiddleLeft, WelfareSpec.Giftcode.Note);
                if (code.Used)
                    HudUi.Txt(row.transform, "Used", L.T("welfare.giftcode.used"), WelfareSpec.Giftcode.NoteSize, GiftGray, true, TextAnchor.MiddleRight, WelfareSpec.Giftcode.Used);
            }
        }
    }

    /// <summary>Tab Giftcode đang mở: vẽ theo <see cref="GiftCodeBox"/> mỗi khung hình (lời kết quả, nút mờ khi chờ hay còn
    /// khoá, xoá ô khi nhập được) và trừ thời gian khoá nút như <c>sqn.act</c>.</summary>
    sealed class GiftCodeView : MonoBehaviour
    {
        public GiftCodeBox box;
        public InputField input;
        public Text mail, message;
        public Button confirm;
        int _cleared;
        static readonly Color Ok = UiColor.Of(GiftCodeSpec.OkInk), Error = UiColor.Of(GiftCodeSpec.ErrorInk);

        void Awake() => _cleared = -1;

        void Update()
        {
            box?.Tick(GameClock.UnscaledDeltaTime);
            Sync();
        }

        public void Sync()
        {
            if (box == null) return;
            if (_cleared < 0) _cleared = box.Cleared;
            if (box.Cleared != _cleared && input != null) input.text = "";
            _cleared = box.Cleared;
            bool shown = box.Message.Length > 0;
            if (mail != null) mail.enabled = !shown;
            if (message != null)
            {
                message.text = box.Message;
                message.color = box.Ok ? Ok : Error;
            }
            // Nút mờ như GiftBtn dim; vẫn bấm được vì sqn.f tự bỏ qua khi đang chờ (GiftCodeBox.Submit).
            if (confirm != null && confirm.targetGraphic != null)
                confirm.targetGraphic.color = box.CanPress ? Color.white : HudColorSpec.Gdx.Gray;
        }
    }
}
