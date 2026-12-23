using System;
using Games.Core.ClanWar;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using RankSpec = Games.UI.Specs.HudRankingSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bố cục cửa sổ xếp hạng Tranh Bá: khung, cột như BXH (<see cref="RankSpec"/>); dọc thì rộng và cao thêm như BXH dọc
    /// (<see cref="RankSpec.Portrait"/>).
    /// </summary>
    readonly struct ClanWarRankingGeo
    {
        public readonly Rect Box;
        /// <summary>Rộng thêm (cột tên và cột số dời theo), cao thêm của danh sách.</summary>
        public readonly float Dw, Dh;

        ClanWarRankingGeo(Rect box, float dw, float dh)
        {
            Box = box;
            Dw = dw;
            Dh = dh;
        }

        public static ClanWarRankingGeo Current()
        {
            if (!StageMode.Portrait) return new ClanWarRankingGeo(RankSpec.Box, 0, 0);
            (int sw, int sh) = StageSize.Current();
            float dw = RankSpec.Portrait.Grow(sw), dh = RankSpec.Portrait.ListGrow;
            Rect box = FromStage(HudPortraitDialogSpec.Box(RankSpec.Box.width + dw, RankSpec.Box.height + dh, sw, sh));
            return new ClanWarRankingGeo(box, dw, dh);
        }

        /// <summary><paramref name="r"/> dời ngang <paramref name="x"/>, dọc <paramref name="y"/>, rộng thêm <paramref name="w"/>, cao thêm <paramref name="h"/>.</summary>
        public static Rect Grow(Rect r, float x, float w, float y, float h) => new Rect(r.x + x, r.y + y, r.width + w, r.height + h);
    }

    /// <summary>
    /// Cửa sổ xếp hạng Tranh Bá (nút Xếp hạng của khung trên bản đồ; docs/remake/clan-war-plan.md mục 7, 9): hai tab Sát Thương Boss / Chiến
    /// PK, mỗi dòng hạng, tên sứ quân, số; dòng sứ quân mình tô sáng, hàng dưới cùng là sứ quân mình. Bảng tới thì vẽ lại tab đang xem.
    /// </summary>
    sealed class ClanWarRankingWindow : HudWindowBase
    {
        public const string WindowName = "ClanWarRanking";

        Action _refill;

        public ClanWarRankingWindow(HudWindows host) : base(host) { }

        /// <summary>Bảng của server vừa tới: vẽ lại tab đang xem nếu cửa sổ đang mở.</summary>
        public void Changed()
        {
            if (Current == WindowName) _refill?.Invoke();
        }

        public void Open(ClanWarBoardKind tab)
        {
            ClanWarPanelState war = Hud.State.ClanWar;
            war.Tab = tab;
            var g = ClanWarRankingGeo.Current();
            float rowW = RankSpec.RowW + g.Dw;
            RectTransform f = Dialog(WindowName, L.T("clan_war.ranking.title"), g.Box);
            Panel(f, "List", ClanWarRankingGeo.Grow(RankSpec.List, 0, g.Dw, 0, g.Dh));
            UiKit.Txt(f, "HeadRank", L.T("ranking.head.rank"), TextStyle.Heading(RankSpec.HeadSize, Ink, TextAnchor.MiddleCenter), RankSpec.HeadRank);
            UiKit.Txt(f, "HeadName", L.T("clan_war.ranking.head_clan"), TextStyle.Heading(RankSpec.HeadSize, Ink, TextAnchor.MiddleCenter),
                ClanWarRankingGeo.Grow(RankSpec.HeadName, g.Dw / 2, 0, 0, 0));
            Text headValue = UiKit.Txt(f, "HeadValue", "", TextStyle.Heading(RankSpec.HeadSize, Ink, TextAnchor.MiddleCenter),
                ClanWarRankingGeo.Grow(RankSpec.HeadValue, g.Dw, 0, 0, 0));
            Rect rowsRect = ClanWarRankingGeo.Grow(RankSpec.Rows, 0, g.Dw, 0, g.Dh);
            RectTransform rows = Scroll(f, "Rows", rowsRect, out ScrollRect scroll);
            VBar(scroll, rowsRect.width, rowsRect.height);
            Text empty = UiKit.Txt(f, "Empty", "", TextStyle.Body(RankSpec.EmptySize, Ink, TextAnchor.MiddleCenter),
                ClanWarRankingGeo.Grow(RankSpec.Empty, 0, g.Dw, 0, g.Dh));
            Image mine = Card(f, "Mine", HudCommonSpec.RowCardSelected, ClanWarRankingGeo.Grow(RankSpec.Mine, 0, g.Dw, g.Dh, 0));

            ClanWarBoardKind? drawn = null;

            void Fill(ClanWarBoardKind k)
            {
                // Vẽ lại cùng tab (bảng mới về, nhịp trạng thái): giữ chỗ đang cuộn; đổi tab thì về đầu.
                float keep = drawn == k ? scroll.verticalNormalizedPosition : 1;
                drawn = k;
                war.Tab = k;
                rows.ClearChildren(detach: true);
                mine.transform.ClearChildren(detach: true);
                headValue.text = ClanWarText.Column(k);
                ClanWarBoard board = war.Board(k);
                int n = board != null ? board.Rows.Count : 0;
                for (int i = 0; i < n; i++)
                {
                    ClanWarRow r = board.Rows[i];
                    bool own = ClanWarRules.IsMine(r, board.MyClanId);
                    Image row = Card(rows, "Row " + i, own ? HudCommonSpec.RowCardSelected : HudCommonSpec.RowCard, 0,
                        RankSpec.RowTop + RankSpec.RowStep * i, rowW, RankSpec.RowH);
                    Cells(row.transform, r.Rank, r.Name, r.Value, g.Dw);
                }
                empty.text = board == null ? L.T("common.text.loading") : L.T("clan_war.ranking.empty");
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(rowsRect.height, RankSpec.ContentPad + RankSpec.RowStep * n));
                scroll.verticalNormalizedPosition = keep;
                if (board == null) return; // hàng của mình để trống tới khi server trả
                if (board.MyRank <= 0)
                    UiKit.Txt(mine.transform, "None", ClanWarText.NotRanked(board), TextStyle.Body(RankSpec.EmptySize, Ink, TextAnchor.MiddleCenter), 0, 0,
                        rowW, RankSpec.RowH);
                else Cells(mine.transform, board.MyRank, board.MyClanName, board.MyValue, g.Dw);
            }

            string[] names = { ClanWarText.Board(ClanWarBoardKind.Boss), ClanWarText.Board(ClanWarBoardKind.Pk) };
            Rect tabs = RankSpec.Tabs;
            TabRow(f, "Tabs", names, (int)tab, tabs.x, tabs.y, tabs.width + g.Dw, tabs.height, HudClanWarSpec.Ranking.TabW, RankSpec.TabGap,
                k => Fill((ClanWarBoardKind)k));
            _refill = () => Fill(war.Tab);
            Fill(tab);
            Hud.WantClanWarBoard(); // một lần mỗi lần mở: gói trả về có cả hai bảng
        }

        protected internal override void OnHide() => _refill = null;

        /// <summary>Hạng (ba hạng đầu có huy chương như BXH), tên sứ quân giữa cột tên, số nhóm nghìn.</summary>
        static void Cells(Transform row, int rank, string name, ulong value, float dw)
        {
            if (rank >= 1 && rank <= RankSpec.Row.MedalCount)
            {
                UiKit.Img(row, "Medal", RankSpec.Row.MedalPrefix + rank, RankSpec.Row.Medal);
                Azuki(UiKit.Txt(row, "Rank", rank.ToString(), TextStyle.Heading(RankSpec.Row.MedalRankSize, Color.white, TextAnchor.MiddleCenter)
                    .Outlined(HudFontSpec.Outline), RankSpec.Row.MedalRank));
            }
            else Azuki(UiKit.Txt(row, "Rank", rank.ToString(), TextStyle.Body(RankSpec.Row.RankSize, Color.black, TextAnchor.MiddleCenter), RankSpec.Row.Rank));
            UiKit.Txt(row, "Name", NoTags(name), TextStyle.Body(RankSpec.Row.NameSize, Ink, TextAnchor.MiddleCenter), RankSpec.Row.NameX + dw / 2, 0,
                RankSpec.Row.NameW, RankSpec.RowH);
            Rect val = RankSpec.Row.Value;
            UiKit.Txt(row, "Value", ClanWarText.Number(value), TextStyle.Body(RankSpec.Row.ValueSize, HudColorSpec.Gdx.DarkGray, TextAnchor.MiddleCenter),
                new Rect(val.x + dw, val.y, val.width, val.height));
        }
    }
}
