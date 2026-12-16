using System.Collections.Generic;
using System.Linq;
using Games.Core.Net;
using Games.Core.Players;
using NUnit.Framework;
using static Games.Tests.NetPlayersTests;

namespace Games.Tests
{
    /// <summary><see cref="RemotePlayerFeed"/> (bước 5): gói người chơi của server thành người vào, đi, ra trên bản đồ.</summary>
    public class PlayerFeedTests
    {
        sealed class Polled
        {
            public readonly List<MapPlayer> Entered = new List<MapPlayer>();
            public readonly List<PlayerMove> Moved = new List<PlayerMove>();
            public readonly List<int> Left = new List<int>();
        }

        static Polled Poll(IPlayerFeed feed, long now)
        {
            var p = new Polled();
            feed.Poll(now, p.Entered, p.Moved, p.Left);
            return p;
        }

        [Test]
        public void Feed_turns_server_packets_into_enter_move_and_leave()
        {
            (RemotePlayers players, PacketRouter router, _) = Make();
            router.Dispatch(new Frame(Opcodes.S2C.Map, new byte[] { 1 }));
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(2, 0, 100)));
            var feed = new RemotePlayerFeed(players, 2);
            Assert.IsEmpty(Poll(feed, 0).Entered, "chưa có Players");

            router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { P(1001, 300, 600), P(1002, 400, 600, battle: true) })));
            Polled a = Poll(feed, 100);
            Assert.AreEqual(1, a.Entered.Count, "người đang trong trận bị ẩn như game gốc");
            MapPlayer m = a.Entered[0];
            Assert.AreEqual(1001, m.Id);
            Assert.AreEqual("Người 1001", m.Look.name);
            Assert.AreEqual((1, 4, 2, 3, 14, 2), (m.Look.appearance.gender, m.Look.appearance.face, m.Look.appearance.hair, m.Look.appearance.skin,
                m.Look.appearance.hairTint, m.Look.appearance.element));
            // Chỗ chân server → góc trái, đỉnh: đổi ngược lại ra đúng chỗ chân (sai số dưới nửa đơn vị server).
            Assert.AreEqual(300 * 1.5f, MapPlayer.FeetX(MapPlayer.Client(m.X)), 0.75f);
            Assert.AreEqual(600 * 1.5f, MapPlayer.FeetY(MapPlayer.Client(m.Y)), 0.001f);
            Assert.IsEmpty(Poll(feed, 120).Entered, "không đổi thì không báo lại");

            router.Dispatch(new Frame(Opcodes.S2C.PlayerMove, PlayerMessages.PlayerMove(1001, 330, 600, 1, false)));
            Polled b = Poll(feed, 200);
            Assert.AreEqual(1, b.Moved.Count);
            Assert.AreEqual((1001, RemotePlayerFeed.Left(330), 1, false, 200L), (b.Moved[0].Id, b.Moved[0].X, b.Moved[0].State, b.Moved[0].FacingRight, b.Moved[0].TimeMs));

            router.Dispatch(new Frame(Opcodes.S2C.PlayerUpdate, PlayerMessages.PlayerUpdate(1002, 11, false)));
            router.Dispatch(new Frame(Opcodes.S2C.PlayerUpdate, PlayerMessages.PlayerUpdate(1001, 12, true)));
            Polled c = Poll(feed, 300);
            CollectionAssert.AreEqual(new[] { 1001 }, c.Left, "vào trận thì ẩn");
            Assert.AreEqual(new[] { 1002 }, c.Entered.Select(e => e.Id).ToArray(), "hết trận thì hiện");
            Assert.AreEqual(11, c.Entered[0].Look.level);

            router.Dispatch(new Frame(Opcodes.S2C.PlayerLeave, PlayerMessages.PlayerLeave(1002)));
            CollectionAssert.AreEqual(new[] { 1002 }, Poll(feed, 400).Left);

            // Qua cổng: gói Map xoá người của bản đồ cũ.
            router.Dispatch(new Frame(Opcodes.S2C.PlayerEnter, PlayerMessages.PlayerEnter(P(1003, 10, 10))));
            Assert.AreEqual(1, Poll(feed, 500).Entered.Count);
            router.Dispatch(new Frame(Opcodes.S2C.Map, new byte[] { 1 }));
            CollectionAssert.AreEqual(new[] { 1003 }, Poll(feed, 600).Left);
            Assert.IsEmpty(players.Players);
        }

        [Test]
        public void Feed_gives_other_players_their_worn_pet()
        {
            (RemotePlayers players, PacketRouter router, _) = Make();
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(2, 0, 100)));
            var feed = new RemotePlayerFeed(players, 2);
            PlayerInfo withPet = P(1001, 300, 600);
            withPet.Look.Pet = 9300;
            router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { withPet, P(1002, 400, 600) })));
            Polled a = Poll(feed, 100);
            Assert.AreEqual(new[] { 9300, 0 }, a.Entered.OrderBy(e => e.Id).Select(e => e.Look.pet).ToArray());

            router.Dispatch(new Frame(Opcodes.S2C.PlayerLook, PlayerMessages.PlayerLookOf(1002, new PlayerLook { Pet = 9301 })));
            Polled b = Poll(feed, 200);
            Assert.AreEqual(1, b.Entered.Count, "đổi thú: dựng lại người đó");
            Assert.AreEqual((1002, 9301), (b.Entered[0].Id, b.Entered[0].Look.pet));
            Assert.IsEmpty(b.Left);

            router.Dispatch(new Frame(Opcodes.S2C.PlayerLook, PlayerMessages.PlayerLookOf(1001, new PlayerLook())));
            Assert.AreEqual(0, Poll(feed, 300).Entered.Single().Look.pet, "cởi thú");
            router.Dispatch(new Frame(Opcodes.S2C.PlayerLook, PlayerMessages.PlayerLookOf(1001, new PlayerLook { Pet = 77 })));
            Assert.IsEmpty(Poll(feed, 400).Entered, "mã ngoài 9300…9399 như không có thú");
        }

        [Test]
        public void Feed_dresses_other_players_and_restyles_them_when_their_gear_changes()
        {
            (RemotePlayers players, PacketRouter router, _) = Make();
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(2, 0, 100)));
            var feed = new RemotePlayerFeed(players, 2);
            PlayerInfo dressed = P(1001, 300, 600);
            dressed.Look = new PlayerLook
            {
                Hat = 91100, Clothing = 71300, Weapon = 400700, Wing = 130000, Aura = 1, WeaponPlus = 12, WeaponElement = 4, HideHat = true,
            };
            router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { dressed, P(1002, 400, 600) })));
            Polled a = Poll(feed, 100);
            MapPlayer m = a.Entered.Single(e => e.Id == 1001);
            Assert.AreEqual((91100, 71300, 400700, 130000, 1), (m.Look.hat, m.Look.clothing, m.Look.weapon, m.Look.wing, m.Look.aura));
            Assert.AreEqual((12, 4, true), (m.Look.weaponLevel, m.Look.weaponElement, m.Look.hideHat));
            MapPlayer bare = a.Entered.Single(e => e.Id == 1002);
            Assert.AreEqual((0, 0, 0, 0, -1), (bare.Look.hat, bare.Look.weapon, bare.Look.wing, bare.Look.weaponLevel, bare.Look.weaponElement));

            var unarmed = new PlayerLook { Hat = 91100, Clothing = 71300, Wing = 130000, Aura = 1, HideHat = true };
            router.Dispatch(new Frame(Opcodes.S2C.PlayerLook, PlayerMessages.PlayerLookOf(1001, unarmed)));
            router.Dispatch(new Frame(Opcodes.S2C.PlayerMove, PlayerMessages.PlayerMove(1001, 330, 600, 1, true)));
            Polled b = Poll(feed, 200);
            Assert.AreEqual(1, b.Entered.Count, "cởi vũ khí: báo lại người đó");
            Assert.AreSame(m, b.Entered[0], "giữ người đang hiện, chỉ thay hình");
            Assert.AreEqual((0, 0, -1, 91100), (m.Look.weapon, m.Look.weaponLevel, m.Look.weaponElement, m.Look.hat));
            Assert.AreEqual(1, b.Moved.Count, "vẫn đi tiếp trong cùng lần hỏi");
            Assert.IsEmpty(b.Left);

            router.Dispatch(new Frame(Opcodes.S2C.PlayerLook, PlayerMessages.PlayerLookOf(1001, unarmed)));
            Assert.IsEmpty(Poll(feed, 300).Entered, "đồ như cũ thì không dựng lại");
            router.Dispatch(new Frame(Opcodes.S2C.PlayerLook, PlayerMessages.PlayerLookOf(4242, unarmed)));
            Assert.IsEmpty(Poll(feed, 400).Entered, "người không có trong khu: bỏ qua");

            // Cải trang đến trong trường áo (game-server/docs/rules/items.md#cải-trang).
            router.Dispatch(new Frame(Opcodes.S2C.PlayerLook, PlayerMessages.PlayerLookOf(1001, new PlayerLook { Hat = 91100, Clothing = 140800 })));
            Assert.AreEqual(1, Poll(feed, 500).Entered.Count, "mặc cải trang: báo lại người đó");
            Assert.AreEqual((140800, 0, 91100), (m.Look.costume, m.Look.clothing, m.Look.hat));
            router.Dispatch(new Frame(Opcodes.S2C.PlayerLook, PlayerMessages.PlayerLookOf(1001, unarmed)));
            Assert.AreEqual(1, Poll(feed, 600).Entered.Count, "cởi cải trang");
            Assert.AreEqual((0, 71300), (m.Look.costume, m.Look.clothing));
        }

        [Test]
        public void Feed_carries_other_players_hp_and_its_changes_to_the_target_label()
        {
            (RemotePlayers players, PacketRouter router, _) = Make();
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(2, 0, 100)));
            var feed = new RemotePlayerFeed(players, 2);
            PlayerInfo hurt = P(1001, 300, 600);
            hurt.Level = 88;
            (hurt.Hp, hurt.HpMax) = (12_345, 15_020);
            router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { hurt })));
            MapPlayer m = Poll(feed, 100).Entered.Single();
            Assert.AreEqual((12_345, 15_020), (m.Hp, m.HpMax));
            Assert.AreEqual("Người 1001 lv88: 12.345/15.020", MapPlayer.PlayerLabel(m));

            int version = players.Version;
            router.Dispatch(new Frame(Opcodes.S2C.PlayerHp, PlayerMessages.PlayerHp(1001, 15_020, 15_500)));
            Assert.AreNotEqual(version, players.Version, "máu đổi: feed hỏi lại");
            Polled b = Poll(feed, 200);
            Assert.IsEmpty(b.Entered, "máu đổi không dựng lại hình");
            Assert.IsEmpty(b.Moved);
            Assert.AreEqual((15_020, 15_500), (m.Hp, m.HpMax), "sửa ngay người đang hiện (ô chọn đọc từ đây)");
            Assert.AreEqual("Người 1001 lv88: 15.020/15.500", MapPlayer.PlayerLabel(m));

            version = players.Version;
            router.Dispatch(new Frame(Opcodes.S2C.PlayerHp, PlayerMessages.PlayerHp(4242, 1, 2)));
            Assert.AreEqual(version, players.Version, "người không có trong khu: bỏ qua");
        }

        [Test]
        public void Feed_of_another_map_shows_nobody()
        {
            (RemotePlayers players, PacketRouter router, _) = Make();
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(3, 0, 100)));
            router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { P(1001, 300, 600) })));
            Assert.IsEmpty(Poll(new RemotePlayerFeed(players, 2), 0).Entered);
            Assert.AreEqual(1, Poll(new RemotePlayerFeed(players, 3), 0).Entered.Count);
        }

    }
}
