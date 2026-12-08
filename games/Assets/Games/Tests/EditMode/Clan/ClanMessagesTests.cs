using System;
using System.Collections.Generic;
using Games.Core.Clan;
using Games.Core.Common;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Gói Sứ quân (game-server/docs/rules/clan.md#gói): byte của từng lệnh c2s, đọc / ghi lại các loại s2c 250 và s2c 251, và
    /// <see cref="RemoteClan"/> với gói như server gửi (Config xin Mine, thẻ của mình từ Mine, ClanTags lạ xin lại Mine, Reset).
    /// </summary>
    public class ClanMessagesTests
    {
        static string Hex(byte[] b) => BitConverter.ToString(b);

        static ClanRequest RoundTrip(ClanRequest q)
        {
            byte[] bytes = ClanMessages.Write(q);
            ClanRequest back = ClanMessages.ReadRequest(bytes);
            Assert.AreEqual(Hex(bytes), Hex(ClanMessages.Write(back)), q.Command.ToString());
            return back;
        }

        [Test]
        public void Requests_have_the_documented_bytes()
        {
            Assert.AreEqual("00", Hex(ClanMessages.Write(ClanRequest.Mine())));
            Assert.AreEqual("01-00-02-61-62-00-03", Hex(ClanMessages.Write(ClanRequest.List("ab", 3))));
            Assert.AreEqual("04-00-00-03-E9", Hex(ClanMessages.Write(ClanRequest.Apply(1001))));
            Assert.AreEqual("07-00-00-00-00-05-F5-E1-01", Hex(ClanMessages.Write(ClanRequest.Approve(100000001))));
            Assert.AreEqual("0D-00-00-00-00-00-00-00-02-03", Hex(ClanMessages.Write(ClanRequest.SetRole(2, ClanRole.Strategist))));
            Assert.AreEqual("13-01-00-1E", Hex(ClanMessages.Write(ClanRequest.SetAdmission(ClanAdmission.Review, 30))));
            Assert.AreEqual("14-00-00-03-E8", Hex(ClanMessages.Write(ClanRequest.Donate(1000))));
            Assert.AreEqual("0A-00-00-03-EA-01", Hex(ClanMessages.Write(ClanRequest.AnswerInvite(1002, true))));
            Assert.AreEqual("17", Hex(ClanMessages.Write(ClanRequest.Activity())));
        }

        [Test]
        public void Every_request_reads_back()
        {
            var all = new[]
            {
                ClanRequest.Mine(), ClanRequest.List("Sứ", 2), ClanRequest.Create("SuQuanA", 5), ClanRequest.Apply(7), ClanRequest.CancelApply(7),
                ClanRequest.Applications(), ClanRequest.Approve(9), ClanRequest.Reject(9), ClanRequest.Invite("NguoiChoiA"), ClanRequest.AnswerInvite(7, false),
                ClanRequest.Members(), ClanRequest.Kick(9), ClanRequest.SetRole(9, ClanRole.Commander), ClanRequest.Transfer(9), ClanRequest.Leave(),
                ClanRequest.Disband("SuQuanA"), ClanRequest.CancelDisband(), ClanRequest.SetNotice("Tối nay đi Bạch Hổ"),
                ClanRequest.SetAdmission(ClanAdmission.Closed, 300), ClanRequest.Donate(5000), ClanRequest.Upgrade(), ClanRequest.Logs(), ClanRequest.Activity(),
            };
            foreach (ClanRequest q in all) Assert.AreEqual(q.Command, RoundTrip(q).Command);
            ClanRequest c = RoundTrip(ClanRequest.Create("Sứ Quân", 7));
            Assert.AreEqual(("Sứ Quân", 7), (c.Text, c.Flag));
        }

        [Test]
        public void Tabs_send_their_command()
        {
            Assert.AreEqual(ClanCommand.Mine, ClanRequest.ForTab(ClanTab.Overview).Command);
            Assert.AreEqual(ClanCommand.Members, ClanRequest.ForTab(ClanTab.Members).Command);
            Assert.AreEqual(ClanCommand.Applications, ClanRequest.ForTab(ClanTab.Applications).Command);
            Assert.AreEqual(ClanCommand.Logs, ClanRequest.ForTab(ClanTab.Log).Command);
            Assert.AreEqual(ClanCommand.Activity, ClanRequest.ForTab(ClanTab.Activity).Command);
        }

        static ClanMine Joined(ClanRole role = ClanRole.Leader) => new ClanMine
        {
            Joined = true, Id = 1001, Name = "SuQuanA", Flag = 2, Level = 3, Prestige = 12692, PrestigeNext = 18000, Fund = 123011, UpgradeCost = 150000,
            Members = 6, Capacity = 30, Upkeep = 15000, UnpaidWeeks = 1, DisbandAtMs = 0, Notice = "Cáo thị", Admission = ClanAdmission.Review,
            MinLevel = 30, LeaderId = 100000001, LeaderName = "NguoiChoiA", MyRole = role, JoinedAtMs = 1_790_000_000_000, WeekMerit = 30, TotalMerit = 420,
            DonatedMerit = 5, DonatedMeritMax = 50, PendingApplications = 2,
        };

        static ClanReply Again(ClanReply r)
        {
            byte[] bytes = ClanMessages.Write(r);
            ClanReply back = ClanMessages.Read(bytes);
            Assert.AreEqual(r.Kind, back.Kind);
            Assert.AreEqual(Hex(bytes), Hex(ClanMessages.Write(back)), r.Kind.ToString());
            return back;
        }

        [Test]
        public void Replies_read_back_every_kind()
        {
            var none = new ClanMine { Joined = false, RejoinAtMs = 1_800_000_000_000 };
            none.Applied.Add(1003);
            ClanMine n = Again(new ClanReply { Kind = ClanKind.Mine, Mine = none }).Mine;
            Assert.AreEqual((false, 1_800_000_000_000ul, 1003u), (n.Joined, n.RejoinAtMs, n.Applied[0]));

            ClanMine m = Again(new ClanReply { Kind = ClanKind.Mine, Mine = Joined() }).Mine;
            Assert.AreEqual(("SuQuanA", 2, ClanRole.Leader, "NguoiChoiA", 2), (m.Name, m.Flag, m.MyRole, m.LeaderName, m.PendingApplications));
            ClanTag own = m.TagWith(true);
            Assert.AreEqual((1001, "SuQuanA", 2, 4, true), (own.id, own.name, own.icon, own.role, own.honor));

            var page = new ClanListPage { Page = 2, Pages = 3 };
            page.Rows.Add(new ClanListRow { Id = 1001, Name = "SuQuanA", Flag = 1, Level = 5, Members = 11, Capacity = 40, Admission = ClanAdmission.Auto, MinLevel = 10, Leader = "NguoiChoiA", Applied = true });
            ClanListPage p = Again(new ClanReply { Kind = ClanKind.List, List = page }).List;
            Assert.AreEqual((2, 3, "SuQuanA", true), (p.Page, p.Pages, p.Rows[0].Name, p.Rows[0].Applied));

            Again(new ClanReply { Kind = ClanKind.Applications, Applications = new List<ClanApplication> { new ClanApplication { CharacterId = 9, Name = "NguoiChoiG", Level = 87, AppliedAtMs = 5 } } });
            Again(new ClanReply { Kind = ClanKind.Members, Members = new List<ClanMember> { new ClanMember { CharacterId = 9, Name = "NguoiChoiB", Level = 134, Role = ClanRole.Elite, WeekMerit = 51, TotalMerit = 200, Online = true, JoinedAtMs = 7 } } });
            Again(new ClanReply { Kind = ClanKind.Logs, Logs = new List<ClanLogLine> { new ClanLogLine { AtMs = 11, Text = "NguoiChoiF vào sứ quân" } } });
            Again(new ClanReply { Kind = ClanKind.Activity, Goals = new List<ClanGoal> { new ClanGoal { Kind = ClanGoalKind.MobWins, Progress = 2, Target = 500, Mine = 1 } } });
            ClanConfig cfg = Again(new ClanReply { Kind = ClanKind.Config, Config = new ClanConfig() }).Config;
            Assert.AreEqual((8, 500u, 30, 4, 14, 150, 10, 300), (cfg.Flags, cfg.CreateCost, cfg.CreateLevel, cfg.NameMin, cfg.NameMax, cfg.NoticeMax, cfg.MinLevelLow, cfg.MinLevelHigh));
            ClanInvite inv = Again(new ClanReply { Kind = ClanKind.Invite, Invite = new ClanInvite { ClanId = 1002, Name = "SuQuanB", Flag = 1, Level = 4, Members = 35, Capacity = 35, Inviter = "NguoiChoiB", Seconds = 60 } }).Invite;
            Assert.AreEqual(("SuQuanB", "NguoiChoiB", 60), (inv.Name, inv.Inviter, inv.Seconds));
        }

        [Test]
        public void Unknown_reply_kind_throws()
        {
            Assert.Throws<InvalidOperationException>(() => ClanMessages.Read(new byte[] { 99 }));
        }

        [Test]
        public void Tags_read_back_and_zero_clan_is_no_tag()
        {
            var rows = new List<ClanTagEntry>
            {
                new ClanTagEntry { CharacterId = 100000002, ClanId = 1001, Name = "SuQuanA", Flag = 3, Role = ClanRole.Commander, Honor = true },
                new ClanTagEntry { CharacterId = 100000003, ClanId = 0 },
            };
            byte[] bytes = ClanMessages.Tags(rows);
            Assert.AreEqual(2 + (8 + 4 + 2 + 7 + 3) + (8 + 4 + 2 + 3), bytes.Length, "mỗi dòng: … u8 cờ, u8 chức, u8 danh");
            List<ClanTagEntry> back = ClanMessages.Tags(bytes);
            Assert.AreEqual(Hex(bytes), Hex(ClanMessages.Tags(back)));
            Assert.AreEqual((1001, "SuQuanA", 3, 2, true), (back[0].Tag.id, back[0].Tag.name, back[0].Tag.icon, back[0].Tag.role, back[0].Tag.honor));
            Assert.IsFalse(back[0].Tag.HonoredLeader, "Thống lĩnh: Uy danh nhưng không có danh hiệu");
            Assert.IsNull(back[1].Tag);
        }

        sealed class Wire
        {
            public readonly PacketRouter Router = new PacketRouter();
            public readonly List<ClanRequest> Sent = new List<ClanRequest>();
            public readonly RemoteClan Clan;

            public Wire(bool hear = false) => Clan = new RemoteClan(Router, (op, data) =>
            {
                Assert.AreEqual(Opcodes.C2S.Clan, op);
                Sent.Add(ClanMessages.ReadRequest(data));
                return true;
            }, hear);

            public void Reply(ClanReply r) => Router.Dispatch(new Frame(Opcodes.S2C.Clan, ClanMessages.Write(r)));
            public void Tags(params ClanTagEntry[] rows) => Router.Dispatch(new Frame(Opcodes.S2C.ClanTags, ClanMessages.Tags(rows)));
        }

        [Test]
        public void Raid_comes_with_activity_and_alone_and_is_forgotten_on_reset()
        {
            var w = new Wire();
            var kinds = new List<ClanKind>();
            w.Clan.Changed += kinds.Add;
            var raid = new ClanRaid { Kind = ClanRaidKind.Bandits, Stage = 2, Left = 30, Total = 30, EndsAtMs = 9, Fought = 12, Max = 12, Stages = 3, Starter = "tiheo1" };
            w.Reply(new ClanReply
            {
                Kind = ClanKind.Activity, Goals = new List<ClanGoal>(), Turns = new ClanRaidTurns { Left = 1, Total = 2, WarlordLeft = 1, WarlordTotal = 1 }, Raid = raid,
            });
            Assert.AreEqual((1, 2), (w.Clan.Turns.Left, w.Clan.Turns.Total));
            Assert.AreEqual(("tiheo1", 2, 30u), (w.Clan.Raid.Starter, w.Clan.Raid.Stage, w.Clan.Raid.Left));
            w.Reply(new ClanReply { Kind = ClanKind.Raid, Raid = new ClanRaid { Stage = 4, Left = 1, Total = 1, Stages = 3, Max = 12 } });
            Assert.IsTrue(w.Clan.Raid.InLair, "ải 4 sau 3 ải là sào huyệt");
            Assert.AreEqual(1, w.Clan.Turns.Left, "Raid không đổi lượt tuần");
            w.Reply(new ClanReply { Kind = ClanKind.Raid });
            Assert.IsNull(w.Clan.Raid, "lượt kết thúc");
            CollectionAssert.AreEqual(new[] { ClanKind.Activity, ClanKind.Raid, ClanKind.Raid }, kinds);
            w.Reply(new ClanReply { Kind = ClanKind.Raid, Raid = raid });
            w.Clan.Reset();
            Assert.IsNull(w.Clan.Raid);
            Assert.IsNull(w.Clan.Turns);
            Assert.AreEqual(ClanCommand.RaidEnter, ClanMessages.ReadRequest(ClanMessages.Write(ClanRequest.RaidEnter())).Command);
        }

        [Test]
        public void Config_at_login_asks_for_mine_and_mine_builds_own_tag()
        {
            var w = new Wire();
            var kinds = new List<ClanKind>();
            int tagEvents = 0;
            w.Clan.Changed += kinds.Add;
            w.Clan.TagsChanged += _ => tagEvents++;

            w.Reply(new ClanReply { Kind = ClanKind.Config, Config = new ClanConfig { NoticeMax = 99 } });
            Assert.AreEqual(99, w.Clan.Config.NoticeMax);
            Assert.AreEqual(ClanCommand.Mine, w.Sent[0].Command, "Config tới thì xin Mine để có thẻ của mình");

            int version = w.Clan.TagsVersion;
            w.Reply(new ClanReply { Kind = ClanKind.Mine, Mine = Joined(ClanRole.Commander) });
            Assert.AreEqual(1, tagEvents, "thẻ của mình đổi");
            Assert.Greater(w.Clan.TagsVersion, version);
            w.Reply(new ClanReply { Kind = ClanKind.Mine, Mine = Joined(ClanRole.Commander) });
            Assert.AreEqual(1, tagEvents, "Mine giống hệt: thẻ không đổi");
            w.Reply(new ClanReply { Kind = ClanKind.Mine, Mine = new ClanMine() });
            Assert.AreEqual(2, tagEvents, "rời sứ quân: bỏ thẻ");
            Assert.IsNull(w.Clan.MyTag);
            CollectionAssert.AreEqual(new[] { ClanKind.Config, ClanKind.Mine, ClanKind.Mine, ClanKind.Mine }, kinds);
        }

        [Test]
        public void Own_tag_takes_honor_from_the_clan_tags_row_of_own_clan()
        {
            var w = new Wire();
            int tagEvents = 0;
            w.Clan.TagsChanged += _ => tagEvents++;
            w.Reply(new ClanReply { Kind = ClanKind.Mine, Mine = Joined(ClanRole.Leader) });
            Assert.IsFalse(w.Clan.MyTag.honor, "chưa có dòng ClanTags: chưa có Uy danh");

            // Dòng của chính mình (mã lạ) và của sứ quân khác: chỉ dòng cùng mã sứ quân với Mine quyết định Uy danh của mình.
            w.Tags(new ClanTagEntry { CharacterId = 7, ClanId = 1002, Name = "SuQuanB", Role = ClanRole.Leader, Honor = true });
            Assert.IsFalse(w.Clan.MyTag.honor);
            w.Tags(new ClanTagEntry { CharacterId = 8, ClanId = 1001, Name = "SuQuanA", Role = ClanRole.Leader, Honor = true });
            ClanTag mine = w.Clan.MyTag;
            Assert.IsTrue(mine.honor);
            Assert.IsTrue(mine.HonoredLeader, "Chủ soái + Uy danh: Danh tướng");
            Assert.IsFalse(RemoteClan.SameTag(mine, w.Clan.Mine.TagWith(false)), "Uy danh đổi là thẻ đổi");

            int events = tagEvents;
            w.Reply(new ClanReply { Kind = ClanKind.Mine, Mine = Joined(ClanRole.Soldier) });
            Assert.AreEqual(events + 1, tagEvents, "đổi chức: thẻ đổi");
            Assert.IsTrue(w.Clan.MyTag.honor && !w.Clan.MyTag.HonoredLeader, "Quân sĩ vẫn có Uy danh, không có danh hiệu");

            w.Tags(new ClanTagEntry { CharacterId = 8, ClanId = 1001, Name = "SuQuanA", Role = ClanRole.Leader, Honor = false });
            Assert.IsFalse(w.Clan.MyTag.honor, "Uy danh hết tác dụng");
            w.Clan.Reset();
            Assert.IsNull(w.Clan.MyTag);
        }

        [Test]
        public void Tags_of_others_are_kept_and_unknown_ids_ask_for_mine()
        {
            var w = new Wire();
            var others = new HashSet<ulong> { 5 };
            w.Clan.IsOtherPlayer = others.Contains;
            w.Tags(new ClanTagEntry { CharacterId = 5, ClanId = 1001, Name = "SuQuanA", Flag = 1, Role = ClanRole.Soldier });
            Assert.AreEqual("SuQuanA", w.Clan.TagOf(5).name);
            Assert.IsEmpty(w.Sent, "người khác trong khu: không xin gì");

            w.Tags(new ClanTagEntry { CharacterId = 6, ClanId = 1001, Name = "SuQuanA" });
            Assert.AreEqual(ClanCommand.Mine, w.Sent[0].Command, "mã lạ có thể là mình: xin lại Mine");

            w.Tags(new ClanTagEntry { CharacterId = 5, ClanId = 0 });
            Assert.IsNull(w.Clan.TagOf(5), "mã sứ quân 0 là bỏ thẻ");

            int version = w.Clan.TagsVersion;
            w.Clan.Reset();
            Assert.IsNull(w.Clan.TagOf(6));
            Assert.IsNull(w.Clan.Mine);
            Assert.Greater(w.Clan.TagsVersion, version);
        }

        [Test]
        public void Invite_and_offline_notices_raise_events()
        {
            var w = new Wire(hear: true);
            ClanInvite got = null;
            string told = null;
            w.Clan.InviteReceived += i => got = i;
            w.Clan.Told += t => told = t;
            w.Reply(new ClanReply { Kind = ClanKind.Invite, Invite = new ClanInvite { ClanId = 1002, Name = "SuQuanB", Inviter = "NguoiChoiB", Seconds = 60 } });
            Assert.AreEqual(("SuQuanB", 60), (got.Name, got.Seconds));
            w.Router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Đã gửi đơn").ToArray()));
            Assert.AreEqual("Đã gửi đơn", told);

            var online = new Wire();
            string heard = null;
            online.Clan.Told += t => heard = t;
            online.Router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("x").ToArray()));
            Assert.IsNull(heard, "Online: Notice đã hiện qua RemoteWorld, không báo lại");
        }
    }
}
