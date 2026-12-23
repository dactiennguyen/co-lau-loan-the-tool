using System;
using System.Collections.Generic;
using Games.Core.Clan;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ActivitySpec = Games.UI.Specs.HudClanSpec.Activity;
using ApplicationsSpec = Games.UI.Specs.HudClanSpec.Applications;
using ButtonsSpec = Games.UI.Specs.HudClanSpec.Buttons;
using ClanListSpec = Games.UI.Specs.HudClanSpec.List;
using ClanLogSpec = Games.UI.Specs.HudClanSpec.Log;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using DialogSpec = Games.UI.Specs.HudClanSpec.Dialog;
using MembersSpec = Games.UI.Specs.HudClanSpec.Members;
using OverviewSpec = Games.UI.Specs.HudClanSpec.Overview;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bảng Sứ quân (<c>com.g.p.sqi</c>; docs/app/hud-windows.md#sứ-quân-comgpsqi, docs/app/events/22-su-quan.md). Mở bảng gửi lệnh 0
    /// (Mine); chưa vào thì là danh sách sứ quân (lệnh 1), đã vào thì các tab theo chức (<see cref="ClanRules.Tabs"/>), mỗi tab gửi
    /// lệnh của nó (<see cref="ClanRequest.ForTab"/>). Dữ liệu lấy từ <see cref="IClanService"/> (server hay server giả Offline); gói
    /// tới thì vẽ lại phần đang xem. Lời báo của server là Notice, đã hiện thành toast nên cửa sổ không báo lại.
    /// </summary>
    sealed partial class ClanWindow : HudWindowBase
    {
        readonly ClanDialogs _dialogs;
        readonly ClanSiegeDialog _siege;
        readonly HashSet<ClanTab> _asked = new HashSet<ClanTab>();
        IClanService _service;
        RectTransform _body, _page;
        IReadOnlyList<ClanTab> _tabList = new ClanTab[0];
        ClanTab _tab;
        string _search = "";
        int _listPage = 1;
        bool _listAsked;
        ulong _selected;
        /// <summary>Ô tìm và vùng cuộn của danh sách đang vẽ (null khi không vẽ danh sách): vẽ lại giữ chữ đang gõ và chỗ cuộn.</summary>
        InputField _searchBox;
        ScrollRect _listScroll;
        /// <summary>Phần Mine mà danh sách dùng (<see cref="ListKey"/>) lúc vẽ; null khi không vẽ danh sách.</summary>
        string _listKey;

        public ClanWindow(HudWindows host) : base(host)
        {
            _dialogs = new ClanDialogs(() => Host.HudRoot, HudToast);
            _siege = new ClanSiegeDialog(() => Host.HudRoot, Send);
        }

        /// <summary>Hộp nhập / chọn đang mở (test, mock).</summary>
        internal ClanDialogs Dialogs => _dialogs;

        /// <summary>Bảng Tranh hùng 12 châu (test, mock).</summary>
        internal ClanSiegeDialog Siege => _siege;

        /// <summary>Tab đang xem (test).</summary>
        internal ClanTab Tab => _tab;

        /// <summary>Tab đang hiện theo thứ tự trên hàng tab (test).</summary>
        internal IReadOnlyList<ClanTab> Tabs => _tabList;

        IClanService Service => _service;

        public void Open(ClanTab tab)
        {
            IClanService service = Hud.Clan;
            if (service == null)
            {
                HudToast(WorldHud.NotConnected);
                return;
            }
            Rect box = HudClanSpec.Box;
            float scale = 1;
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                box = FromStage(HudPortraitDialogSpec.Box(HudClanSpec.Portrait.W, HudClanSpec.Portrait.H, sw, sh));
                scale = HudPortraitDialogSpec.Scale(HudClanSpec.Portrait.W, sw);
            }
            RectTransform f = Win("Clan", L.T("clan.window.title"), box, scale);
            _body = UiKit.Node(f, "Body", HudClanSpec.Page);
            _service = service;
            _tab = tab;
            _asked.Clear();
            _listAsked = false;
            _search = "";
            _listPage = 1;
            _selected = 0;
            ForgetList();
            _service.Changed += OnChanged;
            _service.Told += HudToast;
            Draw();
            _service.Send(ClanRequest.Mine());
        }

        protected internal override void OnHide()
        {
            if (_service != null)
            {
                _service.Changed -= OnChanged;
                _service.Told -= HudToast;
            }
            _dialogs.Close();
            _siege.Close();
            _body = _page = null;
            ForgetList();
        }

        void ForgetList()
        {
            _searchBox = null;
            _listScroll = null;
            _listKey = null;
        }

        /// <summary>Phần Mine mà danh sách sứ quân dùng (chờ xin lại, đơn đã gửi); null khi đã vào sứ quân.</summary>
        internal static string ListKey(ClanMine mine) =>
            mine == null || mine.Joined ? null : mine.RejoinAtMs + ":" + string.Join(",", mine.Applied);

        void OnChanged(ClanKind kind)
        {
            if (_body == null) return;
            switch (kind)
            {
                case ClanKind.Mine:
                    // ClanTags của mã lạ cũng xin Mine (RemoteClan.TakeTags): Mine như lúc vẽ danh sách thì không dựng lại, để ô tìm
                    // đang gõ (cả bàn phím) và chỗ cuộn không mất.
                    if (_listKey == null || _listKey != ListKey(Service.Mine)) Draw(keepScroll: true);
                    RefreshDetail();
                    _siege.Refresh();
                    break;
                case ClanKind.List:
                    Draw();
                    break;
                case ClanKind.SiegeBoard:
                    _siege.BoardArrived();
                    if (_tab == ClanTab.Activity) DrawPage();
                    break;
                case ClanKind.Detail:
                    ShowDetail();
                    break;
                case ClanKind.Applications when _tab == ClanTab.Applications:
                case ClanKind.Members when _tab == ClanTab.Members:
                case ClanKind.Logs when _tab == ClanTab.Log:
                case ClanKind.Activity when _tab == ClanTab.Activity:
                case ClanKind.Raid when _tab == ClanTab.Activity:
                    DrawPage();
                    break;
            }
        }

        static void Clear(Transform t) => t.ClearChildren(detach: true, immediateOutsidePlay: true);

        /// <param name="keepScroll">giữ chỗ cuộn của danh sách (Mine mới, cùng trang); trang mới thì về đầu.</param>
        void Draw(bool keepScroll = false)
        {
            // Chữ đang gõ trong ô tìm (chưa bấm Tìm) giữ qua lần vẽ lại; null: chưa vẽ danh sách thì lấy chữ đã tìm.
            string typed = _searchBox != null ? _searchBox.text : null;
            Vector2? scrolled = keepScroll && _listScroll != null ? _listScroll.content.anchoredPosition : (Vector2?)null;
            ForgetList();
            Clear(_body);
            _page = null;
            ClanMine mine = Service.Mine;
            if (mine == null)
            {
                UiKit.Txt(_body, "Loading", L.T("common.text.loading"), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.MiddleCenter), HudClanSpec.Loading);
                return;
            }
            if (!mine.Joined)
            {
                DrawList(mine, typed, scrolled);
                return;
            }
            _tabList = ClanRules.Tabs(mine.MyRole);
            int active = Math.Max(0, IndexOf(_tabList, _tab));
            _tab = _tabList[active];
            var names = new string[_tabList.Count];
            for (int i = 0; i < names.Length; i++) names[i] = TabName(_tabList[i]);
            TabRow(_body, "Tabs", names, active, HudClanSpec.L, HudClanSpec.TabY, HudClanSpec.W, HudClanSpec.TabH, HudClanSpec.TabW, HudClanSpec.TabGap, k =>
            {
                _tab = _tabList[k];
                _selected = 0;
                _asked.Add(_tab);
                DrawPage();
                Service.Send(ClanRequest.ForTab(_tab));
            });
            _page = UiKit.Node(_body, "Page", HudClanSpec.Page);
            DrawPage();
            if (_tab != ClanTab.Overview && _asked.Add(_tab)) Service.Send(ClanRequest.ForTab(_tab));
        }

        static int IndexOf(IReadOnlyList<ClanTab> tabs, ClanTab tab)
        {
            for (int i = 0; i < tabs.Count; i++)
                if (tabs[i] == tab) return i;
            return -1;
        }

        static string TabName(ClanTab t) => t switch
        {
            ClanTab.Members => L.T("clan.tab.members"),
            ClanTab.Applications => L.T("clan.tab.applications"),
            ClanTab.Log => L.T("clan.tab.log"),
            ClanTab.Activity => L.T("clan.tab.activity"),
            _ => L.T("clan.tab.overview"),
        };

        void DrawPage()
        {
            if (_page == null) return;
            Clear(_page);
            ClanMine mine = Service.Mine;
            if (mine == null || !mine.Joined) return;
            switch (_tab)
            {
                case ClanTab.Activity: DrawActivity(_page, mine); break;
                case ClanTab.Members: DrawMembers(_page, mine); break;
                case ClanTab.Applications: DrawApplications(_page, mine); break;
                case ClanTab.Log: DrawLog(_page); break;
                default: DrawOverview(_page, mine); break;
            }
        }

        // ---- Chưa vào sứ quân ----

        void DrawList(ClanMine mine, string typed, Vector2? scrolled)
        {
            RectTransform f = _body;
            float l = HudClanSpec.L, w = HudClanSpec.W;
            InputField search = TextField(f, "Search", L.T("clan.list.search_hint"), ClanListSpec.SearchMax, l, ClanListSpec.SearchY, w - ClanListSpec.SearchPad,
                ClanListSpec.SearchH);
            search.text = typed ?? _search;
            _searchBox = search;
            Button find = ColorBtn(f, L.T("common.button.find"), CommonSpec.Button.Blue, l + w - ClanListSpec.FindW, ClanListSpec.SearchY, ClanListSpec.FindW,
                ClanListSpec.SearchH, () =>
                {
                    _search = search.text.Trim();
                    AskList(1);
                });
            UiKit.EnterSubmits(search, find);
            string wait = ClanText.RejoinWait(mine, GameClock.UtcNowMs);
            float shrink = wait.Length > 0 ? ClanListSpec.WaitShrink : 0;
            Rect panel = ClanListSpec.Panel, rowsRect = ClanListSpec.Rows;
            panel.height -= shrink;
            rowsRect.height -= shrink;
            Panel(f, "List", panel);
            RectTransform rows = Scroll(f, "Rows", rowsRect, out ScrollRect listScroll);
            if (wait.Length > 0)
                UiKit.Txt(f, "Wait", wait, TextStyle.Body(HudFontSpec.Size16, GdxRed, TextAnchor.MiddleCenter), ClanListSpec.Wait);
            ClanListPage page = Service.List;
            // Hỏi danh sách sau khi vẽ xong: máy chủ giả trả ngay trong Send, vẽ lại giữa chừng sẽ xoá các ô đang dựng.
            bool ask = !_listAsked;
            _listAsked = true;
            int n = page != null ? page.Rows.Count : 0;
            if (n == 0)
            {
                string empty = page == null ? L.T("clan.list.loading") : _search.Length > 0 ? L.T("clan.list.not_found") : L.T("clan.list.empty");
                UiKit.Txt(rows, "Empty", empty, TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.MiddleCenter), ClanListSpec.Message);
            }
            const float rowH = ClanListSpec.RowH;
            for (int i = 0; i < n; i++)
            {
                ClanListRow c = page.Rows[i];
                Image row = UiKit.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, ClanListSpec.RowX, ClanListSpec.RowTop + rowH * i, w,
                    rowH - ClanListSpec.RowGap);
                UiKit.Img(row.transform, "Flag", HudClanSpec.TagPrefix + Mathf.Clamp(c.Flag, 0, HudClanSpec.MaxFlag), ClanListSpec.FlagX,
                    (rowH - ClanListSpec.RowGap - ClanListSpec.FlagH) / 2, ClanListSpec.FlagW, ClanListSpec.FlagH);
                UiKit.Txt(row.transform, "Name", c.Name, TextStyle.Body(HudFontSpec.Size18, Ink, TextAnchor.UpperLeft), ClanListSpec.Name);
                UiKit.Txt(row.transform, "Info", L.F("clan.list.info", ("level", c.Level), ("members", c.Members), ("capacity", c.Capacity),
                    ("admission", ClanText.Admission(c.Admission))), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), ClanListSpec.Info);
                UiKit.Txt(row.transform, "Leader", L.F("clan.info.leader", ("name", c.Leader)), TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.UpperLeft),
                    ClanListSpec.Leader);
                // Theo đơn trong Mine: Huỷ đơn chỉ được trả Mine (game-server handlers/clan.rs Cmd::Cancel), cờ Applied của dòng danh sách
                // cũ thì còn true.
                bool applied = mine.Applied.Contains(c.Id);
                float by = (rowH - ClanListSpec.RowGap - ClanListSpec.JoinH) / 2;
                uint id = c.Id;
                // Chạm dòng: lệnh 2, hộp chi tiết (sqai.a(int) → sqct.a(int) 0x36beefc); nút Xin vào / Huỷ đơn của dòng vẫn bấm riêng.
                UiKit.Click(row, () => Send(ClanRequest.Detail(id))).transition = Selectable.Transition.None;
                if (applied)
                    ColorBtn(row.transform, L.T("clan.list.cancel"), CommonSpec.Button.Gray, w - ClanListSpec.JoinRight, by, ClanListSpec.JoinW, ClanListSpec.JoinH,
                        () => Service.Send(ClanRequest.CancelApply(id)), ClanListSpec.JoinSize);
                else if (c.Members < c.Capacity && c.Admission != ClanAdmission.Closed)
                    ColorBtn(row.transform, L.T("clan.list.join"), CommonSpec.Button.Blue, w - ClanListSpec.JoinRight, by, ClanListSpec.JoinW, ClanListSpec.JoinH,
                        () => Service.Send(ClanRequest.Apply(id)), ClanListSpec.JoinSize);
            }
            ContentHeight(rows, Mathf.Max(rowsRect.height, rowH * n + ClanListSpec.ContentPad));
            if (scrolled.HasValue) rows.anchoredPosition = scrolled.Value;
            _listScroll = listScroll;
            _listKey = ListKey(mine);
            float by2 = ClanListSpec.BottomY, bh = ClanListSpec.BottomH;
            int current = page?.Page ?? _listPage, pages = Math.Max(1, page?.Pages ?? 1);
            ColorBtn(f, "<", CommonSpec.Button.Blue, l, by2, ClanListSpec.NavSize, ClanListSpec.NavSize, () => AskList(ClanRules.ClampPage(current - 1, pages)));
            UiKit.Txt(f, "Page", L.F("clan.list.page", ("page", current), ("pages", pages)), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.MiddleCenter),
                l + ClanListSpec.PageDx, by2, ClanListSpec.PageW, bh);
            ColorBtn(f, ">", CommonSpec.Button.Blue, l + ClanListSpec.NextDx, by2, ClanListSpec.NavSize, ClanListSpec.NavSize,
                () => AskList(ClanRules.ClampPage(current + 1, pages)));
            ColorBtn(f, L.T("clan.list.zones"), CommonSpec.Button.Blue, l + w - ClanListSpec.ZonesRight, by2, ClanListSpec.ZonesW, bh, OpenSiege);
            ColorBtn(f, L.T("clan.list.create"), CommonSpec.Button.Yellow, l + w - ClanListSpec.CreateRight, by2, ClanListSpec.CreateW, bh, AskCreate);
            if (ask)
                Service.Send(ClanRequest.List(_search, _listPage));
        }

        void AskList(int page)
        {
            _listPage = page;
            Service.Send(ClanRequest.List(_search, page));
        }

        /// <summary>Nút "12 châu" (danh sách) và "Xem" (khối Tranh hùng 12 châu): mở bảng 12 châu, gửi lệnh 31 (<c>sqx.k()</c>).</summary>
        void OpenSiege()
        {
            _dialogs.Close();
            _siege.Open(Service);
            Send(ClanRequest.SiegeBoard());
        }

        void AskCreate()
        {
            ClanConfig config = Service.Config;
            _dialogs.Create(config, (name, flag) =>
            {
                string error = ClanErrorText.Of(ClanRules.CheckName(name, config), config);
                if (error != null) return error;
                Send(ClanRequest.Create(name.Trim(), flag));
                return null;
            });
        }

        void Send(ClanRequest request)
        {
            if (!Service.Send(request)) HudToast(WorldHud.NotConnected);
        }

        // ---- Tổng quan ----

        void DrawOverview(RectTransform page, ClanMine m)
        {
            UiKit.Img(page, "Banner", HudClanSpec.BannerPrefix + Mathf.Clamp(m.Flag, 0, HudClanSpec.MaxFlag), OverviewSpec.Banner);
            UiKit.Txt(page, "Name", m.Name, TextStyle.Body(HudFontSpec.Size18, Ink, TextAnchor.UpperLeft), OverviewSpec.Name);
            UiKit.Txt(page, "Level", L.F("clan.info.level_members", ("level", m.Level), ("members", m.Members), ("capacity", m.Capacity)),
                TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), OverviewSpec.Level);
            UiKit.Txt(page, "Leader", L.F("clan.info.leader", ("name", m.LeaderName)), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft),
                OverviewSpec.Leader);
            string status = ClanText.Status(m, GameClock.UtcNowMs);
            if (status.Length > 0) UiKit.Txt(page, "Status", status, TextStyle.Body(HudFontSpec.Size16, GdxRed, TextAnchor.UpperLeft), OverviewSpec.Status);
            (string label, string icon, string value, float ratio, string bar)[] rows =
            {
                (L.T("clan.overview.prestige"), OverviewSpec.Prestige, m.MaxLevel ? ClanText.Money(m.Prestige) : ClanText.Ratio(m.Prestige, m.PrestigeNext),
                    ClanText.Fill(m.Prestige, m.PrestigeNext), CommonSpec.BarPrestige),
                (L.T("clan.overview.fund"), OverviewSpec.Fund, m.MaxLevel ? ClanText.Money(m.Fund) : ClanText.Ratio(m.Fund, m.UpgradeCost),
                    ClanText.Fill(m.Fund, m.UpgradeCost), CommonSpec.BarExp),
                (L.T("clan.overview.merit"), OverviewSpec.Merit,
                    L.F("clan.overview.merit_value", ("merit", ClanText.Money(m.WeekMerit)), ("donated", m.DonatedMerit), ("max", m.DonatedMeritMax)), -1, null),
                (L.T("clan.overview.upkeep"), CommonSpec.Xu, m.Upkeep == 0 ? L.T("clan.overview.free") : L.F("clan.overview.upkeep_value", ("xu", ClanText.Money(m.Upkeep))),
                    -1, null),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float top = OverviewSpec.RowTop + OverviewSpec.RowStep * i;
                UiKit.Img(page, rows[i].label + " Icon", rows[i].icon, OverviewSpec.IconX, top + OverviewSpec.IconDy, OverviewSpec.IconSize, OverviewSpec.IconSize);
                UiKit.Txt(page, rows[i].label, rows[i].label, TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperLeft), OverviewSpec.LabelX, top + OverviewSpec.TextDy,
                    OverviewSpec.LabelW, OverviewSpec.TextH);
                if (rows[i].bar != null)
                {
                    UiKit.Img(page, rows[i].label + " Trough", CommonSpec.Trough, OverviewSpec.TroughX, top + OverviewSpec.TroughDy, OverviewSpec.TroughW,
                        OverviewSpec.TroughH);
                    Image fill = UiKit.Img(page, rows[i].label + " Fill", rows[i].bar, OverviewSpec.FillX, top + OverviewSpec.FillDy, OverviewSpec.FillW,
                        OverviewSpec.FillH);
                    fill.type = Image.Type.Filled;
                    fill.fillMethod = Image.FillMethod.Horizontal;
                    fill.fillAmount = Mathf.Clamp01(rows[i].ratio);
                }
                UiKit.Txt(page, rows[i].label + " Value", rows[i].value, TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperRight), OverviewSpec.ValueX,
                    top + OverviewSpec.TextDy, OverviewSpec.ValueW, OverviewSpec.TextH);
            }
            UiKit.Nine(page, "NoticeBox", CommonSpec.RowCard, CommonSpec.RowCardSlice, OverviewSpec.NoticeBox);
            // Thông báo do người chơi gõ: NoTags để <size>, <color>… không thành thẻ rich text.
            UiKit.Txt(page, "Notice", string.IsNullOrEmpty(m.Notice) ? L.T("clan.overview.notice_empty") : L.F("clan.overview.notice", ("notice", NoTags(m.Notice))),
                TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), OverviewSpec.Notice);

            IReadOnlyList<ClanOverviewAction> actions = ClanRules.OverviewActions(m.MyRole, m.Disbanding);
            for (int i = 0; i < actions.Count; i++)
            {
                (string label, string style, Action click) = OverviewButton(actions[i], m);
                // Hai nút (Góp, Rời) đo trên ảnh thành viên p13; bốn nút đo trên ảnh Chủ soái sq1.
                Rect r = actions.Count == 2 ? (i == 0 ? OverviewSpec.Donate : OverviewSpec.Leave)
                    : new Rect(ButtonsSpec.X(i, actions.Count), ButtonsSpec.Y, ButtonsSpec.W, ButtonsSpec.H);
                ColorBtn(page, label, style, r, click);
            }
        }

        (string label, string style, Action click) OverviewButton(ClanOverviewAction a, ClanMine m)
        {
            ClanConfig config = Service.Config;
            switch (a)
            {
                case ClanOverviewAction.Upgrade:
                    return (L.T("clan.overview.upgrade"), m.MaxLevel ? CommonSpec.Button.BlueDisabled : CommonSpec.Button.Blue, () =>
                    {
                        string error = ClanErrorText.Of(ClanRules.CheckUpgrade(m), config);
                        if (error != null)
                        {
                            HudToast(error);
                            return;
                        }
                        UiKit.Ask(Host.HudRoot, L.F("clan.dialog.upgrade", ("name", m.Name), ("level", m.Level + 1), ("prestige", ClanText.Money(m.PrestigeNext)),
                            ("cost", ClanText.Money(m.UpgradeCost))), () => Send(ClanRequest.Upgrade()));
                    });
                case ClanOverviewAction.Notice:
                    return (L.T("clan.overview.notice_button"), CommonSpec.Button.Blue, () => _dialogs.Input(L.T("clan.dialog.notice_title"),
                        L.F("clan.dialog.notice_body", ("max", config.NoticeMax)), L.T("clan.dialog.notice_hint"), m.Notice, config.NoticeMax,
                        L.T("common.button.ok"), text =>
                        {
                            string error = ClanErrorText.Of(ClanRules.CheckNotice(text, config), config);
                            if (error != null) return error;
                            Send(ClanRequest.SetNotice(text.Trim()));
                            return null;
                        }));
                case ClanOverviewAction.Leave:
                    return (L.T("clan.overview.leave"), CommonSpec.Button.Red,
                        () => UiKit.Ask(Host.HudRoot, L.F("clan.dialog.leave", ("name", m.Name)), () => Send(ClanRequest.Leave())));
                case ClanOverviewAction.Disband:
                    return (L.T("clan.overview.disband"), CommonSpec.Button.Red, () => _dialogs.Input(L.T("clan.dialog.disband_title"), L.T("clan.dialog.disband_body"),
                        L.T("clan.dialog.disband_hint"), "", DialogSpec.NameMax, L.T("clan.overview.disband"), text =>
                        {
                            string error = ClanErrorText.Of(ClanRules.CheckDisband(text, m), config, m.Name);
                            if (error != null) return error;
                            Send(ClanRequest.Disband(text.Trim()));
                            return null;
                        }));
                case ClanOverviewAction.CancelDisband:
                    return (L.T("clan.overview.cancel_disband"), CommonSpec.Button.Blue,
                        () => UiKit.Ask(Host.HudRoot, L.F("clan.dialog.cancel_disband", ("name", m.Name)), () => Send(ClanRequest.CancelDisband())));
                default:
                    return (L.T("clan.overview.donate"), CommonSpec.Button.Yellow, () => _dialogs.Input(L.T("clan.dialog.donate_title"),
                        L.F("clan.dialog.donate_body", ("min", ClanText.Money(config.DonateMin)), ("per", ClanText.Money(config.XuPerMerit)),
                            ("max", config.DonateMeritMax)), L.T("clan.dialog.donate_hint"), "", DialogSpec.DonateMax, L.T("clan.overview.donate"), text =>
                        {
                            string error = ClanErrorText.Of(ClanRules.CheckDonate(text, config, out uint xu), config);
                            if (error != null) return error;
                            Send(ClanRequest.Donate(xu));
                            return null;
                        }));
            }
        }

        // ---- Hoạt động ----

        void DrawActivity(RectTransform page, ClanMine m)
        {
            RectTransform c = Scroll(page, "Body", ActivitySpec.Body, out _);
            void Box(string name, float y, float h) => UiKit.Nine(c, name, CommonSpec.RowCard, CommonSpec.RowCardSlice, ActivitySpec.BoxX, y, HudClanSpec.W, h);
            void Act(string name, string icon, string title, string sub, float y)
            {
                Box(name, y, ActivitySpec.ActH);
                UiKit.Img(c, name + " Icon", icon, ActivitySpec.IconX, y + ActivitySpec.IconDy, ActivitySpec.IconSize, ActivitySpec.IconSize);
                UiKit.Txt(c, name + " Title", title, TextStyle.Body(HudFontSpec.Size18, Ink, TextAnchor.UpperLeft), ActivitySpec.TextX, y + ActivitySpec.TitleDy,
                    ActivitySpec.TextW, ActivitySpec.TitleH);
                UiKit.Txt(c, name + " Sub", sub, TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.UpperLeft), ActivitySpec.TextX, y + ActivitySpec.SubDy,
                    ActivitySpec.TextW, ActivitySpec.SubH);
            }
            // Dòng phụ: lượt tuần còn lại (sqac.a); chưa nhận Activity thì chữ "Chức năng đang được cập nhật." như trước.
            ClanRaidTurns turns = Service.Turns;
            Act("Raid", ActivitySpec.Raid, L.T("clan.activity.raid"), turns == null ? L.T("clan.window.soon") : ClanText.Turns(turns.Left, turns.Total),
                ActivitySpec.RaidY);
            Act("Boss", ActivitySpec.Boss, L.T("clan.activity.boss"),
                turns == null ? L.T("clan.window.soon") : ClanText.Turns(turns.WarlordLeft, turns.WarlordTotal), ActivitySpec.BossY);
            Act("War", HudClanSpec.TagPrefix + Mathf.Clamp(m.Flag, 0, HudClanSpec.MaxFlag), L.T("clan.activity.war"),
                ClanSiege.WarTime(Service.Board, TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow)), ActivitySpec.WarY);
            ColorBtn(c, L.T("clan.activity.view"), CommonSpec.Button.Blue, ActivitySpec.View, OpenSiege);
            float shift = DrawRaidStatus(c, Service.Raid, Box) - ActivitySpec.StatusH;
            Rect goalsTitle = ActivitySpec.GoalsTitle;
            goalsTitle.y += shift;
            UiKit.Txt(c, "GoalsTitle", L.T("clan.activity.goals"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperLeft), goalsTitle);
            float y = ActivitySpec.GoalTop + shift;
            IReadOnlyList<ClanGoal> goals = Service.Goals ?? new ClanGoal[0];
            for (int i = 0; i < goals.Count; i++, y += ActivitySpec.GoalStep)
            {
                ClanGoal g = goals[i];
                Box("Goal " + i, y, ActivitySpec.GoalH);
                UiKit.Img(c, "Goal Icon " + i, HudClanSpec.GoalPrefix + Mathf.Clamp((int)g.Kind, HudClanSpec.MinGoalIcon, HudClanSpec.MaxGoalIcon), ActivitySpec.GoalIconX,
                    y + ActivitySpec.GoalIconDy, ActivitySpec.GoalIconSize, ActivitySpec.GoalIconSize);
                UiKit.Txt(c, "Goal Name " + i, ClanText.Goal(g.Kind), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), ActivitySpec.GoalTextX,
                    y + ActivitySpec.GoalNameDy, ActivitySpec.GoalTextW, ActivitySpec.GoalNameH);
                UiKit.Txt(c, "Goal Mine " + i, L.F("clan.activity.goal_mine", ("mine", ClanText.Money(g.Mine))), TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.UpperLeft),
                    ActivitySpec.GoalTextX, y + ActivitySpec.GoalMineDy, ActivitySpec.GoalTextW, ActivitySpec.GoalMineH);
                UiKit.Txt(c, "Goal Done " + i, g.Done ? L.T("clan.activity.goal_done") : ClanText.Ratio(g.Progress, g.Target),
                    TextStyle.Body(HudFontSpec.Size14, g.Done ? OwnedInk : Muted, TextAnchor.UpperRight), ActivitySpec.GoalBarX, y + ActivitySpec.GoalDoneDy,
                    ActivitySpec.GoalBarW, ActivitySpec.GoalDoneH);
                UiKit.Img(c, "Goal Trough " + i, CommonSpec.Trough, ActivitySpec.GoalBarX, y + ActivitySpec.GoalTroughDy, ActivitySpec.GoalBarW,
                    ActivitySpec.GoalTroughH);
                Image fill = UiKit.Img(c, "Goal Fill " + i, CommonSpec.BarPrestige, ActivitySpec.GoalFillX, y + ActivitySpec.GoalFillDy, ActivitySpec.GoalFillW,
                    ActivitySpec.GoalFillH);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = Mathf.Clamp01(ClanText.Fill(g.Progress, g.Target));
            }
            ContentHeight(c, Mathf.Max(ActivitySpec.MinContentH, y + ActivitySpec.ContentPad));
        }

        /// <summary>
        /// Thẻ lượt của tab Hoạt động (<c>sqar.a6</c>): không có lượt thì hai dòng "Chưa có lượt nào đang diễn ra" / "Gặp NPC Quân Sư Trại…";
        /// có thì "&lt;loại&gt; đang diễn ra", "Khởi binh: X", "Còn …" (đếm mỗi giây như <c>sqar.a3</c>), dòng ải và số trận của remake (bảng
        /// <c>sqar.b/a(sqz)</c> của game gốc CÒN MỞ), "Vào ải qua NPC trong doanh trại". Trả chiều cao thẻ.
        /// </summary>
        float DrawRaidStatus(RectTransform c, ClanRaid raid, Action<string, float, float> box)
        {
            if (raid == null)
            {
                box("Status", ActivitySpec.StatusY, ActivitySpec.StatusH);
                UiKit.Txt(c, "Status Title", L.T("clan.activity.status_none"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperCenter),
                    ActivitySpec.StatusTitle);
                UiKit.Txt(c, "Status Sub", L.T("clan.activity.status_hint"), TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.UpperCenter),
                    ActivitySpec.StatusSub);
                return ActivitySpec.StatusH;
            }
            box("Status", ActivitySpec.StatusY, ActivitySpec.StatusRunningH);
            UiKit.Txt(c, "Status Title", ClanText.RaidTitle(raid), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperCenter), ActivitySpec.StatusTitle);
            int line = 0;
            Text Line(string name, string text, Color ink) => UiKit.Txt(c, name, text, TextStyle.Body(HudFontSpec.Size14, ink, TextAnchor.UpperCenter),
                ActivitySpec.StatusLineX, ActivitySpec.StatusLineTop + ActivitySpec.StatusLineStep * line++, ActivitySpec.StatusLineW, ActivitySpec.StatusLineH);
            Line("Status Starter", ClanText.RaidStarter(raid), SlateInk);
            Text left = Line("Status Left", ClanText.RaidLeft(raid, GameClock.UtcNowMs), SlateInk);
            Line("Status Stage", ClanText.RaidStage(raid), Muted);
            Line("Status Fought", ClanText.RaidFought(raid), Muted);
            Line("Status Hint", L.T("clan.activity.enter_hint"), OwnedInk);
            left.gameObject.AddComponent<ArenaMatchClock>().Begin(() =>
            {
                if (left != null) left.text = ClanText.RaidLeft(raid, GameClock.UtcNowMs);
            }, null);
            return ActivitySpec.StatusRunningH;
        }

        // ---- Thành viên ----

        void DrawMembers(RectTransform page, ClanMine mine)
        {
            UiKit.Txt(page, "HeadName", L.T("clan.members.head_name"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperLeft), MembersSpec.HeadName);
            UiKit.Txt(page, "HeadLevel", L.T("clan.members.head_level"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperCenter), MembersSpec.HeadLevel);
            UiKit.Txt(page, "HeadRole", L.T("clan.members.head_role"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperCenter), MembersSpec.HeadRole);
            UiKit.Txt(page, "HeadMerit", L.T("clan.members.head_merit"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperRight), MembersSpec.HeadMerit);
            Panel(page, "List", MembersSpec.List);
            RectTransform rows = Scroll(page, "Rows", MembersSpec.List, out _);
            IReadOnlyList<ClanMember> members = Service.Members ?? new ClanMember[0];
            if (Service.Members == null)
                UiKit.Txt(rows, "Loading", L.T("common.text.loading"), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.MiddleCenter), ClanLogSpec.Empty);
            new ScrollList<ClanMember>(rows, MembersSpec.RowTop, MembersSpec.RowStep, MembersSpec.ContentPad, MembersSpec.MinContentH, (_, i, top, m) =>
            {
                bool leader = m.Role == ClanRole.Leader;
                Image card = UiKit.Nine(rows, "Row " + i, m.CharacterId == _selected ? CommonSpec.RowCardSelected : CommonSpec.RowCard, CommonSpec.RowCardSlice,
                    MembersSpec.RowX, top, MembersSpec.RowW, MembersSpec.RowH);
                ulong id = m.CharacterId;
                UiKit.Click(card, () =>
                {
                    _selected = id;
                    DrawPage();
                }).transition = Selectable.Transition.None;
                UiKit.Img(rows, "Dot " + i, m.Online ? CommonSpec.Online : CommonSpec.Offline, MembersSpec.DotX, top + MembersSpec.DotDy, MembersSpec.DotW, MembersSpec.DotH);
                UiKit.Img(rows, "Role " + i, HudClanSpec.RolePrefix + (leader ? MembersSpec.RoleLeader : m.Role == ClanRole.Elite ? MembersSpec.RoleElite : MembersSpec.RoleNone),
                    MembersSpec.RoleX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                UiKit.Txt(rows, "Name " + i, m.Name, TextStyle.Body(HudFontSpec.Size16, leader ? Ink : AmberInk, TextAnchor.UpperLeft), MembersSpec.NameX,
                    top + MembersSpec.TextDy, MembersSpec.NameW, MembersSpec.TextH);
                UiKit.Txt(rows, "Level " + i, m.Level.ToString(), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperCenter), MembersSpec.LevelX,
                    top + MembersSpec.TextDy, MembersSpec.LevelW, MembersSpec.TextH);
                UiKit.Txt(rows, "RoleName " + i, ClanText.Role(m.Role), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperCenter), MembersSpec.RoleNameX,
                    top + MembersSpec.TextDy, MembersSpec.RoleNameW, MembersSpec.TextH);
                UiKit.Img(rows, "MeritIcon " + i, OverviewSpec.Merit, MembersSpec.MeritIconX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                UiKit.Txt(rows, "Merit " + i, ClanText.Money(m.WeekMerit), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperRight), MembersSpec.MeritX,
                    top + MembersSpec.TextDy, MembersSpec.MeritW, MembersSpec.TextH);
            }).Fill(members);

            IReadOnlyList<ClanMemberAction> actions = ClanRules.MemberActions(mine.MyRole);
            for (int i = 0; i < actions.Count; i++)
            {
                (string label, string style, Action click) = MemberButton(actions[i], mine, members);
                ColorBtn(page, label, style, ButtonsSpec.X(i, actions.Count), ButtonsSpec.Y, ButtonsSpec.W, ButtonsSpec.H, click);
            }
        }

        ClanMember Selected(IReadOnlyList<ClanMember> members)
        {
            foreach (ClanMember m in members)
                if (m.CharacterId == _selected && _selected != 0) return m;
            return null;
        }

        string MyName => Hud.Character != null ? Hud.Character.name : "";

        (string label, string style, Action click) MemberButton(ClanMemberAction a, ClanMine mine, IReadOnlyList<ClanMember> members)
        {
            ClanConfig config = Service.Config;
            bool Pick(out ClanMember target, ClanError error)
            {
                target = Selected(members);
                string text = ClanErrorText.Of(error, config);
                if (text == null) return true;
                HudToast(text);
                return false;
            }
            switch (a)
            {
                case ClanMemberAction.SetRole:
                    return (L.T("clan.members.set_role"), CommonSpec.Button.Blue, () =>
                    {
                        if (!Pick(out ClanMember t, ClanRules.CheckTarget(Selected(members), MyName))) return;
                        IReadOnlyList<ClanRole> roles = ClanRules.SelectableRoles(t.Role);
                        if (roles.Count == 0)
                        {
                            HudToast(ClanErrorText.Of(ClanError.InvalidRole, config));
                            return;
                        }
                        var names = new List<string>();
                        foreach (ClanRole r in roles) names.Add(ClanText.Role(r));
                        ulong id = t.CharacterId;
                        ClanRole current = t.Role;
                        _dialogs.Choice(L.T("clan.members.set_role"), L.F("clan.dialog.role_body", ("name", t.Name), ("role", ClanText.Role(t.Role))), names, 0,
                            L.T("common.button.ok"), k =>
                            {
                                ClanRole next = roles[Mathf.Clamp(k, 0, roles.Count - 1)];
                                string error = ClanErrorText.Of(ClanRules.CheckRole(current, next), config);
                                if (error != null) return error;
                                Send(ClanRequest.SetRole(id, next));
                                return null;
                            });
                    });
                case ClanMemberAction.Transfer:
                    return (L.T("clan.members.transfer"), CommonSpec.Button.Blue, () =>
                    {
                        if (!Pick(out ClanMember t, ClanRules.CheckTarget(Selected(members), MyName))) return;
                        ulong id = t.CharacterId;
                        UiKit.Ask(Host.HudRoot, L.F("clan.dialog.transfer", ("name", t.Name)), () => Send(ClanRequest.Transfer(id)));
                    });
                case ClanMemberAction.Kick:
                    return (L.T("clan.members.kick"), CommonSpec.Button.Red, () =>
                    {
                        if (!Pick(out ClanMember t, ClanRules.CheckKick(mine.MyRole, Selected(members), MyName))) return;
                        ulong id = t.CharacterId;
                        UiKit.Ask(Host.HudRoot, L.F("clan.dialog.kick", ("name", t.Name)), () => Send(ClanRequest.Kick(id)));
                    });
                default:
                    return (L.T("clan.members.invite"), CommonSpec.Button.Blue, () => _dialogs.Input(L.T("clan.dialog.invite_title"), L.T("clan.dialog.invite_body"),
                        L.T("clan.dialog.invite_hint"), "", DialogSpec.InviteMax, L.T("clan.members.invite"), text =>
                        {
                            string name = text.Trim();
                            if (name.Length == 0) return null;
                            Send(ClanRequest.Invite(name));
                            return null;
                        }));
            }
        }

        // ---- Đơn xin ----

        void DrawApplications(RectTransform page, ClanMine mine)
        {
            Panel(page, "List", ApplicationsSpec.List);
            RectTransform rows = Scroll(page, "Rows", ApplicationsSpec.List, out _);
            IReadOnlyList<ClanApplication> list = Service.Applications;
            if (list == null || list.Count == 0)
                UiKit.Txt(rows, "Empty", list == null ? L.T("common.text.loading") : L.T("clan.applications.empty"),
                    TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.MiddleCenter), ApplicationsSpec.Empty);
            long now = GameClock.UtcNowMs;
            new ScrollList<ClanApplication>(rows, ApplicationsSpec.RowTop, ApplicationsSpec.RowStep, ApplicationsSpec.ContentPad, ApplicationsSpec.MinContentH,
                (_, i, top, a) =>
                {
                    Image card = UiKit.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, ApplicationsSpec.RowX, top, ApplicationsSpec.RowW,
                        ApplicationsSpec.RowH);
                    UiKit.Txt(card.transform, "Name", a.Name, TextStyle.Heading(HudFontSpec.Size18, Ink, TextAnchor.UpperLeft), ApplicationsSpec.Name);
                    UiKit.Txt(card.transform, "Info", L.F("clan.applications.level_ago", ("level", a.Level), ("ago", ClanText.Ago(a.AppliedAtMs, now))),
                        TextStyle.Body(HudFontSpec.Size16, Muted, TextAnchor.UpperLeft), ApplicationsSpec.Info);
                    ulong id = a.CharacterId;
                    ColorBtn(card.transform, L.T("clan.applications.approve"), CommonSpec.Button.Green, ApplicationsSpec.ApproveX, ApplicationsSpec.ButtonY,
                        ApplicationsSpec.ButtonW, ApplicationsSpec.ButtonH, () => Send(ClanRequest.Approve(id)), ApplicationsSpec.ButtonFont);
                    ColorBtn(card.transform, L.T("clan.applications.reject"), CommonSpec.Button.Gray, ApplicationsSpec.RejectX, ApplicationsSpec.ButtonY,
                        ApplicationsSpec.ButtonW, ApplicationsSpec.ButtonH, () => Send(ClanRequest.Reject(id)), ApplicationsSpec.ButtonFont);
                }).Fill(list ?? new ClanApplication[0]);
            UiKit.Txt(page, "Footer", L.T("clan.applications.expire"), TextStyle.Body(HudFontSpec.Size16, Muted, TextAnchor.MiddleCenter), ApplicationsSpec.Footer);
            ClanConfig config = Service.Config;
            ColorBtn(page, L.T("clan.applications.admission"), CommonSpec.Button.Blue, ApplicationsSpec.Admission, () =>
                _dialogs.Admission(mine.Admission, mine.MinLevel, config, (admission, levelText) =>
                {
                    string error = ClanErrorText.Of(ClanRules.CheckMinLevel(levelText, config, out int level), config);
                    if (error != null) return error;
                    Send(ClanRequest.SetAdmission(admission, level));
                    return null;
                }));
        }

        // ---- Nhật ký ----

        void DrawLog(RectTransform page)
        {
            Panel(page, "List", ClanLogSpec.List);
            RectTransform rows = Scroll(page, "Rows", ClanLogSpec.List, out _);
            IReadOnlyList<ClanLogLine> logs = Service.Logs;
            if (logs == null || logs.Count == 0)
                UiKit.Txt(rows, "Empty", logs == null ? L.T("common.text.loading") : L.T("clan.log.empty"), TextStyle.Body(HudFontSpec.Size16, SlateInk,
                    TextAnchor.MiddleCenter), ClanLogSpec.Empty);
            new ScrollList<ClanLogLine>(rows, ClanLogSpec.RowTop, ClanLogSpec.RowStep, ClanLogSpec.ContentPad, ClanLogSpec.MinContentH, (_, i, top, l) =>
            {
                UiKit.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, ClanLogSpec.RowX, top, ClanLogSpec.RowW, ClanLogSpec.RowH);
                TimeSpan offset = TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.FromUnixTimeMilliseconds((long)Math.Min(l.AtMs, long.MaxValue)).UtcDateTime);
                UiKit.Txt(rows, "Time " + i, ClanText.LogTime(l.AtMs, offset), TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.UpperLeft), ClanLogSpec.TextX,
                    top + ClanLogSpec.TimeDy, ClanLogSpec.TextW, ClanLogSpec.TimeH);
                UiKit.Txt(rows, "Text " + i, l.Text, TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), ClanLogSpec.TextX, top + ClanLogSpec.TextDy,
                    ClanLogSpec.TextW, ClanLogSpec.TextH);
            }).Fill(logs ?? new ClanLogLine[0]);
        }
    }
}
