using System.Collections.Generic;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Friends;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Players;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// <see cref="RemoteFriends"/> (bước 6: bạn bè, chat riêng) với gói như server gửi; ca cuối trên game server thật khi có
    /// <c>GAME_SERVER_URI</c>: hai nhân vật kết bạn, xem danh sách, chat riêng, xoá bạn (game-server/docs/rules/friends.md).
    /// </summary>
    public class NetFriendsTests
    {
        static (RemoteFriends friends, PacketRouter router, List<(int op, byte[] payload)> sent) Make()
        {
            var router = new PacketRouter();
            var sent = new List<(int, byte[])>();
            var friends = new RemoteFriends(router, (op, payload) =>
            {
                sent.Add((op, payload));
                return true;
            });
            return (friends, router, sent);
        }

        [Test]
        public void Requests_go_out_as_the_server_reads_them()
        {
            (RemoteFriends friends, _, List<(int op, byte[] payload)> sent) = Make();
            Assert.IsTrue(friends.RequestList());
            Assert.IsTrue(friends.Add(1001));
            Assert.IsTrue(friends.Remove(1002));
            Assert.IsTrue(friends.Whisper(1003, "chào"));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.FriendList, Opcodes.C2S.FriendAdd, Opcodes.C2S.FriendRemove, Opcodes.C2S.Whisper },
                sent.Select(s => s.op).ToArray());
            Assert.IsEmpty(sent[0].payload);
            Assert.AreEqual(1001UL, FriendMessages.FriendId(sent[1].payload));
            Assert.AreEqual(1002UL, FriendMessages.FriendId(sent[2].payload));
            Assert.AreEqual((1003UL, "chào"), FriendMessages.WhisperSend(sent[3].payload));
        }

        [Test]
        public void Friends_are_kept_and_whispers_wait_for_a_listener()
        {
            (RemoteFriends friends, PacketRouter router, _) = Make();
            Assert.IsFalse(friends.Received);
            Assert.IsEmpty(friends.Friends);
            IReadOnlyList<FriendRow> got = null;
            friends.FriendsReceived += l => got = l;
            var rows = new List<FriendRow>
            {
                new FriendRow { Id = 7, Name = "Tiểu Long", Level = 30, Online = true },
                new FriendRow { Id = 8, Name = "Ẩn Sĩ", Level = 12 },
            };
            int version = friends.Version;
            router.Dispatch(new Frame(Opcodes.S2C.Friends, FriendMessages.Friends(rows)));
            Assert.IsTrue(friends.Received);
            Assert.AreEqual(version + 1, friends.Version);
            Assert.AreSame(friends.Friends, got);
            Assert.AreEqual(new[] { "Tiểu Long", "Ẩn Sĩ" }, friends.Friends.Select(f => f.Name).ToArray());
            Assert.AreEqual((7UL, 30, true), (friends.Friends[0].Id, friends.Friends[0].Level, friends.Friends[0].Online));

            // Không ai nghe (trong trận): giữ lại, tối đa BacklogMax tin.
            for (int i = 0; i < RemoteFriends.BacklogMax + 3; i++)
                router.Dispatch(new Frame(Opcodes.S2C.Whisper,
                    FriendMessages.Whisper(new WhisperMessage { From = 7, FromName = "Tiểu Long", To = 1, ToName = "Tôi", Text = "tin " + i })));
            List<WhisperMessage> backlog = friends.TakeBacklog();
            Assert.AreEqual(RemoteFriends.BacklogMax, backlog.Count);
            Assert.AreEqual("tin 3", backlog[0].Text, "bỏ tin cũ nhất");
            Assert.IsEmpty(friends.TakeBacklog());

            var heard = new List<WhisperMessage>();
            friends.WhisperReceived += heard.Add;
            router.Dispatch(new Frame(Opcodes.S2C.Whisper,
                FriendMessages.Whisper(new WhisperMessage { From = 7, FromName = "Tiểu Long", To = 1, ToName = "Tôi", Text = "có đó không" })));
            Assert.AreEqual(1, heard.Count);
            Assert.AreEqual((7UL, "Tiểu Long", "có đó không"), (heard[0].From, heard[0].FromName, heard[0].Text));
            Assert.IsEmpty(friends.TakeBacklog());

            friends.Reset();
            Assert.IsFalse(friends.Received);
            Assert.IsEmpty(friends.Friends);
        }

        /// <summary>
        /// Hai nhân vật mới cùng khu: A xin danh sách (trống), kết bạn với B (Notice, Friends có B online), thêm lại bị từ chối;
        /// B không có A (một chiều); A chat riêng với B (cả hai nhận, chữ đã làm sạch); A xoá B; B thoát thì chat riêng báo không
        /// trực tuyến.
        /// </summary>
        [Test]
        public void Two_players_add_list_whisper_and_remove()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var netA = new NetClient(uri))
            using (var netB = new NetClient(uri))
            {
                var worldA = new RemoteWorld(netA);
                var playersA = new RemotePlayers(netA);
                var friendsA = new RemoteFriends(netA);
                var playersB = new RemotePlayers(netB);
                var friendsB = new RemoteFriends(netB);
                var notices = new List<string>();
                worldA.Noticed += notices.Add;
                CharacterRecord a = NetKit.NewCharacterInGame(netA, new RemoteAuthService(netA, "s1"));
                NetKit.Until(netA, () => playersA.ZoneCount > 0, "Zone của A");
                CharacterRecord b = NetKit.NewCharacterInGame(netB, new RemoteAuthService(netB, "s1"));
                NetKit.Until(netB, () => playersB.ZoneCount > 0, "Zone của B");
                if (playersA.Map != playersB.Map || playersA.Zone != playersB.Zone)
                    Assert.Inconclusive("Hai nhân vật mới không cùng khu (khu đầu đã đầy?): không biết mã của nhau");
                NetKit.Until(netA, () => { netB.Pump(); return playersA.Players.Values.Any(p => p.Name == b.name); }, "A thấy B");
                NetKit.Until(netB, () => { netA.Pump(); return playersB.Players.Values.Any(p => p.Name == a.name); }, "B thấy A");
                ulong idB = playersA.Players.Values.First(p => p.Name == b.name).Id;
                ulong idA = playersB.Players.Values.First(p => p.Name == a.name).Id;

                // Danh sách trống.
                int v = friendsA.Version;
                Assert.IsTrue(friendsA.RequestList());
                NetKit.Until(netA, () => friendsA.Version > v, "Friends trống");
                Assert.IsEmpty(friendsA.Friends);

                // Kết bạn: Notice rồi Friends có B, đang online, cấp 1.
                v = friendsA.Version;
                Assert.IsTrue(friendsA.Add(idB));
                NetKit.Until(netA, () => friendsA.Version > v, "Friends sau FriendAdd");
                Assert.AreEqual(1, friendsA.Friends.Count);
                FriendRow row = friendsA.Friends[0];
                Assert.AreEqual((idB, b.name, 1, true), (row.Id, row.Name, row.Level, row.Online));
                CollectionAssert.Contains(notices, $"Đã thêm {b.name} vào danh sách bạn bè.");

                // Thêm lại: chỉ Notice.
                notices.Clear();
                v = friendsA.Version;
                Assert.IsTrue(friendsA.Add(idB));
                NetKit.Until(netA, () => notices.Count > 0, "Notice thêm lại");
                Assert.AreEqual($"{b.name} đã có trong danh sách bạn bè", notices[0]);
                Assert.AreEqual(v, friendsA.Version, "không gửi lại danh sách");

                // Một chiều: B không có A.
                int vb = friendsB.Version;
                Assert.IsTrue(friendsB.RequestList());
                NetKit.Until(netB, () => friendsB.Version > vb, "Friends của B");
                Assert.IsEmpty(friendsB.Friends);

                // Chat riêng: cả hai nhận, chữ đã làm sạch.
                var heardA = new List<WhisperMessage>();
                var heardB = new List<WhisperMessage>();
                friendsA.WhisperReceived += heardA.Add;
                friendsB.WhisperReceived += heardB.Add;
                Assert.IsTrue(friendsA.Whisper(idB, "  xin   chào  "));
                NetKit.Until(netA, () => { netB.Pump(); return heardA.Count > 0 && heardB.Count > 0; }, "Whisper tới cả hai");
                WhisperMessage got = heardB[0];
                Assert.AreEqual((idA, a.name, idB, b.name, "xin chào"), (got.From, got.FromName, got.To, got.ToName, got.Text));
                Assert.AreEqual((idA, idB, "xin chào"), (heardA[0].From, heardA[0].To, heardA[0].Text), "người gửi nhận lại tin của mình");

                // B trả lời A dù không là bạn.
                heardA.Clear();
                Assert.IsTrue(friendsB.Whisper(idA, "ok"));
                NetKit.Until(netA, () => { netB.Pump(); return heardA.Count > 0; }, "Whisper của B");
                Assert.AreEqual((idB, b.name, "ok"), (heardA[0].From, heardA[0].FromName, heardA[0].Text));

                // Xoá bạn: Notice rồi Friends trống.
                notices.Clear();
                v = friendsA.Version;
                Assert.IsTrue(friendsA.Remove(idB));
                NetKit.Until(netA, () => friendsA.Version > v, "Friends sau FriendRemove");
                Assert.IsEmpty(friendsA.Friends);
                CollectionAssert.Contains(notices, $"Đã xóa {b.name} khỏi danh sách bạn bè");

                // B thoát: chat riêng báo không trực tuyến.
                netB.Dispose();
                NetKit.Until(netA, () => !playersA.Players.ContainsKey(idB), "PlayerLeave của B");
                notices.Clear();
                // Tần suất chat riêng như kênh bản đồ (liền 3 tin rồi 1 tin mỗi 2 s): đã gửi 1 tin, gửi thêm 1 tin là đủ.
                Assert.IsTrue(friendsA.Whisper(idB, "còn đó không"));
                NetKit.Until(netA, () => notices.Count > 0, "Notice người nhận không trong game");
                Assert.AreEqual("Người này không trực tuyến", notices[0]);
                Assert.IsTrue(netA.Connected);
            }
        }
    }
}
