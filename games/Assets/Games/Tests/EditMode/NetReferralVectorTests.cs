using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.Referral;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Mã giới thiệu (opcode 300, 301; game-server/docs/rules/referral.md#gói) và <see cref="RemoteReferral"/>.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] ReferralCovered = { "c2s Referral", "c2s Referral(enter)", "s2c ReferralState", "s2c ReferralInfo", "s2c ReferralInfo(off)" };

        [Test]
        public void Referral_packets()
        {
            CollectionAssert.AreEqual(V("c2s Referral", Opcodes.C2S.Referral).Bytes, ReferralMessages.Ask());
            CollectionAssert.AreEqual(V("c2s Referral(enter)", Opcodes.C2S.Referral).Bytes, ReferralMessages.Enter("KTRMQB"));
            Assert.IsTrue(ReferralMessages.State(V("s2c ReferralState", Opcodes.S2C.ReferralState).Bytes));

            ReferralInfo i = ReferralMessages.Info(V("s2c ReferralInfo", Opcodes.S2C.ReferralInfo).Bytes);
            Assert.AreEqual((10, 5, 30u, 12u, "KTRMQB", "", 2u, 120UL), (i.Percent, i.InviteePercent, i.Days, i.DaysLeft, i.Code, i.Inviter, i.Invited, i.Kim));
            StringAssert.Contains("7 ngày", i.Refused);
            Assert.IsFalse(i.CanEnter);
            CollectionAssert.AreEqual(new[] { ("Lữ Bố", 151, 120UL), ("tester", 3, 0UL) }, i.Friends.Select(f => (f.Name, f.Level, f.Kim)));
            Assert.IsNull(ReferralMessages.Info(V("s2c ReferralInfo(off)", Opcodes.S2C.ReferralInfo).Bytes));
        }

        [Test]
        public void Referral_is_sent_only_while_the_server_has_it_on()
        {
            var sent = new List<int>();
            var router = new PacketRouter();
            var referral = new RemoteReferral(router, (op, _) => { sent.Add(op); return true; });
            Assert.IsFalse(referral.Ask() || referral.Enter("1"), "server cũ ngắt kết nối khi gặp gói lạ");
            router.Dispatch(new Frame(Opcodes.S2C.ReferralState, V("s2c ReferralState", Opcodes.S2C.ReferralState).Bytes));
            Assert.IsTrue(referral.On && referral.Ask() && referral.Enter("KTRMQB"));
            Assert.AreEqual(2, sent.Count);
            router.Dispatch(new Frame(Opcodes.S2C.ReferralInfo, V("s2c ReferralInfo", Opcodes.S2C.ReferralInfo).Bytes));
            Assert.AreEqual("KTRMQB", referral.Info.Code);
            router.Dispatch(new Frame(Opcodes.S2C.ReferralInfo, V("s2c ReferralInfo(off)", Opcodes.S2C.ReferralInfo).Bytes));
            Assert.IsTrue(!referral.On && referral.Info == null && !referral.Ask());
        }
    }
}
