using System.Collections.Generic;
using System.Linq;
using Games.Core.Character;
using Games.Core.Friends;
using Games.Core.Net;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Bạn bè và chat riêng phía HUD (bước 6): Offline sửa trên máy như trước, Online đi qua <see cref="IFriendHandler"/>
    /// (<see cref="RemoteFriendHandler"/> → gói 170–173), tin riêng vào tab Riêng kèm người để trả lời.
    /// </summary>
    public class HudFriendsTests
    {
        sealed class FakeHandler : IFriendHandler
        {
            public readonly List<string> Calls = new List<string>();
            public void Opened() => Calls.Add("list");
            public string Add(long id) { Calls.Add("add " + id); return ""; }
            public string Remove(long id) { Calls.Add("remove " + id); return ""; }
            public string Whisper(long id, string text) { Calls.Add($"whisper {id} {text}"); return ""; }
        }

        static HudState.Friend F(long id, string name) => new HudState.Friend { Id = id, Name = name, Level = 10, Online = true };

        [Test]
        public void Offline_edits_the_list_on_the_device()
        {
            var s = new HudState { Friends = new List<HudState.Friend> { F(1, "A"), F(2, "B") } };
            Assert.AreEqual("", HudFriends.Remove(s, null, s.Friends[0]));
            Assert.AreEqual(new[] { "B" }, s.Friends.Select(f => f.Name).ToArray());
            Assert.AreEqual("", HudFriends.Add(s, null, 3, "C", 5, false));
            Assert.AreEqual("B đã có trong danh sách bạn bè", HudFriends.Add(s, null, 2, "B", 10, true));
            Assert.AreEqual(new[] { "B", "C" }, s.Friends.Select(f => f.Name).ToArray());
        }

        [Test]
        public void Online_goes_through_the_handler_and_keeps_the_list_until_the_server_answers()
        {
            var s = new HudState { Friends = new List<HudState.Friend> { F(1001, "A") } };
            var h = new FakeHandler();
            Assert.AreEqual("", HudFriends.Remove(s, h, s.Friends[0]));
            Assert.AreEqual("", HudFriends.Add(s, h, 1002, "B", 1, true));
            CollectionAssert.AreEqual(new[] { "remove 1001", "add 1002" }, h.Calls);
            Assert.AreEqual(1, s.Friends.Count, "danh sách đổi khi server gửi Friends, không đổi trên máy");

            List<HudState.Friend> list = HudFriends.FromServer(new[]
            {
                new FriendRow { Id = 1002, Name = "B", Level = 3, Online = true }, new FriendRow { Id = 1003, Name = "C", Level = 9 },
            });
            Assert.AreEqual((1002L, "B", 3, true), (list[0].Id, list[0].Name, list[0].Level, list[0].Online));
            Assert.AreEqual((1003L, false), (list[1].Id, list[1].Online));
        }

        [Test]
        public void Remote_handler_sends_packets_and_reports_a_lost_connection()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] payload)>();
            bool up = true;
            var h = new RemoteFriendHandler(new RemoteFriends(router, (op, p) => { sent.Add((op, p)); return up; }));
            h.Opened();
            Assert.AreEqual("", h.Add(1001));
            Assert.AreEqual("", h.Remove(1001));
            Assert.AreEqual("", h.Whisper(1001, "chào"));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.FriendList, Opcodes.C2S.FriendAdd, Opcodes.C2S.FriendRemove, Opcodes.C2S.Whisper },
                sent.Select(x => x.op).ToArray());
            Assert.AreEqual((1001UL, "chào"), FriendMessages.WhisperSend(sent[3].payload));
            up = false;
            Assert.AreEqual(RemoteWorldSource.Lost, h.Whisper(1001, "chào"));
            Assert.AreEqual("", h.Add(0), "mã 0 (bạn mẫu không có mã) thì không gửi");
        }

        [Test]
        public void Whisper_lines_reply_to_the_other_side()
        {
            var fromOther = new WhisperMessage { From = 7, FromName = "Tiểu Long", To = 1, ToName = "Kiếm Khách", Text = "chào" };
            ChatState.ChatLine l = HudFriends.Line(fromOther, "Kiếm Khách");
            Assert.AreEqual((ChatState.ChatPrivate, "Tiểu Long", "chào", 7L, "Tiểu Long"), (l.Channel, l.Name, l.Text, l.PeerId, l.PeerName));

            var mine = new WhisperMessage { From = 1, FromName = "Kiếm Khách", To = 7, ToName = "Tiểu Long", Text = "ừ" };
            l = HudFriends.Line(mine, "Kiếm Khách");
            Assert.AreEqual((ChatState.ChatPrivate, "Kiếm Khách → Tiểu Long", 7L, "Tiểu Long"), (l.Channel, l.Name, l.PeerId, l.PeerName));
        }

        [Test]
        public void Online_hud_state_starts_without_the_mock_friends()
        {
            // Nguồn giả (MockDefaults.Seed) đổ bạn mẫu NguoiChoiA/B/C; RemoteWorldSource.Seed bỏ đi sau khi gọi nguồn giả.
            var source = new RemoteWorldSource(new RemoteCharacter(new PacketRouter(), (op, p) => true), null);
            var s = new HudState { Friends = new List<HudState.Friend> { F(100000001, "NguoiChoiA") } };
            source.Seed(s);
            Assert.IsEmpty(s.Friends);
        }

        /// <summary>Cửa sổ Bạn bè và hộp "Chat với X" dựng trên một HUD thật: Online xin danh sách khi mở, vẽ lại khi server gửi,
        /// xoá và chat riêng đi qua handler; tin riêng của server vào tab Riêng.</summary>
        [Test]
        public void Friends_window_asks_the_server_and_redraws()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            // Cửa sổ vẽ lại bằng Object.Destroy (lúc chơi); EditMode báo lỗi "Destroy may not be called from edit mode" và giữ dòng cũ.
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                var h = new FakeHandler();
                hud.FriendHandler = h;
                hud.SetFriends(new List<HudState.Friend>());
                Assert.IsTrue(hud.Open("friends"));
                CollectionAssert.AreEqual(new[] { "list" }, h.Calls, "mở cửa sổ thì xin danh sách");
                Assert.IsNotNull(Find(root.transform, "Empty"), "chưa có bạn: \"Chưa có bạn bè.\"");

                hud.SetFriends(HudFriends.FromServer(new[] { new FriendRow { Id = 1002, Name = "Tiểu Long", Level = 30, Online = true } }));
                Text name = Find(root.transform, "Name 0")?.GetComponent<Text>();
                Assert.IsNotNull(name, "vẽ lại khi server gửi Friends");
                Assert.AreEqual("Tiểu Long", name.text);
                Assert.AreEqual("Lv 30 - Đang online", Find(root.transform, "Level 0").GetComponent<Text>().text);

                Assert.AreEqual("", hud.RemoveFriend(hud.State.Friends[0]));
                Assert.AreEqual("remove 1002", h.Calls.Last());

                hud.HearWhisper(new WhisperMessage { From = 1002, FromName = "Tiểu Long", To = 1, ToName = "Tôi", Text = "có đó không" });
                ChatState.ChatLine line = hud.State.Chat.Lines.Last();
                Assert.AreEqual((ChatState.ChatPrivate, 1002L), (line.Channel, line.PeerId));

                hud.FriendHandler = null; // Offline: tin riêng của mình vào tab Riêng ngay
                Assert.AreEqual("", hud.Whisper(1002, "Tiểu Long", "ừ"));
                Assert.AreEqual(("→ Tiểu Long", "ừ"), (hud.State.Chat.Lines.Last().Name.Trim(), hud.State.Chat.Lines.Last().Text));
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform f)
                    return f;
            return null;
        }
    }
}
