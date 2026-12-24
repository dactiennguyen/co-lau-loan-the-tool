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
using CheckinL = Games.UI.Specs.HudCheckinSpec.Landscape;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>Tab Phúc lợi theo thứ tự hiện (giá trị = chỉ số tab). Bản làm lại bỏ Tri ân, Mua chung của game gốc
    /// (docs/app/hud-windows.md#phúc-lợi-bản-làm-lại); Nạp đầu ẩn khi chưa có nạp.</summary>
    enum WelfareTab
    {
        Online = 0,
        CheckIn = 1,
        Giftcode = 2,
        /// <summary>Mốc nạp tiền (docs/app/hud-windows.md#tab-mốc-nạp): chỉ hiện khi server có đợt.</summary>
        Topup = 3,
        /// <summary>Mốc tiêu Kim (docs/app/hud-windows.md#tab-mốc-tiêu): chỉ hiện khi server có đợt.</summary>
        Spend = 4,
        /// <summary>Mã giới thiệu (docs/app/hud-windows.md#tab-giới-thiệu): chỉ hiện khi server đang mở.</summary>
        Referral = 5,
        FirstCharge = 6,
    }

    sealed partial class WelfareWindow : HudWindowBase
    {
        const int TabCount = (int)WelfareTab.FirstCharge + 1;

        public WelfareWindow(HudWindows host) : base(host) { }

        public void Open()
        {
            _referralTyped = "";
            Open(WelfareTab.CheckIn);
        }

        void Open(WelfareTab first)
        {
            HudState s = Hud.State;
            RectTransform root = Begin("Welfare", false);
            bool portrait = StageMode.Portrait;
            (int sw, int sh) = StageSize.Current();
            _welfareScroll = WelfareSpec.Scroll;
            // Ẩn tab "Mốc nạp", "Mốc tiêu" khi server không có đợt, "Giới thiệu" khi server không mở, "Nạp đầu" khi chưa có nạp
            // (TopUpState.Enabled); các tab hiện xếp liền từ đầu.
            bool firstCharge = s.TopUp.Enabled, topup = s.Topup.Shown, spend = s.Spend.Shown, referral = s.Referral.On;
            bool Shown(WelfareTab tab) => tab switch
            {
                WelfareTab.Topup => topup,
                WelfareTab.Spend => spend,
                WelfareTab.Referral => referral,
                WelfareTab.FirstCharge => firstCharge,
                _ => true,
            };
            int Slot(int tab)
            {
                int slot = 0;
                for (int i = 0; i < tab; i++)
                    if (Shown((WelfareTab)i)) slot++;
                return slot;
            }
            int shownTabs = Slot(TabCount);
            RectTransform w;
            Rect frameRect;
            if (portrait)
            {
                // docs/remake/portrait-mode.md#phúc-lợi: toàn màn, toạ độ stage dọc thật (sqf.d(FF), sqf.b/c(Batch)).
                w = UiKit.Node(root, "Window", 0, 0, sw, sh);
                frameRect = WelfarePortrait.Frame(sw, sh);
            }
            else
            {
                RectTransform fit = UiKit.Fill(root, "Fit");
                fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
                w = UiKit.Node(fit, "Window", CheckinWindowSpec.Box, Edge.C);
                frameRect = CheckinWindowSpec.FrameRect;
            }
            Text title = DialogFrame(w, frameRect, L.T("welfare.title.checkin"), Close).Title;

            RectTransform page = portrait ? WelfarePortraitPage(w, sw, sh, shownTabs) : UiKit.Node(w, "Page", CheckinWindowSpec.Page);
            string[] names = { L.T("welfare.tab.online"), L.T("welfare.tab.checkin"), L.T("welfare.tab.giftcode"), L.T("welfare.tab.topup"), L.T("welfare.tab.spend"),
                L.T("welfare.tab.referral"), L.T("welfare.tab.first_charge") };
            IReadOnlyList<string> icons = CheckinWindowSpec.TabIcons;
            TabStrip tabs = null;
            var tabViews = new TabView[TabCount];
            WelfareTab shown = first;
            // Số hàng ô quà của thẻ trên trang mốc đang hiện (Mốc nạp, Mốc tiêu); đổi thì cả trang dời chỗ.
            int MilestoneRows(WelfareTab tab) => MilestoneTab(s, tab) is SpendState st ? SpendCellRows(st) : 0;
            int spendRows = MilestoneRows(first);
            void Show(int k, bool refill)
            {
                // Vẽ lại vì dữ liệu server đổi: giữ chỗ cuộn dọc của trang (lịch Điểm danh nằm dưới phần cuộn).
                ScrollRect old = refill ? _pageScroll : null;
                float keep = old != null ? old.verticalNormalizedPosition : 1;
                // Ra khỏi trang ngay; test EditMode, UiMock huỷ ngay.
                page.ClearChildren(detach: true, immediateOutsidePlay: true);
                _pageScroll = null;
                _bindPage = null;
                var tab = (WelfareTab)k;
                shown = tab;
                spendRows = MilestoneRows(tab);
                title.text = WelfareTitle(tab, names);
                tabs.Select(k);
                int level = Hud.Character != null ? Hud.Character.level : 0;
                if (tab == WelfareTab.CheckIn && portrait) CheckinPortrait(page, s, WelfareCheckIn(page));
                else if (tab == WelfareTab.CheckIn) Checkin(page, s, WelfareCheckIn(page));
                else if (portrait) ShowPagePortrait(tab, page, s, level);
                else ShowPage(tab, page, s, level);
                if (old != null && _pageScroll != null)
                {
                    if (_pageScroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_pageScroll.content); // không ép vẽ cả canvas (WorldScreen.Place)
                    _pageScroll.verticalNormalizedPosition = keep;
                }
                // Hiện tab Online hay Điểm danh thì xin tiến độ (sqc.a(I,Z) 0x2eca7d4 gọi sqab.b(); sql.b() → sqy.b() → c2s/1239).
                if (!refill && (tab == WelfareTab.CheckIn || tab == WelfareTab.Online)) Hud.WelfareOpened();
                if (!refill && tab == WelfareTab.Referral) AskReferral();
            }
            Image MakeTab(int i, Action click)
            {
                bool on = i == (int)first;
                if (!portrait) return SideTab(w, i, names[i], Slot(i), on, click);
                Image tab = UiKit.Nine(w, names[i], on ? HudFrameSpec.Tab.Active : HudFrameSpec.Tab.Normal, HudFrameSpec.Tab.Slice, CheckinWindowSpec.TabX,
                    CheckinWindowSpec.TabY, CheckinWindowSpec.TabW, CheckinWindowSpec.TabH);
                TabView view = tabViews[i] = new TabView { Tab = tab };
                view.Icon = UiKit.Img(tab.transform, "Icon", icons[i], CheckinWindowSpec.TabIcon);
                // Chữ tab như HudChrome.Tab: trắng viền đen, đọc được trên cả tab xanh lẫn tab vàng.
                view.Label = UiKit.Txt(tab.transform, "Label", names[i],
                    TextStyle.Heading(CheckinWindowSpec.TabLabelSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), CheckinWindowSpec.TabLabel);
                WelfarePortraitTab(view, Slot(i), on, sw);
                UiKit.Click(tab, click);
                return tab;
            }
            void PaintTab(Image tab, int j, bool on)
            {
                if (!portrait)
                {
                    PaintSideTab(tab, on);
                    return;
                }
                SetTab(tab, on);
                WelfarePortraitTab(tabViews[j], Slot(j), on, sw);
            }
            tabs = new TabStrip(TabCount, MakeTab, PaintTab, k => Show(k, false), selectOnClick: false);
            for (int i = 0; i < TabCount; i++) tabs[i].gameObject.SetActive(Shown((WelfareTab)i));
            // Dọc: sqf.c(Batch): tab có chấm (sqc.a(I)Z) vẽ ảnh sqk.H 18 × 18 ở (mép phải ô tab đang vẽ − 20, đỉnh hàng + 2). Ngang: trong góc trên phải ô tab.
            // Mỗi tab một chấm theo phần quà của nó, nhận xong tab nào thì chấm tab đó mất.
            GameObject MakeDot(string name, WelfareTab tab)
            {
                int i = (int)tab;
                Image badge = UiKit.Img(tabs[i].transform, name, HudClusterSpec.BadgeDot, CheckinWindowSpec.Side.Dot);
                badge.gameObject.AddComponent<BlinkingDot>();
                if (portrait)
                {
                    tabViews[i].Dot = badge;
                    WelfarePortraitTab(tabViews[i], Slot(i), tab == first, sw);
                }
                return badge.gameObject;
            }
            GameObject onlineDot = MakeDot("Online Dot", WelfareTab.Online), dot = MakeDot("Dot", WelfareTab.CheckIn), spendDot = MakeDot("Spend Dot", WelfareTab.Spend);
            GameObject topupDot = MakeDot("Topup Dot", WelfareTab.Topup);
            void PaintDots()
            {
                onlineDot.SetActive(s.Welfare.OnlineDot);
                dot.SetActive(s.Welfare.CheckInDot);
                topupDot.SetActive(s.Topup.Ready);
                spendDot.SetActive(s.Spend.Ready);
            }
            PaintDots();
            _refill = () =>
            {
                if (s.Topup.Shown != topup || s.Spend.Shown != spend || s.Referral.On != referral)
                {
                    // Server mở hay đóng lúc cửa sổ đang mở: tab hiện thêm hay mất, dựng lại ở tab đang xem.
                    bool gone = shown == WelfareTab.Topup && !s.Topup.Shown || shown == WelfareTab.Spend && !s.Spend.Shown
                        || shown == WelfareTab.Referral && !s.Referral.On;
                    Open(gone ? WelfareTab.CheckIn : shown);
                    return;
                }
                PaintDots();
                if (shown == WelfareTab.Referral)
                {
                    if (_referralShown == s.Referral.Version) return;
                    Show((int)shown, true);
                    if (s.Referral.Info == null) AskReferral(); // vừa nối lại: phiên mới chưa có trả lời
                    return;
                }
                // Chỉ tab có dữ liệu Phúc lợi của server; tab Giftcode đang gõ dở thì không đụng tới. Trang cập nhật tại chỗ (giữ node,
                // chỗ cuộn dọc và ngang); trang không ghi cách cập nhật thì dựng lại như trước.
                if (shown != WelfareTab.CheckIn && shown != WelfareTab.Online && shown != WelfareTab.Topup && shown != WelfareTab.Spend) return;
                // Đổi số hàng ô quà của thẻ mốc thì cả trang Mốc nạp, Mốc tiêu dời chỗ.
                if (_bindPage != null && spendRows == MilestoneRows(shown)) _bindPage();
                else Show((int)shown, true);
            };
            Show((int)first, false);
        }

        /// <summary>Vùng cuộn của trang (khung trang ngang 922 rộng). Khi dọc kéo cao bằng ScrollPane dọc chia tỉ lệ thu trang.</summary>
        Rect _welfareScroll = WelfareSpec.Scroll;

        /// <summary>Phần cuộn (con <c>Scroll</c>) của trang đang hiện; null khi trang không có (Giftcode, Nạp đầu).</summary>
        ScrollRect _pageScroll;

        /// <summary>Cập nhật trang đang hiện tại chỗ theo <see cref="HudState"/> (Điểm danh, Online, Mốc nạp, Mốc tiêu); null khi trang không có.</summary>
        Action _bindPage;

        /// <summary>Ô tab bên trái: nền, icon, chữ; chấm đỏ. Chỉ khi dọc.</summary>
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

        /// <summary>Trang khi dọc: nằm trong ScrollPane (22, 86 + 74·hàng tab + 6) rộng W − 44, cách đáy 26 của sqf.d(FF), cắt theo khung đó, tỉ lệ 1. Gốc trang
        /// lùi lên 46 để vùng cuộn của trang (y 46) trùng đỉnh ScrollPane. Mỗi tab dựng bố cục dọc riêng (<see cref="CheckinPortrait"/>,
        /// <see cref="ShowPagePortrait"/>).</summary>
        /// <param name="shownTabs">số tab đang hiện: lưới tab chỉ giữ hàng cho chúng, trang bắt đầu ngay dưới.</param>
        RectTransform WelfarePortraitPage(RectTransform w, float sw, float sh, int shownTabs)
        {
            Rect view = WelfarePortrait.View(shownTabs, sw, sh);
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
            void Trough(string name, Rect r) => Panel(c, name, r);
            Text Plate(string name, string text, float y)
            {
                float x = (CheckinP.W - CheckinP.LabelW) / 2;
                Image plate = GiftFrame(c, name, WelfareSpec.Frames.HeaderGold, x, y, CheckinP.LabelW, CheckinP.LabelH);
                return PlateText(plate.transform, "Text", text, WelfareSpec.Header.TextSize, 0, 0, CheckinP.LabelW, CheckinP.LabelH);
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
            var dayCard = new HudRun(c, () => s.Welfare.CheckedIn, () => GiftCardFrame(c, "DayCard", DayCardState(s), null, WelfareSpec.Header.TextSize, card.x, card.y,
                card.width, card.height, CheckinP.DayTextMid - card.y));
            Text day = Say("Day", DayLine(s), WelfareSpec.Header.TextSize, WelfareSpec.Frames.PlateInk, TextAnchor.MiddleCenter, card.x + card.width / 2, CheckinP.DayTextMid,
                WelfareSpec.Frames.PlateOutline);
            UiKit.Img(c, "Chest", HudCheckinSpec.Chest, CheckinP.Chest);
            Say("Can", L.T("welfare.checkin.can_claim"), HudCheckinSpec.CanSize, GiftAccent, TextAnchor.MiddleCenter, CheckinP.Can.x, CheckinP.Can.y);
            var cells = new List<HudRun>(WelfareSpec.Checkin.Rewards);
            for (int i = 0; i < WelfareSpec.Checkin.Rewards; i++)
            {
                int k = i;
                Vector2 at = CheckinPortraitCellAt(i);
                float x = at.x, y = at.y;
                cells.Add(new HudRun(c, () => RewardKey(k < s.Welfare.CheckinRewards.Count ? s.Welfare.CheckinRewards[k] : null), () =>
                {
                    if (k < s.Welfare.CheckinRewards.Count) GiftCell(c, "Reward " + k, s.Welfare.CheckinRewards[k], false, x, y, CheckinP.CellSize);
                    else UiKit.Img(c, "Reward " + k, WelfareSpec.Cell.Frame, x, y, CheckinP.CellSize, CheckinP.CellSize);
                }));
            }
            var button = new HudRun(c, () => CheckinButtonKey(s), () => GiftBtn(c, CheckinLabel(s), CheckinButtonOn(s) ? WelfareSpec.Button.Yellow : HudCheckinSpec.ButtonDisabled, false,
                CheckinP.Button.x, CheckinP.Button.y, CheckinP.Button.width, CheckinP.Button.height, checkIn));
            SpinFocus(c, s, CheckinPortraitCellAt, CheckinP.CellSize, button);

            int goal = WelfareSpec.Calendar.MonthGoal, step = WelfareSpec.Calendar.MarkStep;
            Say("MonthTitle", L.T("welfare.checkin.month_goal"), WelfareSpec.Header.TextSize, GiftInk, TextAnchor.MiddleLeft, CheckinP.MonthTitle.x, CheckinP.MonthTitle.y);
            Rect bar = CheckinP.Bar;
            GiftFrame(c, "MonthBar", WelfareSpec.Frames.BarTrack, bar);
            float Fill() => (bar.width - 2 * CheckinP.FillInset) * Mathf.Clamp01((float)Calendar(s).Done / goal);
            var monthFill = new HudRun(c, () => Fill(), () =>
            {
                float fill = Fill();
                if (fill > 0) GiftFrame(c, "MonthFill", WelfareSpec.Frames.BarFill, bar.x + CheckinP.FillInset, bar.y + CheckinP.FillInset, fill, CheckinP.FillH);
            });
            Text barText = Say("MonthBarText", MonthBarLine(Calendar(s).Done), HudCheckinSpec.CanSize, GiftInk, TextAnchor.MiddleCenter, bar.x + bar.width / 2, CheckinP.BarTextMid);
            monthFill.Before(barText.transform);
            for (int days = step; days <= goal; days += step)
            {
                bool big = days == goal;
                Rect r = CheckinP.ChestAt(days, goal, big);
                UiKit.Img(c, "Mark Chest " + days, big ? CheckinP.ChestBig : CheckinP.ChestSmall, r);
                Say("Mark " + days, L.F("welfare.checkin.mark_days", ("days", days)), HudCheckinSpec.CanSize, GiftBrown, TextAnchor.MiddleCenter, r.x + r.width / 2, CheckinP.MarkMid);
                MilestoneHit(c, s, days, r, CheckinP.Month.y);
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
                    if (d.Today)
                        GiftRing(c, "Today " + n, WelfareSpec.Frames.CalendarTodayRing, WelfareSpec.Frames.CalendarRingPad, x, y, CheckinP.DaySize, CheckinP.DaySize);
                    GiftFrame(c, "Cell " + n, d.Today ? WelfareSpec.Frames.CalendarToday : d.Missed ? WelfareSpec.Frames.CalendarMissed : WelfareSpec.Frames.CalendarCell, x, y,
                        CheckinP.DaySize, CheckinP.DaySize);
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
                // Đang xoay ô quà: chạm nút bị nuốt, không gửi (sql.a(FF)Z 0x2f51244 đọc sql.f).
                if (s.Welfare.Spin.Spinning) return;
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
            Panel(page, "Trough", HudCheckinSpec.TroughRect);
            Image label = GiftFrame(page, "Today", WelfareSpec.Frames.HeaderGold, HudCheckinSpec.Today);
            Rect todayText = HudCheckinSpec.TodayText;
            PlateText(label.transform, "Text", L.T("welfare.checkin.today"), HudCheckinSpec.TitleSize, todayText.x, todayText.y, todayText.width, todayText.height);
            Rect card = HudCheckinSpec.DayCard;
            var dayCard = new HudRun(page, () => s.Welfare.CheckedIn, () => GiftCardFrame(page, "DayCard", DayCardState(s), null, HudCheckinSpec.TitleSize, card.x, card.y,
                card.width, card.height, HudCheckinSpec.Day.center.y - card.y));
            Text day = UiKit.Txt(page, "Day", DayLine(s), TextStyle.Heading(HudCheckinSpec.TitleSize, WelfareSpec.Frames.PlateInk, TextAnchor.MiddleCenter)
                .Outlined(WelfareSpec.Frames.PlateOutline), HudCheckinSpec.Day);
            UiKit.Img(page, "Chest", HudCheckinSpec.Chest, HudCheckinSpec.ChestRect);
            UiKit.Txt(page, "Can", L.T("welfare.checkin.can_claim"), TextStyle.Heading(HudCheckinSpec.CanSize, UiColor.Of(Palette.Gift.Accent), TextAnchor.MiddleCenter),
                HudCheckinSpec.Can);
            List<HudRun> cells = CheckinCells(page, s);
            Rect b = HudCheckinSpec.ButtonRect;
            var button = new HudRun(page, () => CheckinButtonKey(s), () => GiftBtn(page, CheckinLabel(s), CheckinButtonOn(s) ? HudWelfareSpec.Button.Yellow : HudCheckinSpec.ButtonDisabled, false,
                b.x, b.y, b.width, b.height, checkIn));
            SpinFocus(page, s, CheckinCellAt, WelfareSpec.Checkin.CellSize, button);
            Panel(page, "Month", CheckinL.Month);
            Panel(page, "Calendar", CheckinL.Calendar);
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

        /// <summary>Thẻ "Ngày N": nhận được tới khi đã điểm danh hôm nay.</summary>
        static GiftCardState DayCardState(HudState s) => s.Welfare.CheckedIn ? GiftCardState.Claimed : GiftCardState.Claimable;

        static string DayLine(HudState s) => L.F("welfare.checkin.day", ("day", s.Welfare.CheckinDay));

        static string CheckinLabel(HudState s) => s.Welfare.CheckedIn ? L.T("welfare.checkin.done") : L.T("welfare.checkin.button");

        // docs/app/hud-windows.md#điểm-danh-xoay-ô-quà
        /// <summary>Nút Điểm danh sáng (sql.b(Batch, sqbe) 0x2f4439c, cờ Z của sqd.a(Batch, I, String, FFFFZ) ở 0x2f4bb24): chưa điểm danh
        /// hôm nay (<c>sqbe.j</c>), không chờ trả lời (<c>sqy.g</c>), không đang xoay (<c>sql.f</c>).</summary>
        static bool CheckinButtonOn(HudState s) =>
            !s.Welfare.CheckedIn && !s.Welfare.Box.Waiting(WelfareBox.CheckInPart) && !s.Welfare.Spin.Spinning;

        static object CheckinButtonKey(HudState s) => (s.Welfare.CheckedIn, CheckinButtonOn(s));

        /// <summary>Bốn góc chọn nhảy (<see cref="BagDialog.FocusCorners"/>, như sqbv.a(Batch, x, y, 48, 48, alpha) mà sql.b gọi sau ô
        /// <c>sql.k()</c>) trên ô quà đang sáng, và bộ chạy hiệu ứng xoay mỗi khung hình khi trang này đang hiện.</summary>
        void SpinFocus(RectTransform parent, HudState s, Func<int, Vector2> cellAt, float cellSize, HudRun button)
        {
            BagDialog.FocusCorners focus = BagDialog.FocusCorners.Make(parent, cellSize);
            focus.gameObject.SetActive(false);
            // Bộ chạy nằm trên một node con riêng, không gắn vào parent: màn ngang dùng lại "Page" cho mọi tab và Show chỉ xoá con,
            // gắn vào Page thì bộ chạy cũ còn sống khi sang tab khác (bốn góc đã huỷ) và mỗi lần quay lại Điểm danh thêm một bộ.
            var host = new GameObject("SpinDriver", typeof(RectTransform));
            host.transform.SetParent(parent, false);
            CheckinSpinDriver driver = host.AddComponent<CheckinSpinDriver>();
            driver.Bind(s, focus, cellAt, button, parent);
        }

        /// <summary>
        /// Chạy <see cref="CheckinSpin"/> như <c>sql.act</c>: chỉ khi trang Điểm danh đang hiện (<c>sqc.act</c> 0x2ecd7f0 chỉ gọi act của
        /// tab đang chọn), bước thời gian lấy từ <see cref="GameClock"/> (mock đóng băng thì đứng yên). Xong thì báo lời giữ lại; mỗi khung
        /// hình đặt bốn góc lên ô <see cref="CheckinSpin.Lit"/> và vẽ lại nút khi trạng thái sáng/mờ đổi.
        /// </summary>
        sealed class CheckinSpinDriver : MonoBehaviour
        {
            HudState _state;
            BagDialog.FocusCorners _focus;
            Func<int, Vector2> _cellAt;
            HudRun _button;
            Transform _toastHost;
            float _last = -1;

            public void Bind(HudState state, BagDialog.FocusCorners focus, Func<int, Vector2> cellAt, HudRun button, Transform toastHost)
            {
                (_state, _focus, _cellAt, _button, _toastHost) = (state, focus, cellAt, button, toastHost);
                Place();
            }

            void OnEnable() => _last = -1;

            void Update()
            {
                if (_state == null) return;
                float now = GameClock.UnscaledTime;
                float delta = _last < 0 ? 0 : now - _last;
                _last = now;
                string done = _state.Welfare.Spin.Advance(delta);
                if (done != null) UiKit.Toast(_toastHost, done);
                Place();
            }

            void Place()
            {
                int rewards = _state.Welfare.CheckinRewards.Count;
                int lit = _state.Welfare.Spin.Lit(rewards);
                bool on = lit >= 0 && lit < CheckinSpin.Cells(rewards);
                if (_focus.gameObject.activeSelf != on) _focus.gameObject.SetActive(on);
                if (on)
                {
                    Vector2 at = _cellAt(lit);
                    _focus.At(at.x, at.y);
                    if (_focus.transform.GetSiblingIndex() != _focus.transform.parent.childCount - 1) _focus.transform.SetAsLastSibling();
                }
                _button.Refresh();
            }
        }

        static string MonthTitleLine(HudState s) => L.F("welfare.checkin.month_title", ("month", s.Welfare.CheckinMonth), ("year", s.Welfare.CheckinYear));

        static string SummaryLine(HudState s, int done) => L.F("welfare.checkin.summary", ("done", done), ("days", s.Welfare.CheckinDaysInMonth));

        /// <summary>Khoá của ô quà (<see cref="GiftCell"/>): null khi không có quà.</summary>
        static object RewardKey(WelfareState.Reward r) => r == null ? null : (object)(r.Icon, r.ItemId, r.Quantity, r.Name, r.Locked);

        /// <summary>Khoá của thẻ mốc (<see cref="GiftCard"/>, <c>PortraitCard</c>): mã mốc (nút Nhận của thẻ gửi mã này), trạng thái, mốc, các ô quà.</summary>
        static string MilestoneKey(WelfareState.Milestone m)
        {
            var key = new System.Text.StringBuilder();
            key.Append(m.Id).Append('|').Append(m.State).Append('|').Append(m.Need);
            foreach (WelfareState.Reward r in m.Rewards) key.Append('|').Append(RewardKey(r));
            return key.ToString();
        }

        /// <summary>Khoá của lịch tháng: đủ để vẽ lại ngày (<see cref="CheckinCalendar"/>).</summary>
        static object CalendarKey(HudState s) => (s.Welfare.CheckinYear, s.Welfare.CheckinMonth, s.Welfare.CheckinDaysInMonth, s.Welfare.CheckinMask, s.Welfare.CheckinDay);

        static readonly Color GiftMuted = UiColor.Of(Palette.Gift.Muted),
            GiftBrown = UiColor.Of(Palette.Gift.Brown), GiftGray = UiColor.Of(Palette.Gift.Gray);

        /// <summary>Tab mốc (Mốc nạp, Mốc tiêu) và dữ liệu của nó; null với tab khác.</summary>
        static SpendState MilestoneTab(HudState s, WelfareTab tab) => tab switch
        {
            WelfareTab.Topup => s.Topup,
            WelfareTab.Spend => s.Spend,
            _ => null,
        };

        static string WelfareTitle(WelfareTab tab, string[] names) => tab switch
        {
            WelfareTab.Online => L.T("welfare.title.online"),
            WelfareTab.CheckIn => L.T("welfare.title.checkin"),
            WelfareTab.Topup => L.T("welfare.title.topup"),
            WelfareTab.Spend => L.T("welfare.title.spend"),
            WelfareTab.FirstCharge => L.T("welfare.title.first_charge"),
            _ => names[(int)tab],
        };

        /// <summary>Tên thứ trong tuần của lịch Điểm danh, Thứ Hai trước.</summary>
        static readonly IReadOnlyList<string> Weekdays = new TextList("welfare.week.mon", "welfare.week.tue", "welfare.week.wed", "welfare.week.thu",
            "welfare.week.fri", "welfare.week.sat", "welfare.week.sun");

        void ShowPage(WelfareTab tab, RectTransform page, HudState s, int level)
        {
            switch (tab)
            {
                case WelfareTab.Online: WelfareOnline(page, s, level); break;
                case WelfareTab.Giftcode: WelfareGiftcode(page, s); break;
                case WelfareTab.Topup: WelfareSpend(page, s, s.Topup); break;
                case WelfareTab.Spend: WelfareSpend(page, s, s.Spend); break;
                case WelfareTab.Referral: WelfareReferral(page, s); break;
                case WelfareTab.FirstCharge: Host.FirstCharge(); break;
            }
        }

        RectTransform GiftCard(Transform parent, string name, WelfareState.Milestone m, string label, float x, float y, float w, float h, float cellTop, CardFoot foot)
        {
            float footH = foot?.Height ?? 0;
            RectTransform card = GiftCardFrame(parent, name, CardState(m.State), label, WelfareSpec.Card.LabelSize, x, y, w, h + footH, h * WelfareSpec.Card.LabelRatio);
            bool dim = m.State == 2;
            int n = m.Rewards.Count;
            const int perRow = WelfareSpec.Card.CellsPerRow;
            const float step = WelfareSpec.Card.CellStep, gap = WelfareSpec.Card.CellGap;
            for (int i = 0; i < n; i++)
            {
                int row = i / perRow, inRow = Mathf.Min(perRow, n - row * perRow);
                float cx = (w - (inRow * step - gap)) / 2 + step * (i % perRow);
                GiftCellInfo(card.transform, i, m.Rewards[i], dim, cx, cellTop + step * row, WelfareSpec.Cell.Size);
            }
            foot?.Draw(card, m, w, h);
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
            Panel(parent, name + " Bg", x, y, w, h);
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
        /// <returns>chữ tiến độ (cập nhật tại chỗ) và nút "Nhận quà" (dựng lại khi <paramref name="claimable"/> đổi).</returns>
        static (Text progress, HudRun button) SectionHeader(Transform parent, string name, string label, bool plum, string progress, string btnKey,
            Func<bool> claimable, float y, Func<string> press, string button = null)
        {
            GiftHeader(parent, name + " Label", label, !plum, WelfareSpec.Header.TextSize, WelfareSpec.Header.PlateX, y, WelfareSpec.Header.PlateW,
                WelfareSpec.Header.PlateH);
            Text p = UiKit.Txt(parent, name + " Progress", progress, TextStyle.Heading(WelfareSpec.Header.TextSize, GiftAccent, TextAnchor.MiddleLeft),
                WelfareSpec.Header.ProgressX, y, WelfareSpec.Header.ProgressW, WelfareSpec.Header.PlateH);
            Transform host = parent;
            var run = new HudRun(parent, () => claimable(), () =>
            {
                bool ready = claimable();
                GiftBtn(parent, button ?? L.T("welfare.button.claim"), btnKey, !ready, WelfareSpec.Header.ButtonX, y - WelfareSpec.Header.ButtonRise, WelfareSpec.Header.ButtonW,
                    WelfareSpec.Header.ButtonH, () =>
                    {
                        // Online: WelfareBox.Claim (sqy.f); Offline: báo trên máy như trước.
                        string text = press != null ? press() : ready ? Offline : WelfareBox.NothingReady;
                        if (!string.IsNullOrEmpty(text)) UiKit.Toast(host, text);
                    });
            });
            return (p, run);
        }

        /// <summary>Góc trên-trái ô quà ngày thứ <paramref name="i"/> của trang ngang.</summary>
        static Vector2 CheckinCellAt(int i) =>
            new Vector2(WelfareSpec.Checkin.CellX + WelfareSpec.Checkin.CellStepX * (i % WelfareSpec.Checkin.Columns),
                WelfareSpec.Checkin.CellY + WelfareSpec.Checkin.CellStepY * (i / WelfareSpec.Checkin.Columns));

        /// <summary>Góc trên-trái ô quà ngày thứ <paramref name="i"/> của trang dọc.</summary>
        static Vector2 CheckinPortraitCellAt(int i) =>
            new Vector2(CheckinP.CellX + CheckinP.CellStepX * (i % WelfareSpec.Checkin.Columns), CheckinP.CellY + CheckinP.CellStepY * (i / WelfareSpec.Checkin.Columns));

        /// <returns>mỗi ô quà một nhóm node, dựng lại khi quà đổi.</returns>
        static List<HudRun> CheckinCells(RectTransform page, HudState s)
        {
            const float size = WelfareSpec.Checkin.CellSize;
            var runs = new List<HudRun>(WelfareSpec.Checkin.Rewards);
            for (int i = 0; i < WelfareSpec.Checkin.Rewards; i++)
            {
                int k = i;
                Vector2 at = CheckinCellAt(i);
                float x = at.x, y = at.y;
                runs.Add(new HudRun(page, () => RewardKey(k < s.Welfare.CheckinRewards.Count ? s.Welfare.CheckinRewards[k] : null), () =>
                {
                    if (k < s.Welfare.CheckinRewards.Count) GiftCell(page, "Reward " + k, s.Welfare.CheckinRewards[k], false, x, y, size);
                    else UiKit.Img(page, "Reward " + k, WelfareSpec.Cell.Frame, x, y, size, size);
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
        /// <remarks>Chữ theo toạ độ Frida của game gốc (<see cref="WelfareSpec.Calendar"/>); nhãn vàng, ô ngày, dấu tích, thanh và rương mốc
        /// như trang dọc (<see cref="CheckinL"/>).</remarks>
        Action CheckinMonth(RectTransform page, HudState s)
        {
            Text At(string name, string text, float size, Color color, bool bold, TextAnchor align, float x, float y, float outline = 0)
            {
                float w = WelfareSpec.Calendar.TextW, left = align == TextAnchor.MiddleLeft ? x : align == TextAnchor.MiddleRight ? x - w : x - w / 2;
                return UiKit.Txt(page, name, text, new TextStyle(size, color, bold, align).Outlined(outline), left, y - WelfareSpec.Calendar.TextH / 2, w, WelfareSpec.Calendar.TextH);
            }
            const float textSize = WelfareSpec.Calendar.TextSize, step = WelfareSpec.Calendar.Step;
            int goal = WelfareSpec.Calendar.MonthGoal;

            // Mốc tháng: thanh, phần tô, chữ "n / 28 ngày", rương và chữ từng mốc.
            Rect bar = CheckinL.Bar;
            GiftFrame(page, "MonthTrack", WelfareSpec.Frames.BarTrack, bar);
            float Fill() => (bar.width - 2 * CheckinP.FillInset) * Mathf.Clamp01((float)Calendar(s).Done / goal);
            var monthFill = new HudRun(page, () => Fill(), () =>
            {
                float fill = Fill();
                if (fill > 0) GiftFrame(page, "MonthFill", WelfareSpec.Frames.BarFill, bar.x + CheckinP.FillInset, bar.y + CheckinP.FillInset, fill, CheckinP.FillH);
            });
            int done = Calendar(s).Done;
            Vector2 monthBar = WelfareSpec.Calendar.MonthBar;
            Text barText = At("MonthBar", MonthBarLine(done), textSize, GiftInk, true, TextAnchor.MiddleCenter, monthBar.x, monthBar.y);
            monthFill.Before(barText.transform);
            float[] mx = WelfareSpec.Calendar.MarkX;
            for (int i = 0; i < mx.Length; i++)
            {
                int mark = WelfareSpec.Calendar.MarkStep * (i + 1);
                bool big = mark == goal;
                Rect chest = CheckinL.ChestAt(mark, goal, big);
                UiKit.Img(page, "Mark Chest " + mark, big ? CheckinP.ChestBig : CheckinP.ChestSmall, chest);
                At("Mark " + i, L.F("welfare.checkin.mark_days", ("days", mark)), textSize, GiftBrown, true, TextAnchor.MiddleCenter, mx[i], WelfareSpec.Calendar.MarkY);
                MilestoneHit(page, s, mark, chest, CheckinL.Month.y);
            }

            // Lịch: nhãn vàng tháng, thứ, ô ngày (hôm nay có vòng sáng, ngày lỡ ô xám, đã điểm danh có dấu tích), dòng tổng.
            Rect plate = CheckinL.Plate;
            Image plateImage = GiftFrame(page, "MonthTitle", WelfareSpec.Frames.HeaderGold, plate);
            Text titleText = PlateText(plateImage.transform, "Text", MonthTitleLine(s), HudCheckinSpec.TitleSize, 0, 0, plate.width, plate.height);
            IReadOnlyList<string> week = Weekdays;
            for (int k = 0; k < 7; k++)
                At("Week " + k, week[k], textSize, GiftBrown, true, TextAnchor.MiddleCenter, WelfareSpec.Calendar.WeekX + step * k, WelfareSpec.Calendar.WeekY);
            var days = new HudRun(page, () => CalendarKey(s), () =>
            {
                foreach (CheckinDay d in Calendar(s).Days)
                {
                    int n = d.Day;
                    float x = CheckinL.DayX + step * d.Column, y = CheckinL.DayY + step * d.Row;
                    if (d.Today)
                        GiftRing(page, "Today " + n, WelfareSpec.Frames.CalendarTodayRing, WelfareSpec.Frames.CalendarRingPad, x, y, CheckinP.DaySize, CheckinP.DaySize);
                    GiftFrame(page, "Cell " + n, d.Today ? WelfareSpec.Frames.CalendarToday : d.Missed ? WelfareSpec.Frames.CalendarMissed : WelfareSpec.Frames.CalendarCell, x, y,
                        CheckinP.DaySize, CheckinP.DaySize);
                    At("Day " + n, n.ToString(), textSize, d.Bright ? GiftInk : GiftGray, true, TextAnchor.MiddleLeft, WelfareSpec.Calendar.DayX + step * d.Column,
                        WelfareSpec.Calendar.DayY + step * d.Row);
                    if (d.Checked)
                        UiKit.Img(page, "Check " + n, CheckinP.Check, x + CheckinP.CheckDx, y + CheckinP.CheckDx, CheckinP.CheckSize, CheckinP.CheckSize);
                }
            });
            Vector2 summary = WelfareSpec.Calendar.Summary;
            Text summaryText = At("Summary", SummaryLine(s, done), textSize, GiftInk, true, TextAnchor.MiddleLeft, summary.x, summary.y);
            days.Before(summaryText.transform);
            return () =>
            {
                titleText.text = MonthTitleLine(s);
                days.Refresh();
                monthFill.Refresh();
                int now = Calendar(s).Done;
                summaryText.text = SummaryLine(s, now);
                barText.text = MonthBarLine(now);
            };
        }

        static string MonthBarLine(int done) => L.F("welfare.checkin.month_bar", ("done", done), ("goal", WelfareSpec.Calendar.MonthGoal));

        void WelfareOnline(RectTransform page, HudState s, int level)
        {
            RectTransform c = WelfareScroll(page, WelfareSpec.Online.ScrollH);
            (Text levelNow, HudRun levelClaim) = SectionHeader(c, "LevelUp", L.T("welfare.online.level_title"), false, LevelNowLine(level), WelfareSpec.Button.Red,
                () => s.Welfare.LevelUpMilestones.Exists(m => m.State == 1), WelfareSpec.Online.LevelHeaderY, WelfareClaim(LevelPart, s.Welfare.LevelUpMilestones));
            Action levelCards = CardRowRun(c, "LevelUpCards", WelfareSpec.Online.LevelRowY, s.Welfare.LevelUpMilestones, m => "Lv." + m.Need, WelfareSpec.Online.LevelX,
                WelfareSpec.Online.LevelStep, WelfareSpec.Online.LevelY, WelfareSpec.Online.LevelW, WelfareSpec.Online.LevelH, _ => WelfareSpec.Online.LevelCellTop);
            (Text today, HudRun onlineClaim) = SectionHeader(c, "Online", L.T("welfare.online.title"), true, TodayLine(s), WelfareSpec.Button.Plum,
                () => s.Welfare.OnlineMilestones.Exists(m => m.State == 1), WelfareSpec.Online.OnlineHeaderY, WelfareClaim(OnlinePart, s.Welfare.OnlineMilestones));
            Action onlineCards = CardRowRun(c, "OnlineCards", WelfareSpec.Online.OnlineRowY, s.Welfare.OnlineMilestones, m => m.Need + "'", WelfareSpec.Online.OnlineX,
                WelfareSpec.Online.OnlineStep, WelfareSpec.Online.OnlineY, WelfareSpec.Online.OnlineW, WelfareSpec.Online.OnlineH, _ => WelfareSpec.Online.OnlineCellTop);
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
        Action CardRowRun(RectTransform c, string name, float rowY, List<WelfareState.Milestone> list, Func<WelfareState.Milestone, string> label, float x0, float step,
            float cardY, float cardW, float cardH, Func<WelfareState.Milestone, float> cellTop, float rowH = WelfareSpec.Online.RowH,
            CardFoot foot = null)
        {
            List<HudRun> cards = null;
            var row = new HudRun(c, () => list.Count, () =>
            {
                RectTransform content = CardRow(c, name, WelfareSpec.Online.RowX, rowY, WelfareSpec.Online.RowW, rowH,
                    WelfareSpec.Online.RowPad + step * list.Count);
                cards = new List<HudRun>(list.Count);
                for (int i = 0; i < list.Count; i++)
                {
                    int k = i;
                    cards.Add(new HudRun(content, () => MilestoneKey(list[k]), () =>
                        GiftCard(content, "Card " + k, list[k], label(list[k]), x0 + step * k, cardY, cardW, cardH, cellTop(list[k]), foot)));
                }
                FocusRow(content, list, x0, step, cardW);
            });
            return () =>
            {
                if (row.Refresh()) return;
                foreach (HudRun card in cards) card.Refresh();
            };
        }

        /// <summary>Ô nhập mã đặt trên khung <see cref="WelfareSpec.Frames.CodeInput"/>: nền trong suốt.</summary>
        static InputStyle GiftInputStyle() => new InputStyle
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

        // docs/app/hud-windows.md#giftcode-nhập-mã
        void WelfareGiftcode(RectTransform page, HudState s)
        {
            Panel(page, "Left", WelfareSpec.Giftcode.Left);
            Panel(page, "Right", WelfareSpec.Giftcode.Right);
            UiKit.Img(page, "Ticket", WelfareSpec.Giftcode.Ticket, WelfareSpec.Giftcode.TicketRect);
            UiKit.Txt(page, "Prompt", L.T("welfare.giftcode.prompt"), TextStyle.Heading(WelfareSpec.Giftcode.PromptSize, GiftInk, TextAnchor.MiddleCenter),
                WelfareSpec.Giftcode.Prompt);
            Image box = GiftFrame(page, "InputBg", WelfareSpec.Frames.CodeInput, WelfareSpec.Giftcode.InputBg);
            InputField input = UiKit.Input("Code", box.transform, L.T("welfare.giftcode.input_hint"), InputKind.Text, WelfareSpec.Giftcode.InputMax, GiftInputStyle());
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
            UiKit.EnterSubmits(input, confirm);
            view.Sync();

            GiftHeader(page, "ListHeader", L.T("welfare.giftcode.list"), true, WelfareSpec.Giftcode.ListHeaderSize, WelfareSpec.Giftcode.ListHeader);
            if (s.Welfare.GiftCodes.Count == 0)
                UiKit.Txt(page, "Empty", L.T("welfare.giftcode.empty"), TextStyle.Body(WelfareSpec.Giftcode.EmptySize, GiftMuted, TextAnchor.MiddleCenter),
                    WelfareSpec.Giftcode.Empty);
            for (int i = 0; i < s.Welfare.GiftCodes.Count && i < WelfareSpec.Giftcode.MaxCodes; i++)
            {
                WelfareState.GiftCode code = s.Welfare.GiftCodes[i];
                float y = WelfareSpec.Giftcode.CodeY + WelfareSpec.Giftcode.CodeStep * i;
                Image row = GiftFrame(page, "Code " + i, code.Used ? WelfareSpec.Frames.CodeRowUsed : WelfareSpec.Frames.CodeRow, WelfareSpec.Giftcode.RowX, y,
                    WelfareSpec.Giftcode.RowW, WelfareSpec.Giftcode.RowH);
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
