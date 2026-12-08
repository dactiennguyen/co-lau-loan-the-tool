using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using BossRowSpec = Games.UI.Specs.HudBachHoSpec.Row;
using HistorySpec = Games.UI.Specs.HudBachHoSpec.History;
using HistoryRowSpec = Games.UI.Specs.HudBachHoSpec.History.Row;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hộp "Kết quả Bạch Hổ" (<c>com.mh.sqtq</c>, docs/app/events/17-bach-ho.md) và Lịch sử các phiên đã kết thúc. Lịch sử là phần riêng
    /// của bản làm lại (khác game gốc, chủ game chọn 08/12): nút Lịch sử → danh sách 20 phiên một trang, mới nhất trước → chạm một phiên
    /// → bảng của phiên đó vẽ bằng đúng bố cục bảng đang diễn ra, chỉ xem. Quay lại: bảng phiên cũ → danh sách → bảng đang diễn ra.
    /// </summary>
    sealed class BachHoWindow : HudWindowBase
    {
        public BachHoWindow(HudWindows host) : base(host) { }

        enum View
        {
            Live,
            History,
            Session,
        }

        /// <summary>Kích thước chọn một lần theo <see cref="StageMode"/>: khi dọc khung theo <see cref="HudBachHoSpec.Portrait"/>.</summary>
        readonly struct Geo
        {
            public readonly Rect Box;
            /// <summary>Dọc: danh sách hẹp hơn (âm) và cao hơn ngang.</summary>
            public readonly float Dw, Dh, Scale;

            Geo(Rect box, float dw, float dh, float scale)
            {
                Box = box;
                Dw = dw;
                Dh = dh;
                Scale = scale;
            }

            public static Geo Current()
            {
                if (!StageMode.Portrait) return new Geo(HudBachHoSpec.Box, 0, 0, 1);
                Vector4 grow = HudBachHoSpec.Grow;
                (int sw, int sh) = StageSize.Current();
                float fw = HudBachHoSpec.Portrait.FrameW(sw);
                Rect frame = FromStage(HudPortraitDialogSpec.Box(fw, HudBachHoSpec.Portrait.FrameH, sw, sh));
                var box = new Rect(frame.x + grow.x, frame.y + grow.y, fw - grow.x - grow.z, HudBachHoSpec.Portrait.FrameH - grow.y - grow.w);
                return new Geo(box, HudBachHoSpec.Portrait.Shrink(sw), HudBachHoSpec.Portrait.ListGrow, HudPortraitDialogSpec.Scale(fw, sw));
            }

            public Rect Wide(Rect r) => new Rect(r.x, r.y, r.width + Dw, r.height);

            /// <summary>Hàng dưới (dòng của mình, hàng nút): xuống theo danh sách cao thêm.</summary>
            public Rect Low(Rect r, float shift = 0) => new Rect(r.x + shift, r.y + Dh, r.width, r.height);
        }

        /// <summary>Đường tới nút Lịch sử trong cửa sổ đang mở (mock, test).</summary>
        internal static string HistoryButtonPath => "Frame/Content/" + L.T("bachho.history.button");

        /// <summary>Đường tới dòng phiên thứ <paramref name="i"/> của danh sách Lịch sử (mock, test).</summary>
        internal static string HistoryRowPath(int i) => "Frame/Content/Rows/Content/Session " + i;

        /// <summary>Đường tới nút Quay lại của Lịch sử (test).</summary>
        internal static string BackPath => "Frame/Content/" + L.T("bachho.history.back");

        View _view;
        ScrollRect _scroll;
        /// <summary>Chỗ đang cuộn của danh sách Lịch sử, giữ khi xem một phiên rồi quay lại.</summary>
        float _listScroll = 1;

        /// <summary>Nút Bạch Hổ: Online thì hỏi bảng của server (<see cref="IHudBachHo"/>) rồi vẽ bảng đang có.</summary>
        public void Open()
        {
            _view = View.Live;
            bool sent = Hud.BachHoHandler?.Refresh(true) ?? true;
            RectTransform f = Draw();
            if (!sent) UiKit.Toast(f, L.T("common.error.not_connected"));
        }

        /// <summary>Bảng (hay máu) của server vừa đổ vào <see cref="HudState"/>: vẽ lại nếu đang xem bảng đang diễn ra, giữ chỗ đang cuộn.</summary>
        public void Changed()
        {
            if (Current == "BachHo" && _view == View.Live) Draw(ScrollNow());
        }

        /// <summary>Trang Lịch sử hay bảng phiên cũ vừa đổ vào <see cref="HudState.BachHoHistory"/>: vẽ lại nếu đang xem Lịch sử.</summary>
        public void HistoryChanged()
        {
            if (Current == "BachHo" && _view != View.Live) Draw(ScrollNow());
        }

        float ScrollNow() => _scroll != null ? _scroll.verticalNormalizedPosition : 1;

        /// <summary>Nút Lịch sử: danh sách từ trang 1 (mới nhất).</summary>
        void OpenHistory() => AskPage(1);

        void AskPage(int page)
        {
            _view = View.History;
            _listScroll = 1;
            bool sent = Hud.BachHoHandler?.History(page) ?? true;
            RectTransform f = Draw();
            if (!sent) UiKit.Toast(f, L.T("common.error.not_connected"));
        }

        void OpenSession(ulong id)
        {
            _listScroll = ScrollNow();
            _view = View.Session;
            bool sent = Hud.BachHoHandler?.Session(id) ?? true;
            RectTransform f = Draw();
            if (!sent) UiKit.Toast(f, L.T("common.error.not_connected"));
        }

        void Back()
        {
            if (_view == View.Session)
            {
                _view = View.History;
                Draw(_listScroll);
            }
            else
            {
                _view = View.Live;
                Draw();
            }
        }

        RectTransform Draw(float scrollTo = 1)
        {
            var geo = Geo.Current();
            string title = L.T(_view == View.Live ? "bachho.window.title" : "bachho.history.title");
            RectTransform f = Dialog("BachHo", title, geo.Box, HudBachHoSpec.Grow);
            if (geo.Scale != 1) f.parent.localScale = new Vector3(geo.Scale, geo.Scale, 1);
            if (_view == View.History) DrawHistory(f, geo, scrollTo);
            else DrawBoard(f, geo, _view == View.Live ? Hud.State.BachHo : Hud.State.BachHoHistory.Board, scrollTo);
            return f;
        }

        /// <summary>Bảng công trạng: đang diễn ra (Làm mới + Lịch sử) hay của một phiên cũ (chỉ Quay lại).</summary>
        void DrawBoard(RectTransform f, Geo geo, BachHoState s, float scrollTo)
        {
            float dw = geo.Dw;
            UiKit.Txt(f, "Status", s.Status, TextStyle.Body(HudBachHoSpec.StatusSize, Ink, TextAnchor.MiddleCenter), geo.Wide(HudBachHoSpec.Status));
            UiKit.Txt(f, "Session", s.Session, TextStyle.Body(HudBachHoSpec.SessionSize, UiColor.Of(Palette.Gdx.DarkGray), TextAnchor.MiddleCenter),
                geo.Wide(HudBachHoSpec.Session));
            UiKit.Txt(f, "Killer", s.Killer, TextStyle.Body(HudBachHoSpec.KillerSize, UiColor.Of(Palette.Red), TextAnchor.MiddleCenter), geo.Wide(HudBachHoSpec.Killer));
            Text info = UiKit.Txt(f, "TierInfo", "", TextStyle.Body(HudBachHoSpec.TierInfoSize, UiColor.Of(Palette.Gdx.DarkGray), TextAnchor.MiddleCenter),
                geo.Wide(HudBachHoSpec.TierInfo));
            Rect listRect = new Rect(HudBachHoSpec.List.x, HudBachHoSpec.List.y, HudBachHoSpec.List.width + dw, HudBachHoSpec.List.height + geo.Dh);
            Panel(f, "List", listRect);
            RectTransform list = Scroll(f, "Rows", listRect, out ScrollRect scroll);
            void Fill(int tier)
            {
                s.Tier = tier; // vẽ lại khi bảng mới về giữ bậc đang xem
                list.ClearChildren();
                info.text = s.TierInfo.Length > tier ? s.TierInfo[tier] : "";
                List<BachHoState.BossRow> rows = s.Tiers.Length > tier ? s.Tiers[tier] : new List<BachHoState.BossRow>();
                for (int i = 0; i < rows.Count; i++) BossRow(list, i, rows[i], dw);
                ContentHeight(list, Mathf.Max(listRect.height, BossRowSpec.Top + BossRowSpec.Step * rows.Count));
                scroll.verticalNormalizedPosition = 1;
            }
            new TabStrip(HudBachHoSpec.Tiers, (i, click) => Tab(f, L.F("bachho.tab.tier", ("tier", i + 1)), i == s.Tier,
                HudBachHoSpec.TabX + HudBachHoSpec.TabStep * i, HudBachHoSpec.TabY, HudBachHoSpec.TabW, HudBachHoSpec.TabH, click), SetTab, Fill);
            Fill(s.Tier);
            scroll.verticalNormalizedPosition = scrollTo;
            _scroll = scroll;
            Rect mine = HudBachHoSpec.Mine;
            UiKit.Txt(f, "Mine", s.Mine, TextStyle.Body(HudBachHoSpec.MineSize, Ink, TextAnchor.MiddleLeft), new Rect(mine.x, mine.y + geo.Dh, mine.width + dw, mine.height));
            UiKit.Txt(f, "MineValue", s.MineValue, TextStyle.Body(HudBachHoSpec.MineSize, Ink, TextAnchor.MiddleRight), geo.Low(HudBachHoSpec.MineValue, dw));
            if (_view != View.Live)
            {
                Btn(f, L.T("bachho.history.back"), true, geo.Low(HistorySpec.Button, dw), Back);
                return;
            }
            Btn(f, L.T("common.button.refresh"), true, geo.Low(HudBachHoSpec.Refresh, dw / 2),
                () =>
                {
                    if (Hud.BachHoHandler == null || !Hud.BachHoHandler.Refresh(false)) UiKit.Toast(f, L.T("common.error.not_connected"));
                });
            Btn(f, L.T("bachho.history.button"), true, geo.Low(HistorySpec.Button, dw), OpenHistory);
        }

        /// <summary>Danh sách phiên đã kết thúc của trang đang xem, nút trang ở giữa hàng nút, Quay lại về bảng đang diễn ra.</summary>
        void DrawHistory(RectTransform f, Geo geo, float scrollTo)
        {
            BachHoHistoryState h = Hud.State.BachHoHistory;
            float dw = geo.Dw;
            UiKit.Txt(f, "Status", h.Status, TextStyle.Body(HudBachHoSpec.StatusSize, Ink, TextAnchor.MiddleCenter), geo.Wide(HudBachHoSpec.Status));
            Rect header = HistorySpec.Header;
            float cx = header.x + BossRowSpec.X;
            TextStyle head = TextStyle.Body(HistorySpec.HeaderSize, UiColor.Of(Palette.Gdx.DarkGray), TextAnchor.MiddleLeft);
            UiKit.Txt(f, "HeadTime", L.T("bachho.history.column.time"), head, Column(HistoryRowSpec.Time, cx, header));
            UiKit.Txt(f, "HeadResult", L.T("bachho.history.column.result"), head, Column(HistoryRowSpec.Result, cx, header));
            UiKit.Txt(f, "HeadKiller", L.T("bachho.history.column.killer"), head, Column(KillerColumn(dw), cx, header));
            UiKit.Txt(f, "HeadPlayers", L.T("bachho.history.column.players"),
                TextStyle.Body(HistorySpec.HeaderSize, UiColor.Of(Palette.Gdx.DarkGray), TextAnchor.MiddleRight), Column(PlayersColumn(dw), cx, header));
            Rect listRect = new Rect(HistorySpec.List.x, HistorySpec.List.y, HistorySpec.List.width + dw, HistorySpec.List.height + geo.Dh);
            Panel(f, "List", listRect);
            RectTransform list = Scroll(f, "Rows", listRect, out ScrollRect scroll);
            for (int i = 0; i < h.Sessions.Count; i++) SessionRow(list, i, h.Sessions[i], dw);
            ContentHeight(list, Mathf.Max(listRect.height, HistoryRowSpec.Top + BossRowSpec.Step * h.Sessions.Count));
            scroll.verticalNormalizedPosition = scrollTo;
            _scroll = scroll;
            int pages = Math.Max(1, h.Pages), page = Math.Min(h.Page, pages);
            bool prev = page > 1, next = page < pages;
            Btn(f, "<", prev, geo.Low(HistorySpec.Prev, dw / 2), () =>
            {
                if (prev) AskPage(page - 1);
            });
            UiKit.Txt(f, "Page", L.F("bachho.history.page", ("page", page), ("pages", pages)),
                TextStyle.Body(HistorySpec.PageSize, Ink, TextAnchor.MiddleCenter), geo.Low(HistorySpec.Page, dw / 2));
            Btn(f, ">", next, geo.Low(HistorySpec.Next, dw / 2), () =>
            {
                if (next) AskPage(page + 1);
            });
            Btn(f, L.T("bachho.history.back"), true, geo.Low(HistorySpec.Button, dw), Back);
        }

        static Rect Column(Rect col, float x, Rect header) => new Rect(x + col.x, header.y, col.width, header.height);

        static Rect KillerColumn(float dw)
        {
            Rect r = HistoryRowSpec.Killer;
            return new Rect(r.x, r.y, r.width + dw, r.height);
        }

        static Rect PlayersColumn(float dw)
        {
            Rect r = HistoryRowSpec.Players;
            return new Rect(r.x + dw, r.y, r.width, r.height);
        }

        void SessionRow(RectTransform list, int i, BachHoHistoryState.Entry e, float dw)
        {
            Image row = UiKit.Image("Session " + i, list, UiColor.Of(HudColorSpec.BossRow));
            UiKit.Put(row.rectTransform, BossRowSpec.X, HistoryRowSpec.Top + BossRowSpec.Step * i, BossRowSpec.W + dw, BossRowSpec.H);
            ulong id = e.Id;
            UiKit.Click(row, () => OpenSession(id)).transition = Selectable.Transition.None;
            TextStyle body = TextStyle.Body(HistoryRowSpec.Size, Color.black, TextAnchor.MiddleLeft);
            UiKit.Txt(row.transform, "Time", e.Time, body, HistoryRowSpec.Time);
            UiKit.Txt(row.transform, "Result", e.Result,
                TextStyle.Body(HistoryRowSpec.Size, e.Killed ? UiColor.Of(Palette.Red) : Color.blue, TextAnchor.MiddleLeft), HistoryRowSpec.Result);
            UiKit.Txt(row.transform, "Killer", e.Killer, body, KillerColumn(dw));
            UiKit.Txt(row.transform, "Players", e.Players, TextStyle.Body(HistoryRowSpec.Size, Color.black, TextAnchor.MiddleRight), PlayersColumn(dw));
        }

        /// <param name="dw">dọc: danh sách hẹp hơn ngang (<see cref="HudBachHoSpec.Portrait"/>); cột cấp và sát thương giữ khoảng cách tới mép phải.</param>
        static void BossRow(RectTransform list, int i, BachHoState.BossRow r, float dw = 0)
        {
            bool top3 = i < BossRowSpec.TopRanks;
            Image row = UiKit.Image("Row " + i, list, top3 ? UiColor.Of(HudColorSpec.BossTopRow) : UiColor.Of(HudColorSpec.BossRow));
            row.raycastTarget = false;
            UiKit.Put(row.rectTransform, BossRowSpec.X, BossRowSpec.Top + BossRowSpec.Step * i, BossRowSpec.W + dw, BossRowSpec.H);
            Color rank = i == 0 ? Color.red : i == 1 ? Color.blue : i == 2 ? UiColor.Of(Palette.Gdx.Orange) : Color.black;
            UiKit.Txt(row.transform, "Rank", (i + 1).ToString(), TextStyle.Heading(BossRowSpec.Size, rank, TextAnchor.MiddleCenter), BossRowSpec.Rank);
            UiKit.Txt(row.transform, "Name", r.Name, TextStyle.Body(BossRowSpec.Size, Color.black, TextAnchor.MiddleLeft), BossRowSpec.Name);
            Rect level = BossRowSpec.Level, damage = BossRowSpec.Damage;
            UiKit.Txt(row.transform, "Level", "Lv " + r.Level, TextStyle.Body(BossRowSpec.Size, Color.black, TextAnchor.MiddleLeft),
                new Rect(level.x + dw, level.y, level.width, level.height));
            UiKit.Txt(row.transform, "Damage", Dots(r.Damage), TextStyle.Body(BossRowSpec.Size, Color.black, TextAnchor.MiddleRight),
                new Rect(damage.x + dw, damage.y, damage.width, damage.height));
        }
    }
}
