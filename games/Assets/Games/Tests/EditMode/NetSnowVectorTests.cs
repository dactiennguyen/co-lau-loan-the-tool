using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.Snow;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Sự kiện Noel (opcode 290; game-server/docs/rules/snow.md#gói) và <see cref="RemoteSnow"/>.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] SnowCovered =
        {
            "c2s Snow(info)", "c2s Snow(craft)", "c2s Snow(free)", "c2s Snow(buy)", "c2s Snow(build)", "c2s Snow(claim)", "s2c SnowInfo", "s2c SnowInfo(cleanup)",
            "s2c SnowInfo(off)", "c2s Snow(ranking)", "s2c SnowRanking", "s2c SnowRanking(unranked)",
            "s2c SnowLimits", "s2c SnowLimits(none)",
        };

        static SnowInfo SnowVector(string name) => SnowMessages.Info(V(name, Opcodes.S2C.SnowInfo).Bytes);

        [Test]
        public void Snow_packets()
        {
            CollectionAssert.AreEqual(V("c2s Snow(info)", Opcodes.C2S.Snow).Bytes, SnowMessages.Ask());
            CollectionAssert.AreEqual(V("c2s Snow(craft)", Opcodes.C2S.Snow).Bytes, SnowMessages.Craft(823, 12));
            CollectionAssert.AreEqual(V("c2s Snow(free)", Opcodes.C2S.Snow).Bytes, SnowMessages.Free());
            CollectionAssert.AreEqual(V("c2s Snow(buy)", Opcodes.C2S.Snow).Bytes, SnowMessages.Buy(4));
            CollectionAssert.AreEqual(V("c2s Snow(build)", Opcodes.C2S.Snow).Bytes, SnowMessages.Build(9));
            CollectionAssert.AreEqual(V("c2s Snow(claim)", Opcodes.C2S.Snow).Bytes, SnowMessages.Claim(SnowTrack.Build, 2));

            SnowInfo i = SnowVector("s2c SnowInfo");
            Assert.AreEqual((SnowState.Running, SnowTab.Boxes, "Sự kiện Noel"), (i.State, i.Tab, i.Name));
            Assert.AreEqual((1797872400000 + 14 * 86400000L, 1797872400000 + 17 * 86400000L), ((long)i.EndMs, (long)i.CloseMs));
            Assert.AreEqual((900u, "Cây Thông Noel", 1), (i.Npc.Id, i.Npc.Name, i.Npc.Map));
            Assert.AreEqual((1056, 704), (i.Npc.X, i.Npc.Y), "chỗ chân như gói Map");
            Assert.AreEqual(3, i.Npc.MobGap);
            Assert.AreEqual((821u, 5u, true, 1ul, 2, 8u), (i.Token.ItemId, i.Token.Free, i.Token.FreeTaken, i.Token.Price, i.Token.Currency, i.Token.BuyLeft));
            Assert.AreEqual("Hoa Tuyết", i.Token.Name);
            CollectionAssert.AreEqual(new[] { (823u, 10000ul, 0, 3), (824u, 0ul, 0, 2) }, i.Recipes.Select(r => (r.ItemId, r.Fee, r.Currency, r.Materials.Count)), "phí hộp trả Xu (0)");
            CollectionAssert.AreEqual(new[] { (820u, 2u), (821u, 1u) }, i.Recipes[1].Materials.Select(m => (m.ItemId, m.Quantity)));
            Assert.AreEqual((822u, "Khối Tuyết", 7u, 15u, 120u), (i.SnowItem, i.SnowName, i.Built, i.BuildTop, i.Boxes));
            CollectionAssert.AreEqual(new[] { (823u, 100u, 2), (824u, 20u, 1) }, i.BoxTables.Select(t => (t.ItemId, t.Opened, t.Rows.Count)));
            CollectionAssert.AreEqual(new[] { (1u, 50u, 2), (2u, 100u, 1) }, i.BoxTables[0].Rows.Select(m => (m.Id, m.Need, m.Status)));
            CollectionAssert.AreEqual(new[] { (3u, 50u, 0) }, i.BoxTables[1].Rows.Select(m => (m.Id, m.Need, m.Status)));
            CollectionAssert.AreEqual(new[] { (1u, 5u, 1), (2u, 15u, 0) }, i.BuildRows.Select(m => (m.Id, m.Need, m.Status)));
            CollectionAssert.AreEqual(new[] { (744u, 1u, true), (39u, 5u, true) }, i.BoxTables[0].Rows[1].Items.Select(c => (c.ItemId, c.Quantity, c.Locked)));

            CollectionAssert.AreEqual(V("c2s Snow(ranking)", Opcodes.C2S.Snow).Bytes, SnowMessages.AskRanking());
            SnowRanking board = SnowMessages.Ranking(V("s2c SnowRanking", Opcodes.S2C.SnowRanking).Bytes);
            CollectionAssert.AreEqual(new[] { (1u, 100000007ul, "Tuyết", 30u), (2u, 12ul, "An", 30u) }, board.Rows.Select(r => (r.Rank, r.Id, r.Name, r.Blocks)));
            Assert.AreEqual((2u, 30u), (board.MyRank, board.MyBlocks));
            SnowRanking none = SnowMessages.Ranking(V("s2c SnowRanking(unranked)", Opcodes.S2C.SnowRanking).Bytes);
            Assert.AreEqual((0, 0u), (none.Rows.Count, none.MyRank));

            IReadOnlyList<SnowLimit> limits = SnowMessages.Limits(V("s2c SnowLimits", Opcodes.S2C.SnowLimits).Bytes);
            CollectionAssert.AreEqual(new[] { (823u, 99u, 1000u, 901u), (824u, 0u, 500u, 500u) }, limits.Select(l => (l.ItemId, l.Crafted, l.Max, l.Left)));
            CollectionAssert.IsEmpty(SnowMessages.Limits(V("s2c SnowLimits(none)", Opcodes.S2C.SnowLimits).Bytes));

            SnowInfo end = SnowVector("s2c SnowInfo(cleanup)");
            Assert.AreEqual((SnowState.Cleanup, SnowTab.None, false), (end.State, end.Tab, end.Running));
            Assert.AreSame(SnowInfo.Off, SnowVector("s2c SnowInfo(off)"));
        }

        [Test]
        public void Snow_commands_need_a_running_event_and_wait_for_the_reply()
        {
            var sent = new List<byte[]>();
            var router = new PacketRouter();
            var snow = new RemoteSnow(router, (op, payload) => { sent.Add(payload); return op == Opcodes.C2S.Snow; });
            var opened = new List<SnowTab>();
            snow.Opened += opened.Add;
            void Arrive(string name) => router.Dispatch(new Frame(Opcodes.S2C.SnowInfo, V(name, Opcodes.S2C.SnowInfo).Bytes));

            Assert.IsFalse(snow.Craft(823, 1), "chưa có SnowInfo: server cũ ngắt kết nối khi gặp gói lạ");
            Arrive("s2c SnowInfo");
            CollectionAssert.AreEqual(new[] { SnowTab.Boxes }, opened);
            Assert.IsTrue(snow.Craft(823, 12));
            Assert.IsTrue(snow.Waiting);
            Arrive("s2c SnowInfo(cleanup)");
            Assert.IsFalse(snow.Waiting);
            Assert.AreEqual(1, opened.Count, "gói chỉ cập nhật thì không mở cửa sổ");
            CollectionAssert.AreEqual(SnowMessages.Craft(823, 12), sent.Single());

            int changed = 0;
            snow.Changed += () => changed++;
            Assert.IsTrue(snow.AskRanking());
            Assert.IsFalse(snow.Waiting, "hỏi bảng không giữ hộp chờ");
            router.Dispatch(new Frame(Opcodes.S2C.SnowRanking, V("s2c SnowRanking", Opcodes.S2C.SnowRanking).Bytes));
            Assert.AreEqual((1, 2), (changed, snow.Ranking.Rows.Count));

            router.Dispatch(new Frame(Opcodes.S2C.SnowLimits, V("s2c SnowLimits", Opcodes.S2C.SnowLimits).Bytes));
            Assert.AreEqual((2, 2), (changed, snow.Limits.Count));

            Arrive("s2c SnowInfo(off)");
            Assert.IsFalse(snow.Build(1), "sự kiện đã đóng");
            Assert.IsFalse(snow.AskRanking());
            Arrive("s2c SnowInfo");
            snow.Free();
            snow.Reset();
            Assert.AreEqual((SnowState.Off, false), (snow.Info.State, snow.Waiting), "mất kết nối: quên sự kiện, tắt hộp chờ");
            Assert.IsNull(snow.Ranking, "và bảng xếp hạng");
            CollectionAssert.IsEmpty(snow.Limits, "và giới hạn chế");
        }
    }
}
