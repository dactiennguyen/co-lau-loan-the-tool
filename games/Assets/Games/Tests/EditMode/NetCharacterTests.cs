using System.Collections.Generic;
using System.Linq;
using Games.Core.Character;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Quest;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// <see cref="RemoteCharacter"/> (bước 3): túi đồ ghép từ Bag rồi các BagSlots; các lệnh gửi đúng gói. Ca nối server thật
    /// (khi có <c>GAME_SERVER_URI</c>): nhân vật mới vào tay trắng; mặc từ ô trống, xếp túi, cộng điểm khi hết điểm đều có trả lời.
    /// </summary>
    public class NetCharacterTests
    {
        static ItemRow Row(int slot, uint id, int qty) => new ItemRow { Slot = slot, ItemId = id, Name = "Món " + id, Quantity = qty };

        [Test]
        public void Bag_then_slot_updates_and_commands()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] payload)>();
            var ch = new RemoteCharacter(router, (op, p) =>
            {
                sent.Add((op, p));
                return true;
            });
            int changes = 0;
            ch.Changed += () => changes++;
            router.Dispatch(new Frame(Opcodes.S2C.Bag, CharacterMessages.Bag(42, new[] { Row(0, 7, 3), Row(5, 9, 1) })));
            Assert.AreEqual(42, ch.Capacity);
            CollectionAssert.AreEqual(new[] { 0, 5 }, ch.Bag.Select(b => b.Slot));
            router.Dispatch(new Frame(Opcodes.S2C.BagSlots, CharacterMessages.BagSlots(new List<(int, ItemRow)> { (0, null), (2, Row(2, 11, 4)) })));
            CollectionAssert.AreEqual(new[] { 2, 5 }, ch.Bag.Select(b => b.Slot), "ô 0 trống, ô 2 có đồ mới");
            Assert.AreEqual(11u, ch.BagAt(2).ItemId);
            router.Dispatch(new Frame(Opcodes.S2C.Durability, CharacterMessages.Durability(new[] { new DurabilityRow(DurabilityRow.Bag, 5, 7, 60) })));
            Assert.AreEqual(7u, ch.DurabilityOf(DurabilityRow.Bag, 5)?.Current);
            Assert.IsNull(ch.DurabilityOf(DurabilityRow.Worn, 5));
            Assert.AreEqual(3, changes);

            ch.Equip(5);
            ch.Unequip(1);
            ch.AddPoints(2, 3);
            ch.Repair(DurabilityRow.Worn, 0);
            ch.Sort();
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Equip, Opcodes.C2S.Unequip, Opcodes.C2S.AddPoints, Opcodes.C2S.Repair, Opcodes.C2S.SortBag },
                sent.Select(s => s.op));
            CollectionAssert.AreEqual(new byte[] { 2, 0, 3 }, sent[2].payload);

            router.Dispatch(new Frame(Opcodes.S2C.Skills, CharacterMessages.Skills(new[] { new SkillRow { Id = 1000, Name = "Hỏa Cầu Thuật", Level = 3, MaxLevel = 20 } })));
            Assert.AreEqual((1000u, 3), (ch.Skills[0].Id, ch.Skills[0].Level));
            Assert.IsTrue(ch.LearnSkill(1001));
            Assert.AreEqual(Opcodes.C2S.LearnSkill, sent[sent.Count - 1].op);
            CollectionAssert.AreEqual(new byte[] { 0, 0, 3, 0xE9 }, sent[sent.Count - 1].payload);
            Assert.IsTrue(ch.OpenPanel(Panels.Skills));
            Assert.AreEqual(Opcodes.C2S.OpenPanel, sent[sent.Count - 1].op);
            CollectionAssert.AreEqual(new byte[] { 3 }, sent[sent.Count - 1].payload);

            ch.Reset();
            Assert.IsNull(ch.Skills);
            Assert.IsNull(ch.Info);
            Assert.AreEqual(0, ch.Capacity);
            Assert.IsEmpty(ch.Bag);
        }

        [Test]
        public void A_new_character_starts_empty_handed_and_the_server_answers()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var net = new NetClient(uri))
            {
                var world = new RemoteWorld(net);
                var ch = new RemoteCharacter(net);
                var auth = new Games.Core.Auth.RemoteAuthService(net, "s1");
                var notices = new List<string>();
                world.Noticed += notices.Add;

                NetKit.NewCharacterInGame(net, auth);
                NetKit.Until(net, () => ch.Info != null && ch.Capacity > 0, "CharacterInfo và Bag sau EnterGame");
                Assert.AreEqual(1, ch.Info.Character.Level);
                Assert.Greater(ch.Info.MaxHp, 0u);
                Assert.AreEqual(42, ch.Capacity);
                TestContext.Out.WriteLine($"HP {ch.Info.Hp}/{ch.Info.MaxHp}, Xu {ch.Info.Xu}, túi {ch.Bag.Count()} món");
                Assert.IsEmpty(ch.Bag, "nhân vật mới vào tay trắng (start_items rỗng), đánh quái và boss cấp thấp để ra đồ");
                Assert.IsEmpty(ch.Equipment);

                // Mặc từ ô trống: server báo bằng Notice, nối vẫn giữ.
                int before = notices.Count;
                Assert.IsTrue(ch.Equip(0));
                NetKit.Until(net, () => notices.Count > before, "Notice khi mặc từ ô trống");
                TestContext.Out.WriteLine("Notice: " + notices[notices.Count - 1]);

                // Xếp túi: server gửi lại túi.
                int changes = 0;
                ch.Changed += () => changes++;
                Assert.IsTrue(ch.Sort());
                NetKit.Until(net, () => changes > 0, "túi gửi lại sau SortBag");
                Assert.IsEmpty(ch.Bag);

                // Cộng điểm khi chưa có điểm: server báo, không đổi chỉ số.
                if (ch.Info.Potential == 0)
                {
                    before = notices.Count;
                    Assert.IsTrue(ch.AddPoints(0, 1));
                    NetKit.Until(net, () => notices.Count > before, "Notice khi không có điểm tiềm năng");
                    TestContext.Out.WriteLine("Notice: " + notices[notices.Count - 1]);
                }
                Assert.IsTrue(net.Connected);
            }
        }
    }
}
