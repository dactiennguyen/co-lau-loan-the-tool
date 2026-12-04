using Games.Core.Craft;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Gói Chế tạo (c2s 160–161, s2c 160–161) so với vector của vectors.rs (<c>craft_vectors</c>).</summary>
    public partial class NetVectorTests
    {
        [Test]
        public void Craft_requests()
        {
            Assert.IsEmpty(V("c2s CraftList", Opcodes.C2S.CraftList).Bytes);
            byte[] want = V("c2s Craft", Opcodes.C2S.Craft).Bytes;
            Same(want, CraftMessages.Craft(10, 1), "Craft");
            Assert.AreEqual((10, 1), CraftMessages.Craft(want));
        }

        [Test]
        public void Craft_list_and_result()
        {
            byte[] bytes = V("s2c CraftList", Opcodes.S2C.CraftList).Bytes;
            var list = CraftMessages.CraftList(bytes);
            Assert.AreEqual(2, list.Count);
            CraftRecipe gear = list[0], wing = list[1];
            Assert.AreEqual(10, gear.Id);
            Assert.AreEqual(CraftRecipe.Gear, gear.Group);
            Assert.AreEqual("Nhẫn Bậc I", gear.Name);
            Assert.AreEqual(21, gear.Level);
            Assert.AreEqual(100, gear.Rate);
            Assert.AreEqual(2140UL, gear.Xu);
            Assert.IsTrue(gear.XuKhoa, "Bậc I: Xu khóa hoặc Xu");
            Assert.AreEqual(2, gear.Inputs.Count);
            Assert.AreEqual(1U, gear.Inputs[0].Item);
            Assert.AreEqual(24, gear.Inputs[0].Quantity);
            Assert.AreEqual(3U, gear.Inputs[1].Item);
            Assert.AreEqual(0U, gear.Item, "trang bị ngẫu nhiên");
            Assert.AreEqual(4, gear.Slot, "ô nhẫn của server");
            Assert.AreEqual(21, gear.OutLevel);
            Assert.AreEqual(1, gear.Quantity);
            Assert.AreEqual(13, wing.Id);
            Assert.AreEqual(CraftRecipe.Wings, wing.Group);
            Assert.AreEqual("Cánh Tiên", wing.Name);
            Assert.AreEqual(50, wing.Rate);
            Assert.IsFalse(wing.XuKhoa);
            Assert.AreEqual(2, wing.Inputs.Count);
            Assert.AreEqual(1, wing.Inputs[0].Quantity);
            Assert.AreEqual(100, wing.Inputs[1].Quantity);
            Assert.AreEqual(4U, wing.Item);
            Assert.AreEqual(CraftRecipe.NoSlot, wing.Slot);
            Same(bytes, CraftMessages.CraftList(list), "CraftList (đọc rồi ghi lại)");

            byte[] res = V("s2c CraftResult", Opcodes.S2C.CraftResult).Bytes;
            CraftResultRow r = CraftMessages.CraftResult(res);
            Assert.AreEqual(13, r.Id);
            Assert.AreEqual(1, r.Times);
            Assert.AreEqual(1, r.Successes);
            CollectionAssert.AreEqual(new uint[] { 4 }, r.Items);
            Same(res, CraftMessages.CraftResult(r), "CraftResult (đọc rồi ghi lại)");
        }
    }
}
