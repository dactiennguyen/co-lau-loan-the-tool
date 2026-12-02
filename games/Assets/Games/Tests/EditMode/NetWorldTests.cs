using System;
using System.Collections.Generic;
using System.Threading;
using Games.Core.Auth;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// <see cref="RemoteWorld"/> (bước 2): nhịp gửi Move không cần server; các ca còn lại trên game server thật khi có
    /// <c>GAME_SERVER_URI</c>: vào game nhận Map, Mobs, Quests; Move hợp lệ không bị sửa, nhảy xa bị Position kéo về; nói
    /// chuyện NPC; qua cổng.
    /// </summary>
    public class NetWorldTests
    {
        [Test]
        public void Moves_are_sent_only_on_change_and_at_most_every_100_ms()
        {
            var sent = new List<byte[]>();
            var router = new PacketRouter();
            var world = new RemoteWorld(router, (op, payload) =>
            {
                Assert.AreEqual(Opcodes.C2S.Move, op);
                sent.Add(payload);
                return true;
            });
            Assert.IsTrue(world.ReportMove(150, 300, 0, true, 0), "lần đầu luôn gửi");
            Assert.IsFalse(world.ReportMove(150, 300, 0, true, 40), "không đổi thì không gửi");
            Assert.IsFalse(world.ReportMove(165, 300, 1, true, 80), "đổi nhưng chưa đủ 100 ms");
            Assert.IsTrue(world.ReportMove(180, 300, 1, true, 120), "đủ 100 ms thì gửi vị trí mới nhất");
            Assert.IsTrue(world.ReportMove(180, 300, 4, false, 400), "đánh (4) gửi là đứng, đổi hướng");
            CollectionAssert.AreEqual(WorldMessages.Move(100, 200, 0, true), sent[0]);
            CollectionAssert.AreEqual(WorldMessages.Move(120, 200, 1, true), sent[1]);
            CollectionAssert.AreEqual(WorldMessages.Move(120, 200, 0, false), sent[2]);

            // Server kéo về: nhận làm vị trí đã gửi, chân ở đúng chỗ đó thì không gửi lại.
            router.Dispatch(new Frame(Opcodes.S2C.Position, WorldMessages.Position(50, 60)));
            Assert.IsFalse(world.ReportMove(75, 90, 0, false, 900));
            // Vào bản đồ mới: gửi lại ngay.
            router.Dispatch(new Frame(Opcodes.S2C.Map, new byte[] { 1 }));
            Assert.IsTrue(world.ReportMove(75, 90, 0, false, 910));
            Assert.AreEqual(2, RemoteWorld.ToServer(2.25f), "làm tròn nửa lên");
        }

        [Test]
        public void Npc_close_is_heard()
        {
            var router = new PacketRouter();
            var world = new RemoteWorld(router, (op, payload) => true);
            int closed = 0;
            world.NpcClosed += () => closed++;
            router.Dispatch(new Frame(Opcodes.S2C.NpcClose, new byte[0]));
            Assert.AreEqual(1, closed);
        }

        [Test]
        public void Notices_wait_until_someone_listens_and_a_clock_step_back_does_not_stop_moves()
        {
            var router = new PacketRouter();
            int sent = 0;
            var world = new RemoteWorld(router, (op, payload) => ++sent > 0);
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Túi đầy").ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.QuestDone, WorldMessages.QuestDone(7, "Ngày Đầu", new[] { "500 Xu" })));
            CollectionAssert.AreEqual(new[] { "Túi đầy", "Hoàn thành Ngày Đầu: 500 Xu" }, world.TakeBacklog());
            Assert.IsEmpty(world.TakeBacklog());
            var heard = new List<string>();
            world.Announced += heard.Add;
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Lên cấp 2").ToArray()));
            CollectionAssert.AreEqual(new[] { "Lên cấp 2" }, heard);
            Assert.IsEmpty(world.TakeBacklog(), "có người nghe thì không giữ lại");

            Assert.IsTrue(world.ReportMove(150, 300, 0, true, 10_000));
            Assert.IsTrue(world.ReportMove(180, 300, 1, true, 5_000), "đồng hồ lùi: vẫn gửi");
            Assert.AreEqual(2, sent);
        }

        [Test]
        public void Enter_the_map_move_talk_and_use_a_portal()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var net = new NetClient(uri))
            {
                var world = new RemoteWorld(net);
                var auth = new RemoteAuthService(net, "s1");
                var corrected = new List<(int x, int y)>();
                var notices = new List<string>();
                var says = new List<uint>();
                int maps = 0;
                world.PositionCorrected += (x, y) => corrected.Add((x, y));
                world.Noticed += n => notices.Add(n);
                world.NpcSaid += (id, name, text, rows) => says.Add(id);
                world.MapEntered += _ => maps++;

                NetKit.NewCharacterInGame(net, auth);
                NetKit.Until(net, () => world.MapPayload != null && world.Quests.Count > 0, "Map và Quests sau EnterGame");
                MapData map = MapPacket.Read(world.MapPayload);
                Assert.Greater(map.id, 0);
                Assert.AreEqual(1, maps);
                Assert.IsNotEmpty(world.Quests, "nhân vật mới có nhiệm vụ đầu");
                TestContext.Out.WriteLine($"Bản đồ {map.id} {map.name} ({map.x}, {map.y}), {world.Mobs.Count} quái, {world.Quests.Count} nhiệm vụ");

                // Đứng yên tại chỗ server đặt: hợp lệ.
                float fx = map.x * MapSpec.ClientPerServer, fy = map.y * MapSpec.ClientPerServer;
                Assert.IsTrue(world.ReportMove(fx, fy, 0, true, 0));
                Assert.IsFalse(world.ReportMove(fx, fy, 0, true, 50), "không đổi thì không gửi");
                Thread.Sleep(300);
                net.Pump();
                Assert.IsEmpty(corrected, "đứng tại chỗ không bị kéo về");

                // Nhảy xa 1.500 đơn vị trong 0,1 s: quá tốc độ, server gửi Position về chỗ cũ.
                Assert.IsTrue(world.ReportMove(fx + 1500 * MapSpec.ClientPerServer, fy, 1, true, 200));
                NetKit.Until(net, () => corrected.Count > 0, "Position");
                Assert.AreEqual((map.x, map.y), corrected[0]);

                // Nói chuyện với NPC gần nhất: gần thì NPC trả lời, xa thì server báo (Notice).
                MapPlace npc = Nearest(map, MapPlace.Npc);
                Assert.IsNotNull(npc, "bản đồ đầu có NPC");
                int noticesBefore = notices.Count;
                Assert.IsTrue(world.TalkNpc(npc.id));
                NetKit.Until(net, () => says.Count > 0 || notices.Count > noticesBefore, "NpcSay hay Notice");
                TestContext.Out.WriteLine(says.Count > 0 ? $"NPC {npc.name} trả lời" : $"Notice: {notices[notices.Count - 1]}");

                // Qua cổng gần nhất: đủ gần và đủ cấp thì có Map mới, không thì Notice.
                MapPlace portal = Nearest(map, MapPlace.Portal);
                if (portal != null)
                {
                    noticesBefore = notices.Count;
                    Assert.IsTrue(world.UsePortal(portal.id));
                    NetKit.Until(net, () => maps > 1 || notices.Count > noticesBefore, "Map hay Notice sau UsePortal");
                    TestContext.Out.WriteLine(maps > 1 ? $"Qua cổng {portal.name}: bản đồ {MapPacket.Read(world.MapPayload).id}" : $"Notice: {notices[notices.Count - 1]}");
                }
                Assert.IsTrue(net.Connected, "các gói trên không làm server đóng kết nối");
            }
        }

        static MapPlace Nearest(MapData map, int type)
        {
            MapPlace best = null;
            long bestD = long.MaxValue;
            foreach (MapPlace p in map.places)
            {
                if (p.type != type) continue;
                long dx = p.x - map.x, dy = p.y - map.y, d = dx * dx + dy * dy;
                if (d < bestD) (best, bestD) = (p, d);
            }
            return best;
        }
    }
}
