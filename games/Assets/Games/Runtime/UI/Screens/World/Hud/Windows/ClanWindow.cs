using System;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ActivitySpec = Games.UI.Specs.HudClanSpec.Activity;
using ClanListSpec = Games.UI.Specs.HudClanSpec.List;
using ClanLogSpec = Games.UI.Specs.HudClanSpec.Log;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using MembersSpec = Games.UI.Specs.HudClanSpec.Members;
using OverviewSpec = Games.UI.Specs.HudClanSpec.Overview;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class ClanWindow : HudWindowBase
    {
        public ClanWindow(HudWindows host) : base(host) { }

        public void Open(int tab)
        {
            HudState s = Hud.State;
            Rect box = HudClanSpec.Box;
            float scale = 1;
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                box = FromStage(HudPortraitDialogSpec.Box(HudClanSpec.Portrait.W, HudClanSpec.Portrait.H, sw, sh));
                scale = HudPortraitDialogSpec.Scale(HudClanSpec.Portrait.W, sw);
            }
            RectTransform f = Win("Clan", L.T("clan.window.title"), box, scale);
            if (string.IsNullOrEmpty(s.Clan.Name)) ClanList(f, s);
            else ClanMine(f, s, tab);
        }

        void ClanList(RectTransform f, HudState s)
        {
            float l = HudClanSpec.L, w = HudClanSpec.W;
            TextField(f, "Search", L.T("clan.list.search_hint"), ClanListSpec.SearchMax, l, ClanListSpec.SearchY, w - ClanListSpec.SearchPad, ClanListSpec.SearchH);
            ColorBtn(f, L.T("common.button.find"), CommonSpec.Button.Blue, l + w - ClanListSpec.FindW, ClanListSpec.SearchY, ClanListSpec.FindW, ClanListSpec.SearchH, null);
            Panel(f, "List", ClanListSpec.Panel);
            RectTransform rows = Scroll(f, "Rows", ClanListSpec.Rows, out _);
            if (s.Clan.Clans.Count == 0)
                UiKit.Txt(rows, "Empty", L.T("clan.list.empty"), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.MiddleCenter), 0, ClanListSpec.EmptyY, w,
                    ClanListSpec.EmptyH);
            const float rowH = ClanListSpec.RowH;
            for (int i = 0; i < s.Clan.Clans.Count; i++)
            {
                ClanState.Clan c = s.Clan.Clans[i];
                Image row = UiKit.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, ClanListSpec.RowX, ClanListSpec.RowTop + rowH * i, w,
                    rowH - ClanListSpec.RowGap);
                UiKit.Img(row.transform, "Flag", HudClanSpec.TagPrefix + Mathf.Clamp(c.Flag, 0, HudClanSpec.MaxFlag), ClanListSpec.FlagX,
                    (rowH - ClanListSpec.RowGap - ClanListSpec.FlagH) / 2, ClanListSpec.FlagW, ClanListSpec.FlagH);
                UiKit.Txt(row.transform, "Name", c.Name, TextStyle.Body(HudFontSpec.Size18, Ink, TextAnchor.UpperLeft), ClanListSpec.Name);
                UiKit.Txt(row.transform, "Info", L.F("clan.info.level_members", ("level", c.Level), ("members", c.Members), ("capacity", c.Capacity)), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), ClanListSpec.Info);
                UiKit.Txt(row.transform, "Leader", L.F("clan.info.leader", ("name", c.Leader)), TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.UpperLeft), ClanListSpec.Leader);
                if (c.Members < c.Capacity)
                    ColorBtn(row.transform, L.T("clan.list.join"), CommonSpec.Button.Blue, w - ClanListSpec.JoinRight, (rowH - ClanListSpec.RowGap - ClanListSpec.JoinH) / 2,
                        ClanListSpec.JoinW, ClanListSpec.JoinH, null, ClanListSpec.JoinSize);
            }
            ContentHeight(rows, Mathf.Max(ClanListSpec.MinContentH, rowH * s.Clan.Clans.Count + ClanListSpec.ContentPad));
            float by = ClanListSpec.BottomY, bh = ClanListSpec.BottomH;
            ColorBtn(f, "<", CommonSpec.Button.Blue, l, by, ClanListSpec.NavSize, ClanListSpec.NavSize, null);
            UiKit.Txt(f, "Page", L.F("clan.list.page", ("page", 1)), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.MiddleCenter), l + ClanListSpec.PageDx, by, ClanListSpec.PageW, bh);
            ColorBtn(f, ">", CommonSpec.Button.Blue, l + ClanListSpec.NextDx, by, ClanListSpec.NavSize, ClanListSpec.NavSize, null);
            ColorBtn(f, L.T("clan.list.zones"), CommonSpec.Button.Blue, l + w - ClanListSpec.ZonesRight, by, ClanListSpec.ZonesW, bh, null);
            ColorBtn(f, L.T("clan.list.create"), CommonSpec.Button.Yellow, l + w - ClanListSpec.CreateRight, by, ClanListSpec.CreateW, bh, null);
        }

        void ClanMine(RectTransform f, HudState s, int tab)
        {
            string[] names = { L.T("clan.tab.overview"), L.T("clan.tab.activity"), L.T("clan.tab.members"), L.T("clan.tab.log") };
            TabStrip tabs = null;
            RectTransform page = UiKit.Node(f, "Page", HudClanSpec.Page);
            void Show(int k)
            {
                tabs.Select(k);
                page.ClearChildren();
                switch (k)
                {
                    case 0: ClanOverview(page, s); break;
                    case 1: ClanActivity(page, s); break;
                    case 2: ClanMembers(page, s); break;
                    default: ClanLog(page, s); break;
                }
            }
            tabs = new TabStrip(names.Length, (i, click) => Tab(f, names[i], i == tab, HudClanSpec.TabX + HudClanSpec.TabStep * i, HudClanSpec.TabY,
                HudClanSpec.TabW, HudClanSpec.TabH, click), SetTab, Show, selectOnClick: false);
            Show(Mathf.Clamp(tab, 0, names.Length - 1));
        }

        static void ClanOverview(RectTransform page, HudState s)
        {
            UiKit.Img(page, "Banner", HudClanSpec.BannerPrefix + Mathf.Clamp(s.Clan.Flag, 0, HudClanSpec.MaxFlag), OverviewSpec.Banner);
            UiKit.Txt(page, "Name", s.Clan.Name, TextStyle.Body(HudFontSpec.Size18, Ink, TextAnchor.UpperLeft), OverviewSpec.Name);
            int count = s.Clan.Members.Count;
            UiKit.Txt(page, "Level", L.F("clan.info.level_members", ("level", s.Clan.Level), ("members", count), ("capacity", s.Clan.Capacity)), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), OverviewSpec.Level);
            string leader = !string.IsNullOrEmpty(s.Clan.Leader) ? s.Clan.Leader : count > 0 ? s.Clan.Members[0].Name : "";
            UiKit.Txt(page, "Leader", L.F("clan.info.leader", ("name", leader)), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), OverviewSpec.Leader);
            (string label, string icon, string value, float ratio, string bar)[] rows =
            {
                (L.T("clan.overview.prestige"), OverviewSpec.Prestige, Dots(s.Clan.Prestige) + " / " + Dots(s.Clan.PrestigeNext),
                    s.Clan.PrestigeNext > 0 ? (float)s.Clan.Prestige / s.Clan.PrestigeNext : 0, CommonSpec.BarPrestige),
                (L.T("clan.overview.fund"), OverviewSpec.Fund, Dots(s.Clan.Fund) + " / " + Dots(s.Clan.FundMax),
                    s.Clan.FundMax > 0 ? (float)s.Clan.Fund / s.Clan.FundMax : 0, CommonSpec.BarExp),
                (L.T("clan.overview.merit"), OverviewSpec.Merit,
                    L.F("clan.overview.merit_value", ("merit", s.Clan.WeekMerit), ("donated", s.Clan.Donated), ("max", s.Clan.DonateMax)), -1, null),
                (L.T("clan.overview.upkeep"), CommonSpec.Xu, Dots(s.Clan.Upkeep) + " Xu", -1, null),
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
            UiKit.Txt(page, "Notice", string.IsNullOrEmpty(s.Clan.Notice) ? L.T("clan.overview.notice_empty") : L.F("clan.overview.notice", ("notice", s.Clan.Notice)),
                TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), OverviewSpec.Notice);
            ColorBtn(page, L.T("clan.overview.donate"), CommonSpec.Button.Yellow, OverviewSpec.Donate, null);
            ColorBtn(page, L.T("clan.overview.leave"), CommonSpec.Button.Red, OverviewSpec.Leave, null);
        }

        static void ClanActivity(RectTransform page, HudState s)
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
            Act("Raid", ActivitySpec.Raid, L.T("clan.activity.raid"), L.F("clan.activity.left", ("left", s.Clan.RaidLeft), ("max", s.Clan.RaidMax)),
                ActivitySpec.RaidY);
            Act("Boss", ActivitySpec.Boss, L.T("clan.activity.boss"), L.F("clan.activity.left", ("left", s.Clan.BossLeft), ("max", s.Clan.BossMax)),
                ActivitySpec.BossY);
            Act("War", HudClanSpec.TagPrefix + Mathf.Clamp(s.Clan.Flag, 0, HudClanSpec.MaxFlag), L.T("clan.activity.war"), L.T("clan.activity.war_time"),
                ActivitySpec.WarY);
            ColorBtn(c, L.T("clan.activity.view"), CommonSpec.Button.Blue, ActivitySpec.View, null);
            Box("Status", ActivitySpec.StatusY, ActivitySpec.StatusH);
            UiKit.Txt(c, "Status Title", L.T("clan.activity.status_none"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperCenter), ActivitySpec.StatusTitle);
            UiKit.Txt(c, "Status Sub", L.T("clan.activity.status_hint"), TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.UpperCenter), ActivitySpec.StatusSub);
            UiKit.Txt(c, "GoalsTitle", L.T("clan.activity.goals"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperLeft), ActivitySpec.GoalsTitle);
            float y = ActivitySpec.GoalTop;
            for (int i = 0; i < s.Clan.Goals.Count; i++, y += ActivitySpec.GoalStep)
            {
                ClanState.ClanGoal g = s.Clan.Goals[i];
                Box("Goal " + i, y, ActivitySpec.GoalH);
                UiKit.Img(c, "Goal Icon " + i, HudClanSpec.GoalPrefix + Mathf.Clamp(g.Icon, HudClanSpec.MinGoalIcon, HudClanSpec.MaxGoalIcon), ActivitySpec.GoalIconX,
                    y + ActivitySpec.GoalIconDy, ActivitySpec.GoalIconSize, ActivitySpec.GoalIconSize);
                UiKit.Txt(c, "Goal Name " + i, g.Name, TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), ActivitySpec.GoalTextX, y + ActivitySpec.GoalNameDy,
                    ActivitySpec.GoalTextW, ActivitySpec.GoalNameH);
                UiKit.Txt(c, "Goal Mine " + i, L.F("clan.activity.goal_mine", ("mine", g.Mine)), TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.UpperLeft), ActivitySpec.GoalTextX,
                    y + ActivitySpec.GoalMineDy, ActivitySpec.GoalTextW, ActivitySpec.GoalMineH);
                if (g.Done)
                    UiKit.Txt(c, "Goal Done " + i, L.T("clan.activity.goal_done"), TextStyle.Body(HudFontSpec.Size14, OwnedInk, TextAnchor.UpperRight), ActivitySpec.GoalBarX,
                        y + ActivitySpec.GoalDoneDy, ActivitySpec.GoalBarW, ActivitySpec.GoalDoneH);
                UiKit.Img(c, "Goal Trough " + i, CommonSpec.Trough, ActivitySpec.GoalBarX, y + ActivitySpec.GoalTroughDy, ActivitySpec.GoalBarW,
                    ActivitySpec.GoalTroughH);
                Image fill = UiKit.Img(c, "Goal Fill " + i, CommonSpec.BarPrestige, ActivitySpec.GoalFillX, y + ActivitySpec.GoalFillDy, ActivitySpec.GoalFillW,
                    ActivitySpec.GoalFillH);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = Mathf.Clamp01(g.Done ? 1 : g.Progress);
            }
            ContentHeight(c, Mathf.Max(ActivitySpec.MinContentH, y + ActivitySpec.ContentPad));
        }

        static void ClanMembers(RectTransform page, HudState s)
        {
            UiKit.Txt(page, "HeadName", L.T("clan.members.head_name"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperLeft), MembersSpec.HeadName);
            UiKit.Txt(page, "HeadLevel", L.T("clan.members.head_level"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperCenter), MembersSpec.HeadLevel);
            UiKit.Txt(page, "HeadRole", L.T("clan.members.head_role"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperCenter), MembersSpec.HeadRole);
            UiKit.Txt(page, "HeadMerit", L.T("clan.members.head_merit"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.UpperRight), MembersSpec.HeadMerit);
            Panel(page, "List", MembersSpec.List);
            RectTransform rows = Scroll(page, "Rows", MembersSpec.List, out _);
            new ScrollList<ClanState.ClanMember>(rows, MembersSpec.RowTop, MembersSpec.RowStep, MembersSpec.ContentPad, MembersSpec.MinContentH, (_, i, top, m) =>
            {
                UiKit.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, MembersSpec.RowX, top, MembersSpec.RowW, MembersSpec.RowH);
                bool leader = m.Role == ServerTextSpec.Clan.Leader;
                UiKit.Img(rows, "Dot " + i, m.Online ? CommonSpec.Online : CommonSpec.Offline, MembersSpec.DotX, top + MembersSpec.DotDy, MembersSpec.DotW, MembersSpec.DotH);
                UiKit.Img(rows, "Role " + i, HudClanSpec.RolePrefix + (leader ? MembersSpec.RoleLeader : m.Role == ServerTextSpec.Clan.Elite ? MembersSpec.RoleElite : MembersSpec.RoleNone),
                    MembersSpec.RoleX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                UiKit.Txt(rows, "Name " + i, m.Name, TextStyle.Body(HudFontSpec.Size16, leader ? Ink : AmberInk, TextAnchor.UpperLeft), MembersSpec.NameX,
                    top + MembersSpec.TextDy, MembersSpec.NameW, MembersSpec.TextH);
                UiKit.Txt(rows, "Level " + i, m.Level.ToString(), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperCenter), MembersSpec.LevelX,
                    top + MembersSpec.TextDy, MembersSpec.LevelW, MembersSpec.TextH);
                UiKit.Txt(rows, "RoleName " + i, m.Role, TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperCenter), MembersSpec.RoleNameX, top + MembersSpec.TextDy,
                    MembersSpec.RoleNameW, MembersSpec.TextH);
                UiKit.Img(rows, "MeritIcon " + i, OverviewSpec.Merit, MembersSpec.MeritIconX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                UiKit.Txt(rows, "Merit " + i, Dots(m.Merit), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperRight), MembersSpec.MeritX, top + MembersSpec.TextDy,
                    MembersSpec.MeritW, MembersSpec.TextH);
            }).Fill(s.Clan.Members);
        }

        static void ClanLog(RectTransform page, HudState s)
        {
            Panel(page, "List", ClanLogSpec.List);
            RectTransform rows = Scroll(page, "Rows", ClanLogSpec.List, out _);
            if (s.Clan.Logs.Count == 0)
                UiKit.Txt(rows, "Empty", L.T("clan.log.empty"), TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.MiddleCenter), ClanLogSpec.Empty);
            new ScrollList<ClanState.ClanLog>(rows, ClanLogSpec.RowTop, ClanLogSpec.RowStep, ClanLogSpec.ContentPad, ClanLogSpec.MinContentH, (_, i, top, l) =>
            {
                UiKit.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, ClanLogSpec.RowX, top, ClanLogSpec.RowW, ClanLogSpec.RowH);
                UiKit.Txt(rows, "Time " + i, l.Time, TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.UpperLeft), ClanLogSpec.TextX, top + ClanLogSpec.TimeDy,
                    ClanLogSpec.TextW, ClanLogSpec.TimeH);
                UiKit.Txt(rows, "Text " + i, l.Text, TextStyle.Body(HudFontSpec.Size16, SlateInk, TextAnchor.UpperLeft), ClanLogSpec.TextX, top + ClanLogSpec.TextDy,
                    ClanLogSpec.TextW, ClanLogSpec.TextH);
            }).Fill(s.Clan.Logs);
        }
    }
}
