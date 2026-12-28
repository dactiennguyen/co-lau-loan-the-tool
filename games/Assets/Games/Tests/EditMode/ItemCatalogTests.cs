using System.IO;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Items;
using NUnit.Framework;

namespace Games.Tests
{
    public class ItemCatalogTests
    {
        static ItemCatalog _catalog;

        static ItemCatalog Catalog => _catalog ??= ItemCatalog.Parse(File.ReadAllText("Assets/Games/Resources/ItemCatalog.txt"));

        [Test]
        public void The_catalog_has_every_item_of_the_game_table()
        {
            Assert.AreEqual(823, Catalog.Count); // 919, 920 Bình Kinh Nghiệm Nhỏ, Lớn; 915–918 Hộp Như Ý Thú Cưng, Thần Thú, Phi Vũ, Thiên Dực; 913, 914 cải trang Titan Lò Lửa, Thợ Săn Rồng; 900–912 bảo thạch (10 loại), Búa Đục Lỗ, Búa Đục Lỗ Đặc Biệt, Đá Tăng Sao; 841, 842 Cánh Liên Hoa, Cánh Điệp Vương; 837–840 Hộp Như Ý +14 … +20; 833–836 bốn thú cưng Thỏ Ngọc, Kỳ Lân, Mèo Mây, Gấu Trúc; 831, 832 phù tẩy cánh, cải trang; 830 Chuyển hoá trang bị siêu cấp; 825–828 Bảo rương đồ cấp 151 +17 … +20; 817–824 đồ Sự kiện Noel; 816 Bùa bảo vệ thần cấp; bỏ 40 danh hiệu gốc (427–431, 631–641, 646–669); + 12 danh hiệu mới 804–815, 802/803 Rương Cải Trang / Rương Thiên Diện, 799–801 cải trang, 798 Hồ Ly, 750–797 đồ 6 bộ cấp 151, 748/749 Nhẫn Luyện Ngục Tầng 5 / 6, 746/747 Rương Phi Vũ / Rương Thiên Dực, 744/745 Rương Thú Cưng / Rương Thần Thú, 731/732 Ẩn Binh Phù, 733 Kim Thiềm, 734/735 Cánh Phượng Hoàng / Thanh Long, 736 Cánh Tinh Hà, 737 Dũng Sĩ Lôi Đài (7 ngày), 738–743 vũ khí cấp 151
            ItemDef sword = Catalog.Get(286);
            Assert.AreEqual("Kiếm Anh Hùng", sword.name);
            Assert.AreEqual(2, sword.type);
            Assert.AreEqual(83100, sword.graphic);
            Assert.AreEqual(51, sword.level);
            Assert.AreEqual(60, sword.durability);
            Assert.IsTrue(sword.IsEquipment);
            Assert.AreEqual("Bơm 30% sinh lực", Catalog.Get(0).description);
            Assert.AreEqual(999, Catalog.Get(0).stack);
            Assert.IsFalse(Catalog.Get(0).IsEquipment);
            Assert.IsNull(Catalog.Get(99999));
            Assert.AreEqual("Đá Tăng Sao", Catalog.Get(Games.Core.Smith.GemSpec.StarStone).name);
            Assert.AreEqual(474, Catalog.Get(Games.Core.Smith.GemSpec.StarStone).icon, "icon i474, không dùng i473 Bụi Sao");
            Assert.AreEqual(461, Catalog.Get(Games.Core.Smith.GemSpec.GemFirst).icon);
            Assert.AreEqual(999, Catalog.Get(Games.Core.Smith.GemSpec.Hammer).stack);
        }

        /// <summary>Cánh đeo từ cấp 51 như server (luật chủ game 07/12; bảng gốc ghi 101): cửa sổ thông tin không báo đỏ "Cấp: 101".</summary>
        [Test]
        public void Wings_are_worn_from_level_51()
        {
            foreach (int id in new[] { 393, 394, 395, 396, 397, 398, 734, 735, 736, 841, 842 })
                Assert.AreEqual(51, Catalog.Get(id).level, Catalog.Get(id).name);
            Assert.AreEqual("Kim", Catalog.Get(42).name);
        }

        [Test]
        public void Stat_lines_follow_the_it0_formats()
        {
            Assert.AreEqual("+ 7 phòng thủ", Catalog.StatText(6, 7));
            Assert.AreEqual("+ 4% chí mạng", Catalog.StatText(8, 4));
            Assert.AreEqual("+ 58 sinh lực", Catalog.StatText(9, 58));
            Assert.AreEqual("+ 62 sức tấn công", Catalog.StatText(5, 62));
            Assert.AreEqual("%", Catalog.StatUnit(8), "chí mạng ghi %");
            Assert.AreEqual("", Catalog.StatUnit(5), "tấn công là điểm");
            Assert.AreEqual("", Catalog.StatUnit(99999), "chỉ số lạ");
        }

        [Test]
        public void Item_types_map_to_the_slots_of_the_self_window()
        {
            Assert.AreEqual(0, ItemCatalog.EquipKind(0));
            Assert.AreEqual(1, ItemCatalog.EquipKind(1));
            Assert.AreEqual(4, ItemCatalog.EquipKind(2));
            Assert.AreEqual(5, ItemCatalog.EquipKind(3));
            Assert.AreEqual(6, ItemCatalog.EquipKind(4));
            Assert.AreEqual(8, ItemCatalog.EquipKind(8));
            Assert.AreEqual(9, ItemCatalog.EquipKind(9));
            Assert.AreEqual(-1, ItemCatalog.EquipKind(22));
        }

        [Test]
        public void Slots_follow_the_game_slot_tables()
        {
            int[] a = { 0, 1, 8, 6, 7, 2, 3, 9, 4, 5 }, h = { 0, 1, 8, 2, 3, 4, 5, 9, 6, 7 };
            for (int i = 0; i < 10; i++)
                Assert.AreEqual(h[i], ItemCatalog.EquipKind(a[i]), "loại " + a[i]);
            Assert.AreEqual(2, ItemCatalog.EquipKind(CostumeSpec.ItemType), "cải trang vào ô J[6] (ảnh chờ tóc)");
        }

        [Test]
        public void Costumes_are_type_6_with_a_whole_body_sheet_and_no_durability()
        {
            foreach ((int id, int sheet) in new[] { (799, 140700), (800, 140800), (801, 140900), (913, 141000), (914, 141100) })
            {
                ItemDef d = Catalog.Get(id);
                Assert.AreEqual((CostumeSpec.ItemType, sheet, 1, ItemSpec.AnyGender, 0, 0), (d.type, d.graphic, d.level, d.gender, d.durability, d.elementBits), d.name);
                Assert.IsTrue(d.IsEquipment);
                Assert.AreEqual("Mặc vào ô Cải trang để thay hình nhân vật và cộng chỉ số. Nâng cấp được ở Pháp sư.", d.description);
            }
            Assert.AreEqual("Cải trang", ItemCatalog.TypeName(CostumeSpec.ItemType));
            var worn = new ItemStack[10];
            Assert.AreEqual(CostumeSpec.None, WornLook.Costume(worn, Catalog));
            worn[ItemCatalog.EquipKind(CostumeSpec.ItemType)] = new ItemStack { ItemId = 800 };
            Assert.AreEqual(140800, WornLook.Costume(worn, Catalog));
            var c = new CharacterRecord { hideCostume = true };
            WornLook.ApplyCostume(worn, Catalog, c);
            Assert.AreEqual(CostumeSpec.None, c.costume, "Ẩn Cải Trang");
            c.hideCostume = false;
            WornLook.ApplyCostume(worn, Catalog, c);
            Assert.AreEqual(140800, c.costume);
            worn[2].Term = new CostumeTerm(CostumeTermKind.Ended);
            Assert.AreEqual(CostumeSpec.None, WornLook.Costume(worn, Catalog), "hết hạn mà túi đầy: còn ở ô, không hiện hình");
        }

        [Test]
        public void Every_item_icon_has_a_picture()
        {
            foreach (ItemDef d in Catalog.All)
                if (d.icon >= 0)
                    Assert.IsTrue(File.Exists($"Assets/GameAssets/items/i{d.icon}.png"), $"{d.id} {d.name}: thiếu i{d.icon}.png");
        }

        [Test]
        public void A_stack_clone_does_not_share_stats()
        {
            ItemStack a = new ItemStack { ItemId = 48 }.Stat(6, 5);
            ItemStack b = a.Clone();
            b.Stat(9, 66);
            Assert.AreEqual(1, a.Stats.Count);
            Assert.AreEqual(2, b.Stats.Count);
        }
    }
}
