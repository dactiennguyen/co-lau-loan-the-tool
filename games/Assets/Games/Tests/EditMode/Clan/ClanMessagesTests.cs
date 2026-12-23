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

        // ---- Tranh hùng 12 châu (lệnh 30 / 31, gói loại 31) ----

        static readonly TimeSpan Vn = TimeSpan.FromHours(7);

        /// <summary>Chủ nhật 13/12/2026 19:00 giờ Việt Nam (ms Unix).</summary>
        const ulong SundayEvening = 1797163200000;

        /// <summary>Bảng mẫu: Hồng Giang trống, Bạch Nham do sứ quân 1002 giữ (2 sứ quân khởi binh), Huyền Hồ, Lam Lĩnh; sứ quân mình 1001.</summary>
        static SiegeBoard Board(bool inClan = true, bool leader = true, int mine = 0)
        {
            var b = new SiegeBoard { StartAtMs = SundayEvening, EndAtMs = SundayEvening + 2 * 3_600_000UL, InClan = inClan, Leader = leader, Mine = mine };
            b.Rows.Add(new SiegeChau { Id = 1, Name = "Hồng Giang", Level = 20, XuKhoaPercent = 4 });
            b.Rows.Add(new SiegeChau { Id = 4, Name = "Bạch Nham", Level = 50, Holder = 1002, HolderName = "SuQuanB", Declared = 2, StonePercent = 25 });
            b.Rows.Add(new SiegeChau { Id = 8, Name = "Huyền Hồ", Level = 90, Holder = 1001, HolderName = "SuQuanA", StonePercent = 30, Declared = mine == 8 ? 1 : 0 });
            b.Rows.Add(new SiegeChau { Id = 11, Name = "Lam Lĩnh", Level = 120, RaidTurns = 1, WarlordTurns = 1 });
            b.LeaderGifts.Add(new SiegeGift { Item = 10402, Quantity = 1, Name = "Trứng Phượng Hoàng" });
            return b;
        }

        [Test]
        public void Siege_requests_have_the_documented_bytes()
        {
            Assert.AreEqual("1F", Hex(ClanMessages.Write(ClanRequest.SiegeBoard())));
            Assert.AreEqual("1E-04", Hex(ClanMessages.Write(ClanRequest.SiegeDeclare(4))));
            Assert.AreEqual("1E-00", Hex(ClanMessages.Write(ClanRequest.SiegeCancel())));
            Assert.AreEqual(12, RoundTrip(ClanRequest.SiegeDeclare(12)).Chau);
        }

        [Test]
        public void Siege_board_reads_back_and_is_kept_until_reset()
        {
            SiegeBoard b = Board(mine: 8);
            b.Phase = SiegePhase.Running;
            b.ClanPoints = 37;
            b.MyPoints = 9;
            SiegeBoard back = Again(new ClanReply { Kind = ClanKind.SiegeBoard, Board = b }).Board;
            Assert.AreEqual((SiegePhase.Running, 4, 8, 37u, 9u, true, true), (back.Phase, back.Rows.Count, back.Mine, back.ClanPoints, back.MyPoints, back.InClan,
                back.Leader));
            SiegeChau held = back.Find(4);
            Assert.AreEqual(("Bạch Nham", 1002u, "SuQuanB", 2, 25), (held.Name, held.Holder, held.HolderName, held.Declared, held.StonePercent));
            Assert.AreEqual("Trứng Phượng Hoàng", back.LeaderGifts[0].Name);
            Assert.IsNull(back.Find(0));

            var w = new Wire();
            ClanKind? changed = null;
            w.Clan.Changed += k => changed = k;
            w.Reply(new ClanReply { Kind = ClanKind.SiegeBoard, Board = b });
            Assert.AreEqual(ClanKind.SiegeBoard, changed);
            Assert.AreEqual(8, w.Clan.Board.Mine);
            w.Clan.Reset();
            Assert.IsNull(w.Clan.Board);
        }

        [Test]
        public void Siege_action_follows_clan_leader_and_declared_chau()
        {
            Assert.AreEqual(SiegeAction.Declare, ClanSiege.Action(Board(), 4), "Chủ soái chưa khởi binh");
            Assert.AreEqual(SiegeAction.Cancel, ClanSiege.Action(Board(mine: 8), 8), "đúng châu đang khởi binh");
            Assert.AreEqual(SiegeAction.Switch, ClanSiege.Action(Board(mine: 8), 4), "đang khởi binh châu khác");
            Assert.AreEqual(SiegeAction.None, ClanSiege.Action(Board(leader: false, mine: 8), 4), "không phải Chủ soái");
            Assert.AreEqual(SiegeAction.None, ClanSiege.Action(Board(inClan: false, leader: false), 4), "chưa có sứ quân");
            SiegeBoard running = Board(mine: 8);
            running.Phase = SiegePhase.Running;
            Assert.AreEqual(SiegeAction.None, ClanSiege.Action(running, 4), "ngoài giai đoạn Khởi binh server trả SiegeClosed");
            Assert.AreEqual("Đã chốt danh sách khởi binh tuần này", ClanSiege.Reason(running));

            Assert.AreEqual("Chỉ Chủ soái mới khởi binh được", ClanSiege.Reason(Board(leader: false)));
            Assert.AreEqual("Gia nhập một sứ quân để tranh châu", ClanSiege.Reason(Board(inClan: false, leader: false)));
            Assert.AreEqual(("Khởi binh", "Đổi sang châu này", "Huỷ khởi binh", ""), (ClanSiege.Button(SiegeAction.Declare), ClanSiege.Button(SiegeAction.Switch),
                ClanSiege.Button(SiegeAction.Cancel), ClanSiege.Button(SiegeAction.None)));
            Assert.IsTrue(ClanSiege.RedButton(SiegeAction.Cancel));
            Assert.IsFalse(ClanSiege.RedButton(SiegeAction.Switch));

            Assert.AreEqual("Khởi binh châu Bạch Nham? Công thành Chủ nhật 19:00 đến 21:00.", ClanSiege.Confirm(SiegeAction.Declare, Board(), 4, Vn));
            Assert.AreEqual("Đổi khởi binh từ châu Huyền Hồ sang châu Bạch Nham?", ClanSiege.Confirm(SiegeAction.Switch, Board(mine: 8), 4, Vn));
            Assert.AreEqual("Huỷ khởi binh châu Bạch Nham?", ClanSiege.Confirm(SiegeAction.Cancel, Board(mine: 4), 4, Vn));

            Assert.AreEqual("1E-04", Hex(ClanMessages.Write(ClanSiege.Request(SiegeAction.Switch, 4))));
            Assert.AreEqual("1E-00", Hex(ClanMessages.Write(ClanSiege.Request(SiegeAction.Cancel, 8))), "huỷ gửi châu 0");
            Assert.IsNull(ClanSiege.Request(SiegeAction.None, 4));
        }

        [Test]
        public void Siege_rows_and_head_use_the_original_texts()
        {
            SiegeBoard b = Board(mine: 4);
            Assert.AreEqual("4. Bạch Nham", ClanSiege.RowTitle(b.Find(4)));
            Assert.AreEqual("Cấp 50, Chủ châu: SuQuanB", ClanSiege.RowInfo(b.Find(4)));
            Assert.AreEqual("Cấp 20, Chưa có chủ", ClanSiege.RowInfo(b.Find(1)));
            Assert.AreEqual("Khởi binh: 2", ClanSiege.RowDeclared(b.Find(4)));
            Assert.AreEqual("Đang giữ", ClanSiege.RowStatus(b, b.Find(8), 1001), "sứ quân mình giữ châu");
            Assert.AreEqual("Đã khởi binh", ClanSiege.RowStatus(b, b.Find(4), 1001));
            Assert.AreEqual("", ClanSiege.RowStatus(b, b.Find(1), 1001));
            Assert.AreEqual("", ClanSiege.RowStatus(b, b.Find(8), 0), "chưa có sứ quân thì không có châu nào Đang giữ");

            Assert.AreEqual("Đã khởi binh châu Bạch Nham", ClanSiege.Status(b));
            Assert.AreEqual("Chưa khởi binh châu nào", ClanSiege.Status(Board()));
            Assert.AreEqual("Bạn chưa ở sứ quân nào", ClanSiege.Status(Board(inClan: false, leader: false)));

            const string schedule = "Khởi binh từ thứ Hai đến thứ Bảy. Công thành Chủ nhật 19:00 đến 21:00.";
            Assert.AreEqual(schedule, ClanSiege.Schedule(b, Vn), "giờ từ gói");
            Assert.AreEqual(schedule, ClanSiege.Schedule(new SiegeBoard(), Vn), "chưa có giờ: lịch của game gốc");
            Assert.AreEqual(schedule, ClanSiege.PhaseLine(b, Vn), "giai đoạn Khởi binh: lịch như game gốc");
            Assert.AreEqual("Công thành Chủ nhật 19:00 đến 21:00", ClanSiege.WarTime(null, Vn));
            b.Phase = SiegePhase.Running;
            b.ClanPoints = 1200;
            b.MyPoints = 9;
            Assert.AreEqual("Đang Công thành đến 21:00. Điểm sứ quân: 1.200, của bạn: 9.", ClanSiege.PhaseLine(b, Vn));
            Assert.AreEqual("Công thành tuần này đã kết thúc.", ClanSiege.PhaseLine(new SiegeBoard { Phase = SiegePhase.Ended }, Vn), "chưa khởi binh: không có điểm");
        }

        [Test]
        public void Siege_perks_and_benefits_follow_the_server_numbers()
        {
            SiegeBoard b = Board();
            Assert.AreEqual("+4% Xu khóa nhặt được", ClanSiege.Perk(b.Find(1)));
            Assert.AreEqual("Đá rơi 25% (thường 20%)", ClanSiege.Perk(b.Find(4)));
            Assert.AreEqual("+1 lượt Tiễu phỉ và +1 lượt Phỉ tướng mỗi tuần (sứ quân cấp 3 trở lên)", ClanSiege.Perk(b.Find(11)));
            Assert.AreEqual("+1 lượt Tiễu phỉ mỗi tuần", ClanSiege.Perk(new SiegeChau { RaidTurns = 1 }));
            Assert.AreEqual("", ClanSiege.Perk(new SiegeChau()));

            IReadOnlyList<string> lines = ClanSiege.Benefits(b, b.Find(4));
            Assert.AreEqual("Thuế châu vào quỹ: 10.000 + 1.000 x cấp map Xu và 1.000 Thanh thế", lines[0]);
            Assert.AreEqual("Chủ soái nhận 1 Trứng Phượng Hoàng", lines[1]);
            Assert.AreEqual("Dành cho thành viên ở sứ quân từ 3 ngày, từ trước giờ chốt danh sách", lines[2]);
            Assert.AreEqual(4, lines.Count, "chưa có điểm cao nhất thì không có dòng đó");
            b.Find(4).Best = 42;
            StringAssert.EndsWith("42", ClanSiege.Benefits(b, b.Find(4))[4]);
        }

        [Test]
        public void Siege_selection_keeps_current_then_declared_then_first()
        {
            Assert.AreEqual(4, ClanSiege.Selected(Board(mine: 8), 4));
            Assert.AreEqual(8, ClanSiege.Selected(Board(mine: 8), 0));
            Assert.AreEqual(1, ClanSiege.Selected(Board(), 99), "châu đã mất khỏi bảng");
            Assert.AreEqual(0, ClanSiege.Selected(new SiegeBoard(), 4));
        }

        [Test]
        public void Siege_zone_shows_cong_thanh_in_the_zone_box()
        {
            Assert.AreEqual("Công thành", ClanSiege.ZoneLabel(100));
            Assert.AreEqual("Công thành", ClanSiege.ZoneLabel(107));
            Assert.IsNull(ClanSiege.ZoneLabel(3));
        }
    }
}
