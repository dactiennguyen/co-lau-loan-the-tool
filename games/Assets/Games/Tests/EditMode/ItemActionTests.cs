using System.Collections.Generic;
using System.IO;
using Games.Core.Items;
using NUnit.Framework;

namespace Games.Tests
{
    public class ItemActionTests
    {
        static ItemCatalog _catalog;
        static ItemCatalog Catalog => _catalog ??= ItemCatalog.Parse(File.ReadAllText("Assets/Games/Resources/ItemCatalog.txt"));

        static string Labels(int type, bool worn, bool repair) => string.Join(",", ItemSlotRules.Actions(type, worn, repair).ConvertAll(ItemSlotRules.Label));

        [Test]
        public void Use_asks_how_many_only_for_boost_stacks_of_two_or_more()
        {
            // Tăng Kinh Nghiệm, Bùa Tự Động 1 giờ, Ẩn Binh Phù 7 ngày, Bình Kinh Nghiệm Nhỏ: cộng dồn được.
            foreach (int id in new[] { 7, 727, 731, 919 })
            {
                int type = Catalog.Get(id).type;
                Assert.IsTrue(ItemSlotRules.UsesMany(type, 2), "món " + id);
                Assert.IsFalse(ItemSlotRules.UsesMany(type, 1), "món " + id + ": 1 cái thì dùng luôn");
            }
            // Hoàn Linh Dược, Túi vải cấp 1, Tẩy Tủy Đan: dùng từng cái.
            foreach (int id in new[] { 0, 432, 47 })
                Assert.IsFalse(ItemSlotRules.UsesMany(Catalog.Get(id).type, 50), "món " + id);
            StringAssert.Contains("Tăng Kinh Nghiệm", ItemSlotRules.UseManyAsk("Tăng Kinh Nghiệm", 12));
        }

        [Test]
        public void Bag_buttons_follow_com_g_l_sqe_a()
        {
            foreach (int type in new[] { 0, 1, 2, 3, 4, 5, 6, 8, 9 })
            {
                Assert.AreEqual("Trang bị,Vứt bỏ", Labels(type, false, false), "type " + type);
                Assert.AreEqual("Trang bị,Sửa chữa,Vứt bỏ", Labels(type, false, true), "type " + type);
            }
            Assert.AreEqual("Sử dụng,Vứt bỏ", Labels(7, false, true));
            Assert.AreEqual("Mở,Vứt bỏ", Labels(29, false, false));
            foreach (int type in new[] { 10, 20, 21, 22, 23, 24 }) Assert.AreEqual("Sử dụng,Vứt bỏ", Labels(type, false, false), "type " + type);
        }

        [Test]
        public void Worn_buttons_are_unequip_then_repair()
        {
            Assert.AreEqual("Cởi ra", Labels(2, true, false));
            Assert.AreEqual("Cởi ra,Sửa chữa", Labels(2, true, true));
            Assert.AreEqual("Cởi ra", Labels(7, true, false));
        }

        [Test]
        public void An_ended_costume_can_only_be_dropped()
        {
            string Costume(bool worn, bool ended) =>
                string.Join(",", ItemSlotRules.Actions(Games.Core.Art.CostumeSpec.ItemType, worn, false, ended).ConvertAll(ItemSlotRules.Label));
            Assert.AreEqual("Trang bị,Vứt bỏ", Costume(false, false));
            Assert.AreEqual("Vứt bỏ", Costume(false, true));
            Assert.AreEqual("Cởi ra", Costume(true, true), "túi đầy lúc hết hạn: còn ở ô mặc");
        }

        [Test]
        public void Costume_term_line()
        {
            const long hour = 3_600_000, now = 1_800_000_000_000;
            Assert.AreEqual("", default(CostumeTerm).Line(now), "vĩnh viễn");
            Assert.AreEqual("Hạn dùng: 7 ngày, tính từ lần mặc đầu", new CostumeTerm(CostumeTermKind.Days, 7).Line(now));
            Assert.AreEqual("Còn hạn: 2 ngày 03:00:09", new CostumeTerm(CostumeTermKind.Until, now + 51 * hour + 9_500).Line(now));
            Assert.AreEqual("Còn hạn: 23:59:59", new CostumeTerm(CostumeTermKind.Until, now + 24 * hour - 1).Line(now));
            Assert.AreEqual("Sắp hết hạn", new CostumeTerm(CostumeTermKind.Until, now - 1).Line(now), "chỉ server báo hết hạn");
            Assert.AreEqual("Đã hết hạn", new CostumeTerm(CostumeTermKind.Ended).Line(now));
            Assert.AreEqual(default(CostumeTerm).Kind, CostumeTerm.FromWire(9, 5).Kind, "trạng thái lạ");
        }

        [Test]
        public void Repair_needs_wear_and_hammers()
        {
            Assert.IsTrue(ItemSlotRules.CanRepair(34, 60, 1));
            Assert.IsFalse(ItemSlotRules.CanRepair(60, 60, 1));
            Assert.IsFalse(ItemSlotRules.CanRepair(0, 60, 0));
            Assert.IsFalse(ItemSlotRules.CanRepair(0, 0, 1));
            Assert.AreEqual("Cần 5 búa để sửa chữa", ItemSlotRules.RepairLine(5));
            Assert.AreEqual("Không thể sửa chữa", ItemSlotRules.RepairLine(0));
            Assert.AreEqual("Không thể sửa chữa", ItemSlotRules.RepairLine(-1));
        }

        [Test]
        public void Luyen_Nguc_ring_breaks_and_cannot_be_repaired()
        {
            ItemDef ring = Catalog.Get(375);
            Assert.AreEqual(3, ring.type);
            Assert.AreEqual(0, ring.hammers);
            Assert.IsTrue(ItemSlotRules.Broken(0, ring.durability));
            Assert.AreEqual("Trang bị,Vứt bỏ", Labels(ring.type, false, ItemSlotRules.CanRepair(0, ring.durability, ring.hammers)));
            Assert.AreEqual(1, Catalog.Get(306).hammers);
            Assert.AreEqual(5, Catalog.Get(393).hammers);
        }

        [Test]
        public void Confirm_texts_match_the_class_strings()
        {
            Assert.AreEqual("Bạn có chắc là muốn vứt bỏ Đá cấp 2 này không?", ItemSlotRules.DropAsk("Đá cấp 2"));
            Assert.AreEqual("Bạn có chắc là muốn sửa chữa Nhẫn Trơn này không? Cần 1 búa.", ItemSlotRules.RepairAsk("Nhẫn Trơn", 1));
            Assert.AreEqual("Sau khi sử dụng, Áo Hào Kiệt sẽ bị khóa. Bạn có muốn sử dụng không?", ItemSlotRules.BindAsk("Áo Hào Kiệt", true));
            Assert.IsNull(ItemSlotRules.BindAsk("Áo Hào Kiệt", false));
            Assert.AreEqual("Đập 1 Trứng Gà mất 500 Xu. Bạn có muốn đập không?", ItemSlotRules.OpenAsk("Trứng Gà", 500));
            Assert.AreEqual("Đập 1 Trứng Thần Ưng mất 5000 Xu. Bạn có muốn đập không?", ItemSlotRules.OpenAsk("Trứng Thần Ưng", 5000));
        }

        [Test]
        public void Open_check_asks_only_for_xu_fees()
        {
            var f = ItemActionSpec.OpenFee.Free;
            const int xu = ItemActionSpec.OpenFee.CurrencyXu, kim = 2;
            Assert.AreEqual(f, ItemSlotRules.OpenCheck(-1, -1, 0), "món ngoài bảng phí");
            Assert.AreEqual(f, ItemSlotRules.OpenCheck(0, xu, 0), "phí 0");
            Assert.AreEqual(f, ItemSlotRules.OpenCheck(500, kim, 0), "phí Kim: không hỏi, server kiểm");
            Assert.AreEqual(ItemActionSpec.OpenFee.Enough, ItemSlotRules.OpenCheck(500, xu, 500));
            Assert.AreEqual(ItemActionSpec.OpenFee.NoXu, ItemSlotRules.OpenCheck(500, xu, 499));
            Assert.AreEqual(ItemActionSpec.OpenFee.Enough, ItemSlotRules.OpenCheck(5000, xu, 5000));
            Assert.AreEqual(ItemActionSpec.OpenFee.NoXu, ItemSlotRules.OpenCheck(5000, xu, 4999));
            Assert.AreEqual(ItemActionSpec.OpenFee.Enough, ItemSlotRules.OpenCheck(5000, xu, -1), "chưa biết số dư: server kiểm");
        }

        [Test]
        public void Quantity_uses_K_Tr_Ty_from_10000()
        {
            var cases = new Dictionary<long, string>
            {
                [1] = "1", [999] = "999", [9999] = "9999", [10000] = "10K", [12345] = "12.3K", [20000] = "20K", [999999] = "999.9K",
                [1000000] = "1Tr", [1500000] = "1.5Tr", [2000000000] = "2Tỷ", [1250000000] = "1.2Tỷ",
            };
            foreach (KeyValuePair<long, string> kv in cases) Assert.AreEqual(kv.Value, ItemSlotRules.Quantity(kv.Key), kv.Key.ToString());
        }
    }
}
