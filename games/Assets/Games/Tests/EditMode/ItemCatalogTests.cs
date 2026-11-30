using System.IO;
using Games.Core.Items;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Bảng vật phẩm sinh từ data/items.json (npm run export:items) đọc đúng, và mọi món có hình trong GameAssets/items.</summary>
    public class ItemCatalogTests
    {
        static ItemCatalog catalog;

        static ItemCatalog Catalog => catalog ??= ItemCatalog.Parse(File.ReadAllText("Assets/Games/Resources/ItemCatalog.txt"));

        [Test]
        public void The_catalog_has_every_item_of_the_game_table()
        {
            Assert.AreEqual(731, Catalog.Count);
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
        }

        [Test]
        public void Stat_lines_follow_the_it0_formats()
        {
            Assert.AreEqual("+ 7 phòng thủ", Catalog.StatText(6, 7));
            Assert.AreEqual("+ 4% chí mạng", Catalog.StatText(8, 4));
            Assert.AreEqual("+ 58 sinh lực", Catalog.StatText(9, 58));
            Assert.AreEqual("+ 62 sức tấn công", Catalog.StatText(5, 62)); // ảnh máy 02-worn-weapon
        }

        [Test]
        public void Item_types_map_to_the_slots_of_the_self_window()
        {
            Assert.AreEqual(0, ItemCatalog.EquipKind(0));   // nón
            Assert.AreEqual(1, ItemCatalog.EquipKind(1));   // áo
            Assert.AreEqual(4, ItemCatalog.EquipKind(2));   // vũ khí
            Assert.AreEqual(5, ItemCatalog.EquipKind(3));   // nhẫn
            Assert.AreEqual(6, ItemCatalog.EquipKind(4));   // cánh
            Assert.AreEqual(8, ItemCatalog.EquipKind(8));   // giày
            Assert.AreEqual(9, ItemCatalog.EquipKind(9));   // dây chuyền
            Assert.AreEqual(-1, ItemCatalog.EquipKind(22)); // nguyên liệu
        }

        [Test]
        public void Slots_follow_the_game_slot_tables()
        {
            // com.g.h.sqp clinit 0x30a4538: ô i giữ loại a[i], vẽ ảnh chờ h[i].
            int[] a = { 0, 1, 8, 6, 7, 2, 3, 9, 4, 5 }, h = { 0, 1, 8, 2, 3, 4, 5, 9, 6, 7 };
            for (int i = 0; i < 10; i++)
                if (a[i] != 6) Assert.AreEqual(h[i], ItemCatalog.EquipKind(a[i]), "loại " + a[i]);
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
            var a = new ItemStack { itemId = 48 }.Stat(6, 5);
            ItemStack b = a.Clone();
            b.Stat(9, 66);
            Assert.AreEqual(1, a.stats.Count);
            Assert.AreEqual(2, b.stats.Count);
        }
    }
}
