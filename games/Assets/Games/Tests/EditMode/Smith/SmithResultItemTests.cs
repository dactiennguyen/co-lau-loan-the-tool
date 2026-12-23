using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;
using NUnit.Framework;

namespace Games.Tests
{
    public class SmithResultItemTests
    {
        // Mã 50: loại 1 (Áo, trang bị); mã 60: loại 20 (bình, không phải trang bị).
        static readonly ItemCatalog Catalog = MakeCatalog();

        static ItemCatalog MakeCatalog()
        {
            var c = new ItemCatalog();
            c.Remember(new ItemDef { id = 50, type = 1, name = "Áo" });
            c.Remember(new ItemDef { id = 60, type = 20, name = "Bình", stack = 99 });
            return c;
        }

        static ItemRow Row(uint id, int plus = 0, int quantity = 1) => new ItemRow
        {
            Slot = 3, ItemId = id, Quantity = quantity, Plus = plus, Locked = true, Element = 2, Quality = Quality.Rare,
        };

        [Test]
        public void A_bag_item_that_already_matches_the_record_is_copied_as_is()
        {
            var bag = new ItemStack { ItemId = 50, Plus = 4, Quantity = 1, Durability = 17, Element = 2, Locked = true, Quality = Quality.Epic };
            ItemStack it = SmithResultItem.From(Row(50, plus: 4), bag, Catalog);
            Assert.AreNotSame(bag, it);
            Assert.AreEqual((50, 4, 17, Quality.Epic), (it.ItemId, it.Plus, it.Durability, it.Quality), "Offline: túi đã đổi trước kết quả");
        }

        /// <summary>Tẩy cánh, Đổi hệ: mã, cấp +, số lượng như cũ nhưng chỉ số, khoá, hệ đã khác; kết quả tới trước gói túi.</summary>
        [Test]
        public void A_change_of_stats_lock_or_element_alone_takes_the_record()
        {
            ItemStack Bag() => new ItemStack { ItemId = 50, Plus = 4, Durability = 17, Element = 2, Locked = true }.Stat(1, 10);
            ItemRow New(int stat, int value)
            {
                ItemRow r = Row(50, plus: 4);
                r.Stats = new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(stat, value) };
                return r;
            }
            Assert.AreEqual(25, SmithResultItem.From(New(1, 25), Bag(), Catalog).Stats[0].Value);
            Assert.AreEqual(9, SmithResultItem.From(New(9, 10), Bag(), Catalog).Stats[0].Key);
            ItemStack open = Bag(), fire = Bag();
            open.Locked = false;
            fire.Element = 1;
            Assert.IsTrue(SmithResultItem.From(New(1, 10), open, Catalog).Locked);
            Assert.AreEqual(2, SmithResultItem.From(New(1, 10), fire, Catalog).Element);
            Assert.AreEqual(17, SmithResultItem.From(New(1, 25), Bag(), Catalog).Durability);
        }

        [Test]
        public void A_bag_item_of_the_same_id_takes_the_record_and_keeps_the_rest()
        {
            var bag = new ItemStack { ItemId = 50, Plus = 3, Durability = 17, Stats = new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(1, 10) } };
            ItemRow row = Row(50, plus: 4);
            row.Stats = new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(1, 12) };
            ItemStack it = SmithResultItem.From(row, bag, Catalog);
            Assert.AreEqual((4, true, 2, Quality.Rare), (it.Plus, it.Locked, it.Element, it.Quality));
            Assert.AreEqual(17, it.Durability, "độ bền giữ của món trong túi");
            Assert.AreEqual(12, it.Stats[0].Value, "chỉ số theo bản ghi");
            Assert.AreEqual(10, bag.Stats[0].Value, "không sửa món trong túi");
        }

        [Test]
        public void A_record_without_stats_keeps_the_bag_stats()
        {
            var bag = new ItemStack { ItemId = 50, Plus = 3, Stats = new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(1, 10) } };
            ItemRow row = Row(50, plus: 4);
            row.Stats.Clear();
            Assert.AreEqual(10, SmithResultItem.From(row, bag, Catalog).Stats[0].Value);
        }

        [Test]
        public void Without_a_matching_bag_item_it_is_built_from_the_record()
        {
            var other = new ItemStack { ItemId = 60, Durability = 9 };
            ItemStack it = SmithResultItem.From(Row(50, plus: 2, quantity: 0), other, Catalog);
            Assert.AreEqual((50, 1, 2, -1), (it.ItemId, it.Quantity, it.Plus, it.Durability), "số lượng tối thiểu 1, không lấy gì của món khác mã");
            Assert.AreEqual(Quality.Rare, it.Quality);
            Assert.AreEqual(50, SmithResultItem.From(Row(50), null, Catalog).ItemId, "ô túi trống");
        }

        [Test]
        public void Quality_only_sticks_to_equipment()
        {
            Assert.AreEqual(Quality.None, SmithResultItem.From(Row(60, quantity: 5), null, Catalog).Quality, "bình");
            Assert.AreEqual(Quality.None, SmithResultItem.From(Row(70), null, Catalog).Quality, "món bảng không có");
        }

        [Test]
        public void Server_ids_become_client_ids()
        {
            Assert.AreEqual(2, SmithResultItem.From(Row(10002), null, Catalog).ItemId, "10001–10004 về 1–4");
            Assert.AreEqual(ServerItemIds.ServerOnlyBase + 3, SmithResultItem.From(Row(3), null, Catalog).ItemId, "đồ mẫu 1–4 của server");
            Assert.AreEqual(1, ServerItemIds.ClientItemId(10001));
            Assert.AreEqual(4, ServerItemIds.ClientItemId(10004));
            Assert.AreEqual(ServerItemIds.ServerOnlyBase + 1, ServerItemIds.ClientItemId(1));
            Assert.AreEqual(0, ServerItemIds.ClientItemId(0));
            Assert.AreEqual(5, ServerItemIds.ClientItemId(5));
            Assert.AreEqual(10005, ServerItemIds.ClientItemId(10005));
        }
    }
}
