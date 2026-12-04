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

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Clan(int tab = 0)
        {
            HudState s = _hud.State;
            Rect box = HudClanSpec.Box;
            float scale = 1;
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                box = FromStage(HudPortraitDialogSpec.Box(HudClanSpec.Portrait.W, HudClanSpec.Portrait.H, sw, sh));
                scale = HudPortraitDialogSpec.Scale(HudClanSpec.Portrait.W, sw);
            }
            RectTransform f = Win("Clan", "Sứ quân", box, scale);
            if (string.IsNullOrEmpty(s.ClanName)) ClanList(f, s);
            else ClanMine(f, s, tab);
        }

        void ClanList(RectTransform f, HudState s)
        {
            float l = HudClanSpec.L, w = HudClanSpec.W;
            TextField(f, "Search", "Tìm theo tên sứ quân", ClanListSpec.SearchMax, l, ClanListSpec.SearchY, w - ClanListSpec.SearchPad, ClanListSpec.SearchH);
            ColorBtn(f, "Tìm", CommonSpec.Button.Blue, l + w - ClanListSpec.FindW, ClanListSpec.SearchY, ClanListSpec.FindW, ClanListSpec.SearchH, null);
            Panel(f, "List", ClanListSpec.Panel);
            RectTransform rows = Scroll(f, "Rows", ClanListSpec.Rows, out _);
            if (s.Clans.Count == 0)
                Label(rows, "Empty", "Chưa có sứ quân nào.", HudFontSpec.Size16, SlateInk, false, TextAnchor.MiddleCenter, 0, ClanListSpec.EmptyY, w,
                    ClanListSpec.EmptyH);
            const float rowH = ClanListSpec.RowH;
            for (int i = 0; i < s.Clans.Count; i++)
            {
                HudState.Clan c = s.Clans[i];
                Image row = HudUi.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, ClanListSpec.RowX, ClanListSpec.RowTop + rowH * i, w,
                    rowH - ClanListSpec.RowGap);
                HudUi.Img(row.transform, "Flag", HudClanSpec.TagPrefix + Mathf.Clamp(c.Flag, 0, HudClanSpec.MaxFlag), ClanListSpec.FlagX,
                    (rowH - ClanListSpec.RowGap - ClanListSpec.FlagH) / 2, ClanListSpec.FlagW, ClanListSpec.FlagH);
                Label(row.transform, "Name", c.Name, HudFontSpec.Size18, Ink, false, TextAnchor.UpperLeft, ClanListSpec.Name);
                Label(row.transform, "Info", "Cấp " + c.Level + ", " + c.Members + " / " + c.Capacity + " quân", HudFontSpec.Size16, SlateInk, false,
                    TextAnchor.UpperLeft, ClanListSpec.Info);
                Label(row.transform, "Leader", "Chủ soái: " + c.Leader, HudFontSpec.Size14, Muted, false, TextAnchor.UpperLeft, ClanListSpec.Leader);
                if (c.Members < c.Capacity)
                    ColorBtn(row.transform, "Xin vào", CommonSpec.Button.Blue, w - ClanListSpec.JoinRight, (rowH - ClanListSpec.RowGap - ClanListSpec.JoinH) / 2,
                        ClanListSpec.JoinW, ClanListSpec.JoinH, null, ClanListSpec.JoinSize);
            }
            ContentHeight(rows, Mathf.Max(ClanListSpec.MinContentH, rowH * s.Clans.Count + ClanListSpec.ContentPad));
            float by = ClanListSpec.BottomY, bh = ClanListSpec.BottomH;
            ColorBtn(f, "<", CommonSpec.Button.Blue, l, by, ClanListSpec.NavSize, ClanListSpec.NavSize, null);
            Label(f, "Page", "Trang 1", HudFontSpec.Size16, SlateInk, false, TextAnchor.MiddleCenter, l + ClanListSpec.PageDx, by, ClanListSpec.PageW, bh);
            ColorBtn(f, ">", CommonSpec.Button.Blue, l + ClanListSpec.NextDx, by, ClanListSpec.NavSize, ClanListSpec.NavSize, null);
            ColorBtn(f, "12 châu", CommonSpec.Button.Blue, l + w - ClanListSpec.ZonesRight, by, ClanListSpec.ZonesW, bh, null);
            ColorBtn(f, "Lập sứ quân", CommonSpec.Button.Yellow, l + w - ClanListSpec.CreateRight, by, ClanListSpec.CreateW, bh, null);
        }

        void ClanMine(RectTransform f, HudState s, int tab)
        {
            string[] names = { "Tổng quan", "Hoạt động", "Thành viên", "Nhật ký" };
            var tabs = new Image[names.Length];
            RectTransform page = HudUi.Node(f, "Page", HudClanSpec.Page);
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
            HudUi.Img(page, "Banner", HudClanSpec.BannerPrefix + Mathf.Clamp(s.ClanFlag, 0, HudClanSpec.MaxFlag), OverviewSpec.Banner);
            Label(page, "Name", s.ClanName, HudFontSpec.Size18, Ink, false, TextAnchor.UpperLeft, OverviewSpec.Name);
            int count = s.ClanMembers.Count;
            Label(page, "Level", "Cấp " + s.ClanLevel + ", " + count + " / " + s.ClanCapacity + " quân", HudFontSpec.Size16, SlateInk, false,
                TextAnchor.UpperLeft, OverviewSpec.Level);
            string leader = !string.IsNullOrEmpty(s.ClanLeader) ? s.ClanLeader : count > 0 ? s.ClanMembers[0].Name : "";
            Label(page, "Leader", "Chủ soái: " + leader, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperLeft, OverviewSpec.Leader);
            (string label, string icon, string value, float ratio, string bar)[] rows =
            {
                ("Thanh thế", OverviewSpec.Prestige, Dots(s.ClanPrestige) + " / " + Dots(s.ClanPrestigeNext),
                    s.ClanPrestigeNext > 0 ? (float)s.ClanPrestige / s.ClanPrestigeNext : 0, CommonSpec.BarPrestige),
                ("Quân lương", OverviewSpec.Fund, Dots(s.ClanFund) + " / " + Dots(s.ClanFundMax),
                    s.ClanFundMax > 0 ? (float)s.ClanFund / s.ClanFundMax : 0, CommonSpec.BarExp),
                ("Quân công tuần", OverviewSpec.Merit, s.ClanWeekMerit + "  (góp " + s.ClanDonated + " / " + s.ClanDonateMax + ")", -1, null),
                ("Duy trì / tuần", CommonSpec.Xu, Dots(s.ClanUpkeep) + " Xu", -1, null),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float top = OverviewSpec.RowTop + OverviewSpec.RowStep * i;
                HudUi.Img(page, rows[i].label + " Icon", rows[i].icon, OverviewSpec.IconX, top + OverviewSpec.IconDy, OverviewSpec.IconSize, OverviewSpec.IconSize);
                Label(page, rows[i].label, rows[i].label, HudFontSpec.Size16, Ink, false, TextAnchor.UpperLeft, OverviewSpec.LabelX, top + OverviewSpec.TextDy,
                    OverviewSpec.LabelW, OverviewSpec.TextH);
                if (rows[i].bar != null)
                {
                    HudUi.Img(page, rows[i].label + " Trough", CommonSpec.Trough, OverviewSpec.TroughX, top + OverviewSpec.TroughDy, OverviewSpec.TroughW,
                        OverviewSpec.TroughH);
                    Image fill = HudUi.Img(page, rows[i].label + " Fill", rows[i].bar, OverviewSpec.FillX, top + OverviewSpec.FillDy, OverviewSpec.FillW,
                        OverviewSpec.FillH);
                    fill.type = Image.Type.Filled;
                    fill.fillMethod = Image.FillMethod.Horizontal;
                    fill.fillAmount = Mathf.Clamp01(rows[i].ratio);
                }
                Label(page, rows[i].label + " Value", rows[i].value, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperRight, OverviewSpec.ValueX,
                    top + OverviewSpec.TextDy, OverviewSpec.ValueW, OverviewSpec.TextH);
            }
            HudUi.Nine(page, "NoticeBox", CommonSpec.RowCard, CommonSpec.RowCardSlice, OverviewSpec.NoticeBox);
            Label(page, "Notice", string.IsNullOrEmpty(s.ClanNotice) ? "Cáo thị: (chưa có)" : "Cáo thị: " + s.ClanNotice, HudFontSpec.Size16, SlateInk, false,
                TextAnchor.UpperLeft, OverviewSpec.Notice);
            ColorBtn(page, "Góp", CommonSpec.Button.Yellow, OverviewSpec.Donate, null);
            ColorBtn(page, "Rời", CommonSpec.Button.Red, OverviewSpec.Leave, null);
        }

        static void ClanActivity(RectTransform page, HudState s)
        {
            RectTransform c = Scroll(page, "Body", ActivitySpec.Body, out _);
            void Box(string name, float y, float h) => HudUi.Nine(c, name, CommonSpec.RowCard, CommonSpec.RowCardSlice, ActivitySpec.BoxX, y, HudClanSpec.W, h);
            void Act(string name, string icon, string title, string sub, float y)
            {
                Box(name, y, ActivitySpec.ActH);
                HudUi.Img(c, name + " Icon", icon, ActivitySpec.IconX, y + ActivitySpec.IconDy, ActivitySpec.IconSize, ActivitySpec.IconSize);
                Label(c, name + " Title", title, HudFontSpec.Size18, Ink, false, TextAnchor.UpperLeft, ActivitySpec.TextX, y + ActivitySpec.TitleDy,
                    ActivitySpec.TextW, ActivitySpec.TitleH);
                Label(c, name + " Sub", sub, HudFontSpec.Size14, Muted, false, TextAnchor.UpperLeft, ActivitySpec.TextX, y + ActivitySpec.SubDy,
                    ActivitySpec.TextW, ActivitySpec.SubH);
            }
            Act("Raid", ActivitySpec.Raid, "Tiễu phỉ", $"Còn {s.ClanRaidLeft} / {s.ClanRaidMax} lượt tuần này", ActivitySpec.RaidY);
            Act("Boss", ActivitySpec.Boss, "Phỉ tướng", $"Còn {s.ClanBossLeft} / {s.ClanBossMax} lượt tuần này", ActivitySpec.BossY);
            Act("War", HudClanSpec.TagPrefix + Mathf.Clamp(s.ClanFlag, 0, HudClanSpec.MaxFlag), "Tranh hùng 12 châu", "Công thành Chủ nhật 19:00 đến 21:00",
                ActivitySpec.WarY);
            ColorBtn(c, "Xem", CommonSpec.Button.Blue, ActivitySpec.View, null);
            Box("Status", ActivitySpec.StatusY, ActivitySpec.StatusH);
            Label(c, "Status Title", "Chưa có lượt nào đang diễn ra", HudFontSpec.Size16, Ink, false, TextAnchor.UpperCenter, ActivitySpec.StatusTitle);
            Label(c, "Status Sub", "Gặp NPC Quân Sư Trại trong doanh trại để khởi binh (Thống lĩnh trở lên).", HudFontSpec.Size14, Muted, false,
                TextAnchor.UpperCenter, ActivitySpec.StatusSub);
            Label(c, "GoalsTitle", "Mục tiêu tuần", HudFontSpec.Size16, Ink, false, TextAnchor.UpperLeft, ActivitySpec.GoalsTitle);
            float y = ActivitySpec.GoalTop;
            for (int i = 0; i < s.ClanGoals.Count; i++, y += ActivitySpec.GoalStep)
            {
                HudState.ClanGoal g = s.ClanGoals[i];
                Box("Goal " + i, y, ActivitySpec.GoalH);
                HudUi.Img(c, "Goal Icon " + i, HudClanSpec.GoalPrefix + Mathf.Clamp(g.Icon, HudClanSpec.MinGoalIcon, HudClanSpec.MaxGoalIcon), ActivitySpec.GoalIconX,
                    y + ActivitySpec.GoalIconDy, ActivitySpec.GoalIconSize, ActivitySpec.GoalIconSize);
                Label(c, "Goal Name " + i, g.Name, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperLeft, ActivitySpec.GoalTextX, y + ActivitySpec.GoalNameDy,
                    ActivitySpec.GoalTextW, ActivitySpec.GoalNameH);
                Label(c, "Goal Mine " + i, "Bạn góp " + g.Mine, HudFontSpec.Size14, Muted, false, TextAnchor.UpperLeft, ActivitySpec.GoalTextX,
                    y + ActivitySpec.GoalMineDy, ActivitySpec.GoalTextW, ActivitySpec.GoalMineH);
                if (g.Done)
                    Label(c, "Goal Done " + i, "Đã đạt", HudFontSpec.Size14, OwnedInk, false, TextAnchor.UpperRight, ActivitySpec.GoalBarX,
                        y + ActivitySpec.GoalDoneDy, ActivitySpec.GoalBarW, ActivitySpec.GoalDoneH);
                HudUi.Img(c, "Goal Trough " + i, CommonSpec.Trough, ActivitySpec.GoalBarX, y + ActivitySpec.GoalTroughDy, ActivitySpec.GoalBarW,
                    ActivitySpec.GoalTroughH);
                Image fill = HudUi.Img(c, "Goal Fill " + i, CommonSpec.BarPrestige, ActivitySpec.GoalFillX, y + ActivitySpec.GoalFillDy, ActivitySpec.GoalFillW,
                    ActivitySpec.GoalFillH);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = Mathf.Clamp01(g.Done ? 1 : g.Progress);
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
            for (int i = 0; i < s.ClanMembers.Count; i++)
            {
                HudState.ClanMember m = s.ClanMembers[i];
                float top = MembersSpec.RowTop + MembersSpec.RowStep * i;
                HudUi.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, MembersSpec.RowX, top, MembersSpec.RowW, MembersSpec.RowH);
                bool leader = m.Role == ServerTextSpec.Clan.Leader;
                HudUi.Img(rows, "Dot " + i, m.Online ? CommonSpec.Online : CommonSpec.Offline, MembersSpec.DotX, top + MembersSpec.DotDy, MembersSpec.DotW, MembersSpec.DotH);
                HudUi.Img(rows, "Role " + i, HudClanSpec.RolePrefix + (leader ? MembersSpec.RoleLeader : m.Role == ServerTextSpec.Clan.Elite ? MembersSpec.RoleElite : MembersSpec.RoleNone),
                    MembersSpec.RoleX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                Label(rows, "Name " + i, m.Name, HudFontSpec.Size16, leader ? Ink : AmberInk, false, TextAnchor.UpperLeft, MembersSpec.NameX,
                    top + MembersSpec.TextDy, MembersSpec.NameW, MembersSpec.TextH);
                Label(rows, "Level " + i, m.Level.ToString(), HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperCenter, MembersSpec.LevelX,
                    top + MembersSpec.TextDy, MembersSpec.LevelW, MembersSpec.TextH);
                Label(rows, "RoleName " + i, m.Role, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperCenter, MembersSpec.RoleNameX, top + MembersSpec.TextDy,
                    MembersSpec.RoleNameW, MembersSpec.TextH);
                HudUi.Img(rows, "MeritIcon " + i, OverviewSpec.Merit, MembersSpec.MeritIconX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                Label(rows, "Merit " + i, Dots(m.Merit), HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperRight, MembersSpec.MeritX, top + MembersSpec.TextDy,
                    MembersSpec.MeritW, MembersSpec.TextH);
            }
            ContentHeight(rows, Mathf.Max(MembersSpec.MinContentH, MembersSpec.ContentPad + MembersSpec.RowStep * s.ClanMembers.Count));
        }

        static void ClanLog(RectTransform page, HudState s)
        {
            Panel(page, "List", ClanLogSpec.List);
            RectTransform rows = Scroll(page, "Rows", ClanLogSpec.List, out _);
            if (s.ClanLogs.Count == 0)
                Label(rows, "Empty", "Chưa có nhật ký.", HudFontSpec.Size16, SlateInk, false, TextAnchor.MiddleCenter, ClanLogSpec.Empty);
            for (int i = 0; i < s.ClanLogs.Count; i++)
            {
                HudState.ClanLog l = s.ClanLogs[i];
                float top = ClanLogSpec.RowTop + ClanLogSpec.RowStep * i;
                HudUi.Nine(rows, "Row " + i, CommonSpec.RowCard, CommonSpec.RowCardSlice, ClanLogSpec.RowX, top, ClanLogSpec.RowW, ClanLogSpec.RowH);
                Label(rows, "Time " + i, l.Time, HudFontSpec.Size14, Muted, false, TextAnchor.UpperLeft, ClanLogSpec.TextX, top + ClanLogSpec.TimeDy,
                    ClanLogSpec.TextW, ClanLogSpec.TimeH);
                Label(rows, "Text " + i, l.Text, HudFontSpec.Size16, SlateInk, false, TextAnchor.UpperLeft, ClanLogSpec.TextX, top + ClanLogSpec.TextDy,
                    ClanLogSpec.TextW, ClanLogSpec.TextH);
            }
            ContentHeight(rows, Mathf.Max(ClanLogSpec.MinContentH, ClanLogSpec.ContentPad + ClanLogSpec.RowStep * s.ClanLogs.Count));
        }
    }
}
