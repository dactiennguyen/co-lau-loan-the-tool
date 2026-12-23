using System;
using Games.Core.Ranking;
using Games.Core.Social;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using RankSpec = Games.UI.Specs.HudRankingSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class RankingWindow : HudWindowBase
    {
        Action _refill;
        PlayerMenuPopup _menu;

        public RankingWindow(HudWindows host) : base(host) { }

        /// <summary>Popup "Xem thông tin", "Kết bạn" của dòng vừa chạm (test, mock); null khi không mở.</summary>
        internal PlayerMenuPopup RowMenu => _menu != null && _menu.Open ? _menu : null;

        /// <summary>Bảng của server vừa tới (Online): vẽ lại tab đang xem của cửa sổ BXH đang mở.</summary>
        public void Changed()
        {
            if (Current == "Ranking") _refill?.Invoke();
        }

        /// <summary>Nút cúp, "ranking" của mock: BXH chung, gửi RankingOpen.</summary>
        public void Open() => Open(false);

        /// <summary>BXH Đấu Trường (Lôi Đài Quan › Bảng xếp hạng) ở tab mã <paramref name="tabId"/>: chỉ tab 7–10, server đã gửi bảng nên
        /// không xin lại.</summary>
        public void OpenArena(int tabId)
        {
            Hud.RankingOpening(true);
            int index = Hud.State.Ranking.Tabs.FindIndex(t => t.Id == tabId);
            Hud.State.Ranking.TabIndex = Mathf.Max(0, index);
            Open(true);
        }

        void Open(bool arena)
        {
            if (!arena) Hud.RankingOpening(false);
            HudState s = Hud.State;
            Rect box = RankSpec.Box;
            float dw = 0, dh = 0;
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                dw = RankSpec.Portrait.Grow(sw);
                dh = RankSpec.Portrait.ListGrow;
                box = FromStage(HudPortraitDialogSpec.Box(box.width + dw, box.height + dh, sw, sh));
            }
            Rect Grow(Rect r, float x, float w, float y, float h) => new Rect(r.x + x, r.y + y, r.width + w, r.height + h);
            float rowW = RankSpec.RowW + dw;
            RectTransform f = Dialog("Ranking", L.T("ranking.window.title"), box);
            RectTransform listPanel = Panel(f, "List", Grow(RankSpec.List, 0, dw, 0, dh)).rectTransform;
            UiKit.Txt(f, "HeadRank", L.T("ranking.head.rank"), TextStyle.Heading(RankSpec.HeadSize, Ink, TextAnchor.MiddleCenter), RankSpec.HeadRank);
            Text headName = UiKit.Txt(f, "HeadName", L.T("ranking.head.name"), TextStyle.Heading(RankSpec.HeadSize, Ink, TextAnchor.MiddleCenter), Grow(RankSpec.HeadName, dw / 2, 0, 0, 0));
            Text headValue = UiKit.Txt(f, "HeadValue", "", TextStyle.Heading(RankSpec.HeadSize, Ink, TextAnchor.MiddleCenter), Grow(RankSpec.HeadValue, dw, 0, 0, 0));
            Rect rowsRect = Grow(RankSpec.Rows, 0, dw, 0, dh);
            RectTransform rows = Scroll(f, "Rows", rowsRect, out ScrollRect scroll);
            VBar(scroll, rowsRect.width, rowsRect.height);
            Text empty = UiKit.Txt(f, "Empty", L.T("ranking.window.empty"), TextStyle.Body(RankSpec.EmptySize, Ink, TextAnchor.MiddleCenter),
                Grow(RankSpec.Empty, 0, dw, 0, dh));
            Image mine = Card(f, "Mine", HudCommonSpec.RowCardSelected, Grow(RankSpec.Mine, 0, dw, dh, 0));

            void Fill(int k)
            {
                s.Ranking.TabIndex = k;
                CloseRowMenu();
                rows.ClearChildren(detach: true);
                mine.transform.ClearChildren(detach: true);
                RankingState.RankTab tab = k < s.Ranking.Tabs.Count ? s.Ranking.Tabs[k] : null;
                headValue.text = tab != null ? tab.Column : "";
                RankingState.RankList data = k < s.Ranking.Lists.Count ? s.Ranking.Lists[k] : null;
                int n = data != null ? data.Rows.Count : 0;
                for (int i = 0; i < n; i++)
                {
                    Image row = Card(rows, "Row " + i, HudCommonSpec.RowCard, 0, RankSpec.RowTop + RankSpec.RowStep * i, rowW, RankSpec.RowH);
                    RankingState.RankRow r = data.Rows[i];
                    RankCells(row.transform, r.Rank, r.Name, r.ReachedAt, r.Value, dw);
                    int tabId = tab != null ? tab.Id : k;
                    if (RankingMenu.Opens(tabId, r.Id, r.Name, Hud.Character != null ? Hud.Character.name : null))
                        UiKit.Click(row, () => TapRow(row, r, tabId, f, headName.rectTransform, listPanel)).transition = Selectable.Transition.None;
                }
                bool loading = data != null && data.Loading;
                empty.text = loading ? L.T("common.text.loading") : L.T("ranking.window.empty");
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(rowsRect.height, RankSpec.ContentPad + RankSpec.RowStep * n));
                scroll.verticalNormalizedPosition = 1;
                if (loading) return; // dòng của mình để trống tới khi server trả
                if (data == null || data.MyRank < 0)
                    UiKit.Txt(mine.transform, "None", L.T("ranking.window.not_ranked"), TextStyle.Body(RankSpec.EmptySize, Ink, TextAnchor.MiddleCenter), 0, 0,
                        rowW, RankSpec.RowH);
                else
                    RankCells(mine.transform, data.MyRank, RankingMenu.MineName(tab != null ? tab.Id : k, Hud.Character != null ? Hud.Character.name : "",
                        Hud.Character?.clan?.name), data.MyReachedAt, data.MyValue, dw);
            }

            string built = null;
            int BuildTabs()
            {
                Transform old = f.Find("Tabs");
                if (old != null)
                {
                    old.SetParent(null, false);
                    UnityEngine.Object.Destroy(old.gameObject);
                }
                string[] names = new string[s.Ranking.Tabs.Count];
                for (int i = 0; i < names.Length; i++) names[i] = s.Ranking.Tabs[i].Name;
                int at = Mathf.Clamp(s.Ranking.TabIndex, 0, Mathf.Max(0, names.Length - 1));
                Rect tabs = RankSpec.Tabs;
                TabRow(f, "Tabs", names, at, tabs.x, tabs.y, tabs.width + dw, tabs.height, RankSpec.TabW, RankSpec.TabGap, k =>
                {
                    Fill(k);
                    Hud.RankingTabPicked(k);
                });
                built = TabsKey(s.Ranking.Tabs);
                return at;
            }

            int start = BuildTabs();
            _refill = () =>
            {
                // Danh sách tab là của server (RankingTabs tới sau khi cửa sổ đã mở bằng tab của client): khác hàng tab đang vẽ
                // (tab server thêm như 11 "Danh vọng") thì dựng lại hàng tab.
                if (TabsKey(s.Ranking.Tabs) != built) BuildTabs();
                Fill(s.Ranking.TabIndex);
            };
            Fill(start);
            if (!arena) Hud.RankingOpened(start);
        }

        /// <summary>Mã và tên các tab, để biết hàng tab đang vẽ còn khớp <see cref="RankingState.Tabs"/> không.</summary>
        static string TabsKey(System.Collections.Generic.List<RankingState.RankTab> tabs)
        {
            var sb = new System.Text.StringBuilder();
            foreach (RankingState.RankTab t in tabs) sb.Append(t.Id).Append(':').Append(t.Name).Append('\n');
            return sb.ToString();
        }

        /// <summary>
        /// Chạm dòng người chơi (<c>com.g.e.sqfv</c> gọi <c>sqfw</c>; docs/app/hud-windows.md#chạm-dòng-bxh): dòng sáng lên, popup hai nút
        /// giữa cột tên, dưới dòng (tràn đáy khung danh sách thì lên trên dòng). Popup đóng thì dòng về như cũ.
        /// </summary>
        void TapRow(Image row, RankingState.RankRow r, int tabId, RectTransform frame, RectTransform headName, RectTransform list)
        {
            CloseRowMenu();
            var space = (RectTransform)CurrentRoot;
            if (space == null) return;
            // Toạ độ trong khung BXH (khung neo giữa màn): không phụ thuộc cỡ màn lúc chạm.
            Rect at = PlayerMenuPopup.StageRect(frame, row.rectTransform), head = PlayerMenuPopup.StageRect(frame, headName),
                bottom = PlayerMenuPopup.StageRect(frame, list);
            PlayerMenuPopup.Placement place = PlayerMenuPopup.ForRow(head.center.x, at.yMin, at.yMax, bottom.yMax, RankingMenu.Items.Count);
            row.sprite = UiKit.Sliced(HudCommonSpec.RowCardSelected, HudCommonSpec.RowCardSlice);
            _menu = new PlayerMenuPopup(space, RankingMenu.Items, _ => PlayerMenuBlock.None, a => RunRow(a, r, tabId), null, place, () =>
            {
                if (row != null) row.sprite = UiKit.Sliced(HudCommonSpec.RowCard, HudCommonSpec.RowCardSlice);
            }, frame);
        }

        void CloseRowMenu()
        {
            _menu?.Close();
            _menu = null;
        }

        /// <summary>
        /// Xem thông tin: bảng Thông tin xin bằng nguồn BXH (server trả cả người offline, như <c>c2s/1255</c> của game gốc); nút đóng của
        /// bảng mở lại BXH ở tab đang xem. Kết bạn: như menu người chơi, cấp lấy từ cột số của tab cấp.
        /// </summary>
        void RunRow(PlayerAction a, RankingState.RankRow r, int tabId)
        {
            _menu = null;
            switch (a)
            {
                case PlayerAction.ViewInfo:
                    Host.PlayerInfo(r.Id, r.Name, InfoFrom.Ranking, () => Open(Hud.State.Ranking.Arena));
                    return;
                case PlayerAction.AddFriend:
                    HudToast(Hud.AddFriend(r.Id, r.Name, RankingMenu.LevelOf(tabId, r.Value), false));
                    return;
            }
        }

        protected internal override void OnHide() => _menu = null; // popup nằm trong gốc cửa sổ, huỷ cùng gốc

        /// <param name="dw">dọc: cột tên rộng thêm (<see cref="RankSpec.Portrait"/>), tên và giờ dời dw/2, cột số dời dw.</param>
        /// <remarks>Cột số nhóm nghìn bằng "." (<see cref="Games.Core.Arena.ArenaTab.Group"/>): điểm Đấu Trường như ảnh DT5 p52 ("1.012");
        /// tab chung cũng vậy cho đồng bộ [Suy luận: chưa chụp tab chung có số ≥ 1000].</remarks>
        static void RankCells(Transform row, int rank, string name, long reachedAt, int value, float dw = 0)
        {
            bool medal = rank >= 1 && rank <= RankSpec.Row.MedalCount;
            if (medal)
            {
                UiKit.Img(row, "Medal", RankSpec.Row.MedalPrefix + rank, RankSpec.Row.Medal);
                Azuki(UiKit.Txt(row, "Rank", rank.ToString(), TextStyle.Heading(RankSpec.Row.MedalRankSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), RankSpec.Row.MedalRank));
            }
            else Azuki(UiKit.Txt(row, "Rank", rank.ToString(), TextStyle.Body(RankSpec.Row.RankSize, Color.black, TextAnchor.MiddleCenter), RankSpec.Row.Rank));
            bool time = reachedAt > 0;
            UiKit.Txt(row, "Name", NoTags(name), TextStyle.Body(RankSpec.Row.NameSize, Ink, TextAnchor.MiddleCenter), RankSpec.Row.NameX + dw / 2,
                time ? RankSpec.Row.NameTimedY : 0, RankSpec.Row.NameW, time ? RankSpec.Row.NameTimedH : RankSpec.RowH);
            Rect at = RankSpec.Row.At, val = RankSpec.Row.Value;
            if (time) UiKit.Txt(row, "At", L.F("ranking.row.reached_at", ("time", AtText(reachedAt))), TextStyle.Body(RankSpec.Row.AtSize, HudColorSpec.Gdx.Gray, TextAnchor.MiddleCenter),
                new Rect(at.x + dw / 2, at.y, at.width, at.height));
            UiKit.Txt(row, "Value", Games.Core.Arena.ArenaTab.Group(value), TextStyle.Body(RankSpec.Row.ValueSize, HudColorSpec.Gdx.DarkGray, TextAnchor.MiddleCenter),
                new Rect(val.x + dw, val.y, val.width, val.height));
        }

        static string AtText(long ms) =>
            DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TimeSpan.FromHours(RankSpec.UtcOffsetHours)).ToString(RankSpec.AtFormat);
    }
}
