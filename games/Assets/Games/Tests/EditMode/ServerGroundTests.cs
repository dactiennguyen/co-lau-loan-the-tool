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
            Assert.IsTrue(ServerGround.MayAutoPick(0, 0, 0, true), "không giữ riêng: ai cũng nhặt");
            Assert.IsTrue(ServerGround.MayAutoPick(16_000, 1_000, 5_000, false), "mới rơi sau lúc mình vào trận: đồ trận mình");
            Assert.IsFalse(ServerGround.MayAutoPick(16_000, 1_000, 5_000, true), "có từ trước trận, còn giữ riêng: của người khác");
            Assert.IsTrue(ServerGround.MayAutoPick(16_000, 1_000, 17_000, true), "hết 16 s giữ riêng: nhặt được");
            Assert.IsTrue(ServerGround.MayAutoPick(16_000, 1_000, 5_000, true, mine: true), "rương mình còn sót từ trận trước: nhặt được");
        }

        [Test]
        public void A_drop_at_the_fight_spot_is_from_my_fight_wherever_i_stand_now()
        {
            // Server: món thứ i ở (x + 32·i, y) của chỗ đứng lúc thách đấu (game-server ground::place).
            for (int i = 0; i < 20; i++)
                Assert.IsTrue(ServerGround.AtFightSpot(new GroundItemInfo { X = 400 + 32 * i, Y = 300 }, 400, 300), $"món thứ {i + 1}, cả món ngoài ±200 client");
            Assert.IsTrue(ServerGround.AtFightSpot(new GroundItemInfo { X = 399, Y = 301 }, 400, 300), "lệch làm tròn");
            Assert.IsFalse(ServerGround.AtFightSpot(new GroundItemInfo { X = 400, Y = 360 }, 400, 300), "khác bục: không phải chỗ thả");
            Assert.IsFalse(ServerGround.AtFightSpot(new GroundItemInfo { X = 300, Y = 300 }, 400, 300), "server chỉ xếp sang phải");
            Assert.IsFalse(ServerGround.AtFightSpot(new GroundItemInfo { X = 400 + ServerGround.FightDropSpan + 1, Y = 300 }, 400, 300), "quá xa");
        }

        [Test]
        public void The_own_owner_id_is_learned_only_from_one_dropper()
        {
            Assert.AreEqual(77UL, ServerGround.SoleOwner(new ulong[] { 77, 77, 0 }), "các rương mới rơi của trận mình: một người làm rơi");
            Assert.AreEqual(0UL, ServerGround.SoleOwner(new ulong[] { 77, 88 }), "hai người làm rơi: không đoán");
            Assert.AreEqual(0UL, ServerGround.SoleOwner(new ulong[0]), "không có rương: chưa biết");
        }
    }
}
