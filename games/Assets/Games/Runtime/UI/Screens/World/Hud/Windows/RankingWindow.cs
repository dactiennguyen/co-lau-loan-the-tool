using System;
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
            HudState s = hud.State;
            RectTransform f = Dialog("Ranking", "Bảng xếp hạng", RankSpec.Box);
            Panel(f, "List", RankSpec.List);
            Label(f, "HeadRank", "Hạng", RankSpec.HeadSize, Ink, true, TextAnchor.MiddleCenter, RankSpec.HeadRank);
            Label(f, "HeadName", "Tên nhân vật", RankSpec.HeadSize, Ink, true, TextAnchor.MiddleCenter, RankSpec.HeadName);
            Text headValue = Label(f, "HeadValue", "", RankSpec.HeadSize, Ink, true, TextAnchor.MiddleCenter, RankSpec.HeadValue);
            RectTransform rows = Scroll(f, "Rows", RankSpec.Rows, out ScrollRect scroll);
            VBar(scroll, RankSpec.Rows.width, RankSpec.Rows.height);
            Text empty = Label(f, "Empty", "Chưa có dữ liệu xếp hạng.", RankSpec.EmptySize, Ink, false, TextAnchor.MiddleCenter, RankSpec.Empty);
            Image mine = Card(f, "Mine", HudCommonSpec.RowCardSelected, RankSpec.Mine);

            void Fill(int k)
            {
                s.rankTab = k;
                Clear(rows);
                Clear(mine.transform);
                HudState.RankTab tab = k < s.rankTabs.Count ? s.rankTabs[k] : null;
                headValue.text = tab != null ? tab.column : "";
                HudState.RankList data = k < s.rankLists.Count ? s.rankLists[k] : null;
                int n = data != null ? data.rows.Count : 0;
                for (int i = 0; i < n; i++)
                {
                    Image row = Card(rows, "Row " + i, HudCommonSpec.RowCard, 0, RankSpec.RowTop + RankSpec.RowStep * i, RankSpec.RowW, RankSpec.RowH);
                    RankCells(row.transform, data.rows[i].rank, data.rows[i].name, data.rows[i].reachedAt, data.rows[i].value);
                }
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(RankSpec.Rows.height, RankSpec.ContentPad + RankSpec.RowStep * n));
                scroll.verticalNormalizedPosition = 1;
                if (data == null || data.myRank < 0)
                    Label(mine.transform, "None", "Bạn chưa có tên trong bảng", RankSpec.EmptySize, Ink, false, TextAnchor.MiddleCenter, 0, 0,
                        RankSpec.RowW, RankSpec.RowH);
                else
                    RankCells(mine.transform, data.myRank, hud.Character != null ? hud.Character.name : "", data.myReachedAt, data.myValue);
            }

            string[] names = new string[s.rankTabs.Count];
            for (int i = 0; i < names.Length; i++) names[i] = s.rankTabs[i].name;
            int start = Mathf.Clamp(s.rankTab, 0, Mathf.Max(0, names.Length - 1));
            Rect tabs = RankSpec.Tabs;
            TabRow(f, "Tabs", names, start, tabs.x, tabs.y, tabs.width, tabs.height, RankSpec.TabW, RankSpec.TabGap, Fill);
            Fill(start);
        }

        static void RankCells(Transform row, int rank, string name, long reachedAt, int value)
        {
            bool medal = rank >= 1 && rank <= RankSpec.Row.MedalCount;
            if (medal)
            {
                Hu.Img(row, "Medal", RankSpec.Row.MedalPrefix + rank, RankSpec.Row.Medal);
                Azuki(Hu.Txt(row, "Rank", rank.ToString(), RankSpec.Row.MedalRankSize, Color.white, true, TextAnchor.MiddleCenter, RankSpec.Row.MedalRank,
                    Edge.TL, HudFontSpec.Outline, Color.black));
            }
            else Azuki(Label(row, "Rank", rank.ToString(), RankSpec.Row.RankSize, Color.black, false, TextAnchor.MiddleCenter, RankSpec.Row.Rank));
            bool time = reachedAt > 0;
            Label(row, "Name", NoTags(name), RankSpec.Row.NameSize, Ink, false, TextAnchor.MiddleCenter, RankSpec.Row.NameX,
                time ? RankSpec.Row.NameTimedY : 0, RankSpec.Row.NameW, time ? RankSpec.Row.NameTimedH : RankSpec.RowH);
            if (time) Label(row, "At", "Đạt lúc " + AtText(reachedAt), RankSpec.Row.AtSize, HudColorSpec.Gdx.Gray, false, TextAnchor.MiddleCenter, RankSpec.Row.At);
            Label(row, "Value", value.ToString(), RankSpec.Row.ValueSize, HudColorSpec.Gdx.DarkGray, false, TextAnchor.MiddleCenter, RankSpec.Row.Value);
        }

        static string AtText(long ms) =>
            DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TimeSpan.FromHours(RankSpec.UtcOffsetHours)).ToString(RankSpec.AtFormat);
    }
}
