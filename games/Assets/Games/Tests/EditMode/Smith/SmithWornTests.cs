using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Smith;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Cánh, cải trang đang mặc ở tab Hành trang của Pháp sư (chủ game 29/12, game-server/docs/rules/smith.md#đồ-đang-mặc): mã ô 200 + ô trang
    /// bị của server, chỉ Nâng cấp [Thường], [Cẩn thận] và Tẩy cánh / cải trang nhận.
    /// </summary>
    public class SmithWornTests
    {
        const int Wing = 9001, Costume = 9002;

        static SmithBench Bench(SmithMode mode) => new SmithBench(mode, id => id switch
        {
            Wing => new ItemDef { id = id, type = SmithSpec.WingType, name = "Cánh" },
            Costume => new ItemDef { id = id, type = SmithSpec.CostumeType, name = "Cải trang" },
            _ => new ItemDef { id = id, type = 99, name = "x" },
        });

        [Test]
        public void Codes_are_200_plus_the_server_equip_slot_and_read_the_client_equip_slot()
        {
            CollectionAssert.AreEqual(new[] { (207, ItemSpec.EquipSlots[SmithSpec.WingType]), (208, ItemSpec.EquipSlots[SmithSpec.CostumeType]) },
                new List<(int, int)>(SmithWorn.Slots()));
            Assert.AreEqual((6, 2, -1), (SmithWorn.Kind(207), SmithWorn.Kind(208), SmithWorn.Kind(200)));
            Assert.IsFalse(SmithWorn.IsWorn(89), "ô túi cao nhất");
            Assert.IsTrue(SmithWorn.IsWorn(207));

            var bag = new List<ItemStack> { null, new ItemStack { ItemId = 1 } };
            var equipped = new ItemStack[10];
            equipped[6] = new ItemStack { ItemId = Wing };
            Assert.AreSame(bag[1], SmithWorn.At(1, bag, equipped));
            Assert.AreSame(equipped[6], SmithWorn.At(207, bag, equipped));
            Assert.IsNull(SmithWorn.At(208, bag, equipped), "không mặc cải trang");
            Assert.IsNull(SmithWorn.At(209, bag, equipped), "mã lạ");
            Assert.IsNull(SmithWorn.At(5, bag, equipped), "ngoài túi");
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
            Assert.IsNull(up.Shown(207, wing), "đã đặt: ô ở tab Hành trang thành ô trống giữ chỗ");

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
            smith.Reset();
            Assert.IsFalse(smith.TakesWorn, "nối lại: chờ cờ mới");
        }
    }
}
