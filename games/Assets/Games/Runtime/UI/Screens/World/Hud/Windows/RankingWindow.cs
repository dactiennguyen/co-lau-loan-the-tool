using System;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using RankSpec = Games.UI.Specs.HudRankingSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Ranking()
        {
            HudState s = _hud.State;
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
            Panel(f, "List", Grow(RankSpec.List, 0, dw, 0, dh));
            Label(f, "HeadRank", L.T("ranking.head.rank"), RankSpec.HeadSize, Ink, true, TextAnchor.MiddleCenter, RankSpec.HeadRank);
            Label(f, "HeadName", L.T("ranking.head.name"), RankSpec.HeadSize, Ink, true, TextAnchor.MiddleCenter, Grow(RankSpec.HeadName, dw / 2, 0, 0, 0));
            Text headValue = Label(f, "HeadValue", "", RankSpec.HeadSize, Ink, true, TextAnchor.MiddleCenter, Grow(RankSpec.HeadValue, dw, 0, 0, 0));
            Rect rowsRect = Grow(RankSpec.Rows, 0, dw, 0, dh);
            RectTransform rows = Scroll(f, "Rows", rowsRect, out ScrollRect scroll);
            VBar(scroll, rowsRect.width, rowsRect.height);
            Text empty = Label(f, "Empty", L.T("ranking.window.empty"), RankSpec.EmptySize, Ink, false, TextAnchor.MiddleCenter,
                Grow(RankSpec.Empty, 0, dw, 0, dh));
            Image mine = Card(f, "Mine", HudCommonSpec.RowCardSelected, Grow(RankSpec.Mine, 0, dw, dh, 0));

            void Fill(int k)
            {
                s.RankTabIndex = k;
                Clear(rows);
                Clear(mine.transform);
                HudState.RankTab tab = k < s.RankTabs.Count ? s.RankTabs[k] : null;
                headValue.text = tab != null ? tab.Column : "";
                HudState.RankList data = k < s.RankLists.Count ? s.RankLists[k] : null;
                int n = data != null ? data.Rows.Count : 0;
                for (int i = 0; i < n; i++)
                {
                    Image row = Card(rows, "Row " + i, HudCommonSpec.RowCard, 0, RankSpec.RowTop + RankSpec.RowStep * i, rowW, RankSpec.RowH);
                    RankCells(row.transform, data.Rows[i].Rank, data.Rows[i].Name, data.Rows[i].ReachedAt, data.Rows[i].Value, dw);
                }
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(rowsRect.height, RankSpec.ContentPad + RankSpec.RowStep * n));
                scroll.verticalNormalizedPosition = 1;
                if (data == null || data.MyRank < 0)
                    Label(mine.transform, "None", L.T("ranking.window.not_ranked"), RankSpec.EmptySize, Ink, false, TextAnchor.MiddleCenter, 0, 0,
                        rowW, RankSpec.RowH);
                else
                    RankCells(mine.transform, data.MyRank, _hud.Character != null ? _hud.Character.name : "", data.MyReachedAt, data.MyValue, dw);
            }

            string[] names = new string[s.RankTabs.Count];
            for (int i = 0; i < names.Length; i++) names[i] = s.RankTabs[i].Name;
            int start = Mathf.Clamp(s.RankTabIndex, 0, Mathf.Max(0, names.Length - 1));
            Rect tabs = RankSpec.Tabs;
            TabRow(f, "Tabs", names, start, tabs.x, tabs.y, tabs.width + dw, tabs.height, RankSpec.TabW, RankSpec.TabGap, Fill);
            Fill(start);
        }

        /// <param name="dw">dọc: cột tên rộng thêm (<see cref="RankSpec.Portrait"/>), tên và giờ dời dw/2, cột số dời dw.</param>
        static void RankCells(Transform row, int rank, string name, long reachedAt, int value, float dw = 0)
        {
            bool medal = rank >= 1 && rank <= RankSpec.Row.MedalCount;
            if (medal)
            {
                HudUi.Img(row, "Medal", RankSpec.Row.MedalPrefix + rank, RankSpec.Row.Medal);
                Azuki(HudUi.Txt(row, "Rank", rank.ToString(), RankSpec.Row.MedalRankSize, Color.white, true, TextAnchor.MiddleCenter, RankSpec.Row.MedalRank,
                    Edge.TL, HudFontSpec.Outline, Color.black));
            }
            else Azuki(Label(row, "Rank", rank.ToString(), RankSpec.Row.RankSize, Color.black, false, TextAnchor.MiddleCenter, RankSpec.Row.Rank));
            bool time = reachedAt > 0;
            Label(row, "Name", NoTags(name), RankSpec.Row.NameSize, Ink, false, TextAnchor.MiddleCenter, RankSpec.Row.NameX + dw / 2,
                time ? RankSpec.Row.NameTimedY : 0, RankSpec.Row.NameW, time ? RankSpec.Row.NameTimedH : RankSpec.RowH);
            Rect at = RankSpec.Row.At, val = RankSpec.Row.Value;
            if (time) Label(row, "At", L.F("ranking.row.reached_at", ("time", AtText(reachedAt))), RankSpec.Row.AtSize, HudColorSpec.Gdx.Gray, false, TextAnchor.MiddleCenter,
                new Rect(at.x + dw / 2, at.y, at.width, at.height));
            Label(row, "Value", value.ToString(), RankSpec.Row.ValueSize, HudColorSpec.Gdx.DarkGray, false, TextAnchor.MiddleCenter,
                new Rect(val.x + dw, val.y, val.width, val.height));
        }

        static string AtText(long ms) =>
            DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TimeSpan.FromHours(RankSpec.UtcOffsetHours)).ToString(RankSpec.AtFormat);
    }
}
