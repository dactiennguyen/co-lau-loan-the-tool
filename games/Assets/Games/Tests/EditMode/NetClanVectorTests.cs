using System.Collections.Generic;
using System.Text;
using Games.Core.Clan;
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
            Assert.IsNull(none.Tag, "chưa vào thì không có thẻ");

            ClanMine mine = ClanS2C("mine", ClanKind.Mine).Mine;
            Assert.IsTrue(mine.Joined);
            Assert.IsNotEmpty(mine.Name);
            Assert.AreEqual(((int)mine.Id, mine.Name, mine.Flag, (int)mine.MyRole), (mine.Tag.id, mine.Tag.name, mine.Tag.icon, mine.Tag.role), "thẻ của mình từ Mine");

            ClanListPage list = ClanS2C("list", ClanKind.List).List;
            Assert.GreaterOrEqual(list.Pages, 1);
            Assert.IsNotEmpty(list.Rows);

            Assert.IsNotEmpty(ClanS2C("applications", ClanKind.Applications).Applications);
            Assert.IsNotEmpty(ClanS2C("members", ClanKind.Members).Members);
            Assert.IsNotEmpty(ClanS2C("logs", ClanKind.Logs).Logs);
            Assert.IsNotEmpty(ClanS2C("activity", ClanKind.Activity).Goals);

            ClanConfig config = ClanS2C("config", ClanKind.Config).Config;
            Assert.LessOrEqual(config.NameMin, config.NameMax);
            Assert.LessOrEqual(config.MinLevelLow, config.MinLevelHigh);

            ClanInvite invite = ClanS2C("invite", ClanKind.Invite).Invite;
            Assert.AreNotEqual(0u, invite.ClanId);
            Assert.Greater(invite.Seconds, 0);

            byte[] tagBytes = V("s2c ClanTags", Opcodes.S2C.ClanTags).Bytes;
            List<ClanTagEntry> tags = ClanMessages.Tags(tagBytes);
            Assert.IsNotEmpty(tags);
            Same(tagBytes, ClanMessages.Tags(tags), "ClanTags ghi lại");
        }
    }
}
