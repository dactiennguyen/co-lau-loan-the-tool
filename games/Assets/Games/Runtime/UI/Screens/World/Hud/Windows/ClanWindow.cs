using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ActivitySpec = Games.UI.Specs.HudClanSpec.Activity;
using ClanListSpec = Games.UI.Specs.HudClanSpec.List;
using ClanLogSpec = Games.UI.Specs.HudClanSpec.Log;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using MembersSpec = Games.UI.Specs.HudClanSpec.Members;
using OverviewSpec = Games.UI.Specs.HudClanSpec.Overview;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Clan(int tab = 0)
        {
            HudState s = hud.State;
            RectTransform f = Win("Clan", "Sứ quân", HudClanSpec.Box);
            if (string.IsNullOrEmpty(s.clanName)) ClanList(f, s);
            else ClanMine(f, s, tab);
        }

        void ClanList(RectTransform f, HudState s)
        {
            float L = HudClanSpec.L, W = HudClanSpec.W;
            TextField(f, "Search", "Tìm theo tên sứ quân", ClanListSpec.SearchMax, L, ClanListSpec.SearchY, W - ClanListSpec.SearchPad, ClanListSpec.SearchH);
            ColorBtn(f, "Tìm", CommonSpec.Button.Blue, L + W - ClanListSpec.FindW, ClanListSpec.SearchY, ClanListSpec.FindW, ClanListSpec.SearchH, null);
            Panel(f, "List", ClanListSpec.Panel);
            RectTransform rows = Scroll(f, "Rows", ClanListSpec.Rows, out _);
            if (s.clans.Count == 0)
                Label(rows, "Empty", "Chưa có sứ quân nào.", HudFontSpec.Size16, SlateInk, false, TextAnchor.MiddleCenter, 0, ClanListSpec.EmptyY, W,
                    ClanListSpec.EmptyH);
            const float RowH = ClanListSpec.RowH;
            for (int i = 0; i < s.clans.Count; i++)
            {
                HudState.Clan c = s.clans[i];
                Image row = Hu.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, ClanListSpec.RowX, ClanListSpec.RowTop + RowH * i, W,
                    RowH - ClanListSpec.RowGap);
                Hu.Img(row.transform, "Flag", HudClanSpec.TagPrefix + Mathf.Clamp(c.flag, 0, HudClanSpec.MaxFlag), ClanListSpec.FlagX,
                    (RowH - ClanListSpec.RowGap - ClanListSpec.FlagH) / 2, ClanListSpec.FlagW, ClanListSpec.FlagH);
                Label(row.transform, "Name", c.name, HudFontSpec.Size18, Ink, false, TextAnchor.UpperLeft, ClanListSpec.Name);
                Label(row.transform, "Info", "Cấp " + c.level + ", " + c.members + " / " + c.capacity + " quân", HudFontSpec.Size16, SlateInk, false,
                    TextAnchor.UpperLeft, ClanListSpec.Info);
                Label(row.transform, "Leader", "Chủ soái: " + c.leader, HudFontSpec.Size14, Muted, false, TextAnchor.UpperLeft, ClanListSpec.Leader);
                if (c.members < c.capacity)
                    ColorBtn(row.transform, "Xin vào", CommonSpec.Button.Blue, W - ClanListSpec.JoinRight, (RowH - ClanListSpec.RowGap - ClanListSpec.JoinH) / 2,
                        ClanListSpec.JoinW, ClanListSpec.JoinH, null, ClanListSpec.JoinSize);
            }
            ContentHeight(rows, Mathf.Max(ClanListSpec.MinContentH, RowH * s.clans.Count + ClanListSpec.ContentPad));
            float by = ClanListSpec.BottomY, bh = ClanListSpec.BottomH;
            ColorBtn(f, "<", CommonSpec.Button.Blue, L, by, ClanListSpec.NavSize, ClanListSpec.NavSize, null);
            Label(f, "Page", "Trang 1", HudFontSpec.Size16, SlateInk, false, TextAnchor.MiddleCenter, L + ClanListSpec.PageDx, by, ClanListSpec.PageW, bh);
            ColorBtn(f, ">", CommonSpec.Button.Blue, L + ClanListSpec.NextDx, by, ClanListSpec.NavSize, ClanListSpec.NavSize, null);
            ColorBtn(f, "12 châu", CommonSpec.Button.Blue, L + W - ClanListSpec.ZonesRight, by, ClanListSpec.ZonesW, bh, null);
            ColorBtn(f, "Lập sứ quân", CommonSpec.Button.Yellow, L + W - ClanListSpec.CreateRight, by, ClanListSpec.CreateW, bh, null);
        }

        void ClanMine(RectTransform f, HudState s, int tab)
        {
            string[] names = { "Tổng quan", "Hoạt động", "Thành viên", "Nhật ký" };
            var tabs = new Image[names.Length];
            RectTransform page = Hu.Node(f, "Page", HudClanSpec.Page);
            void Show(int k)
            {
                for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == k);
                DestroyChildren(page);
                switch (k)
                {
                    case 0: ClanOverview(page, s); break;
                    case 1: ClanActivity(page, s); break;
                    case 2: ClanMembers(page, s); break;
                    default: ClanLog(page, s); break;
                }
            }
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(f, names[i], i == tab, HudClanSpec.TabX + HudClanSpec.TabStep * i, HudClanSpec.TabY, HudClanSpec.TabW, HudClanSpec.TabH,
                    () => Show(k));
            }
            Show(Mathf.Clamp(tab, 0, names.Length - 1));
        }

        static void ClanOverview(RectTransform page, HudState s)
        {
            Hu.Img(page, "Banner", HudClanSpec.BannerPrefix + Mathf.Clamp(s.clanFlag, 0, HudClanSpec.MaxFlag), OverviewSpec.Banner);
            Label(page, "Name", s.clanName, HudFontSpec.Size18, Ink, false, TextAnchor.UpperLeft, OverviewSpec.Name);
            int count = s.clanMembers.Count;
            Label(page, "Level", "Cấp " + s.clanLevel + ", " + count + " / " + s.clanCapacity + " quân", HudFontSpec.Size16, SlateInk, false,
                TextAnchor.UpperLeft, OverviewSpec.Level);
            string leader = !string.IsNullOrEmpty(s.clanLeader) ? s.clanLeader : count > 0 ? s.clanMembers[0].name : "";
            Label(page, "Leader", "Chủ soái: " + leader, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperLeft, OverviewSpec.Leader);
            (string label, string icon, string value, float ratio, string bar)[] rows =
            {
                ("Thanh thế", OverviewSpec.Prestige, Dots(s.clanPrestige) + " / " + Dots(s.clanPrestigeNext),
                    s.clanPrestigeNext > 0 ? (float)s.clanPrestige / s.clanPrestigeNext : 0, CommonSpec.BarPrestige),
                ("Quân lương", OverviewSpec.Fund, Dots(s.clanFund) + " / " + Dots(s.clanFundMax),
                    s.clanFundMax > 0 ? (float)s.clanFund / s.clanFundMax : 0, CommonSpec.BarExp),
                ("Quân công tuần", OverviewSpec.Merit, s.clanWeekMerit + "  (góp " + s.clanDonated + " / " + s.clanDonateMax + ")", -1, null),
                ("Duy trì / tuần", CommonSpec.Xu, Dots(s.clanUpkeep) + " Xu", -1, null),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float top = OverviewSpec.RowTop + OverviewSpec.RowStep * i;
                Hu.Img(page, rows[i].label + " Icon", rows[i].icon, OverviewSpec.IconX, top + OverviewSpec.IconDy, OverviewSpec.IconSize, OverviewSpec.IconSize);
                Label(page, rows[i].label, rows[i].label, HudFontSpec.Size16, Ink, false, TextAnchor.UpperLeft, OverviewSpec.LabelX, top + OverviewSpec.TextDy,
                    OverviewSpec.LabelW, OverviewSpec.TextH);
                if (rows[i].bar != null)
                {
                    Hu.Img(page, rows[i].label + " Trough", CommonSpec.Trough, OverviewSpec.TroughX, top + OverviewSpec.TroughDy, OverviewSpec.TroughW,
                        OverviewSpec.TroughH);
                    Image fill = Hu.Img(page, rows[i].label + " Fill", rows[i].bar, OverviewSpec.FillX, top + OverviewSpec.FillDy, OverviewSpec.FillW,
                        OverviewSpec.FillH);
                    fill.type = Image.Type.Filled;
                    fill.fillMethod = Image.FillMethod.Horizontal;
                    fill.fillAmount = Mathf.Clamp01(rows[i].ratio);
                }
                Label(page, rows[i].label + " Value", rows[i].value, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperRight, OverviewSpec.ValueX,
                    top + OverviewSpec.TextDy, OverviewSpec.ValueW, OverviewSpec.TextH);
            }
            Hu.Nine(page, "NoticeBox", CommonSpec.RowCard, CommonSpec.RowCardSlice, OverviewSpec.NoticeBox);
            Label(page, "Notice", string.IsNullOrEmpty(s.clanNotice) ? "Cáo thị: (chưa có)" : "Cáo thị: " + s.clanNotice, HudFontSpec.Size16, SlateInk, false,
                TextAnchor.UpperLeft, OverviewSpec.Notice);
            ColorBtn(page, "Góp", CommonSpec.Button.Yellow, OverviewSpec.Donate, null);
            ColorBtn(page, "Rời", CommonSpec.Button.Red, OverviewSpec.Leave, null);
        }

        static void ClanActivity(RectTransform page, HudState s)
        {
            RectTransform c = Scroll(page, "Body", ActivitySpec.Body, out _);
            void Box(string name, float y, float h) => Hu.Nine(c, name, CommonSpec.RowCard, CommonSpec.RowCardSlice, ActivitySpec.BoxX, y, HudClanSpec.W, h);
            void Act(string name, string icon, string title, string sub, float y)
            {
                Box(name, y, ActivitySpec.ActH);
                Hu.Img(c, name + " Icon", icon, ActivitySpec.IconX, y + ActivitySpec.IconDy, ActivitySpec.IconSize, ActivitySpec.IconSize);
                Label(c, name + " Title", title, HudFontSpec.Size18, Ink, false, TextAnchor.UpperLeft, ActivitySpec.TextX, y + ActivitySpec.TitleDy,
                    ActivitySpec.TextW, ActivitySpec.TitleH);
                Label(c, name + " Sub", sub, HudFontSpec.Size14, Muted, false, TextAnchor.UpperLeft, ActivitySpec.TextX, y + ActivitySpec.SubDy,
                    ActivitySpec.TextW, ActivitySpec.SubH);
            }
            Act("Raid", ActivitySpec.Raid, "Tiễu phỉ", $"Còn {s.clanRaidLeft} / {s.clanRaidMax} lượt tuần này", ActivitySpec.RaidY);
            Act("Boss", ActivitySpec.Boss, "Phỉ tướng", $"Còn {s.clanBossLeft} / {s.clanBossMax} lượt tuần này", ActivitySpec.BossY);
            Act("War", HudClanSpec.TagPrefix + Mathf.Clamp(s.clanFlag, 0, HudClanSpec.MaxFlag), "Tranh hùng 12 châu", "Công thành Chủ nhật 19:00 đến 21:00",
                ActivitySpec.WarY);
            ColorBtn(c, "Xem", CommonSpec.Button.Blue, ActivitySpec.View, null);
            Box("Status", ActivitySpec.StatusY, ActivitySpec.StatusH);
            Label(c, "Status Title", "Chưa có lượt nào đang diễn ra", HudFontSpec.Size16, Ink, false, TextAnchor.UpperCenter, ActivitySpec.StatusTitle);
            Label(c, "Status Sub", "Gặp NPC Quân Sư Trại trong doanh trại để khởi binh (Thống lĩnh trở lên).", HudFontSpec.Size14, Muted, false,
                TextAnchor.UpperCenter, ActivitySpec.StatusSub);
            Label(c, "GoalsTitle", "Mục tiêu tuần", HudFontSpec.Size16, Ink, false, TextAnchor.UpperLeft, ActivitySpec.GoalsTitle);
            float y = ActivitySpec.GoalTop;
            for (int i = 0; i < s.clanGoals.Count; i++, y += ActivitySpec.GoalStep)
            {
                HudState.ClanGoal g = s.clanGoals[i];
                Box("Goal " + i, y, ActivitySpec.GoalH);
                Hu.Img(c, "Goal Icon " + i, HudClanSpec.GoalPrefix + Mathf.Clamp(g.icon, HudClanSpec.MinGoalIcon, HudClanSpec.MaxGoalIcon), ActivitySpec.GoalIconX,
                    y + ActivitySpec.GoalIconDy, ActivitySpec.GoalIconSize, ActivitySpec.GoalIconSize);
                Label(c, "Goal Name " + i, g.name, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperLeft, ActivitySpec.GoalTextX, y + ActivitySpec.GoalNameDy,
                    ActivitySpec.GoalTextW, ActivitySpec.GoalNameH);
                Label(c, "Goal Mine " + i, "Bạn góp " + g.mine, HudFontSpec.Size14, Muted, false, TextAnchor.UpperLeft, ActivitySpec.GoalTextX,
                    y + ActivitySpec.GoalMineDy, ActivitySpec.GoalTextW, ActivitySpec.GoalMineH);
                if (g.done)
                    Label(c, "Goal Done " + i, "Đã đạt", HudFontSpec.Size14, OwnedInk, false, TextAnchor.UpperRight, ActivitySpec.GoalBarX,
                        y + ActivitySpec.GoalDoneDy, ActivitySpec.GoalBarW, ActivitySpec.GoalDoneH);
                Hu.Img(c, "Goal Trough " + i, CommonSpec.Trough, ActivitySpec.GoalBarX, y + ActivitySpec.GoalTroughDy, ActivitySpec.GoalBarW,
                    ActivitySpec.GoalTroughH);
                Image fill = Hu.Img(c, "Goal Fill " + i, CommonSpec.BarPrestige, ActivitySpec.GoalFillX, y + ActivitySpec.GoalFillDy, ActivitySpec.GoalFillW,
                    ActivitySpec.GoalFillH);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = Mathf.Clamp01(g.done ? 1 : g.progress);
            }
            ContentHeight(c, Mathf.Max(ActivitySpec.MinContentH, y + ActivitySpec.ContentPad));
        }

        static void ClanMembers(RectTransform page, HudState s)
        {
            Label(page, "HeadName", "Thành viên", HudFontSpec.Size16, Ink, false, TextAnchor.UpperLeft, MembersSpec.HeadName);
            Label(page, "HeadLevel", "Cấp", HudFontSpec.Size16, Ink, false, TextAnchor.UpperCenter, MembersSpec.HeadLevel);
            Label(page, "HeadRole", "Chức", HudFontSpec.Size16, Ink, false, TextAnchor.UpperCenter, MembersSpec.HeadRole);
            Label(page, "HeadMerit", "Quân công", HudFontSpec.Size16, Ink, false, TextAnchor.UpperRight, MembersSpec.HeadMerit);
            Panel(page, "List", MembersSpec.List);
            RectTransform rows = Scroll(page, "Rows", MembersSpec.List, out _);
            for (int i = 0; i < s.clanMembers.Count; i++)
            {
                HudState.ClanMember m = s.clanMembers[i];
                float top = MembersSpec.RowTop + MembersSpec.RowStep * i;
                Hu.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, MembersSpec.RowX, top, MembersSpec.RowW, MembersSpec.RowH);
                bool leader = m.role == "Chủ soái";
                Hu.Img(rows, "Dot " + i, m.online ? CommonSpec.Online : CommonSpec.Offline, MembersSpec.DotX, top + MembersSpec.DotDy, MembersSpec.DotW, MembersSpec.DotH);
                Hu.Img(rows, "Role " + i, HudClanSpec.RolePrefix + (leader ? MembersSpec.RoleLeader : m.role == "Tinh binh" ? MembersSpec.RoleElite : MembersSpec.RoleNone),
                    MembersSpec.RoleX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                Label(rows, "Name " + i, m.name, HudFontSpec.Size16, leader ? Ink : AmberInk, false, TextAnchor.UpperLeft, MembersSpec.NameX,
                    top + MembersSpec.TextDy, MembersSpec.NameW, MembersSpec.TextH);
                Label(rows, "Level " + i, m.level.ToString(), HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperCenter, MembersSpec.LevelX,
                    top + MembersSpec.TextDy, MembersSpec.LevelW, MembersSpec.TextH);
                Label(rows, "RoleName " + i, m.role, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperCenter, MembersSpec.RoleNameX, top + MembersSpec.TextDy,
                    MembersSpec.RoleNameW, MembersSpec.TextH);
                Hu.Img(rows, "MeritIcon " + i, OverviewSpec.Merit, MembersSpec.MeritIconX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                Label(rows, "Merit " + i, Dots(m.merit), HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperRight, MembersSpec.MeritX, top + MembersSpec.TextDy,
                    MembersSpec.MeritW, MembersSpec.TextH);
            }
            ContentHeight(rows, Mathf.Max(MembersSpec.MinContentH, MembersSpec.ContentPad + MembersSpec.RowStep * s.clanMembers.Count));
        }

        static void ClanLog(RectTransform page, HudState s)
        {
            Panel(page, "List", ClanLogSpec.List);
            RectTransform rows = Scroll(page, "Rows", ClanLogSpec.List, out _);
            if (s.clanLogs.Count == 0)
                Label(rows, "Empty", "Chưa có nhật ký.", HudFontSpec.Size16, SlateInk, false, TextAnchor.MiddleCenter, ClanLogSpec.Empty);
            for (int i = 0; i < s.clanLogs.Count; i++)
            {
                HudState.ClanLog l = s.clanLogs[i];
                float top = ClanLogSpec.RowTop + ClanLogSpec.RowStep * i;
                Hu.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, ClanLogSpec.RowX, top, ClanLogSpec.RowW, ClanLogSpec.RowH);
                Label(rows, "Time " + i, l.time, HudFontSpec.Size14, Muted, false, TextAnchor.UpperLeft, ClanLogSpec.TextX, top + ClanLogSpec.TimeDy,
                    ClanLogSpec.TextW, ClanLogSpec.TimeH);
                Label(rows, "Text " + i, l.text, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperLeft, ClanLogSpec.TextX, top + ClanLogSpec.TextDy,
                    ClanLogSpec.TextW, ClanLogSpec.TextH);
            }
            ContentHeight(rows, Mathf.Max(ClanLogSpec.MinContentH, ClanLogSpec.ContentPad + ClanLogSpec.RowStep * s.clanLogs.Count));
        }
    }
}
