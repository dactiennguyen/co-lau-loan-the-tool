using Games.Core.Donate;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của nút Nạp Kim (S2C 261 DonateButton; game-server/docs/rules/donate.md#nút-nạp-kim-trong-game).</summary>
    public partial class NetVectorTests
    {
        static readonly string[] DonateCovered = { "s2c DonateButton", "c2s DonateInfo", "s2c DonateInfo", "s2c DonateInfo(closed)" };

        [Test]
        public void Donate_button_packet() =>
            Assert.AreEqual(DonatePlatforms.Android | DonatePlatforms.Pc, RemoteDonate.Read(V("s2c DonateButton", Opcodes.S2C.DonateButton).Bytes));

        [Test]
        public void Donate_info_packet()
        {
            Assert.AreEqual(0, V("c2s DonateInfo", Opcodes.C2S.DonateInfo).Bytes.Length);
            DonateInfo info = DonateInfo.Read(V("s2c DonateInfo", Opcodes.S2C.DonateInfo).Bytes);
            Assert.AreEqual(("MB Bank", "970422", "0123456789", "NGUYEN VAN A", "TNSQ tester_01"),
                (info.Bank, info.Bin, info.AccountNumber, info.AccountName, info.Memo));
            Assert.AreEqual((10_000L, 1_000L, 1_000_000_000L), (info.Min, info.Step, info.Max));
            CollectionAssert.AreEqual(new[] { 20_000L, 50_000, 100_000, 200_000, 500_000, 1_000_000 }, info.Presets);
            // Đuôi Kim: 1 Kim mỗi 1.000 đ, bậc 500.000 đ thêm 10 %, đợt "Mừng khai mở" 30 % (cao hơn bậc nên luôn thắng).
            Assert.IsTrue(info.HasKim);
            Assert.AreEqual(1L, info.KimPerThousand);
            CollectionAssert.AreEqual(new[] { (500_000L, 10) }, info.Bonus);
            Assert.AreEqual((30, "Mừng khai mở"), (info.PromoPercent, info.PromoName));
            Assert.AreEqual((26L, 1_300L), (info.Kim(20_000), info.Kim(1_000_000)));
            Assert.IsNull(DonateInfo.Read(V("s2c DonateInfo(closed)", Opcodes.S2C.DonateInfo).Bytes));
        }
    }
}
