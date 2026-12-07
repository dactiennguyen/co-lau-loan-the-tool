using Games.Core.Clan;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Vector byte của Sứ quân giao thức 10 (lệnh 2 và Detail, S2C 252 ClanChat; game-server/docs/rules/clan.md#giao-thức): lệnh dựng lại
    /// bằng <see cref="ClanRequest.Detail"/>, gói s2c đọc rồi ghi lại đúng byte.
    /// </summary>
    public partial class NetVectorTests
    {
        static readonly string[] ClanInfoCovered =
        {
            "c2s Clan(detail)", "s2c Clan(detail)", "s2c Clan(detail, ngoài top)", "s2c ClanChat", "s2c ClanChat(rỗng)",
        };

        [Test]
        public void Clan_detail_and_chat_history()
        {
            ClanRequest q = ClanC2S("detail", ClanCommand.Detail, x => ClanRequest.Detail(x.ClanId));
            Assert.AreNotEqual(0u, q.ClanId);

            ClanDetail d = ClanS2C("detail", ClanKind.Detail).Detail;
            Assert.AreEqual(q.ClanId, d.Id);
            Assert.IsNotEmpty(d.Name);
            Assert.IsNotEmpty(d.Leader);
            Assert.IsTrue(d.Applied);
            Assert.Greater(d.Rank, 0);
            Assert.LessOrEqual(d.Members, d.Capacity);
            ClanDetail outside = ClanS2C("detail, ngoài top", ClanKind.Detail).Detail;
            Assert.AreEqual((false, 0), (outside.Applied, outside.Rank));

            byte[] bytes = V("s2c ClanChat", Opcodes.S2C.ClanChat).Bytes;
            ClanChatHistory h = ClanInfoMessages.ReadChat(bytes);
            Same(bytes, ClanInfoMessages.WriteChat(h), "ClanChat ghi lại");
            Assert.IsTrue(h.Replace);
            Assert.AreEqual(2, h.Lines.Count);
            Assert.AreNotEqual(0ul, h.Lines[0].SenderId, "dòng người chơi");
            Assert.AreEqual(ClanRole.Elite, h.Lines[0].Role);
            Assert.AreEqual((0ul, ""), (h.Lines[1].SenderId, h.Lines[1].Name), "dòng hệ thống: mã 0, tên rỗng");
            Assert.Less(h.Lines[0].AtMs, h.Lines[1].AtMs, "cũ trước");

            byte[] empty = V("s2c ClanChat(rỗng)", Opcodes.S2C.ClanChat).Bytes;
            ClanChatHistory none = ClanInfoMessages.ReadChat(empty);
            Assert.IsTrue(none.Replace);
            Assert.IsEmpty(none.Lines);
            Same(empty, ClanInfoMessages.WriteChat(none), "ClanChat rỗng ghi lại");
        }
    }
}
