using System;
using Games.Core.Clan;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Quyền theo chức (<c>com.mh.ah.sqy</c>), tab, hàng nút Tổng quan (<c>sqi.a21</c> chạy giả lập), hàng nút Thành viên, và các kiểm tra
    /// trước khi gửi lệnh (docs/app/events/22-su-quan.md#chức-và-quyền, game-server/docs/rules/clan.md#số-và-luật).
    /// </summary>
    public class ClanRulesTests
    {
        static readonly ClanConfig Config = new ClanConfig();

        [Test]
        public void Permissions_follow_sqy()
        {
            // r:                     0      1      2      3      4
            bool[] recruit = { false, false, true, true, true };
            bool[] manage = { false, false, false, true, true };
            bool[] leader = { false, false, false, false, true };
            for (int r = 0; r <= 4; r++)
            {
                var role = (ClanRole)r;
                Assert.AreEqual(recruit[r], ClanRules.CanRecruit(role), $"b({r})");
                Assert.AreEqual(leader[r], ClanRules.CanSetRole(role), $"c({r})");
                Assert.AreEqual(leader[r], ClanRules.CanTransfer(role), $"d({r})");
                Assert.AreEqual(manage[r], ClanRules.CanManage(role), $"e({r})");
                Assert.AreEqual(!leader[r], ClanRules.CanLeave(role), $"f({r})");
                Assert.AreEqual(leader[r], ClanRules.CanDisband(role), $"g({r})");
            }
        }

        [Test]
        public void Kick_strategist_below_strategist_leader_everyone_but_leader()
        {
            for (int t = 0; t <= 4; t++)
            {
                var target = (ClanRole)t;
                Assert.AreEqual(t < 3, ClanRules.CanKick(ClanRole.Strategist, target), $"Quân sư đuổi {t}");
                Assert.AreEqual(t != 4, ClanRules.CanKick(ClanRole.Leader, target), $"Chủ soái đuổi {t}");
                Assert.IsFalse(ClanRules.CanKick(ClanRole.Commander, target), $"Thống lĩnh đuổi {t}");
            }
        }

        [Test]
        public void Selectable_roles_match_sqy_h()
        {
            CollectionAssert.AreEqual(new[] { ClanRole.Commander, ClanRole.Strategist }, ClanRules.SelectableRoles(ClanRole.Soldier));
            CollectionAssert.AreEqual(new[] { ClanRole.Commander, ClanRole.Strategist }, ClanRules.SelectableRoles(ClanRole.Elite));
            CollectionAssert.AreEqual(new[] { ClanRole.Soldier, ClanRole.Strategist }, ClanRules.SelectableRoles(ClanRole.Commander));
            CollectionAssert.AreEqual(new[] { ClanRole.Soldier, ClanRole.Commander }, ClanRules.SelectableRoles(ClanRole.Strategist));
            CollectionAssert.IsEmpty(ClanRules.SelectableRoles(ClanRole.Leader));
            Assert.AreEqual(ClanError.None, ClanRules.CheckRole(ClanRole.Soldier, ClanRole.Strategist));
            Assert.AreEqual(ClanError.InvalidRole, ClanRules.CheckRole(ClanRole.Soldier, ClanRole.Elite), "Tinh binh do server phong");
            Assert.AreEqual(ClanError.InvalidRole, ClanRules.CheckRole(ClanRole.Commander, ClanRole.Leader));
        }

        [Test]
        public void Tabs_add_applications_from_commander_up()
        {
            var basic = new[] { ClanTab.Overview, ClanTab.Activity, ClanTab.Members, ClanTab.Log };
            var full = new[] { ClanTab.Overview, ClanTab.Activity, ClanTab.Members, ClanTab.Applications, ClanTab.Log };
            CollectionAssert.AreEqual(basic, ClanRules.Tabs(ClanRole.Soldier));
            CollectionAssert.AreEqual(basic, ClanRules.Tabs(ClanRole.Elite));
            CollectionAssert.AreEqual(full, ClanRules.Tabs(ClanRole.Commander));
            CollectionAssert.AreEqual(full, ClanRules.Tabs(ClanRole.Leader));
        }

        [Test]
        public void Overview_buttons_match_sqi_a21()
        {
            var two = new[] { ClanOverviewAction.Donate, ClanOverviewAction.Leave };
            for (int r = 0; r <= 2; r++) CollectionAssert.AreEqual(two, ClanRules.OverviewActions((ClanRole)r, false), $"chức {r}");
            CollectionAssert.AreEqual(new[] { ClanOverviewAction.Donate, ClanOverviewAction.Upgrade, ClanOverviewAction.Notice, ClanOverviewAction.Leave },
                ClanRules.OverviewActions(ClanRole.Strategist, false));
            CollectionAssert.AreEqual(new[] { ClanOverviewAction.Donate, ClanOverviewAction.Upgrade, ClanOverviewAction.Notice, ClanOverviewAction.Disband },
                ClanRules.OverviewActions(ClanRole.Leader, false));
            CollectionAssert.AreEqual(new[] { ClanOverviewAction.Donate, ClanOverviewAction.Upgrade, ClanOverviewAction.Notice, ClanOverviewAction.CancelDisband },
                ClanRules.OverviewActions(ClanRole.Leader, true));
        }

        [Test]
        public void Member_buttons_by_role()
        {
            CollectionAssert.IsEmpty(ClanRules.MemberActions(ClanRole.Elite));
            CollectionAssert.AreEqual(new[] { ClanMemberAction.Invite }, ClanRules.MemberActions(ClanRole.Commander));
            CollectionAssert.AreEqual(new[] { ClanMemberAction.Invite, ClanMemberAction.Kick }, ClanRules.MemberActions(ClanRole.Strategist));
            CollectionAssert.AreEqual(new[] { ClanMemberAction.Invite, ClanMemberAction.SetRole, ClanMemberAction.Transfer, ClanMemberAction.Kick },
                ClanRules.MemberActions(ClanRole.Leader));
        }

        [Test]
        public void Target_checks_give_the_original_messages()
        {
            var a = new ClanMember { CharacterId = 1, Name = "NguoiChoiA", Role = ClanRole.Soldier };
            var me = new ClanMember { CharacterId = 2, Name = "NhanVat", Role = ClanRole.Leader };
            Assert.AreEqual(ClanError.NoSelection, ClanRules.CheckTarget(null, "NhanVat"));
            Assert.AreEqual(ClanError.SelectedSelf, ClanRules.CheckTarget(me, "NhanVat"));
            Assert.AreEqual(ClanError.None, ClanRules.CheckTarget(a, "NhanVat"));
            Assert.AreEqual(ClanError.NoPermission, ClanRules.CheckKick(ClanRole.Strategist, new ClanMember { Name = "B", Role = ClanRole.Strategist }, "NhanVat"));
            Assert.AreEqual(ClanError.None, ClanRules.CheckKick(ClanRole.Strategist, a, "NhanVat"));
            Assert.AreEqual("Hãy chọn một thành viên trước", ClanErrorText.Of(ClanError.NoSelection, Config));
            Assert.AreEqual("Không thể chọn chính mình", ClanErrorText.Of(ClanError.SelectedSelf, Config));
            Assert.AreEqual("Chức không hợp lệ", ClanErrorText.Of(ClanError.InvalidRole, Config));
            Assert.AreEqual("Bạn không có quyền làm việc này", ClanErrorText.Of(ClanError.NoPermission, Config));
            Assert.IsNull(ClanErrorText.Of(ClanError.None, Config));
        }

        [TestCase("SuQuanA", ClanError.None)]
        [TestCase("  Sứ Quân 1  ", ClanError.None)]
        [TestCase("abc", ClanError.NameLength)]
        [TestCase("SuQuanDaiQuaMuoiBon", ClanError.NameLength)]
        [TestCase("Su  Quan", ClanError.NameChars)]
        [TestCase("Su_Quan", ClanError.NameChars)]
        [TestCase("", ClanError.NameLength)]
        public void Clan_name(string name, ClanError want) => Assert.AreEqual(want, ClanRules.CheckName(name, Config));

        [Test]
        public void Donate_notice_min_level_disband_upgrade()
        {
            Assert.AreEqual(ClanError.DonateTooSmall, ClanRules.CheckDonate("999", Config, out _));
            Assert.AreEqual(ClanError.DonateTooSmall, ClanRules.CheckDonate("abc", Config, out _));
            Assert.AreEqual(ClanError.None, ClanRules.CheckDonate(" 1000 ", Config, out uint xu));
            Assert.AreEqual(1000u, xu);
            Assert.AreEqual("Mỗi lần góp tối thiểu 1.000 Xu", ClanErrorText.Of(ClanError.DonateTooSmall, Config));

            Assert.AreEqual(ClanError.None, ClanRules.CheckNotice(new string('a', 150), Config));
            Assert.AreEqual(ClanError.NoticeTooLong, ClanRules.CheckNotice(new string('a', 151), Config));

            Assert.AreEqual(ClanError.None, ClanRules.CheckMinLevel("30", Config, out int level));
            Assert.AreEqual(30, level);
            Assert.AreEqual(ClanError.MinLevelRange, ClanRules.CheckMinLevel("9", Config, out _));
            Assert.AreEqual(ClanError.MinLevelRange, ClanRules.CheckMinLevel("301", Config, out _));
            Assert.AreEqual("Cấp tối thiểu từ 10 đến 300", ClanErrorText.Of(ClanError.MinLevelRange, Config));

            var mine = new ClanMine { Joined = true, Name = "SuQuanA", PrestigeNext = 9500 };
            Assert.AreEqual(ClanError.None, ClanRules.CheckDisband("SuQuanA", mine));
            Assert.AreEqual(ClanError.DisbandName, ClanRules.CheckDisband("suquana2", mine));
            Assert.AreEqual("Hãy gõ lại tên Sứ quân SuQuanA", ClanErrorText.Of(ClanError.DisbandName, Config, mine.Name));
            Assert.AreEqual(ClanError.None, ClanRules.CheckUpgrade(mine));
            mine.PrestigeNext = 0;
            Assert.AreEqual(ClanError.MaxLevel, ClanRules.CheckUpgrade(mine));
            Assert.AreEqual("Sứ quân đã đạt cấp tối đa", ClanErrorText.Of(ClanError.MaxLevel, Config));
        }

        [Test]
        public void Page_clamps_to_one_and_last()
        {
            Assert.AreEqual(1, ClanRules.ClampPage(0, 3));
            Assert.AreEqual(3, ClanRules.ClampPage(4, 3));
            Assert.AreEqual(1, ClanRules.ClampPage(2, 0));
        }

        [Test]
        public void Texts_built_from_numbers()
        {
            const long hour = 3_600_000, now = 1_800_000_000_000;
            Assert.AreEqual("vừa xong", ClanText.Ago((ulong)(now - 30_000), now));
            Assert.AreEqual("5 phút trước", ClanText.Ago((ulong)(now - 5 * 60_000), now));
            Assert.AreEqual("3 giờ trước", ClanText.Ago((ulong)(now - 3 * hour), now));
            Assert.AreEqual("hôm qua", ClanText.Ago((ulong)(now - 30 * hour), now));
            Assert.AreEqual("2 ngày trước", ClanText.Ago((ulong)(now - 50 * hour), now));
            Assert.AreEqual("23 giờ 15 phút", ClanText.Remaining((ulong)(now + 23 * hour + 15 * 60_000), now));
            Assert.AreEqual("dưới 1 phút", ClanText.Remaining((ulong)now, now));
            Assert.AreEqual("20.062 / 29.500", ClanText.Ratio(20062, 29500));
            Assert.AreEqual(1f, ClanText.Fill(5, 0), "mốc 0 là đầy");
            Assert.AreEqual("Quân sư", ClanText.Role(ClanRole.Strategist));
            Assert.AreEqual("Xét duyệt", ClanText.Admission(ClanAdmission.Review));
            Assert.AreEqual("Thắng trận đánh quái", ClanText.Goal(ClanGoalKind.MobWins));
            ulong at = (ulong)new DateTimeOffset(2026, 11, 30, 0, 5, 0, TimeSpan.FromHours(7)).ToUnixTimeMilliseconds();
            Assert.AreEqual("00:05 30/11", ClanText.LogTime(at, TimeSpan.FromHours(7)), "giờ Việt Nam như ảnh tab Nhật ký");

            var mine = new ClanMine { Joined = true, UnpaidWeeks = 2, DisbandAtMs = (ulong)(now + 2 * hour) };
            Assert.AreEqual("Thiếu lương 2 tuần  Giải tán sau 2 giờ 0 phút", ClanText.Status(mine, now));
            Assert.AreEqual("", ClanText.Status(new ClanMine { Joined = true }, now));
            Assert.AreEqual("Bạn vừa rời sứ quân, còn chờ 1 giờ 0 phút", ClanText.RejoinWait(new ClanMine { RejoinAtMs = (ulong)(now + hour) }, now));
            Assert.AreEqual("", ClanText.RejoinWait(new ClanMine { RejoinAtMs = (ulong)(now - hour) }, now));
        }

        [Test]
        public void Raid_texts()
        {
            const long now = 1_800_000_000_000;
            Assert.AreEqual("Còn 1 / 2 lượt tuần này", ClanText.Turns(1, 2));
            Assert.AreEqual("Sứ quân cấp 3 mới đánh được Phỉ tướng", ClanText.Turns(0, 0), "tổng 0 (sqac.a)");
            var raid = new ClanRaid { Kind = ClanRaidKind.Bandits, Stage = 1, Left = 19, Total = 20, EndsAtMs = (ulong)(now + 47 * 60_000), Fought = 1, Max = 12, Stages = 3, Starter = "tiheo1" };
            Assert.AreEqual("Tiễu phỉ đang diễn ra", ClanText.RaidTitle(raid));
            Assert.AreEqual("Khởi binh: tiheo1", ClanText.RaidStarter(raid));
            Assert.AreEqual("Còn 47 phút", ClanText.RaidLeft(raid, now));
            Assert.AreEqual("Ải 1 / 3: còn 19 / 20 quân phỉ", ClanText.RaidStage(raid));
            Assert.AreEqual("Bạn đã đánh 1 / 12 trận", ClanText.RaidFought(raid));
            raid.Stage = 4;
            raid.Left = raid.Total = 1;
            Assert.AreEqual("Sào huyệt: còn 1 / 1 Thủ lĩnh", ClanText.RaidStage(raid));
            raid.Kind = ClanRaidKind.Warlord;
            Assert.AreEqual("Phỉ tướng đang diễn ra", ClanText.RaidTitle(raid));
        }

        [Test]
        public void Warlord_turn_shows_spirit_not_lair()
        {
            const long now = 1_800_000_000_000;
            // Khối lượt Phỉ tướng của server: ải 1, số ải 0, quái còn / của ải = khí lực còn / tổng (clan.md).
            var raid = new ClanRaid { Kind = ClanRaidKind.Warlord, Stage = 1, Left = 37, Total = 50, EndsAtMs = (ulong)(now + 90 * 60_000), Fought = 2, Max = 5, Stages = 0, Starter = "NguoiChoiA" };
            Assert.IsFalse(raid.InLair, "số ải 0: không có sào huyệt");
            Assert.AreEqual("Phỉ tướng: còn 37 / 50 khí lực", ClanText.RaidStage(raid));
            Assert.AreEqual("Phỉ tướng đang diễn ra", ClanText.RaidTitle(raid));
            Assert.AreEqual("Khởi binh: NguoiChoiA", ClanText.RaidStarter(raid));
            Assert.AreEqual("Còn 1 giờ 30 phút", ClanText.RaidLeft(raid, now));
            Assert.AreEqual("Bạn đã đánh 2 / 5 trận", ClanText.RaidFought(raid));
            // Phỉ tướng luôn ghi khí lực, kể cả khi ải lớn hơn số ải (không rơi vào nhánh sào huyệt).
            raid.Stage = 2;
            Assert.AreEqual("Phỉ tướng: còn 37 / 50 khí lực", ClanText.RaidStage(raid));
        }
    }
}
