using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    // docs/app/map-entities.md#đồ-rơi-online
    public class ServerGroundTests
    {
        [Test]
        public void A_server_ground_item_becomes_a_chest_record_like_the_original()
        {
            var it = new GroundItemInfo { ItemId = 41, X = 480, Y = 672, ExpireMs = 599_400, ProtectMs = 16_000 };
            GroundDropRecord r = ServerGround.Record(123456789012UL, it);
            Assert.AreEqual("123456789012", r.Uid, "mã server làm uid; nhặt gửi lại đúng mã");
            Assert.IsTrue(ServerGround.TryId(r.Uid, out ulong id));
            Assert.AreEqual(123456789012UL, id);
            Assert.AreEqual(41, r.ItemId);
            Assert.AreEqual((720, 1008), (r.X, r.Y), "x, y đơn vị server × 1,5: A = x, đáy ở y (sqir.a71)");
            Assert.AreEqual(599, r.Seconds, "giây còn lại");
            var drop = new GroundDrop(r, 0, 1);
            Assert.AreEqual(1008 - DropSpec.Height, drop.Y, "đáy hòm ở y");
            Assert.IsFalse(ServerGround.TryId("drop-7", out _), "uid của hòm Offline không phải mã server");
        }

        [Test]
        public void Auto_pick_skips_only_another_players_drop_while_it_is_protected()
        {
            Assert.IsTrue(ServerGround.MayAutoPick(0, 0, 0, mine: false), "không giữ riêng: ai cũng nhặt");
            Assert.IsFalse(ServerGround.MayAutoPick(16_000, 1_000, 5_000, mine: false), "của người khác, còn giữ riêng");
            Assert.IsTrue(ServerGround.MayAutoPick(16_000, 1_000, 17_000, mine: false), "hết 16 s giữ riêng: nhặt được");
            Assert.IsTrue(ServerGround.MayAutoPick(16_000, 1_000, 5_000, mine: true), "của mình: nhặt được ngay");
        }

        [Test]
        public void A_drop_is_mine_when_its_owner_is_the_character_behind_my_id()
        {
            Assert.IsTrue(ServerGround.DroppedBy(5131, 100_005_131), "ID = 100000000 + mã nhân vật");
            Assert.IsFalse(ServerGround.DroppedBy(5132, 100_005_131), "người khác");
            Assert.IsFalse(ServerGround.DroppedBy(0, 100_000_000), "món không có người làm rơi");
            Assert.IsFalse(ServerGround.DroppedBy(5131, 0), "chưa nhận SelfId");
        }
    }
}
