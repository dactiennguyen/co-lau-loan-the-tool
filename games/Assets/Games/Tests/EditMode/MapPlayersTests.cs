using System.Collections.Generic;
using System.IO;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Pet;
using Games.Core.Players;
using Games.Dev;
using Games.UI.Screens;
using Games.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Games.Tests.NetPlayersTests;

namespace Games.Tests
{
    public class MapPlayersTests
    {
        static string Asset(string path) => Path.Combine(Application.dataPath, "GameAssets", path);

        sealed class QueuedFeed : IPlayerFeed
        {
            public readonly List<MapPlayer> Next = new List<MapPlayer>();

            public void Poll(long nowMs, List<MapPlayer> entered, List<PlayerMove> moved, List<int> left)
            {
                entered.AddRange(Next);
                Next.Clear();
            }
        }

        static MapLayout Flat(int rows, int cols, int groundRow, int air = 15, int ground = 27)
        {
            var l = new MapLayout { rows = rows, cols = cols, tiles = new byte[rows * cols], types = new byte[rows * cols], extra = new byte[rows * cols] };
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    l.types[r * cols + c] = (byte)(r == groundRow ? ground : air);
            return l;
        }

        [Test]
        public void Pet_file_gives_the_base_idle_frame_and_its_anchor()
        {
            PetSheet s = PetSheet.Parse(File.ReadAllText(Asset("pets-wings/pet_9300.pet.bytes")));
            Assert.AreEqual(9300, s.Id);
            Assert.AreEqual((289, 496), (s.Width, s.Height), "tấm gốc 289 × 451 + 4 khung `attack` của bản làm lại xếp thêm ở dưới");
            Assert.AreEqual("stand0", s.Base().Name);
            PetFrame f = s.BaseFrame().Value;
            Assert.AreEqual((0, 223, 56, 41, 27, 39), (f.X, f.Y, f.Width, f.Height, f.AnchorX, f.AnchorY));
            Assert.IsTrue(PetSpec.Valid(9302));
            Assert.IsFalse(PetSpec.Valid(423), "mã vật phẩm không phải mã thú cưng");
            Assert.IsFalse(PetSpec.Valid(9400));
        }

        [Test]
        public void Pet_spawns_48_behind_the_owner_on_the_standable_tile_below()
        {
            MapLayout l = Flat(12, 20, 6);
            Assert.AreEqual((64, 288), PetPlacement.Spawn(l, 112, 288, true));
            Assert.AreEqual((160, 288), PetPlacement.Spawn(l, 112, 288, false));
            l.types[8 * 20 + 2] = 27;
            l.types[6 * 20 + 2] = 15;
            Assert.AreEqual(384, PetPlacement.GroundBelow(l, 112, 240));
            Assert.AreEqual(288, PetPlacement.Ground(l, 100, 240, 12), "lấy mặt đất cao nhất của ba cột x, x − 12, x + 12 (sqi.a 0x20ac688)");
            Assert.AreEqual(PetPlacement.NoGround, PetPlacement.GroundBelow(Flat(4, 4, 99), 10, 0));
        }

        [Test]
        public void Track_plays_200_ms_behind_and_interpolates_between_updates()
        {
            var t = new PlayerTrack();
            t.Push(new PlayerMove { Id = 1, X = 300, Y = 600, State = 1, FacingRight = true, TimeMs = 1000 });
            t.Push(new PlayerMove { Id = 1, X = 312, Y = 600, State = 1, FacingRight = true, TimeMs = 1100 });
            Assert.AreEqual(300, t.Sample(1150).X, 0.01f);
            Assert.AreEqual((int)(300 + 12 * 50 / 118f), t.Sample(1250).X, "cắt về số nguyên như fcvtzs");
            PlayerPose end = t.Sample(1400);
            Assert.AreEqual(312, end.X, 0.01f);
            Assert.IsFalse(end.Moving);
        }

        [Test]
        public void Player_states_pick_the_map_motions()
        {
            Assert.AreEqual(MotionSpec.StandMotion, PlayerTrack.Motion(PlayerTrackSpec.Stand));
            Assert.AreEqual(MotionSpec.RunMotion, PlayerTrack.Motion(PlayerTrackSpec.Run));
            Assert.AreEqual(MotionSpec.SlashMotion, PlayerTrack.Motion(PlayerTrackSpec.Slash));
            Assert.AreEqual(MotionSpec.JumpMotion, PlayerTrack.Motion(PlayerTrackSpec.Jump));
            Assert.AreEqual(MotionSpec.FallMotion, PlayerTrack.Motion(PlayerTrackSpec.Land));
            Assert.AreEqual(MotionSpec.LadderMotion, PlayerTrack.Motion(PlayerTrackSpec.LadderMove));
            Assert.AreSame(MotionSpec.Landing, PlayerTrack.Steps(PlayerTrackSpec.Land));
        }

        [Test]
        public void Server_top_left_turns_into_client_feet()
        {
            Assert.AreEqual(12.5f + 150, MapPlayer.FeetX(MapPlayer.Client(100)), 0.001f);
            Assert.AreEqual(48 + 960, MapPlayer.FeetY(MapPlayer.Client(640)), 0.001f);
        }

        [Test]
        public void Dev_feed_sends_the_players_once_then_moves_the_walker_every_100_ms()
        {
            int before = MockPlayers.Count;
            try
            {
                MockPlayers.Count = 3;
                var map = new MapData { id = 1, x = 400, y = 100, layout = Flat(30, 60, 20) };
                var feed = new MockPlayers(map);
                var entered = new List<MapPlayer>();
                var moved = new List<PlayerMove>();
                var left = new List<int>();
                feed.Poll(5000, entered, moved, left);
                Assert.AreEqual(3, entered.Count);
                Assert.AreEqual("NguoiChoiA", entered[0].Look.name);
                Assert.AreEqual(130000, entered[0].Look.wing);
                Assert.AreEqual((int)System.Math.Floor((20 * 48 - 48) / 1.5f), entered[0].Y, "đứng trên đất");
                entered.Clear();
                feed.Poll(5300, entered, moved, left);
                Assert.IsEmpty(entered);
                Assert.AreEqual(3, moved.Count, "một người đi, 3 gói trong 300 ms");
                Assert.IsTrue(moved.TrueForAll(m => m.State == PlayerTrackSpec.Run));
            }
            finally
            {
                MockPlayers.Count = before;
            }
        }

        [Test]
        public void Others_weapon_fx_follows_the_setting_every_draw_and_a_gear_change_restyles_in_place()
        {
            CharacterSheets sheets = CharacterSheets.Load();
            Assume.That(sheets, Is.Not.Null);
            bool before = HudPrefs.OtherWeaponFx;
            var go = new GameObject("World", typeof(RectTransform));
            try
            {
                HudPrefs.OtherWeaponFx = true;
                var feed = new QueuedFeed();
                var look = new CharacterRecord { name = "NguoiChoiA", weapon = 83100, weaponLevel = 15, weaponElement = 2 };
                feed.Next.Add(new MapPlayer { Id = 7, Look = look, X = 100, Y = 100, FacingRight = true });
                var map = new MapData { id = 1, x = 100, y = 100, layout = Flat(30, 60, 20) };
                var layer = new MapPlayerLayer((RectTransform)go.transform, map, feed, 1);
                layer.Update(0);
                PlayerView v = layer.Players[7];
                Assert.AreEqual(WeaponFx.Code(15, 2), v.Rig.WeaponFxCode);

                HudPrefs.OtherWeaponFx = false;
                layer.Update(40);
                Assert.AreEqual(0, v.Rig.WeaponFxCode, "tắt cài đặt: người đang có trên bản đồ hết hiệu ứng ngay (sqlr.l() mỗi lần vẽ)");
                var hero = new CharacterRig((RectTransform)go.transform, sheets, 1);
                hero.Show(look, CharacterOptionSet.Default());
                Assert.AreEqual(WeaponFx.Code(15, 2), hero.WeaponFxCode, "nhân vật mình luôn bật");

                HudPrefs.OtherWeaponFx = true;
                layer.Update(80);
                Assert.AreEqual(WeaponFx.Code(15, 2), v.Rig.WeaponFxCode);

                CharacterRecord stronger = look.Clone();
                stronger.weaponLevel = 16;
                feed.Next.Add(new MapPlayer { Id = 7, Look = stronger, X = 100, Y = 100, FacingRight = true });
                layer.Update(120);
                Assert.AreSame(v, layer.Players[7], "đổi đồ: dựng lại hình trên cùng người");
                Assert.AreSame(stronger, v.Look);
                Assert.AreEqual(WeaponFx.Code(16, 2), v.Rig.WeaponFxCode);
            }
            finally
            {
                HudPrefs.OtherWeaponFx = before;
                Object.DestroyImmediate(go);
            }
        }

        // Người khác vào trận: game gốc ẩn họ (game-server/docs/rules/multiplayer.md). Hình và thú cưng chỉ ẩn, hết trận hiện lại đúng hình đó,
        // không huỷ rồi dựng lại mỗi trận; trong lúc ẩn không nằm trong danh sách chọn, chạm. Rời khu lúc đang đánh thì huỷ.
        [Test]
        public void A_player_in_a_battle_is_hidden_and_comes_back_as_the_same_view()
        {
            LogAssert.ignoreFailingMessages = true; // người rời khu: Destroy trong EditMode báo lỗi ra log
            (RemotePlayers players, PacketRouter router, _) = Make();
            router.Dispatch(new Frame(Opcodes.S2C.Map, new byte[] { 1 }));
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(2, 0, 100)));
            PlayerInfo withPet = P(1001, 300, 600);
            withPet.Look = new PlayerLook { Pet = 9300 };
            router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { withPet, P(1002, 400, 600) })));
            var go = new GameObject("World", typeof(RectTransform));
            try
            {
                var map = new MapData { id = 2, x = 100, y = 100, layout = Flat(30, 60, 20) };
                var feed = new RosterFeed(new RemotePlayerFeed(players, 2));
                var layer = new MapPlayerLayer((RectTransform)go.transform, map, feed, 1);
                var hid = new List<int>();
                layer.Hid = hid.Add;
                layer.Update(0);
                PlayerView fighter = layer.Players[1001], other = layer.Players[1002];
                Assert.IsFalse(feed.Away(1001));

                router.Dispatch(new Frame(Opcodes.S2C.PlayerUpdate, PlayerMessages.PlayerUpdate(1001, 10, true)));
                layer.Update(40);
                Assert.IsTrue(feed.Away(1001), "còn ở khu, đang trong trận");
                CollectionAssert.AreEquivalent(new[] { 1002 }, new List<int>(layer.Players.Keys), "không tick, không vẽ, không chọn được");
                Assert.AreSame(fighter, layer.Hidden[1001], "hình giữ lại");
                Assert.IsFalse(fighter.Stage.gameObject.activeSelf, "ẩn");
                if (fighter.Pet != null) Assert.IsFalse(fighter.Pet.Root.gameObject.activeSelf, "thú cưng ẩn theo");
                Assert.IsNull(feed.Roster.Find(1001), "danh sách người bỏ như cũ");
                CollectionAssert.AreEqual(new[] { 1001 }, hid);

                // Hết trận, lên cấp trong lúc đánh, server đặt ở chỗ khác.
                router.Dispatch(new Frame(Opcodes.S2C.PlayerMove, PlayerMessages.PlayerMove(1001, 500, 600, 0, false)));
                router.Dispatch(new Frame(Opcodes.S2C.PlayerUpdate, PlayerMessages.PlayerUpdate(1001, 11, false)));
                layer.Update(80);
                Assert.AreSame(fighter, layer.Players[1001], "hết trận: đúng hình cũ hiện lại");
                Assert.IsEmpty(layer.Hidden);
                Assert.IsTrue(fighter.Stage.gameObject.activeSelf);
                if (fighter.Pet != null) Assert.IsTrue(fighter.Pet.Root.gameObject.activeSelf);
                Assert.AreEqual(11, fighter.Look.level);
                Assert.AreSame(feed.Roster.Find(1001).Look, fighter.Look, "đọc bản ghi mới của nguồn");
                Assert.AreEqual(new Vector2(MapPlayer.FeetX(MapPlayer.Client(RemotePlayerFeed.Left(500))), MapPlayer.FeetY(MapPlayer.Client(RemotePlayerFeed.Top(600)))), fighter.Feet,
                    "đứng ngay ở chỗ server báo");
                Assert.AreSame(other, layer.Players[1002]);

                // Vào trận rồi rời khu lúc đang đánh: hình ẩn bị huỷ, không nằm lại.
                router.Dispatch(new Frame(Opcodes.S2C.PlayerUpdate, PlayerMessages.PlayerUpdate(1002, 10, true)));
                layer.Update(120);
                Assert.AreSame(other, layer.Hidden[1002]);
                router.Dispatch(new Frame(Opcodes.S2C.PlayerLeave, PlayerMessages.PlayerLeave(1002)));
                layer.Update(160);
                Assert.IsEmpty(layer.Hidden);
                Assert.IsFalse(layer.Players.ContainsKey(1002));
                Assert.IsFalse(feed.Away(1002));

                // Nguồn không biết ai đang trong trận (người giả): rời là huỷ như cũ.
                var queued = new QueuedFeed();
                Assert.IsFalse(new RosterFeed(queued).Away(7));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Server_coordinates_turn_into_client_units_like_sqjp_c()
        {
            var want = new (int server, int client)[]
            {
                (-10, -15), (-3, -4), (-2, -3), (-1, -1), (0, 0), (1, 2), (2, 3), (3, 5), (7, 11),
                (100, 150), (101, 152), (404, 606), (505, 758), (1000, 1500), (1001, 1502),
            };
            foreach ((int server, int client) in want) Assert.AreEqual(client, MapPlayer.Client(server), "sqjp.c(" + server + ")");
        }
    }
}
