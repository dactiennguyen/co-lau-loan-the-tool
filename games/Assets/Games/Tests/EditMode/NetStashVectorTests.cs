using System.Collections.Generic;
using System.Linq;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Stash;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Kho đồ (opcode 280; game-server/docs/rules/stash.md#gói) và <see cref="RemoteStash"/>.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] StashCovered = { "c2s Stash(deposit)", "c2s Stash(withdraw)", "c2s Stash(sort)", "s2c Stash(open)", "s2c Stash(empty)" };

        [Test]
        public void Stash_packets()
        {
            CollectionAssert.AreEqual(V("c2s Stash(deposit)", Opcodes.C2S.Stash).Bytes, StashMessages.Deposit(5, 6, 1));
            CollectionAssert.AreEqual(V("c2s Stash(withdraw)", Opcodes.C2S.Stash).Bytes, StashMessages.Withdraw(29, 0, 999));
            CollectionAssert.AreEqual(V("c2s Stash(sort)", Opcodes.C2S.Stash).Bytes, StashMessages.Sort());

            StashInfo i = StashMessages.Info(V("s2c Stash(open)", Opcodes.S2C.Stash).Bytes);
            Assert.AreEqual((true, 30, 4), (i.Open, i.Capacity, i.Rows.Count));
            CollectionAssert.AreEqual(new[] { (0, 0u, 250), (1, 6u, 1), (8, 6u, 1), (29, 6u, 1) }, i.Rows.Select(r => (r.Item.Slot, r.Item.ItemId, r.Item.Quantity)));
            StashRow sword = i.Rows[1];
            Assert.AreEqual((true, 9, 2, Quality.Epic), (sword.Item.Locked, sword.Item.Plus, sword.Item.Element, sword.Item.Quality));
            Assert.AreEqual((7u, 60u), (sword.Durability, sword.MaxDurability));
            Assert.AreEqual((0u, 0u), (i.Rows[0].Durability, i.Rows[0].MaxDurability), "bình không có độ bền");
            CollectionAssert.AreEqual(new[] { CostumeTermKind.Forever, CostumeTermKind.Forever, CostumeTermKind.Days, CostumeTermKind.Until }, i.Rows.Select(r => r.Term.Kind));
            Assert.AreEqual(7, i.Rows[2].Term.Value);

            StashInfo empty = StashMessages.Info(V("s2c Stash(empty)", Opcodes.S2C.Stash).Bytes);
            Assert.AreEqual((false, 30, 0), (empty.Open, empty.Capacity, empty.Rows.Count));
        }

        [Test]
        public void Stash_commands_wait_for_the_reply_and_need_a_stash_from_the_server_first()
        {
            var sent = new List<byte[]>();
            var router = new PacketRouter();
            var stash = new RemoteStash(router, (op, payload) => { sent.Add(payload); return op == Opcodes.C2S.Stash; });
            int changed = 0, opened = 0;
            stash.Changed += () => changed++;
            stash.Opened += () => opened++;
            Assert.IsFalse(stash.Sort(), "chưa nhận Stash: server cũ ngắt kết nối khi gặp gói lạ");
            router.Dispatch(new Frame(Opcodes.S2C.Stash, V("s2c Stash(open)", Opcodes.S2C.Stash).Bytes));
            Assert.AreEqual((1, 1, false), (changed, opened, stash.Waiting));

            Assert.IsTrue(stash.Deposit(5, 6, 1));
            Assert.IsTrue(stash.Waiting);
            router.Dispatch(new Frame(Opcodes.S2C.Stash, V("s2c Stash(empty)", Opcodes.S2C.Stash).Bytes));
            Assert.AreEqual((2, 1, false), (changed, opened, stash.Waiting), "trả lời chỉ cập nhật, không mở lại cửa sổ");
            CollectionAssert.AreEqual(StashMessages.Deposit(5, 6, 1), sent.Single());

            stash.Sort();
            stash.Reset();
            Assert.IsNull(stash.Info, "mất kết nối: quên kho");
            Assert.IsFalse(stash.Waiting, "tắt hộp chờ");
        }

        [Test]
        public void Stash_item_ids_map_back_to_the_server()
        {
            foreach (uint id in new uint[] { 0, 1, 4, 5, 301, 798, 10001, 10004 })
                Assert.AreEqual(id, ServerItemIds.ServerItemId(ServerItemIds.ClientItemId(id)));
        }
    }
}
