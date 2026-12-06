using Games.Core.Open;
using NUnit.Framework;
using OpenFeeSpec = Games.Core.Items.ItemActionSpec.OpenFee;

namespace Games.Tests
{
    /// <summary>Hộp chọn số món khi mở nhiều trứng, rương (game-server/docs/rules/open.md#mở-nhiều): số "Mở hết", ô nhập, chữ.</summary>
    public class OpenBatchTests
    {
        [Test]
        public void Open_all_is_the_eggs_the_fee_and_the_cap()
        {
            // 12 Trứng Gà, 500 Xu khóa mỗi quả, có 2.600 Xu khóa: đủ 5 quả.
            Assert.AreEqual(5, OpenBatch.Max(12, 500, OpenFeeSpec.CurrencyXuLock, 0, 2_600));
            // Đủ tiền: hết số trứng.
            Assert.AreEqual(12, OpenBatch.Max(12, 500, OpenFeeSpec.CurrencyXuLock, 0, 1_000_000));
            // Trả bằng Xu thì xét Xu, không xét Xu khóa.
            Assert.AreEqual(2, OpenBatch.Max(12, 5_000, OpenFeeSpec.CurrencyXu, 10_000, 1_000_000));
            // Rương phí 0, món ngoài bảng phí (−1) hay Lượng: không giới hạn theo tiền, kẹp ở 100 một gói.
            Assert.AreEqual(OpenBatch.MaxBatch, OpenBatch.Max(250, 0, OpenFeeSpec.CurrencyXu, 0, 0));
            Assert.AreEqual(OpenBatch.MaxBatch, OpenBatch.Max(250, -1, -1, 0, 0));
            Assert.AreEqual(7, OpenBatch.Max(7, 10, 2, 0, 0));
            // Chưa biết số dư (Xu âm): server kiểm.
            Assert.AreEqual(9, OpenBatch.Max(9, 500, OpenFeeSpec.CurrencyXuLock, -1, 0));
            Assert.AreEqual(0, OpenBatch.Max(3, 500, OpenFeeSpec.CurrencyXuLock, 0, 499));
        }

        [Test]
        public void The_field_clamps_to_one_and_the_max()
        {
            Assert.AreEqual(4, OpenBatch.Parse("4", 10));
            Assert.AreEqual(10, OpenBatch.Parse(" 99 ", 10));
            Assert.AreEqual(1, OpenBatch.Parse("0", 10));
            Assert.AreEqual(1, OpenBatch.Parse("-3", 10));
            Assert.AreEqual(1, OpenBatch.Parse("", 10));
            Assert.AreEqual(1, OpenBatch.Parse(null, 10));
            Assert.AreEqual(10, OpenBatch.Parse("99999999999999", 10));
        }

        [Test]
        public void Texts_of_the_dialog()
        {
            Assert.AreEqual("Mở bao nhiêu Trứng Gà? (có 12)", OpenBatch.Ask("Trứng Gà", 12));
            Assert.AreEqual("Tốn 2.500 Xu khóa", OpenBatch.FeeLine(500, OpenFeeSpec.CurrencyXuLock, 5));
            Assert.AreEqual("Tốn 15.000 Xu", OpenBatch.FeeLine(5_000, OpenFeeSpec.CurrencyXu, 3));
            Assert.AreEqual("", OpenBatch.FeeLine(0, OpenFeeSpec.CurrencyXu, 3), "rương phí 0");
            Assert.AreEqual("", OpenBatch.FeeLine(10, 2, 3), "Lượng: client không hỏi");
            Assert.AreEqual("Mở hết", OpenBatch.All);
        }
    }
}
