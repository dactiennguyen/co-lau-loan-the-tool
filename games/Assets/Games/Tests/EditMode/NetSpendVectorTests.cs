using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.Spend;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Mốc tiêu Kim (opcode 270; game-server/docs/rules/spend.md#gói) và <see cref="RemoteSpend"/>.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] SpendCovered = { "c2s SpendClaim", "s2c SpendInfo", "s2c SpendInfo(upcoming)", "s2c SpendInfo(off)" };

        const ulong SpendStart = 1_796_180_400_000;

        [Test]
        public void Spend_packets()
        {
            CollectionAssert.AreEqual(V("c2s SpendClaim", Opcodes.C2S.SpendClaim).Bytes, SpendMessages.Claim(3));
            SpendInfo e = SpendMessages.Info(V("s2c SpendInfo", Opcodes.S2C.SpendInfo).Bytes);
            Assert.AreEqual((SpendEventState.Running, SpendStart, SpendStart + 7 * 86_400_000UL, 130UL), (e.State, e.StartMs, e.EndMs, e.Total));
            StringAssert.Contains("Mua ở Chợ trời không tính", e.Note);
            CollectionAssert.AreEqual(new[] { (1u, 40u, 2), (2u, 120u, 1), (3u, 400u, 0) }, e.Milestones.Select(m => (m.Id, m.Need, m.Status)));
            CollectionAssert.AreEqual(new[] { (40u, "Xu", 35_000u, false), (417u, "Vật phẩm #417", 3u, true) },
                e.Milestones[1].Items.Select(i => (i.ItemId, i.Name, i.Quantity, i.Locked)));

            SpendInfo soon = SpendMessages.Info(V("s2c SpendInfo(upcoming)", Opcodes.S2C.SpendInfo).Bytes);
            Assert.AreEqual((SpendEventState.Upcoming, 0UL, 3), (soon.State, soon.Total, soon.Milestones.Count));
            Assert.AreSame(SpendInfo.Off, SpendMessages.Info(V("s2c SpendInfo(off)", Opcodes.S2C.SpendInfo).Bytes));
        }

        [Test]
        public void Spend_claim_is_sent_only_while_the_server_has_an_event()
        {
            var sent = new List<int>();
            var router = new PacketRouter();
            var spend = new RemoteSpend(router, (op, _) => { sent.Add(op); return true; }, SpendKind.Spend);
            int changed = 0;
            spend.Changed += () => changed++;
            Assert.IsFalse(spend.Claim(SpendMessages.All), "chưa có đợt: server cũ ngắt kết nối khi gặp gói lạ");
            router.Dispatch(new Frame(Opcodes.S2C.SpendInfo, V("s2c SpendInfo", Opcodes.S2C.SpendInfo).Bytes));
            Assert.IsTrue(spend.Claim(2));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.SpendClaim }, sent);
            spend.Reset();
            Assert.IsFalse(spend.Claim(2));
            Assert.AreEqual((2, SpendEventState.Off), (changed, spend.Info.State));
        }
    }
}
