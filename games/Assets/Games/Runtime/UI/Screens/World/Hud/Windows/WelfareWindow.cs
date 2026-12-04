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
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed partial class WelfareWindow : HudWindowBase
    {
        public WelfareWindow(HudWindows host) : base(host) { }

        public void Open()
        {
            HudState s = Hud.State;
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
                w = UiKit.Node(root, "Window", 0, 0, sw, sh);
                frameRect = WelfarePortrait.Frame(sw, sh);
                plateRect = WelfarePortrait.Plate(sw);
                titleRect = new Rect(0, WelfarePortrait.TitleMid - WelfarePortrait.PlateTop - WelfarePortrait.TitleH / 2, plateRect.width, WelfarePortrait.TitleH);
                closeRect = WelfarePortrait.Close(sw);
            }
            else
            {
                RectTransform fit = UiKit.Fill(root, "Fit");
                fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
                w = UiKit.Node(fit, "Window", CheckinWindowSpec.Box, Edge.C);
            }
            Image frame = UiKit.Nine(w, "Frame", HudWelfareSpec.Frame, portrait ? WelfarePortrait.FrameSlice : HudWelfareSpec.FrameSlice, frameRect);
            frame.raycastTarget = true;
            Image plate = UiKit.Img(w, "TitlePlate", HudWelfareSpec.TitlePlum, plateRect);
            Text title = UiKit.Txt(plate.transform, "Title", L.T("welfare.title.checkin"), TextStyle.Heading(CheckinWindowSpec.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), titleRect);
            Image close = UiKit.Img(w, "Close", HudWelfareSpec.Close, closeRect);
            UiKit.Click(close, Close);

            RectTransform page = portrait ? WelfarePortraitPage(w, sw, sh) : UiKit.Node(w, "Page", CheckinWindowSpec.Page);
            string[] names =
            {
                L.T("welfare.tab.online"), L.T("welfare.tab.thanks"), L.T("welfare.tab.group_buy"), L.T("welfare.tab.checkin"),
                L.T("welfare.tab.giftcode"), L.T("welfare.tab.first_charge"),
            };
            string[] icons = CheckinWindowSpec.TabIcons;
            TabStrip tabs = null;
            var tabViews = new TabView[CheckinWindowSpec.TabCount];
            int shown = -1;
            void Show(int k, bool refill)
            {
                // Vẽ lại vì dữ liệu server đổi: giữ chỗ cuộn dọc của trang (lịch Điểm danh nằm dưới phần cuộn).
                ScrollRect old = refill ? _pageScroll : null;
                float keep = old != null ? old.verticalNormalizedPosition : 1;
                // Ra khỏi trang ngay; test EditMode, UiMock huỷ ngay.
                page.ClearChildren(detach: true, immediateOutsidePlay: true);
                _pageScroll = null;
                _bindPage = null;
                shown = k;
                title.text = WelfareTitle(k, names, title.transform.parent);
                tabs.Select(k);
                if (k == CheckinWindowSpec.CheckinTab && portrait) CheckinPortrait(page, s, WelfareCheckIn(page));
                else if (k == CheckinWindowSpec.CheckinTab) Checkin(page, s, WelfareCheckIn(page));
                else if (portrait) WelfareTabPortrait(k, page, s, Hud.Character != null ? Hud.Character.level : 0);
                else WelfareTab(k, page, s, Hud.Character != null ? Hud.Character.level : 0);
                if (old != null && _pageScroll != null)
                {
                    Canvas.ForceUpdateCanvases();
                    _pageScroll.verticalNormalizedPosition = keep;
                }
                // Hiện tab Online hay Điểm danh thì xin tiến độ (sqc.a(I,Z) 0x2eca7d4 gọi sqab.b(); sql.b() → sqy.b() → c2s/1239).
                if (!refill && (k == CheckinWindowSpec.CheckinTab || k == OnlineTab)) Hud.WelfareOpened();
            }
            Image MakeTab(int i, Action click)
            {
                Image tab = UiKit.Img(w, names[i], i == CheckinWindowSpec.CheckinTab ? CheckinWindowSpec.TabOn : CheckinWindowSpec.Tab, CheckinWindowSpec.TabX,
                    CheckinWindowSpec.TabY + CheckinWindowSpec.TabStep * i, CheckinWindowSpec.TabW, CheckinWindowSpec.TabH);
                TabView view = tabViews[i] = new TabView { Tab = tab };
                view.Icon = UiKit.Img(tab.transform, "Icon", icons[i], CheckinWindowSpec.TabIcon);
                view.Label = UiKit.Txt(tab.transform, "Label", names[i], TextStyle.Heading(CheckinWindowSpec.TabLabelSize, Color.white, TextAnchor.MiddleCenter), CheckinWindowSpec.TabLabel);
                if (portrait) WelfarePortraitTab(view, i, i == CheckinWindowSpec.CheckinTab, sw);
                UiKit.Click(tab, click);
                return tab;
            }
            void PaintTab(Image tab, int j, bool on)
            {
                tab.sprite = HudArt.Current != null ? HudArt.Current.Get(on ? CheckinWindowSpec.TabOn : CheckinWindowSpec.Tab) : null;
                if (portrait) WelfarePortraitTab(tabViews[j], j, on, sw);
                WelfareTabLabel(tabViews[j].Label, on);
            }
            tabs = new TabStrip(CheckinWindowSpec.TabCount, MakeTab, PaintTab, k => Show(k, false), selectOnClick: false);
            // Chưa có nạp (TopUpState.Enabled): ẩn tab "Nạp đầu", tab cuối nên các tab khác không dời.
            tabs[CheckinWindowSpec.FirstChargeTab].gameObject.SetActive(s.TopUp.Enabled);
            GameObject dot;
            if (portrait)
            {
                // sqf.c(Batch): tab có chấm (sqc.a(I)Z) vẽ ảnh sqk.H 18 × 18 ở (mép phải ô tab đang vẽ − 20, đỉnh hàng + 2). Bản làm lại có
                // một cờ chấm (s2c/1279), đặt ở tab Điểm danh.
                TabView view = tabViews[CheckinWindowSpec.CheckinTab];
                view.Dot = UiKit.Img(view.Tab.transform, "Dot", HudClusterSpec.BadgeDot, 0, 0, WelfarePortrait.DotSize, WelfarePortrait.DotSize);
                dot = view.Dot.gameObject;
                WelfarePortraitTab(view, CheckinWindowSpec.CheckinTab, true, sw);
            }
            else dot = UiKit.Img(w, "Dot", HudClusterSpec.BadgeDot, CheckinWindowSpec.DotRect).gameObject;
            dot.SetActive(s.Welfare.Dot);
            _refill = () =>
            {
                dot.SetActive(s.Welfare.Dot);
                // Chỉ tab có dữ liệu Phúc lợi của server; tab Giftcode đang gõ dở thì không đụng tới. Trang cập nhật tại chỗ (giữ node,
                // chỗ cuộn dọc và ngang); trang không ghi cách cập nhật thì dựng lại như trước.
                if (shown != CheckinWindowSpec.CheckinTab && shown != OnlineTab) return;
                if (_bindPage != null) _bindPage();
                else Show(shown, true);
            };
            Show(CheckinWindowSpec.CheckinTab, false);
        }

        const int OnlineTab = 0;

        /// <summary>Vùng cuộn của trang (khung trang ngang 922 rộng). Khi dọc kéo cao bằng ScrollPane dọc chia tỉ lệ thu trang.</summary>
        Rect _welfareScroll = WelfareSpec.Scroll;

        /// <summary>Phần cuộn (con <c>Scroll</c>) của trang đang hiện; null khi trang không có (Giftcode, Nạp đầu).</summary>
        ScrollRect _pageScroll;

        /// <summary>Cập nhật trang đang hiện tại chỗ theo <see cref="HudState"/> (Điểm danh, Online); null khi trang không có.</summary>
        Action _bindPage;

        /// <summary>Ô tab bên trái: nền, icon, chữ; chấm đỏ chỉ ở tab Điểm danh khi dọc.</summary>
        sealed class TabView
        {
            public Image Tab, Icon, Dot;
            public Text Label;
        }

        /// <summary>Đặt tab Phúc lợi khi dọc: ô, icon, chữ theo sqf.c(Batch) (docs/remake/portrait-mode.md#phúc-lợi).</summary>
        static void WelfarePortraitTab(TabView tab, int i, bool on, float stageW)
        {
            Rect r = WelfarePortrait.Tab(i, stageW), at = on ? WelfarePortrait.On(r) : r;
            UiKit.Put(tab.Tab.rectTransform, Edge.TL, at.x, at.y, at.width, at.height);
            float dx = r.x - at.x, dy = r.y - at.y;
            if (tab.Icon != null)
                UiKit.Put(tab.Icon.rectTransform, Edge.TL, dx + WelfarePortrait.IconDx, dy + (on ? WelfarePortrait.IconOnDy : WelfarePortrait.IconDy), WelfarePortrait.IconSize,
                    WelfarePortrait.IconSize);
            if (tab.Dot != null)
                UiKit.Put(tab.Dot.rectTransform, Edge.TL, at.width - WelfarePortrait.DotRight, dy + WelfarePortrait.DotDy, WelfarePortrait.DotSize, WelfarePortrait.DotSize);
            if (tab.Label != null)
                UiKit.Put(tab.Label.rectTransform, Edge.TL, dx + WelfarePortrait.LabelDx - WelfarePortrait.LabelW / 2, dy + WelfarePortrait.LabelDy - WelfarePortrait.LabelH / 2,
                    WelfarePortrait.LabelW, WelfarePortrait.LabelH);
        }

        /// <summary>Trang khi dọc: nằm trong ScrollPane (22, 240) (W − 44) × (H − 266) của sqf.d(FF), cắt theo khung đó, tỉ lệ 1. Gốc trang
        /// lùi lên 46 để vùng cuộn của trang (y 46) trùng đỉnh ScrollPane. Mỗi tab dựng bố cục dọc riêng (<see cref="CheckinPortrait"/>,
        /// <see cref="WelfareTabPortrait"/>).</summary>
        RectTransform WelfarePortraitPage(RectTransform w, float sw, float sh)
        {
            Rect view = WelfarePortrait.View(CheckinWindowSpec.TabCount, sw, sh);
            RectTransform clip = UiKit.Node(w, "PageClip", view);
            clip.gameObject.AddComponent<RectMask2D>();
            _welfareScroll = new Rect(WelfareSpec.Scroll.x, WelfareSpec.Scroll.y, WelfareSpec.Scroll.width, view.height);
            _welfarePageW = view.width;
            return UiKit.Node(clip, "Page", 0, -WelfareSpec.Scroll.y, CheckinWindowSpec.Page.width, WelfareSpec.Scroll.y + view.height);
        }

        // docs/remake/portrait-mode.md#phúc-lợi: trang Điểm danh khi dọc (com.g.g.sql giả lập, HudCheckinSpec.Portrait).
        void CheckinPortrait(RectTransform page, HudState s, Action checkIn)
        {
            Rect view = new Rect(0, _welfareScroll.y, CheckinP.W, _welfareScroll.height);
            RectTransform c = Scroll(page, "Scroll", view, out _pageScroll);
            ContentHeight(c, Mathf.Max(view.height, CheckinP.ContentH));
            void Trough(string name, Rect r) => UiKit.Nine(c, name, WelfareSpec.Trough, CheckinP.TroughSlice, r);
            Text Plate(string name, string text, float y)
            {
                float x = (CheckinP.W - CheckinP.LabelW) / 2;
                Image plate = UiKit.Nine(c, name, WelfareSpec.Header.Gold, CheckinP.LabelSlice, x, y, CheckinP.LabelW, CheckinP.LabelH);
                return UiKit.Txt(plate.transform, "Text", text, TextStyle.Heading(WelfareSpec.Header.TextSize, GiftInk, TextAnchor.MiddleCenter), 0, 0, CheckinP.LabelW, CheckinP.LabelH);
            }
            Text Say(string name, string text, float size, Color color, TextAnchor align, float x, float mid, float outline = 0)
            {
                const float tw = WelfareSpec.Calendar.TextW, th = WelfareSpec.Calendar.TextH;
                float left = align == TextAnchor.MiddleLeft ? x : x - tw / 2;
                return UiKit.Txt(c, name, text, TextStyle.Heading(size, color, align).Outlined(outline), left, mid - th / 2, tw, th);
            }

            Trough("Calendar", CheckinP.Calendar);
            Trough("TodayBox", CheckinP.Today);
            Trough("MonthBox", CheckinP.Month);

            Plate("TodayLabel", L.T("welfare.checkin.today"), CheckinP.Today.y + CheckinP.LabelInset);
            Rect card = CheckinP.DayCard;
            var dayCard = new HudRun(c, () => s.Welfare.CheckedIn, () => UiKit.Img(c, "DayCard", s.Welfare.CheckedIn ? WelfareSpec.Card.Done : WelfareSpec.Card.On, card));
            Text day = Say("Day", DayLine(s), WelfareSpec.Header.TextSize, GiftDark, TextAnchor.MiddleCenter, card.x + card.width / 2, CheckinP.DayTextMid);
            UiKit.Img(c, "Chest", HudCheckinSpec.Chest, CheckinP.Chest);
            Say("Can", L.T("welfare.checkin.can_claim"), HudCheckinSpec.CanSize, GiftAccent, TextAnchor.MiddleCenter, CheckinP.Can.x, CheckinP.Can.y);
            var cells = new List<HudRun>(WelfareSpec.Checkin.Rewards);
            for (int i = 0; i < WelfareSpec.Checkin.Rewards; i++)
            {
                int k = i;
                float x = CheckinP.CellX + CheckinP.CellStepX * (i % WelfareSpec.Checkin.Columns), y = CheckinP.CellY + CheckinP.CellStepY * (i / WelfareSpec.Checkin.Columns);
                cells.Add(new HudRun(c, () => RewardKey(k < s.Welfare.CheckinRewards.Count ? s.Welfare.CheckinRewards[k] : null), () =>
                {
                    if (k < s.Welfare.CheckinRewards.Count) GiftCell(c, "Reward " + k, s.Welfare.CheckinRewards[k], false, x, y, CheckinP.CellSize);
                    else Card(c, "Reward " + k, HudCommonSpec.RowCard, x, y, CheckinP.CellSize, CheckinP.CellSize);
                }));
            }
            var button = new HudRun(c, () => s.Welfare.CheckedIn, () => GiftBtn(c, CheckinLabel(s), s.Welfare.CheckedIn ? HudCheckinSpec.ButtonDisabled : WelfareSpec.Button.Yellow, false,
                CheckinP.Button.x, CheckinP.Button.y, CheckinP.Button.width, CheckinP.Button.height, checkIn));

            int goal = WelfareSpec.Calendar.MonthGoal, step = WelfareSpec.Calendar.MarkStep;
            Say("MonthTitle", L.T("welfare.checkin.month_goal"), WelfareSpec.Header.TextSize, GiftInk, TextAnchor.MiddleLeft, CheckinP.MonthTitle.x, CheckinP.MonthTitle.y);
            Rect bar = CheckinP.Bar;
            UiKit.Nine(c, "MonthBar", CheckinP.BarTrack, CheckinP.BarSlice, bar);
            float Fill() => (bar.width - 2 * CheckinP.FillInset) * Mathf.Clamp01((float)Calendar(s).Done / goal);
            var monthFill = new HudRun(c, () => Fill(), () =>
            {
                float fill = Fill();
                if (fill > 0) UiKit.Nine(c, "MonthFill", CheckinP.BarFill, CheckinP.FillSlice, bar.x + CheckinP.FillInset, bar.y + CheckinP.FillInset, fill, CheckinP.FillH);
            });
            Text barText = Say("MonthBarText", MonthBarLine(Calendar(s).Done), HudCheckinSpec.CanSize, Color.white, TextAnchor.MiddleCenter, bar.x + bar.width / 2, CheckinP.BarTextMid,
                HudFontSpec.Outline);
            monthFill.Before(barText.transform);
            for (int days = step; days <= goal; days += step)
            {
                bool big = days == goal;
                Rect r = CheckinP.ChestAt(days, goal, big);
                UiKit.Img(c, "Mark Chest " + days, big ? CheckinP.ChestBig : CheckinP.ChestSmall, r);
                Say("Mark " + days, L.F("welfare.checkin.mark_days", ("days", days)), HudCheckinSpec.CanSize, GiftBrown, TextAnchor.MiddleCenter, r.x + r.width / 2, CheckinP.MarkMid);
            }

            Text monthLabel = Plate("MonthLabel", MonthTitleLine(s), CheckinP.Calendar.y + CheckinP.LabelInset);
            IReadOnlyList<string> week = Weekdays;
            for (int k = 0; k < 7; k++)
                Say("Week " + k, week[k], HudCheckinSpec.CanSize, GiftBrown, TextAnchor.MiddleCenter, CheckinP.WeekX + CheckinP.DayStep * k, CheckinP.WeekMid);
            var dayCells = new HudRun(c, () => CalendarKey(s), () =>
            {
                foreach (CheckinDay d in Calendar(s).Days)
                {
                    int n = d.Day;
                    float x = CheckinP.DayX + CheckinP.DayStep * d.Column, y = CheckinP.DayY + CheckinP.DayStep * d.Row;
                    UiKit.Nine(c, "Cell " + n, d.Today ? CheckinP.TodayArt : d.Missed ? CheckinP.MissedArt : CheckinP.CellArt, CheckinP.CellSlice, x, y, CheckinP.DaySize,
                        CheckinP.DaySize);
                    Say("Day " + n, n.ToString(), HudCheckinSpec.CanSize, d.Missed ? GiftGray : GiftInk, TextAnchor.MiddleLeft, x + CheckinP.DayTextDx,
                        y + CheckinP.DayTextDy);
                    if (d.Checked)
                        UiKit.Img(c, "Check " + n, CheckinP.Check, x + CheckinP.CheckDx, y + CheckinP.CheckDx, CheckinP.CheckSize, CheckinP.CheckSize);
                }
            });
            Text summary = Say("Summary", SummaryLine(s, Calendar(s).Done), HudCheckinSpec.CanSize, GiftInk, TextAnchor.MiddleLeft, CheckinP.Summary.x,
                CheckinP.Summary.y);
            dayCells.Before(summary.transform);
            _bindPage = () =>
            {
                dayCard.Refresh();
                day.text = DayLine(s);
                foreach (HudRun cell in cells) cell.Refresh();
                button.Refresh();
                monthFill.Refresh();
                int done = Calendar(s).Done;
                barText.text = MonthBarLine(done);
                monthLabel.text = MonthTitleLine(s);
                dayCells.Refresh();
                summary.text = SummaryLine(s, done);
            };
        }

        /// <summary>Phần của WelfareClaim (game-server/docs/rules/welfare.md#gói): 2 Quà thăng cấp (<c>LEVEL_UP</c>), 3 Quà online
        /// (<c>ONLINE_DAILY</c>).</summary>
        const int LevelPart = 2, OnlinePart = 3;
        Action _refill;

        /// <summary>Bảng hay chấm đỏ Phúc lợi vừa đổi (gói của server): cập nhật cửa sổ Phúc lợi đang mở tại chỗ (<see cref="Bind"/>).</summary>
        public void Changed() => Bind();

        /// <summary>Chấm đỏ, trang Điểm danh / Online đang hiện cập nhật tại chỗ: giữ tab, chỗ cuộn, node không đổi (ô, nút chỉ dựng lại
        /// khi thứ nó vẽ đổi).</summary>
        protected internal override void Bind()
        {
            if (Current == "Welfare") _refill?.Invoke();
        }

        /// <summary>Nút Điểm danh. Online: gửi WelfareCheckIn theo <see cref="WelfareBox.CheckIn"/>; Offline: không làm gì như trước.</summary>
        Action WelfareCheckIn(Transform host)
        {
            IWelfareHandler h = Hud.WelfareHandler;
            if (h == null) return null;
            HudState s = Hud.State;
            return () =>
            {
                string error = s.Welfare.Box.CheckIn(s.Welfare.Loaded, s.Welfare.CheckedIn, h.CheckIn);
                if (!string.IsNullOrEmpty(error)) UiKit.Toast(host, error);
            };
        }

        /// <summary>Nút Nhận quà của phần <paramref name="part"/>. Online: <see cref="WelfareBox.Claim"/>; Offline (null): báo như trước.</summary>
        Func<string> WelfareClaim(int part, List<WelfareState.Milestone> list)
        {
            IWelfareHandler h = Hud.WelfareHandler;
            if (h == null) return null;
            HudState s = Hud.State;
            return () =>
            {
                var rows = new List<(long, int)>(list.Count);
                foreach (WelfareState.Milestone m in list) rows.Add((m.Id, m.State));
                return s.Welfare.Box.Claim(part, s.Welfare.Loaded, rows, h.Claim);
            };
        }

        void Checkin(RectTransform page, HudState s, Action checkIn)
        {
            page = CheckinScroll(page);
            UiKit.Nine(page, "Trough", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, HudCheckinSpec.TroughRect);
            Image label = UiKit.Img(page, "Today", HudWelfareSpec.Header.Gold, HudCheckinSpec.Today);
            UiKit.Txt(label.transform, "Text", L.T("welfare.checkin.today"), TextStyle.Heading(HudCheckinSpec.TitleSize, UiColor.Of(Palette.Gift.Ink), TextAnchor.MiddleCenter),
                HudCheckinSpec.TodayText);
            var dayCard = new HudRun(page, () => s.Welfare.CheckedIn,
                () => UiKit.Img(page, "DayCard", s.Welfare.CheckedIn ? HudWelfareSpec.Card.Done : HudWelfareSpec.Card.On, HudCheckinSpec.DayCard));
            Text day = UiKit.Txt(page, "Day", DayLine(s), TextStyle.Heading(HudCheckinSpec.TitleSize, UiColor.Of(Palette.Gift.Dark), TextAnchor.MiddleCenter),
                HudCheckinSpec.Day);
            UiKit.Img(page, "Chest", HudCheckinSpec.Chest, HudCheckinSpec.ChestRect);
            UiKit.Txt(page, "Can", L.T("welfare.checkin.can_claim"), TextStyle.Heading(HudCheckinSpec.CanSize, UiColor.Of(Palette.Gift.Accent), TextAnchor.MiddleCenter),
                HudCheckinSpec.Can);
            List<HudRun> cells = CheckinCells(page, s);
            Rect b = HudCheckinSpec.ButtonRect;
            var button = new HudRun(page, () => s.Welfare.CheckedIn, () => GiftBtn(page, CheckinLabel(s), s.Welfare.CheckedIn ? HudCheckinSpec.ButtonDisabled : HudWelfareSpec.Button.Yellow, false,
                b.x, b.y, b.width, b.height, checkIn));
            UiKit.Nine(page, "Month", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, HudCheckinSpec.Month);
            UiKit.Txt(page, "MonthLabel", L.T("welfare.checkin.month_goal"), TextStyle.Heading(HudCheckinSpec.TitleSize, UiColor.Of(Palette.Gift.Ink), TextAnchor.MiddleLeft),
                HudCheckinSpec.MonthLabel);
            Action month = CheckinMonth(page, s);
            _bindPage = () =>
            {
                dayCard.Refresh();
                day.text = DayLine(s);
                foreach (HudRun cell in cells) cell.Refresh();
                button.Refresh();
                month();
            };
        }

        static string DayLine(HudState s) => L.F("welfare.checkin.day", ("day", s.Welfare.CheckinDay));

        static string CheckinLabel(HudState s) => s.Welfare.CheckedIn ? L.T("welfare.checkin.done") : L.T("welfare.checkin.button");

        static string MonthTitleLine(HudState s) => L.F("welfare.checkin.month_title", ("month", s.Welfare.CheckinMonth), ("year", s.Welfare.CheckinYear));

        static string SummaryLine(HudState s, int done) => L.F("welfare.checkin.summary", ("done", done), ("days", s.Welfare.CheckinDaysInMonth));

        /// <summary>Khoá của ô quà (<see cref="GiftCell"/>): null khi không có quà.</summary>
        static object RewardKey(WelfareState.Reward r) => r == null ? null : (object)(r.Icon, r.ItemId, r.Quantity, r.Name, r.Locked);

        /// <summary>Khoá của thẻ mốc (<see cref="GiftCard"/>, <c>PortraitCard</c>): trạng thái, mốc, ghi chú, các ô quà.</summary>
        static string MilestoneKey(WelfareState.Milestone m)
        {
            var key = new System.Text.StringBuilder();
            key.Append(m.State).Append('|').Append(m.Need).Append('|').Append(m.Note);
            foreach (WelfareState.Reward r in m.Rewards) key.Append('|').Append(RewardKey(r));
            return key.ToString();
        }

        /// <summary>Khoá của lịch tháng: đủ để vẽ lại ngày (<see cref="CheckinCalendar"/>).</summary>
        static object CalendarKey(HudState s) => (s.Welfare.CheckinYear, s.Welfare.CheckinMonth, s.Welfare.CheckinDaysInMonth, s.Welfare.CheckinMask, s.Welfare.CheckinDay);

        static readonly Color GiftMuted = UiColor.Of(Palette.Gift.Muted), GiftCream = UiColor.Of(Palette.Gift.Cream),
            GiftYellow = UiColor.Of(Palette.Gift.Yellow), GiftRed = UiColor.Of(Palette.Gift.Red),
            GiftBrown = UiColor.Of(Palette.Gift.Brown), GiftGray = UiColor.Of(Palette.Gift.Gray), GiftRust = UiColor.Of(Palette.Gift.Rust);

        static string WelfareTitle(int tab, string[] names, Transform plateHost = null)
        {
            if (plateHost != null && plateHost.GetComponent<Image>() is Image plate)
                UiKit.SetSprite(plate, tab == 0 ? WelfareSpec.TitleOrange : WelfareSpec.TitlePlum);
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

        static void WelfareTabLabel(Text t, bool active)
        {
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
                case 5: Host.FirstCharge(); break;
            }
        }

        static Image GiftCard(Transform parent, string name, WelfareState.Milestone m, string label, bool locked, float x, float y, float w, float h,
            float cellTop, bool goldLabel = false)
        {
            string key = locked ? WelfareSpec.Card.Lock : m.State == 2 ? WelfareSpec.Card.Done : m.State == 1 ? WelfareSpec.Card.On : WelfareSpec.Card.Off;
            Image card = UiKit.Img(parent, name, key, x, y, w, h);
            float ly = h * WelfareSpec.Card.LabelRatio;
            Color labelInk = !locked && m.State == 1 ? GiftDark : GiftCardInk;
            if (goldLabel)
            {
                UiKit.Txt(card.transform, "Label", label, TextStyle.Heading(WelfareSpec.Card.LabelSize, labelInk, TextAnchor.MiddleRight), 0, ly - WelfareSpec.Card.LabelRise,
                    w / 2 + WelfareSpec.Card.GoldLabelPad, WelfareSpec.Card.LabelH);
                UiKit.Img(card.transform, "Gold", HudCommonSpec.Gold, w / 2 + WelfareSpec.Card.GoldX, ly - WelfareSpec.Card.GoldRise, WelfareSpec.Card.GoldW,
                    WelfareSpec.Card.GoldH);
            }
            else
                UiKit.Txt(card.transform, "Label", label, TextStyle.Heading(WelfareSpec.Card.LabelSize, labelInk, TextAnchor.MiddleCenter), 0, ly - WelfareSpec.Card.LabelRise,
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
                UiKit.Put(box.rectTransform, (w - bw) / 2, by, bw, WelfareSpec.Card.NoteH);
                UiKit.Txt(box.transform, "Text", m.Note, TextStyle.Heading(WelfareSpec.Card.NoteSize, Color.white, TextAnchor.MiddleCenter).Wrapped(), 0, 0, bw, WelfareSpec.Card.NoteH);
            }
            return card;
        }

        RectTransform WelfareScroll(RectTransform page, float height)
        {
            RectTransform content = Scroll(page, "Scroll", _welfareScroll, out _pageScroll);
            ContentHeight(content, Mathf.Max(_welfareScroll.height, height));
            return content;
        }

        static RectTransform CardRow(Transform parent, string name, float x, float y, float w, float h, float contentW)
        {
            const float inset = WelfareSpec.RowInset;
            UiKit.Nine(parent, name + " Bg", WelfareSpec.Trough, WelfareSpec.TroughSlice, x, y, w, h);
            RectTransform view = UiKit.Node(parent, name, x + inset, y, w - 2 * inset, h);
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

        static void FocusRow(RectTransform row, List<WelfareState.Milestone> list, float x0, float step, float cardW, float viewW = WelfareSpec.FocusViewW)
        {
            if (list.Count == 0) return;
            int idx = list.FindIndex(m => m.State != 2);
            if (idx < 0) idx = list.Count - 1;
            float contentW = row.sizeDelta.x / HudStageSpec.Scale;
            float offset = Mathf.Clamp(x0 + step * idx + cardW + WelfareSpec.FocusPad - viewW, 0, Mathf.Max(0, contentW - viewW));
            row.anchoredPosition = new Vector2(-offset * HudStageSpec.Scale, 0);
        }

        /// <param name="claimable">có mốc nhận được (nút sáng); đọc lại khi nút dựng lại.</param>
        /// <returns>chữ tiến độ (cập nhật tại chỗ khi không có thỏi vàng hay chữ thêm phía sau) và nút "Nhận quà" (dựng lại khi
        /// <paramref name="claimable"/> đổi).</returns>
        static (Text progress, HudRun button) SectionHeader(Transform parent, string name, string label, bool plum, string progress, string extra, string btnKey,
            Func<bool> claimable, float y, bool goldIcon = false, Func<string> press = null)
        {
            Image plate = UiKit.Img(parent, name + " Label", plum ? WelfareSpec.Header.Plum : WelfareSpec.Header.Gold, WelfareSpec.Header.PlateX, y,
                WelfareSpec.Header.PlateW, WelfareSpec.Header.PlateH);
            UiKit.Txt(plate.transform, "Text", label, TextStyle.Heading(WelfareSpec.Header.TextSize, plum ? GiftCream : GiftInk, TextAnchor.MiddleCenter), 0, 0,
                WelfareSpec.Header.PlateW, WelfareSpec.Header.PlateH);
            Text p = UiKit.Txt(parent, name + " Progress", progress, TextStyle.Heading(WelfareSpec.Header.TextSize, GiftAccent, TextAnchor.MiddleLeft),
                WelfareSpec.Header.ProgressX, y, WelfareSpec.Header.ProgressW, WelfareSpec.Header.PlateH);
            float px = WelfareSpec.Header.ProgressX + p.preferredWidth / HudStageSpec.Scale;
            if (goldIcon)
            {
                UiKit.Img(parent, name + " Gold", HudCommonSpec.Gold, px + WelfareSpec.Header.GoldGap, y + WelfareSpec.Header.GoldDy,
                    WelfareSpec.Header.GoldW, WelfareSpec.Header.GoldH);
                px += WelfareSpec.Header.GoldAdvance;
            }
            if (!string.IsNullOrEmpty(extra))
                UiKit.Txt(parent, name + " Extra", extra, TextStyle.Heading(WelfareSpec.Header.TextSize, GiftRed, TextAnchor.MiddleLeft), px + WelfareSpec.Header.ExtraGap, y,
                    WelfareSpec.Header.ExtraW, WelfareSpec.Header.PlateH);
            Transform host = parent;
            var button = new HudRun(parent, () => claimable(), () =>
            {
                bool ready = claimable();
                GiftBtn(parent, L.T("welfare.button.claim"), btnKey, !ready, WelfareSpec.Header.ButtonX, y - WelfareSpec.Header.ButtonRise, WelfareSpec.Header.ButtonW,
                    WelfareSpec.Header.ButtonH, () =>
                    {
                        // Online: WelfareBox.Claim (sqy.f); Offline: báo trên máy như trước.
                        string text = press != null ? press() : ready ? Offline : WelfareBox.NothingReady;
                        if (!string.IsNullOrEmpty(text)) UiKit.Toast(host, text);
                    });
            });
            return (p, button);
        }

        /// <returns>mỗi ô quà (kèm khung "hôm nay") một nhóm node, dựng lại khi quà hay khung đổi.</returns>
        static List<HudRun> CheckinCells(RectTransform page, HudState s)
        {
            const int cols = WelfareSpec.Checkin.Columns;
            const float size = WelfareSpec.Checkin.CellSize, pad = WelfareSpec.Checkin.TodayPad;
            var runs = new List<HudRun>(WelfareSpec.Checkin.Rewards);
            for (int i = 0; i < WelfareSpec.Checkin.Rewards; i++)
            {
                int k = i;
                float x = WelfareSpec.Checkin.CellX + WelfareSpec.Checkin.CellStepX * (i % cols),
                    y = WelfareSpec.Checkin.CellY + WelfareSpec.Checkin.CellStepY * (i / cols);
                runs.Add(new HudRun(page, () => (RewardKey(k < s.Welfare.CheckinRewards.Count ? s.Welfare.CheckinRewards[k] : null), k == s.Welfare.CheckinRewardIndex), () =>
                {
                    if (k < s.Welfare.CheckinRewards.Count) GiftCell(page, "Reward " + k, s.Welfare.CheckinRewards[k], false, x, y, size);
                    else Card(page, "Reward " + k, HudCommonSpec.RowCard, x, y, size, size);
                    if (k == s.Welfare.CheckinRewardIndex)
                        UiKit.Nine(page, "Today " + k, WelfareSpec.Checkin.TodayFrame, WelfareSpec.Checkin.TodaySlice, x - pad, y - pad,
                            WelfareSpec.Checkin.TodaySize, WelfareSpec.Checkin.TodaySize);
                }));
            }
            return runs;
        }

        RectTransform CheckinScroll(RectTransform page)
        {
            const float height = WelfareSpec.Checkin.Height;
            Rect view = _welfareScroll;
            RectTransform content = Scroll(page, "Scroll", view, out _pageScroll);
            ContentHeight(content, height - view.y);
            return UiKit.Node(content, "Inner", 0, -view.y, view.width, height);
        }

        static CheckinCalendar Calendar(HudState s) => new CheckinCalendar(s.Welfare.CheckinYear, s.Welfare.CheckinMonth, s.Welfare.CheckinDaysInMonth, s.Welfare.CheckinMask, s.Welfare.CheckinDay);

        /// <returns>cập nhật tại chỗ: tiêu đề, số ngày, thanh tháng; các ngày dựng lại khi lịch đổi.</returns>
        static Action CheckinMonth(RectTransform page, HudState s)
        {
            Text At(string name, string text, float size, Color color, bool bold, TextAnchor align, float x, float y, float outline = 0)
            {
                float w = WelfareSpec.Calendar.TextW, left = align == TextAnchor.MiddleLeft ? x : align == TextAnchor.MiddleRight ? x - w : x - w / 2;
                return UiKit.Txt(page, name, text, new TextStyle(size, color, bold, align).Outlined(outline), left, y - WelfareSpec.Calendar.TextH / 2, w, WelfareSpec.Calendar.TextH);
            }
            const float textSize = WelfareSpec.Calendar.TextSize, step = WelfareSpec.Calendar.Step;
            Vector2 title = WelfareSpec.Calendar.Title;
            Text titleText = At("MonthTitle", MonthTitleLine(s), WelfareSpec.Calendar.TitleSize, GiftInk,
                true, TextAnchor.MiddleCenter, title.x, title.y);
            IReadOnlyList<string> week = Weekdays;
            for (int k = 0; k < 7; k++)
                At("Week " + k, week[k], textSize, GiftBrown, true, TextAnchor.MiddleCenter, WelfareSpec.Calendar.WeekX + step * k, WelfareSpec.Calendar.WeekY);
            var days = new HudRun(page, () => CalendarKey(s), () =>
            {
                foreach (CheckinDay day in Calendar(s).Days)
                    At("Day " + day.Day, day.Day.ToString(), textSize, day.Bright ? GiftInk : GiftGray, true, TextAnchor.MiddleLeft, WelfareSpec.Calendar.DayX + step * day.Column,
                        WelfareSpec.Calendar.DayY + step * day.Row);
            });
            int done = Calendar(s).Done;
            Vector2 summary = WelfareSpec.Calendar.Summary, monthBar = WelfareSpec.Calendar.MonthBar;
            Text summaryText = At("Summary", SummaryLine(s, done), textSize, GiftInk, true, TextAnchor.MiddleLeft, summary.x, summary.y);
            days.Before(summaryText.transform);
            Text barText = At("MonthBar", MonthBarLine(done), textSize, Color.white, true, TextAnchor.MiddleCenter, monthBar.x, monthBar.y,
                HudFontSpec.Outline);
            float[] mx = WelfareSpec.Calendar.MarkX;
            for (int i = 0; i < mx.Length; i++)
                At("Mark " + i, L.F("welfare.checkin.mark_days", ("days", WelfareSpec.Calendar.MarkStep * (i + 1))), textSize, GiftBrown, true, TextAnchor.MiddleCenter, mx[i],
                    WelfareSpec.Calendar.MarkY);
            return () =>
            {
                titleText.text = MonthTitleLine(s);
                days.Refresh();
                int now = Calendar(s).Done;
                summaryText.text = SummaryLine(s, now);
                barText.text = MonthBarLine(now);
            };
        }

        static string MonthBarLine(int done) => L.F("welfare.checkin.month_bar", ("done", done), ("goal", WelfareSpec.Calendar.MonthGoal));

        void WelfareOnline(RectTransform page, HudState s, int level)
        {
            RectTransform c = WelfareScroll(page, WelfareSpec.Online.ScrollH);
            (Text levelNow, HudRun levelClaim) = SectionHeader(c, "LevelUp", L.T("welfare.online.level_title"), false, LevelNowLine(level), null, WelfareSpec.Button.Red,
                () => s.Welfare.LevelUpMilestones.Exists(m => m.State == 1), WelfareSpec.Online.LevelHeaderY, false, WelfareClaim(LevelPart, s.Welfare.LevelUpMilestones));
            Action levelCards = CardRowRun(c, "LevelUpCards", WelfareSpec.Online.LevelRowY, s.Welfare.LevelUpMilestones, m => "Lv." + m.Need, WelfareSpec.Online.LevelX,
                WelfareSpec.Online.LevelStep, WelfareSpec.Online.LevelY, WelfareSpec.Online.LevelW, WelfareSpec.Online.LevelH, WelfareSpec.Online.LevelCellTop);
            (Text today, HudRun onlineClaim) = SectionHeader(c, "Online", L.T("welfare.online.title"), true, TodayLine(s), null, WelfareSpec.Button.Plum,
                () => s.Welfare.OnlineMilestones.Exists(m => m.State == 1), WelfareSpec.Online.OnlineHeaderY, false, WelfareClaim(OnlinePart, s.Welfare.OnlineMilestones));
            Action onlineCards = CardRowRun(c, "OnlineCards", WelfareSpec.Online.OnlineRowY, s.Welfare.OnlineMilestones, m => m.Need + "'", WelfareSpec.Online.OnlineX,
                WelfareSpec.Online.OnlineStep, WelfareSpec.Online.OnlineY, WelfareSpec.Online.OnlineW, WelfareSpec.Online.OnlineH, WelfareSpec.Online.OnlineCellTop);
            // Cuối trang (nhóm rỗng khi chưa có mốc online dựng lại ở cuối).
            var bar = new HudRun(c, () => OnlineBarLine(s), () =>
            {
                string line = OnlineBarLine(s);
                if (line != null)
                    UiKit.Txt(c, "OnlineBar", line, TextStyle.Heading(WelfareSpec.Online.BarSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), WelfareSpec.Online.BarX, WelfareSpec.Online.BarY - WelfareSpec.Scroll.y - WelfareSpec.Online.BarRise,
                        WelfareSpec.Online.BarW, WelfareSpec.Online.BarH);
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

        static string LevelNowLine(int level) => L.F("welfare.online.level_now", ("level", level));

        static string TodayLine(HudState s) => L.F("welfare.online.today", ("minutes", s.Welfare.OnlineMinutes));

        /// <summary>Chữ thanh phút online, null khi chưa có mốc online.</summary>
        static string OnlineBarLine(HudState s)
        {
            int maxNeed = 0;
            foreach (WelfareState.Milestone m in s.Welfare.OnlineMilestones) maxNeed = Mathf.Max(maxNeed, m.Need);
            return maxNeed > 0 ? L.F("welfare.online.bar", ("done", Mathf.Min(s.Welfare.OnlineMinutes, maxNeed)), ("max", maxNeed)) : null;
        }

        /// <summary>
        /// Hàng thẻ mốc khi ngang (máng, vùng cắt cuộn ngang, thẻ <see cref="GiftCard"/>, cuộn sẵn tới thẻ đầu chưa nhận). Cập nhật tại chỗ:
        /// cùng số thẻ thì chỉ thẻ đổi dựng lại (giữ chỗ cuộn ngang), khác số thẻ thì dựng lại cả hàng.
        /// </summary>
        static Action CardRowRun(RectTransform c, string name, float rowY, List<WelfareState.Milestone> list, Func<WelfareState.Milestone, string> label, float x0, float step,
            float cardY, float cardW, float cardH, float cellTop)
        {
            List<HudRun> cards = null;
            var row = new HudRun(c, () => list.Count, () =>
            {
                RectTransform content = CardRow(c, name, WelfareSpec.Online.RowX, rowY, WelfareSpec.Online.RowW, WelfareSpec.Online.RowH,
                    WelfareSpec.Online.RowPad + step * list.Count);
                cards = new List<HudRun>(list.Count);
                for (int i = 0; i < list.Count; i++)
                {
                    int k = i;
                    cards.Add(new HudRun(content, () => MilestoneKey(list[k]), () =>
                        GiftCard(content, "Card " + k, list[k], label(list[k]), false, x0 + step * k, cardY, cardW, cardH, cellTop)));
                }
                FocusRow(content, list, x0, step, cardW);
            });
            return () =>
            {
                if (row.Refresh()) return;
                foreach (HudRun card in cards) card.Refresh();
            };
        }

        void WelfareThanks(RectTransform page, HudState s)
        {
            RectTransform c = WelfareScroll(page, WelfareSpec.Thanks.ScrollH);
            bool reached = s.Welfare.RechargeMilestones.Exists(m => m.State > 0);
            SectionHeader(c, "Recharge", L.T("welfare.thanks.recharge_title"), false, L.F("welfare.thanks.recharged", ("amount", Dots(s.Welfare.RechargeTotal))),
                reached ? null : L.T("welfare.thanks.not_reached"), WelfareSpec.Button.Red,
                () => s.Welfare.RechargeMilestones.Exists(m => m.State == 1), WelfareSpec.Thanks.RechargeHeaderY, true);
            RectTransform row = CardRow(c, "RechargeCards", WelfareSpec.Thanks.RowX, WelfareSpec.Thanks.RechargeRowY, WelfareSpec.Thanks.RowW,
                WelfareSpec.Thanks.RowH, WelfareSpec.Thanks.RowPad + WelfareSpec.Thanks.CardStep * s.Welfare.RechargeMilestones.Count);
            for (int i = 0; i < s.Welfare.RechargeMilestones.Count; i++)
                GiftCard(row, "Card " + i, s.Welfare.RechargeMilestones[i], Dots(s.Welfare.RechargeMilestones[i].Need), false,
                    WelfareSpec.Thanks.CardX + WelfareSpec.Thanks.CardStep * i, WelfareSpec.Thanks.CardY, WelfareSpec.Thanks.CardW, WelfareSpec.Thanks.CardH,
                    WelfareSpec.Thanks.CellTop, true);
            SectionHeader(c, "Spend", L.T("welfare.thanks.spend_title"), false, L.F("welfare.thanks.spent", ("amount", Dots(s.Welfare.SpendTotal))), null,
                WelfareSpec.Button.Red,
                () => s.Welfare.SpendMilestones.Exists(m => m.State == 1), WelfareSpec.Thanks.SpendHeaderY, true);
            row = CardRow(c, "SpendCards", WelfareSpec.Thanks.RowX, WelfareSpec.Thanks.SpendRowY, WelfareSpec.Thanks.RowW, WelfareSpec.Thanks.RowH,
                WelfareSpec.Thanks.RowPad + WelfareSpec.Thanks.CardStep * s.Welfare.SpendMilestones.Count);
            for (int i = 0; i < s.Welfare.SpendMilestones.Count; i++)
                GiftCard(row, "Card " + i, s.Welfare.SpendMilestones[i], Dots(s.Welfare.SpendMilestones[i].Need), false,
                    WelfareSpec.Thanks.CardX + WelfareSpec.Thanks.CardStep * i, WelfareSpec.Thanks.CardY, WelfareSpec.Thanks.CardW, WelfareSpec.Thanks.CardH,
                    WelfareSpec.Thanks.CellTop, true);
        }

        void WelfareGroupBuy(RectTransform page, HudState s)
        {
            int packs = s.Welfare.GroupPacks.Count;
            RectTransform c = WelfareScroll(page, WelfareSpec.GroupBuy.ScrollTop + WelfareSpec.GroupBuy.PackStep * Mathf.Max(1, packs));
            string until = string.IsNullOrEmpty(s.Welfare.GroupBuyUntil) ? L.T("welfare.group_buy.closed") : L.F("welfare.group_buy.until", ("date", s.Welfare.GroupBuyUntil));
            UiKit.Txt(c, "Until", until, TextStyle.Heading(WelfareSpec.GroupBuy.UntilSize, GiftInk, TextAnchor.MiddleLeft), WelfareSpec.GroupBuy.Until);
            UiKit.Txt(c, "Hint", L.T("welfare.group_buy.hint"), TextStyle.Heading(WelfareSpec.GroupBuy.HintSize, GiftAccent, TextAnchor.MiddleRight),
                WelfareSpec.GroupBuy.Hint);
            int max = 1;
            foreach (WelfareState.GroupPack p in s.Welfare.GroupPacks)
                foreach (WelfareState.Milestone m in p.Milestones) max = Mathf.Max(max, m.Need);
            Image track = UiKit.Nine(c, "BarTrack", WelfareSpec.GroupBuy.BarTrack, WelfareSpec.GroupBuy.TrackSlice, WelfareSpec.GroupBuy.Track);
            float frac = Mathf.Clamp01(s.Welfare.GroupBuyers / (float)max);
            if (frac > 0)
                UiKit.Nine(track.transform, "Fill", WelfareSpec.GroupBuy.BarFill, WelfareSpec.GroupBuy.FillSlice, WelfareSpec.GroupBuy.FillX,
                    WelfareSpec.GroupBuy.FillY, Mathf.Max(WelfareSpec.GroupBuy.FillMinW, WelfareSpec.GroupBuy.FillW * frac), WelfareSpec.GroupBuy.FillH);
            UiKit.Txt(track.transform, "Text", s.Welfare.GroupBuyers + "/" + max, TextStyle.Heading(WelfareSpec.GroupBuy.BarTextSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                WelfareSpec.GroupBuy.BarText);
            UiKit.Img(c, "Medal", WelfareSpec.GroupBuy.Medal, WelfareSpec.GroupBuy.MedalRect);
            for (int pi = 0; pi < packs; pi++)
            {
                WelfareState.GroupPack pack = s.Welfare.GroupPacks[pi];
                float top = WelfareSpec.GroupBuy.PackTop + WelfareSpec.GroupBuy.PackStep * pi;
                Image plate = UiKit.Img(c, $"Pack {pi} Label", WelfareSpec.Header.Gold, WelfareSpec.Header.PlateX, top, WelfareSpec.Header.PlateW,
                    WelfareSpec.Header.PlateH);
                UiKit.Txt(plate.transform, "Text", pack.Name + ":", TextStyle.Heading(WelfareSpec.Header.TextSize, GiftInk, TextAnchor.MiddleCenter), 0, 0,
                    WelfareSpec.Header.PlateW, WelfareSpec.Header.PlateH);
                RectTransform row = CardRow(c, $"Pack {pi} Cards", WelfareSpec.GroupBuy.RowX, top + WelfareSpec.GroupBuy.RowDy, WelfareSpec.GroupBuy.RowW,
                    WelfareSpec.GroupBuy.RowH, WelfareSpec.GroupBuy.RowPad + WelfareSpec.GroupBuy.CardStep * pack.Milestones.Count);
                Image card = UiKit.Img(row, "Pack", pi % 2 == 0 ? WelfareSpec.GroupBuy.PackGold : WelfareSpec.GroupBuy.PackPlum, WelfareSpec.GroupBuy.Pack);
                UiKit.Txt(card.transform, "Name", pack.Name, TextStyle.Heading(WelfareSpec.GroupBuy.PackNameSize, GiftCream, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                    WelfareSpec.GroupBuy.PackName);
                for (int r = 0; r < pack.Rewards.Count && r < WelfareSpec.GroupBuy.MaxPackRewards; r++)
                    GiftCell(card.transform, "Reward " + r, pack.Rewards[r], false, WelfareSpec.GroupBuy.PackCellX + WelfareSpec.Card.CellStep * r,
                        WelfareSpec.GroupBuy.PackCellY);
                bool open = !string.IsNullOrEmpty(s.Welfare.GroupBuyUntil);
                Transform host = page;
                GiftBtn(card.transform, pack.Unlocked ? L.T("welfare.group_buy.buy_more") : L.T("welfare.group_buy.unlock"), open, WelfareSpec.GroupBuy.PackButton, () => UiKit.Toast(host, Offline));
                for (int i = 0; i < pack.Milestones.Count; i++)
                {
                    WelfareState.Milestone m = pack.Milestones[i];
                    GiftCard(row, "Card " + i, m, m.Need.ToString(), !pack.Unlocked, WelfareSpec.GroupBuy.CardX + WelfareSpec.GroupBuy.CardStep * i,
                        WelfareSpec.GroupBuy.CardY, WelfareSpec.GroupBuy.CardW, WelfareSpec.GroupBuy.CardH, WelfareSpec.GroupBuy.CellTop);
                }
            }
        }

        // docs/app/hud-windows.md#giftcode-nhập-mã
        void WelfareGiftcode(RectTransform page, HudState s)
        {
            UiKit.Nine(page, "Left", WelfareSpec.Trough, WelfareSpec.TroughSlice, WelfareSpec.Giftcode.Left);
            UiKit.Nine(page, "Right", WelfareSpec.Trough, WelfareSpec.TroughSlice, WelfareSpec.Giftcode.Right);
            UiKit.Img(page, "Ticket", WelfareSpec.Giftcode.Ticket, WelfareSpec.Giftcode.TicketRect);
            UiKit.Txt(page, "Prompt", L.T("welfare.giftcode.prompt"), TextStyle.Heading(WelfareSpec.Giftcode.PromptSize, GiftInk, TextAnchor.MiddleCenter),
                WelfareSpec.Giftcode.Prompt);
            Image box = UiKit.Nine(page, "InputBg", WelfareSpec.Giftcode.Input, WelfareSpec.TroughSlice, WelfareSpec.Giftcode.InputBg);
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
            UiKit.Put((RectTransform)input.transform, WelfareSpec.Giftcode.InputRect);
            UiKit.Txt(page, "Warn1", L.T("welfare.giftcode.warn_line1"), TextStyle.Heading(WelfareSpec.Giftcode.NoteSize, GiftAccent, TextAnchor.MiddleCenter),
                WelfareSpec.Giftcode.Warn1);
            UiKit.Txt(page, "Warn2", L.T("welfare.giftcode.warn_line2"), TextStyle.Heading(WelfareSpec.Giftcode.NoteSize, GiftAccent, TextAnchor.MiddleCenter),
                WelfareSpec.Giftcode.Warn2);
            Text mail = UiKit.Txt(page, "Mail", L.T("welfare.giftcode.mail_note"), TextStyle.Heading(WelfareSpec.Giftcode.NoteSize, GiftMuted, TextAnchor.MiddleCenter), WelfareSpec.Giftcode.Mail);
            // Lời kết quả thay dòng trên, cùng chữ, lùi 12 mỗi bên và xuống dòng khi dài (sqn.draw).
            Text message = UiKit.Txt(page, "Message", "", TextStyle.Heading(WelfareSpec.Giftcode.NoteSize, GiftMuted, TextAnchor.UpperCenter).Wrapped(),
                WelfareSpec.Giftcode.Message);
            GiftCodeBox gift = s.Welfare.Gift;
            Button confirm = GiftBtn(page, L.T("common.button.confirm"), true, WelfareSpec.Giftcode.Confirm,
                () => gift.Submit(input.text, code => Hud.GiftHandler != null ? Hud.GiftHandler(code) : GiftCodeSpec.NotConnected));
            GiftCodeView view = input.gameObject.AddComponent<GiftCodeView>(); // trên ô (trang giữ qua các tab, ô thì không)
            (view.box, view.input, view.mail, view.message, view.confirm) = (gift, input, mail, message, confirm);
            view.Sync();

            Image plate = UiKit.Img(page, "ListHeader", WelfareSpec.Header.Gold, WelfareSpec.Giftcode.ListHeader);
            UiKit.Txt(plate.transform, "Text", L.T("welfare.giftcode.list"), TextStyle.Heading(WelfareSpec.Giftcode.ListHeaderSize, GiftInk, TextAnchor.MiddleCenter), 0, 0,
                WelfareSpec.Giftcode.ListHeader.width, WelfareSpec.Giftcode.ListHeader.height);
            if (s.Welfare.GiftCodes.Count == 0)
                UiKit.Txt(page, "Empty", L.T("welfare.giftcode.empty"), TextStyle.Body(WelfareSpec.Giftcode.EmptySize, GiftMuted, TextAnchor.MiddleCenter),
                    WelfareSpec.Giftcode.Empty);
            for (int i = 0; i < s.Welfare.GiftCodes.Count && i < WelfareSpec.Giftcode.MaxCodes; i++)
            {
                WelfareState.GiftCode code = s.Welfare.GiftCodes[i];
                float y = WelfareSpec.Giftcode.CodeY + WelfareSpec.Giftcode.CodeStep * i;
                Image row = UiKit.Nine(page, "Code " + i, code.Used ? WelfareSpec.Giftcode.RowDim : WelfareSpec.Giftcode.Row, WelfareSpec.TroughSlice,
                    WelfareSpec.Giftcode.RowX, y, WelfareSpec.Giftcode.RowW, WelfareSpec.Giftcode.RowH);
                Color ink = code.Used ? GiftGray : GiftInk;
                UiKit.Txt(row.transform, "Code", code.Code, TextStyle.Heading(WelfareSpec.Giftcode.CodeSize, ink, TextAnchor.MiddleLeft), WelfareSpec.Giftcode.Code);
                UiKit.Txt(row.transform, "Note", code.Note, TextStyle.Heading(WelfareSpec.Giftcode.NoteSize, ink, TextAnchor.MiddleLeft), WelfareSpec.Giftcode.Note);
                if (code.Used)
                    UiKit.Txt(row.transform, "Used", L.T("welfare.giftcode.used"), TextStyle.Heading(WelfareSpec.Giftcode.NoteSize, GiftGray, TextAnchor.MiddleRight), WelfareSpec.Giftcode.Used);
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
