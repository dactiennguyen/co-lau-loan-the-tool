using System.Collections.Generic;
using System.Text;
using Games.Core.Clan;
using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Players;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Vector byte của Sứ quân (C2S 250, S2C 250 Clan, S2C 251 ClanTags, chat kênh 3; game-server/docs/rules/clan.md): lệnh c2s dựng
    /// lại bằng hàm của <see cref="ClanRequest"/> ra đúng byte (giá trị mẫu đọc từ chính vector), gói s2c đọc rồi ghi lại đúng byte.
    /// </summary>
    public partial class NetVectorTests
    {
        static readonly string[] ClanCovered =
        {
            "c2s Clan(mine)", "c2s Clan(list)", "c2s Clan(create)", "c2s Clan(apply)", "c2s Clan(approve)", "c2s Clan(set role)", "c2s Clan(disband)",
            "c2s Clan(admission)", "c2s Clan(donate)", "c2s Clan(invite answer)", "c2s Chat(clan)",
            "s2c Clan(mine none)", "s2c Clan(mine)", "s2c Clan(list)", "s2c Clan(applications)", "s2c Clan(members)", "s2c Clan(logs)", "s2c Clan(activity)",
            "s2c Clan(config)", "s2c Clan(invite)", "s2c ClanTags",
            "c2s Clan(tactics)", "c2s Clan(research)", "c2s Clan(supplies)", "c2s Clan(buy)",
            "s2c Clan(tactics)", "s2c Clan(research)", "s2c Clan(supplies)", "s2c Clan(open logistics)",
            "s2c Clan(activity no raid)", "s2c Clan(raid)", "s2c Clan(raid none)", "c2s Clan(raid enter)",
            "c2s Clan(siege board)", "c2s Clan(siege declare)", "c2s Clan(siege cancel)", "s2c Clan(siege board)", "s2c Clan(siege board empty)",
        };

        /// <summary>Đọc lệnh trong vector, kiểm số lệnh, dựng lại bằng hàm của client từ chính giá trị đọc được.</summary>
        static ClanRequest ClanC2S(string name, ClanCommand command, System.Func<ClanRequest, ClanRequest> build)
        {
            byte[] bytes = V("c2s Clan(" + name + ")", Opcodes.C2S.Clan).Bytes;
            ClanRequest q = ClanMessages.ReadRequest(bytes);
            Assert.AreEqual(command, q.Command, $"lệnh của Clan({name})");
            Same(bytes, ClanMessages.Write(build(q)), $"Clan({name}) dựng lại");
            return q;
        }

        [Test]
        public void Clan_c2s_packets()
        {
            ClanC2S("mine", ClanCommand.Mine, _ => ClanRequest.Mine());
            ClanRequest list = ClanC2S("list", ClanCommand.List, q => ClanRequest.List(q.Text, q.Page));
            Assert.GreaterOrEqual(list.Page, 1, "trang đếm từ 1");
            ClanRequest create = ClanC2S("create", ClanCommand.Create, q => ClanRequest.Create(q.Text, q.Flag));
            Assert.IsNotEmpty(create.Text);
            ClanRequest apply = ClanC2S("apply", ClanCommand.Apply, q => ClanRequest.Apply(q.ClanId));
            Assert.AreNotEqual(0u, apply.ClanId);
            ClanRequest approve = ClanC2S("approve", ClanCommand.Approve, q => ClanRequest.Approve(q.CharacterId));
            Assert.AreNotEqual(0ul, approve.CharacterId);
            ClanC2S("set role", ClanCommand.SetRole, q => ClanRequest.SetRole(q.CharacterId, q.Role));
            ClanC2S("disband", ClanCommand.Disband, q => ClanRequest.Disband(q.Text));
            ClanC2S("admission", ClanCommand.SetAdmission, q => ClanRequest.SetAdmission(q.Admission, q.MinLevel));
            ClanRequest donate = ClanC2S("donate", ClanCommand.Donate, q => ClanRequest.Donate(q.Xu));
            Assert.Greater(donate.Xu, 0u);
            ClanC2S("invite answer", ClanCommand.AnswerInvite, q => ClanRequest.AnswerInvite(q.ClanId, q.Accept));
            ClanC2S("tactics", ClanCommand.Tactics, _ => ClanRequest.ForTab(LogisticsTab.Tactics));
            ClanRequest research = ClanC2S("research", ClanCommand.Research, q => ClanRequest.Research(q.TacticId));
            Assert.Greater(research.TacticId, 0);
            ClanC2S("supplies", ClanCommand.Supplies, _ => ClanRequest.ForTab(LogisticsTab.Supplies));
            ClanRequest buy = ClanC2S("buy", ClanCommand.Buy, q => ClanRequest.Buy(q.SupplyRow));
            Assert.AreEqual(1, buy.Quantity, "client gốc luôn mua 1");
            ClanC2S("raid enter", ClanCommand.RaidEnter, _ => ClanRequest.RaidEnter());
            ClanC2S("siege board", ClanCommand.SiegeBoard, _ => ClanRequest.SiegeBoard());
            ClanRequest declare = ClanC2S("siege declare", ClanCommand.SiegeDeclare, q => ClanRequest.SiegeDeclare(q.Chau));
            Assert.AreEqual(4, declare.Chau, "khởi binh Bạch Nham");
            ClanRequest cancel = ClanC2S("siege cancel", ClanCommand.SiegeDeclare, _ => ClanRequest.SiegeCancel());
            Assert.AreEqual(0, cancel.Chau, "châu 0 là huỷ");

            byte[] chat = V("c2s Chat(clan)", Opcodes.C2S.Chat).Bytes;
            Assert.AreEqual(ChatMessage.Clan, chat[0], "kênh Sứ quân là 3");
            string text = Encoding.UTF8.GetString(chat, 3, chat.Length - 3);
            Same(chat, PlayerMessages.SendChat(ChatMessage.Clan, text), "Chat kênh Sứ quân");
        }

        static ClanReply ClanS2C(string name, ClanKind kind)
        {
            byte[] bytes = V("s2c Clan(" + name + ")", Opcodes.S2C.Clan).Bytes;
            ClanReply r = ClanMessages.Read(bytes);
            Assert.AreEqual(kind, r.Kind, $"loại của Clan({name})");
            Same(bytes, ClanMessages.Write(r), $"Clan({name}) ghi lại");
            return r;
        }

        [Test]
        public void Clan_s2c_packets()
        {
            ClanMine none = ClanS2C("mine none", ClanKind.Mine).Mine;
            Assert.IsFalse(none.Joined);
            Assert.IsNull(none.TagWith(false), "chưa vào thì không có thẻ");

            ClanMine mine = ClanS2C("mine", ClanKind.Mine).Mine;
            Assert.IsTrue(mine.Joined);
            Assert.IsNotEmpty(mine.Name);
            ClanTag own = mine.TagWith(false);
            Assert.AreEqual(((int)mine.Id, mine.Name, mine.Flag, (int)mine.MyRole), (own.id, own.name, own.icon, own.role), "thẻ của mình từ Mine");

            ClanListPage list = ClanS2C("list", ClanKind.List).List;
            Assert.GreaterOrEqual(list.Pages, 1);
            Assert.IsNotEmpty(list.Rows);

            Assert.IsNotEmpty(ClanS2C("applications", ClanKind.Applications).Applications);
            Assert.IsNotEmpty(ClanS2C("members", ClanKind.Members).Members);
            Assert.IsNotEmpty(ClanS2C("logs", ClanKind.Logs).Logs);
            ClanReply activity = ClanS2C("activity", ClanKind.Activity);
            Assert.IsNotEmpty(activity.Goals);
            Assert.AreEqual((1, 2, 1, 1), (activity.Turns.Left, activity.Turns.Total, activity.Turns.WarlordLeft, activity.Turns.WarlordTotal),
                "sqg a,b,c,d sau khi khởi binh (DP1)");
            Assert.IsNotNull(activity.Raid, "Activity có lượt đang chạy");
            ClanReply idle = ClanS2C("activity no raid", ClanKind.Activity);
            Assert.AreEqual((2, 2), (idle.Turns.Left, idle.Turns.Total));
            Assert.IsNull(idle.Raid);
            ClanRaid raid = ClanS2C("raid", ClanKind.Raid).Raid;
            Assert.AreEqual((ClanRaidKind.Bandits, 1, 19u, 20u, 1796614883110UL, 1, 12, 3), (raid.Kind, raid.Stage, raid.Left, raid.Total, raid.EndsAtMs, raid.Fought,
                raid.Max, raid.Stages), "gói 103 của DP1");
            Assert.IsNotEmpty(raid.Starter);
            Assert.IsNull(ClanS2C("raid none", ClanKind.Raid).Raid);

            ClanConfig config = ClanS2C("config", ClanKind.Config).Config;
            Assert.LessOrEqual(config.NameMin, config.NameMax);
            Assert.LessOrEqual(config.MinLevelLow, config.MinLevelHigh);
            Assert.AreEqual(26, config.CampMap, "Doanh Trại là M26");
            CollectionAssert.AreEqual(new[] { 26, 27, 28 }, config.FixedMaps, "sqm.p = thứ tự 25, 26, 27");

            List<ClanTactic> tactics = ClanS2C("tactics", ClanKind.Tactics).Tactics;
            Assert.AreEqual("Luyện binh", tactics[0].Name);
            Assert.AreEqual(tactics[0].Max, tactics[0].Effects.Count, "mỗi cấp một chữ hiệu ứng");
            Assert.IsNotEmpty(ClanS2C("research", ClanKind.Research).Tactics);
            ClanSupplies supplies = ClanS2C("supplies", ClanKind.Supplies).Supplies;
            Assert.IsNotEmpty(supplies.Rows);
            Assert.AreEqual(3, supplies.StayDays);
            Assert.AreEqual(LogisticsTab.Supplies, ClanS2C("open logistics", ClanKind.OpenLogistics).Tab);

            ClanInvite invite = ClanS2C("invite", ClanKind.Invite).Invite;
            Assert.AreNotEqual(0u, invite.ClanId);
            Assert.Greater(invite.Seconds, 0);

            SiegeBoard board = ClanS2C("siege board", ClanKind.SiegeBoard).Board;
            Assert.AreEqual(SiegePhase.Declare, board.Phase);
            Assert.AreEqual((1700000000000UL, 1700007200000UL), (board.StartAtMs, board.EndAtMs));
            CollectionAssert.AreEqual(new[] { 1, 4, 11 }, board.Rows.ConvertAll(c => c.Id));
            SiegeChau held = board.Find(4);
            Assert.AreEqual(("Bạch Nham", 50, 7u, 3, 2, 25), (held.Name, held.Level, held.Holder, held.HolderFlag, held.Declared, held.StonePercent));
            Assert.IsNotEmpty(held.HolderName);
            Assert.AreEqual((4, 0, 0), (board.Find(1).XuKhoaPercent, board.Find(1).StonePercent, board.Find(1).RaidTurns));
            Assert.AreEqual((1, 1), (board.Find(11).RaidTurns, board.Find(11).WarlordTurns), "Lam Lĩnh: +1 Tiễu phỉ, +1 Phỉ tướng");
            Assert.AreEqual((4, 12u, 5u, true, true), (board.Mine, board.ClanPoints, board.MyPoints, board.InClan, board.Leader));
            Assert.AreEqual((10000u, 1000u, 1000u), (board.TaxXu, board.TaxXuPerLevel, board.TaxPrestige));
            Assert.AreEqual(1, board.LeaderGifts.Count);
            Assert.AreEqual((3, 1, 3), (board.StayDays, board.SoldierPoints, board.GeneralPoints));
            SiegeBoard empty = ClanS2C("siege board empty", ClanKind.SiegeBoard).Board;
            Assert.AreEqual((SiegePhase.Running, 0, 0, false, false), (empty.Phase, empty.Rows.Count, empty.Mine, empty.InClan, empty.Leader));

            byte[] tagBytes = V("s2c ClanTags", Opcodes.S2C.ClanTags).Bytes;
            List<ClanTagEntry> tags = ClanMessages.Tags(tagBytes);
            Assert.IsNotEmpty(tags);
            Same(tagBytes, ClanMessages.Tags(tags), "ClanTags ghi lại");
            // Dòng 1: Chủ soái của sứ quân có Uy danh (danh = 1); dòng 2: bỏ thẻ (danh 0).
            Assert.AreEqual((ClanRole.Leader, true), (tags[0].Role, tags[0].Honor), "byte danh sau chức (giao thức 12)");
            Assert.IsTrue(tags[0].Tag.HonoredLeader);
            Assert.IsFalse(tags[1].Honor);
        }
    }
}
