using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Smith;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Đồ đang mặc ở bảng chọn của Pháp sư (game-server/docs/rules/smith.md#đồ-đang-mặc): mã ô 200 + ô trang bị của server, chỉ Nâng
    /// cấp [Thường], [Cẩn thận] và Tẩy cánh / cải trang nhận; vũ khí, áo, nón, giày, nhẫn, dây chuyền khi server có cờ FeatureWornGear.
    /// </summary>
    public class SmithWornTests
    {
        const int Wing = 9001, Costume = 9002, Sword = 9003, Stone = 411;

        static SmithBench Bench(SmithMode mode) => new SmithBench(mode, id => id switch
        {
            Wing => new ItemDef { id = id, type = SmithSpec.WingType, name = "Cánh" },
            Costume => new ItemDef { id = id, type = SmithSpec.CostumeType, name = "Cải trang" },
            Sword => new ItemDef { id = id, type = SmithSpec.WeaponType, name = "Kiếm" },
            _ => new ItemDef { id = id, type = 99, name = "x" },
        });

        [Test]
        public void Codes_are_200_plus_the_server_equip_slot_and_read_the_client_equip_slot()
        {
            CollectionAssert.AreEqual(new[] { (207, ItemSpec.EquipSlots[SmithSpec.WingType]), (208, ItemSpec.EquipSlots[SmithSpec.CostumeType]) },
                new List<(int, int)>(SmithWorn.Slots(false)));
            int Slot(int type) => ItemSpec.EquipSlots[type];
            CollectionAssert.AreEqual(new[]
            {
                (200, Slot(SmithSpec.WeaponType)), (201, Slot(SmithSpec.ArmorType)), (202, Slot(SmithSpec.HatType)), (203, Slot(SmithSpec.ShoesType)),
                (204, Slot(SmithSpec.RingType)), (205, Slot(SmithSpec.NecklaceType)), (207, Slot(SmithSpec.WingType)), (208, Slot(SmithSpec.CostumeType)),
            }, new List<(int, int)>(SmithWorn.Slots(true)));
            Assert.AreEqual((6, 2, -1, -1), (SmithWorn.Kind(207, false), SmithWorn.Kind(208, false), SmithWorn.Kind(200, false), SmithWorn.Kind(206, true)));
            Assert.AreEqual((4, 1, 9), (SmithWorn.Kind(200, true), SmithWorn.Kind(201, true), SmithWorn.Kind(205, true)), "vũ khí, áo, dây chuyền");
            Assert.IsFalse(SmithWorn.IsWorn(89), "ô túi cao nhất");
            Assert.IsTrue(SmithWorn.IsWorn(207));

            var bag = new List<ItemStack> { null, new ItemStack { ItemId = 1 } };
            var equipped = new ItemStack[10];
            equipped[6] = new ItemStack { ItemId = Wing };
            equipped[4] = new ItemStack { ItemId = Sword };
            Assert.AreSame(bag[1], SmithWorn.At(1, bag, equipped, false));
            Assert.AreSame(equipped[6], SmithWorn.At(207, bag, equipped, false));
            Assert.IsNull(SmithWorn.At(208, bag, equipped, true), "không mặc cải trang");
            Assert.IsNull(SmithWorn.At(209, bag, equipped, true), "mã lạ");
            Assert.IsNull(SmithWorn.At(5, bag, equipped, true), "ngoài túi");
            Assert.IsNull(SmithWorn.At(200, bag, equipped, false), "server không có cờ FeatureWornGear");
            Assert.AreSame(equipped[4], SmithWorn.At(200, bag, equipped, true));
        }

        [TestCase(SmithMode.Upgrade, true)]
        [TestCase(SmithMode.Careful, true)]
        [TestCase(SmithMode.GearWash, true)]
        [TestCase(SmithMode.Transmute, false)]
        [TestCase(SmithMode.Split, false)]
        [TestCase(SmithMode.Fuse, false)]
        [TestCase(SmithMode.Reelement, false)]
        [TestCase(SmithMode.SpiritOpen, false)]
        [TestCase(SmithMode.Socket, false)]
        public void Only_upgrade_and_gear_wash_take_worn_items(SmithMode mode, bool takes) => Assert.AreEqual(takes, Bench(mode).TakesWorn);

        [Test]
        public void A_worn_wing_is_placed_and_sent_with_its_code()
        {
            var wing = new ItemStack { ItemId = Wing, Quantity = 1, Plus = 3 };
            SmithBench up = Bench(SmithMode.Upgrade);
            Assert.IsTrue(up.Accepts(wing));
            Assert.AreEqual(SmithError.None, up.Put(207, wing, 1));
            Assert.AreEqual(207, up.Request(false).Item);
            Assert.IsNull(up.Shown(207, wing), "đã đặt: không hiện lại ở bảng chọn");

            var costume = new ItemStack { ItemId = Costume, Quantity = 1 };
            SmithBench wash = Bench(SmithMode.GearWash);
            Assert.AreEqual(SmithError.None, wash.Put(208, costume, 1));
            CollectionAssert.Contains(wash.Request(false).Slots, 208);
        }

        [Test]
        public void Worn_items_only_after_the_server_says_it_takes_them()
        {
            var sent = new List<int>();
            var router = new PacketRouter();
            var smith = new RemoteSmith(router, (op, _) => { sent.Add(op); return true; });
            Assert.IsFalse(smith.TakesWorn, "server cũ không gửi cờ");
            router.Dispatch(new Frame(Opcodes.S2C.SmithFeatures, SmithMessages.Features(SmithMessages.FeatureAutoStones)));
            Assert.IsFalse(smith.TakesWorn, "server chỉ có Tự chọn đá");
            router.Dispatch(new Frame(Opcodes.S2C.SmithFeatures, SmithMessages.Features(SmithMessages.FeatureAutoStones | SmithMessages.FeatureWorn)));
            Assert.IsTrue(smith.TakesWorn);
            Assert.IsFalse(smith.TakesWornGear, "server chỉ có FeatureWorn: chỉ cánh, cải trang");
            router.Dispatch(new Frame(Opcodes.S2C.SmithFeatures, SmithMessages.Features(SmithMessages.FeatureWorn | SmithMessages.FeatureWornGear)));
            Assert.IsTrue(smith.TakesWornGear);
            router.Dispatch(new Frame(Opcodes.S2C.SmithFeatures, SmithMessages.Features(SmithMessages.FeatureWornGear)));
            Assert.IsFalse(smith.TakesWornGear, "không có FeatureWorn thì không nhận món đang mặc nào");
            smith.Reset();
            Assert.IsFalse(smith.TakesWorn, "nối lại: chờ cờ mới");
            Assert.IsFalse(smith.TakesWornGear);
        }

        [TestCase(SmithMode.Upgrade)]
        [TestCase(SmithMode.Careful)]
        public void Upgrade_picks_gear_stones_and_charms_each_on_its_own_board(SmithMode mode)
        {
            var sword = new ItemStack { ItemId = Sword, Quantity = 1, Plus = 2 };
            var stone = new ItemStack { ItemId = Stone, Quantity = 5 };
            var charm = new ItemStack { ItemId = SmithSpec.CharmFirst, Quantity = 2 };
            SmithBench up = Bench(mode);
            Assert.IsTrue(up.UsesPickers);
            Assert.IsTrue(up.Pickable(SmithPick.Gear, sword));
            Assert.IsFalse(up.Pickable(SmithPick.Gear, stone));
            Assert.IsTrue(up.Pickable(SmithPick.Stone, stone));
            Assert.IsFalse(up.Pickable(SmithPick.Stone, charm));
            Assert.IsTrue(up.Pickable(SmithPick.Charm, charm));
            Assert.IsFalse(up.Pickable(SmithPick.Charm, sword));
            Assert.IsFalse(up.Pickable(SmithPick.Gear, null));
        }

        [TestCase(SmithMode.Transmute, SmithPick.Other)]
        [TestCase(SmithMode.Split, SmithPick.Any)]
        [TestCase(SmithMode.Fuse, SmithPick.Any)]
        [TestCase(SmithMode.Socket, SmithPick.Other)]
        [TestCase(SmithMode.GearWash, SmithPick.Any)]
        public void Other_windows_have_no_upgrade_slots_and_their_grid_board_fits_the_window(SmithMode mode, SmithPick grid)
        {
            SmithBench b = Bench(mode);
            Assert.IsFalse(b.UsesPickers, "không có ô bùa riêng, lưới không chỉ đá");
            Assert.AreEqual(grid, b.GridPick);
        }

        [Test]
        public void Gear_wash_boards_list_wings_but_the_item_board_does_not()
        {
            SmithBench b = Bench(SmithMode.GearWash);
            var wing = new ItemStack { ItemId = Wing, Quantity = 1, Plus = 2 };
            Assert.IsTrue(b.Pickable(SmithPick.Any, wing));
            Assert.IsFalse(b.Pickable(SmithPick.Other, wing), "cánh là trang bị");
            Assert.IsFalse(b.Pickable(SmithPick.Any, null));
        }

        [Test]
        public void Transmute_source_board_lists_upgraded_gear_and_target_board_bare_plus_zero_gear()
        {
            SmithBench b = Bench(SmithMode.Transmute);
            var up = new ItemStack { ItemId = Sword, Quantity = 1, Plus = 7 };
            var bare = new ItemStack { ItemId = Sword, Quantity = 1 };
            var holed = new ItemStack { ItemId = Sword, Quantity = 1, Holes = 2 };
            var starred = new ItemStack { ItemId = Sword, Quantity = 1, Stars = 1 };
            Assert.AreEqual((true, false, false, false), (b.Pickable(SmithPick.Source, up), b.Pickable(SmithPick.Source, bare),
                b.Pickable(SmithPick.Source, holed), b.Pickable(SmithPick.Source, starred)), "nguồn: chỉ món +N");
            Assert.AreEqual((false, true, false, false), (b.Pickable(SmithPick.Target, up), b.Pickable(SmithPick.Target, bare),
                b.Pickable(SmithPick.Target, holed), b.Pickable(SmithPick.Target, starred)), "đích: +0, không lỗ, không sao");
            Assert.IsTrue(SmithBench.IsGearPick(SmithPick.Source) && SmithBench.IsGearPick(SmithPick.Target), "đặt từng món, không hỏi số lượng");
        }

        [Test]
        public void Transmute_target_board_keeps_the_source_slot_and_a_level_not_lower()
        {
            const int High = 9101, Low = 9102, Ring = 9103;
            var b = new SmithBench(SmithMode.Transmute, id => id switch
            {
                Sword => new ItemDef { id = id, type = SmithSpec.WeaponType, level = 51, name = "Kiếm 51" },
                High => new ItemDef { id = id, type = SmithSpec.WeaponType, level = 101, name = "Kiếm 101" },
                Low => new ItemDef { id = id, type = SmithSpec.WeaponType, level = 21, name = "Kiếm 21" },
                Ring => new ItemDef { id = id, type = SmithSpec.RingType, level = 101, name = "Nhẫn 101" },
                _ => new ItemDef { id = id, type = 99, name = "x" },
            });
            var high = new ItemStack { ItemId = High, Quantity = 1 };
            var low = new ItemStack { ItemId = Low, Quantity = 1 };
            var ring = new ItemStack { ItemId = Ring, Quantity = 1 };
            Assert.IsTrue(b.Pickable(SmithPick.Target, low) && b.Pickable(SmithPick.Target, ring), "chưa đặt nguồn: món +0 nào cũng hiện");
            Assert.AreEqual(SmithError.None, b.Put(0, new ItemStack { ItemId = Sword, Quantity = 1, Plus = 7 }, 1));
            Assert.AreEqual((true, false, false), (b.Pickable(SmithPick.Target, high), b.Pickable(SmithPick.Target, low), b.Pickable(SmithPick.Target, ring)),
                "đích cùng ô mặc với nguồn, cấp mặc bằng hoặc cao hơn");
            Assert.AreEqual(SmithError.None, b.Put(1, high, 1));
            Assert.AreEqual(SmithError.None, b.Put(2, new ItemStack { ItemId = Ring, Quantity = 1, Plus = 5 }, 1));
            Assert.IsNull(b.Target, "đổi nguồn sang nhẫn: kiếm đích không còn hợp nên bỏ ra");
        }
    }
}
