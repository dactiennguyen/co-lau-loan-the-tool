using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.World;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using static Games.Tests.NetPlayersTests;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    /// <summary>Bóng chat trên đầu ở chế độ Online: docs/app/map-players.md#bóng-chat-trên-bản-đồ.</summary>
    public class ChatBubbleOnlineTests
    {
        static ChatMessage Chat(int channel, ulong from, string name, string text) =>
            new ChatMessage { Channel = channel, From = from, Name = name, Text = text };

        [Test]
        public void Only_map_channel_gives_a_speaker_and_my_own_line_is_the_hero()
        {
            var others = new Dictionary<ulong, PlayerInfo> { [1001] = P(1001, 300, 600) };
            Assert.AreEqual(1001, MapView.ChatSpeaker(Chat(ChatMessage.Map, 1001, "Người 1001", "chào"), others, "Tôi"));
            Assert.AreEqual(MapView.HeroSpeaker, MapView.ChatSpeaker(Chat(ChatMessage.Map, 7, "Tôi", "chào"), others, "Tôi"),
                "mã không có trong người khác, tên trùng tên mình: sqir.a(int,String) 0xf9d0c0 id == sqin.f.e → nhân vật mình");
            Assert.AreEqual(1001, MapView.ChatSpeaker(Chat(ChatMessage.Map, 1001, "Tôi", "chào"), others, "Tôi"), "mã của người khác đi trước tên");
            Assert.AreEqual(8, MapView.ChatSpeaker(Chat(ChatMessage.Map, 8, "Người 8", "chào"), others, "Tôi"), "người chưa hiện: MapView.Say tự bỏ");
            Assert.IsNull(MapView.ChatSpeaker(Chat(ChatMessage.World, 1001, "Người 1001", "chào"), others, "Tôi"), "Thế giới không ra bóng");
            Assert.IsNull(MapView.ChatSpeaker(Chat(ChatMessage.World, 7, "Tôi", "chào"), others, "Tôi"));
            Assert.IsNull(MapView.ChatSpeaker(Chat(ChatMessage.Server, 0, "", "Bảo trì"), others, "Tôi"), "tin hệ thống không ra bóng");
            Assert.IsNull(MapView.ChatSpeaker(Chat(ChatMessage.Map, 0, "", "x"), others, "Tôi"));
        }

        [Test]
        public void Online_sending_does_not_pop_my_bubble_offline_near_does_once()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var world = new WorldScreen();
                world.Create(null, host.transform);
                WorldHud hud = world.Hud;
                int fired = 0;
                hud.ChatSent += _ => fired++;

                hud.ChatHandler = (channel, text) => "";
                Assert.AreEqual("", hud.Say(HudState.ChatNear, "chào"));
                Assert.AreEqual("", hud.Say(HudState.ChatWorld, "chào"));
                Assert.AreEqual(0, fired, "Online: bóng đi theo tin server gửi lại, không bật lúc bấm gửi");

                hud.ChatHandler = null;
                hud.Say(HudState.ChatNear, "chào");
                Assert.AreEqual(1, fired, "Offline Lân cận: bóng của mình");
                hud.Say(HudState.ChatWorld, "chào");
                Assert.AreEqual(1, fired, "Offline Thế giới: không bóng");
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void Server_map_chat_puts_the_bubble_over_the_speaker_world_chat_does_not()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            (RemotePlayers players, PacketRouter router, _) = Make();
            router.Dispatch(new Frame(Opcodes.S2C.Map, new byte[] { 1 }));
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(map.id, 0, 10)));
            IWorldDataSource before = WorldData.Source;
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                WorldData.Source = new RemoteWorldSource(new RemoteCharacter(router, (op, p) => true), null, players);
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                var view = new MapView(rt, map, null, null);
                router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { P(1001, map.x, map.y) })));
                view.Players.Update(100);
                Assume.That(view.Players.Players.ContainsKey(1001), "người 1001 lên bản đồ");

                Assert.IsFalse(MapView.SayFromServer(view, players, "Tôi", Chat(ChatMessage.World, 1001, "Người 1001", "thế giới")));
                Assert.IsNull(view.PlayerBubble(1001), "Thế giới không ra bóng");

                Assert.IsTrue(MapView.SayFromServer(view, players, "Tôi", Chat(ChatMessage.Map, 1001, "Người 1001", "chào bạn")));
                ChatBubbleView other = view.PlayerBubble(1001);
                Assert.IsNotNull(other);
                other.Bubble.Tick();
                Assert.AreEqual("chào bạn", other.Bubble.Text);
                Assert.IsNull(view.HeroBubble, "tin người khác không chạm bóng của mình");

                Assert.IsTrue(MapView.SayFromServer(view, players, "Tôi", Chat(ChatMessage.Map, 77, "Tôi", "tôi đây")));
                Assert.IsNotNull(view.HeroBubble);
                Assert.AreEqual(1, view.HeroBubble.Bubble.Queued, "tin của mình: đúng một lần (lúc server gửi lại)");
                Assert.AreEqual(0, other.Bubble.Queued);

                Assert.IsFalse(MapView.SayFromServer(view, players, "Tôi", Chat(ChatMessage.Server, 0, "", "Bảo trì")));
                Assert.IsFalse(MapView.SayFromServer(null, players, "Tôi", Chat(ChatMessage.Map, 1001, "Người 1001", "x")), "chưa có bản đồ");
                Assert.AreEqual(new[] { 1001 }, view.Players.Players.Keys.ToArray());
            }
            finally
            {
                WorldData.Source = before;
                Object.DestroyImmediate(go);
            }
        }
    }
}
