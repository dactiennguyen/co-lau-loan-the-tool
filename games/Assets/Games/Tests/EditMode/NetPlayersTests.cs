using System.Collections.Generic;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Players;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// <see cref="RemotePlayers"/> (bước 5) với gói như server gửi; ca cuối trên game server thật khi có
    /// <c>GAME_SERVER_URI</c>: hai nhân vật cùng khu thấy nhau, chat, đổi khu. Phần lên bản đồ: PlayerFeedTests.
    /// </summary>
    public class NetPlayersTests
    {
        static readonly byte[] Look = { 1, 4, 2, 3, 14, 2 };

        internal static PlayerInfo P(ulong id, int x, int y, bool battle = false) =>
            new PlayerInfo { Id = id, Name = "Người " + id, Level = 10, Element = 2, Appearance = Look, X = x, Y = y, Battle = battle, FacingRight = true };

        internal static (RemotePlayers players, PacketRouter router, List<(int op, byte[] payload)> sent) Make()
        {
            var router = new PacketRouter();
            var sent = new List<(int, byte[])>();
            var players = new RemotePlayers(router, (op, payload) =>
            {
                sent.Add((op, payload));
                return true;
            });
            return (players, router, sent);
        }

        [Test]
        public void Server_notices_go_to_the_ticker_unless_marked_chat_only()
        {
            (RemotePlayers players, PacketRouter router, _) = Make();
            var ticker = new List<string>();
            var chat = new List<string>();
            players.ServerNotice += m => ticker.Add(m.Text);
            players.ChatReceived += m => chat.Add(m.Text);
            router.Dispatch(new Frame(Opcodes.S2C.Chat, PlayerMessages.Chat(new ChatMessage { Channel = ChatMessage.Server, Text = "Bạch Hổ đã xuất hiện" })));
            router.Dispatch(new Frame(Opcodes.S2C.Chat, PlayerMessages.Chat(new ChatMessage { Channel = ChatMessage.Server, Name = ChatMessage.ChatOnly, Text = "BOSS Hổ Tinh đang ở Bạch Nham: khu 0" })));
            CollectionAssert.AreEqual(new[] { "Bạch Hổ đã xuất hiện" }, ticker);
            CollectionAssert.AreEqual(new[] { "Bạch Hổ đã xuất hiện", "BOSS Hổ Tinh đang ở Bạch Nham: khu 0" }, chat, "dòng Hệ thống vẫn có");
        }

        [Test]
        public void Chat_zones_and_ground_are_kept_and_sent()
        {
            (RemotePlayers players, PacketRouter router, List<(int op, byte[] payload)> sent) = Make();
            router.Dispatch(new Frame(Opcodes.S2C.Chat, PlayerMessages.Chat(new ChatMessage { Channel = ChatMessage.Map, From = 7, Name = "A", Text = "chào" })));
            List<ChatMessage> backlog = players.TakeBacklog();
            Assert.AreEqual(("A", "chào"), (backlog[0].Name, backlog[0].Text), "chưa ai nghe thì giữ lại");
            var heard = new List<ChatMessage>();
            players.ChatReceived += heard.Add;
            router.Dispatch(new Frame(Opcodes.S2C.Chat, PlayerMessages.Chat(new ChatMessage { Channel = ChatMessage.Server, Text = "Bảo trì" })));
            Assert.AreEqual(1, heard.Count);
            Assert.IsEmpty(players.TakeBacklog());

            Assert.IsTrue(players.SendChat(ChatMessage.World, "xin chào"));
            Assert.IsTrue(players.RequestZones());
            Assert.IsTrue(players.SwitchZone(4));
            Assert.IsTrue(players.PickUp(77));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Chat, Opcodes.C2S.ZoneList, Opcodes.C2S.ZoneSwitch, Opcodes.C2S.PickUp }, sent.Select(s => s.op));
            CollectionAssert.AreEqual(PlayerMessages.SendChat(1, "xin chào"), sent[0].payload);

            int zoneEvents = 0;
            players.ZoneChanged += z => zoneEvents++;
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(2, 4, 100)));
            Assert.AreEqual((2, 4, 100, 1), (players.Map, players.Zone, players.ZoneCount, zoneEvents));
            router.Dispatch(new Frame(Opcodes.S2C.Zones, ZoneMessages.Zones(new[] { new ZoneRow(0, 1, 9, 20) })));
            Assert.AreEqual(9, players.Zones[0].Count);

            var item = new GroundItemInfo { Id = 77, ItemId = 41, Name = "Xu khóa", Quantity = 5, X = 10, Y = 20 };
            router.Dispatch(new Frame(Opcodes.S2C.GroundList, GroundMessages.Items(2, new[] { item })));
            router.Dispatch(new Frame(Opcodes.S2C.GroundAdd, GroundMessages.Items(2, new[] { new GroundItemInfo { Id = 78, ItemId = 3, Name = "Kiếm" } })));
            Assert.AreEqual(2, players.Ground.Count);
            router.Dispatch(new Frame(Opcodes.S2C.GroundRemove, GroundMessages.Remove(2, 77, GroundMessages.Picked)));
            CollectionAssert.AreEqual(new[] { 78ul }, players.Ground.Keys);
            // Đổi sang khu không có đồ: server không gửi GroundList, gói Zone phải bỏ hòm khu cũ.
            int groundEvents = 0;
            players.GroundChanged += () => groundEvents++;
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(2, 5, 100)));
            Assert.AreEqual((0, 1), (players.Ground.Count, groundEvents));

            players.Reset();
            Assert.AreEqual((-1, 0, 0), (players.Map, players.Ground.Count, players.Zones.Count));
        }

        /// <summary>Hai nhân vật mới cùng vào bản đồ đầu (khu đầu còn chỗ): thấy nhau, chat bản đồ tới cả hai (người gửi nhận
        /// lại), đổi khu thì người kia thấy rời đi.</summary>
        [Test]
        public void Two_players_see_each_other_chat_and_switch_zone()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var netA = new NetClient(uri))
            using (var netB = new NetClient(uri))
            {
                var playersA = new RemotePlayers(netA);
                var playersB = new RemotePlayers(netB);
                CharacterRecord a = NetKit.NewCharacterInGame(netA, new RemoteAuthService(netA, "s1"));
                NetKit.Until(netA, () => playersA.ZoneCount > 0, "Zone của A sau Map");
                CharacterRecord b = NetKit.NewCharacterInGame(netB, new RemoteAuthService(netB, "s1"));
                NetKit.Until(netB, () => playersB.ZoneCount > 0, "Zone của B sau Map");
                TestContext.Out.WriteLine($"A ở bản đồ {playersA.Map} khu {playersA.Zone}, B ở bản đồ {playersB.Map} khu {playersB.Zone}");
                if (playersA.Map != playersB.Map || playersA.Zone != playersB.Zone)
                    Assert.Inconclusive("Hai nhân vật mới không cùng khu (khu đầu đã đầy?)");

                bool BSeesA() => playersB.Players.Values.Any(p => p.Name == a.name);
                bool ASeesB() { netB.Pump(); return playersA.Players.Values.Any(p => p.Name == b.name); }
                NetKit.Until(netB, BSeesA, "B thấy A trong Players");
                NetKit.Until(netA, ASeesB, "A thấy B qua PlayerEnter");
                Assert.AreEqual(1, playersA.Players.Values.First(p => p.Name == b.name).Level);
                Assert.IsFalse(playersA.Players.Values.Any(p => p.Name == a.name), "server không gửi chính mình");

                // Chat bản đồ: cả hai nhận, người gửi nhận lại chữ đã làm sạch.
                var heardA = new List<ChatMessage>();
                var heardB = new List<ChatMessage>();
                playersA.ChatReceived += heardA.Add;
                playersB.ChatReceived += heardB.Add;
                Assert.IsTrue(playersA.SendChat(ChatMessage.Map, "  chào   bạn  "));
                NetKit.Until(netA, () => { netB.Pump(); return heardA.Count > 0 && heardB.Count > 0; }, "chat tới cả hai");
                Assert.AreEqual((ChatMessage.Map, a.name, "chào bạn"), (heardB[0].Channel, heardB[0].Name, heardB[0].Text));
                Assert.AreEqual("chào bạn", heardA[0].Text);
                // Bóng chat (docs/app/map-players.md#bóng-chat-trên-bản-đồ): B thấy bóng trên đầu A, A thấy bóng của chính mình.
                ulong idA = playersB.Players.Values.First(p => p.Name == a.name).Id;
                Assert.AreEqual(idA, heardB[0].From);
                Assert.AreEqual((int)idA, ChatMessage.Speaker(heardB[0], playersB.Players, b.name));
                Assert.AreEqual(ChatMessage.HeroSpeaker, ChatMessage.Speaker(heardA[0], playersA.Players, a.name));
                Assert.AreEqual(1, heardA.Count(m => m.Channel == ChatMessage.Map), "người gửi nhận lại đúng một lần");

                // Danh sách khu rồi đổi khu: B thấy A rời đi.
                IReadOnlyList<ZoneRow> zones = null;
                playersA.ZonesReceived += z => zones = z;
                Assert.IsTrue(playersA.RequestZones());
                NetKit.Until(netA, () => zones != null, "Zones");
                ZoneRow here = zones.First(z => z.Zone == playersA.Zone);
                Assert.GreaterOrEqual(here.Count, 2);
                int target = zones.First(z => z.Zone != playersA.Zone && z.Count < z.Max).Zone;
                int zoneBefore = playersA.Zone;
                Assert.IsTrue(playersA.SwitchZone(target));
                NetKit.Until(netA, () => playersA.Zone == target, "Zone mới của A");
                NetKit.Until(netB, () => !BSeesA(), "B nhận PlayerLeave của A");
                Assert.AreNotEqual(zoneBefore, playersA.Zone);
                Assert.IsTrue(netA.Connected && netB.Connected);
            }
        }
    }
}
