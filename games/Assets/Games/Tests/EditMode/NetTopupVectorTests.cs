using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.Spend;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Mốc nạp (opcode 271, bố cục như Mốc tiêu, số tiền tính bằng đồng) và <see cref="RemoteSpend"/> loại
    /// <see cref="SpendKind.Topup"/>.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] TopupCovered = { "c2s TopupClaim", "s2c TopupInfo", "s2c TopupInfo(upcoming)", "s2c TopupInfo(off)" };

        [Test]
        public void Topup_packets()
        {
            CollectionAssert.AreEqual(V("c2s TopupClaim", Opcodes.C2S.TopupClaim).Bytes, SpendMessages.Claim(2));
            SpendInfo e = SpendMessages.Info(V("s2c TopupInfo", Opcodes.S2C.TopupInfo).Bytes);
            Assert.AreEqual((SpendEventState.Running, SpendStart, SpendStart + 7 * 86_400_000UL, 600_000UL), (e.State, e.StartMs, e.EndMs, e.Total), "tiền tính bằng đồng");
            StringAssert.Contains("Nạp Kim", e.Note);
            CollectionAssert.AreEqual(new[] { (1u, 100_000u, 2), (2u, 500_000u, 1), (3u, 1_000_000u, 0) }, e.Milestones.Select(m => (m.Id, m.Need, m.Status)));
            CollectionAssert.AreEqual(new[] { (40u, 35_000u), (417u, 3u) }, e.Milestones[1].Items.Select(i => (i.ItemId, i.Quantity)));

            SpendInfo soon = SpendMessages.Info(V("s2c TopupInfo(upcoming)", Opcodes.S2C.TopupInfo).Bytes);
            Assert.AreEqual((SpendEventState.Upcoming, 0UL, 3), (soon.State, soon.Total, soon.Milestones.Count));
            Assert.AreSame(SpendInfo.Off, SpendMessages.Info(V("s2c TopupInfo(off)", Opcodes.S2C.TopupInfo).Bytes));
        }

        [Test]
        public void Topup_listens_and_claims_on_its_own_opcode()
        {
            var sent = new List<int>();
            var router = new PacketRouter();
            var spend = new RemoteSpend(router, (op, _) => { sent.Add(op); return true; }, SpendKind.Spend);
            var topup = new RemoteSpend(router, (op, _) => { sent.Add(op); return true; }, SpendKind.Topup);
            byte[] running = V("s2c SpendInfo", Opcodes.S2C.SpendInfo).Bytes; // cùng bố cục
            Assert.IsFalse(topup.Claim(SpendMessages.All), "chưa có đợt: server cũ ngắt kết nối khi gặp gói lạ");

            router.Dispatch(new Frame(Opcodes.S2C.SpendInfo, running));
            Assert.AreEqual((SpendEventState.Running, SpendEventState.Off), (spend.Info.State, topup.Info.State), "SpendInfo không phải của Mốc nạp");
            Assert.IsFalse(topup.Claim(2));

            router.Dispatch(new Frame(Opcodes.S2C.TopupInfo, running));
            Assert.AreEqual(SpendEventState.Running, topup.Info.State);
            Assert.IsTrue(topup.Claim(2));
            Assert.IsTrue(spend.Claim(2));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.TopupClaim, Opcodes.C2S.SpendClaim }, sent);

            topup.Reset();
            Assert.AreEqual((SpendEventState.Off, SpendEventState.Running), (topup.Info.State, spend.Info.State));
            Assert.IsFalse(topup.Claim(2));
        }
    }
}
