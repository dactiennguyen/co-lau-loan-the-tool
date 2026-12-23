using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.AutoFarm;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Players;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Games.Tests.NetPlayersTests;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    // docs/app/battle-transition.md#hết-trận-và-về-bản-đồ
    /// <summary>
    /// Hết trận về lại đúng bản đồ: màn dùng lại cảnh đang có (<see cref="WorldAttack.KeepView"/>, <see cref="MapView.Resume"/>) thay vì
    /// dựng lại ô nền, NPC, quái, người chơi; những gì đổi trong lúc đánh (quái chết, người vào ra, hòm trên đất) vẫn đúng. Bản đồ khác
    /// thì dựng cảnh mới như cũ.
    /// </summary>
    public class BattleReturnTests
    {
        static TextAsset OfflineAsset()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            return offline;
        }

        static MobInfo Mob(uint spawn, int x, MobState state = MobState.Ready) =>
            new MobInfo { Spawn = spawn, MobId = 1, Name = "Gà Điên", Level = 3, Element = 2, X = x, Y = 608, State = state };

        static Vector2 FeetOf(int serverFeetX, int serverFeetY) =>
            new Vector2(MapPlayer.FeetX(MapPlayer.Client(RemotePlayerFeed.Left(serverFeetX))), MapPlayer.FeetY(MapPlayer.Client(RemotePlayerFeed.Top(serverFeetY))));

        /// <summary>Chỗ nhân vật đứng sau khi về: chỗ lúc rời trận ghi vào bản đồ (đơn vị server) rồi đọc ra, như cảnh dựng lại.</summary>
        static Vector2 Returned(Vector2 feet)
        {
            (int x, int y) = MapSpawn.Packet(feet.x, feet.y);
            (float fx, float fy) = MapSpawn.Feet(x, y);
            return new Vector2(fx, fy);
        }

        [Test]
        public void Resume_keeps_the_scene_and_follows_what_changed_during_the_battle()
        {
            LogAssert.ignoreFailingMessages = true; // người rời bản đồ: Destroy trong EditMode báo lỗi ra log
            MapData map = MapPacket.Read(OfflineAsset().bytes);
            (RemotePlayers players, PacketRouter router, _) = Make();
            router.Dispatch(new Frame(Opcodes.S2C.Map, new byte[] { 1 }));
            router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(map.id, 0, 10)));
            router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { P(1001, 300, 600), P(1002, 400, 600), P(1003, 500, 600) })));
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                var source = new RemoteWorldSource(new RemoteCharacter(router, (op, p) => true), null, players);
                var before = new List<MobInfo> { Mob(1, 300), Mob(2, 600), Mob(3, 900, MobState.Dead) };
                var view = new MapView(rt, map, null, null, before, source);
                view.Players.Update(100);
                Assume.That(view.Body, Is.Not.Null);
                Assert.AreEqual(3, view.Players.Players.Count);
                int nodes = rt.childCount;
                Transform tiles = rt.Find("World/Tiles");
                PlayerView stays = view.Players.Players[1001], walker = view.Players.Players[1003];
                MapEntityLayer.MobView fought = view.Entities.Mobs[0], other = view.Entities.Mobs[1], respawning = view.Entities.Mobs[2];
                MapEntityLayer.NpcView npc = view.Entities.Npcs.Count > 0 ? view.Entities.Npcs[0] : null;
                PlatformBody body = view.Body;
                int otherX = other.Walker.X, otherSpeed = other.Walker.Speed;

                // Chém con 1: vào trận. Chỗ đứng và dáng lúc đó.
                view.Teleport(view.Feet + new Vector2(96, 0));
                Vector2 feet = view.Feet;
                var pose = new ReturnPose();
                pose.BeforeBattle(MoveState.Stand, false);
                view.Fight(0);
                view.SelectPlayer(1002);
                Assert.AreEqual((0, 1002), (view.Fighting, view.TargetPlayer));
                Assert.IsTrue(fought.Fighting);

                // Trong lúc đánh: con 1 chết, con 3 hồi sinh, con 4 mới ra; người 1002 rời khu, 1003 đi chỗ khác, 1004 vào.
                router.Dispatch(new Frame(Opcodes.S2C.PlayerLeave, PlayerMessages.PlayerLeave(1002)));
                router.Dispatch(new Frame(Opcodes.S2C.PlayerMove, PlayerMessages.PlayerMove(1003, 900, 600, 0, false)));
                router.Dispatch(new Frame(Opcodes.S2C.PlayerEnter, PlayerMessages.PlayerEnter(P(1004, 350, 600))));
                var after = new List<MobInfo> { Mob(1, 300, MobState.Dead), Mob(2, 600), Mob(3, 900), Mob(4, 1200) };

                // Rời trận: màn ghi chỗ đứng vào bản đồ rồi cho cảnh hiện lại.
                (map.x, map.y) = MapSpawn.Packet(feet.x, feet.y);
                view.Resume(after, pose);
                view.Players.Update(200);

                Assert.AreEqual(nodes, rt.childCount, "không dựng thêm lớp nào");
                Assert.AreSame(tiles, rt.Find("World/Tiles"), "ô nền giữ nguyên");
                if (npc != null) Assert.AreSame(npc, view.Entities.Npcs[0], "NPC giữ nguyên");

                Assert.AreEqual((-1, -1, -1), (view.Fighting, view.Target, view.TargetPlayer), "không còn mục tiêu, không còn con đang đánh");
                IReadOnlyList<MapEntityLayer.MobView> mobs = view.Entities.Mobs;
                Assert.AreEqual(new uint[] { 1, 2, 3, 4 }, mobs.Select(m => m.Spawn).ToArray());
                Assert.AreSame(fought, mobs[0]);
                Assert.IsFalse(fought.Fighting, "thôi tư thế đánh");
                Assert.IsFalse(fought.Node.gameObject.activeSelf, "con vừa giết ẩn tới khi hồi sinh");
                Assert.AreSame(other, mobs[1], "con không đổi giữ nguyên hình");
                Assert.AreEqual((otherX, otherSpeed), (other.Walker.X, other.Walker.Speed), "và chỗ đang đi");
                Assert.AreSame(respawning, mobs[2]);
                Assert.IsTrue(respawning.Node.gameObject.activeSelf, "con hồi sinh trong lúc đánh hiện lại");
                Assert.IsTrue(mobs[3].Node.gameObject.activeSelf, "con mới của server");

                IReadOnlyDictionary<int, PlayerView> shown = view.Players.Players;
                CollectionAssert.AreEquivalent(new[] { 1001, 1003, 1004 }, shown.Keys.ToArray(), "người rời thì bỏ, người vào thì có");
                Assert.AreSame(stays, shown[1001], "người còn đó giữ nguyên hình");
                Assert.AreSame(walker, shown[1003]);
                Assert.AreEqual(FeetOf(900, 600), walker.Feet, "đã đi trong lúc khuất: đứng ngay ở chỗ mới, không đi từ chỗ cũ tới");
                Assert.IsNull(view.Roster.Find(1002));
                Assert.IsNotNull(view.Roster.Find(1004));

                Assert.AreNotSame(body, view.Body, "thân mới: không còn phím, nhát chém của thân trước");
                Assert.AreEqual(Returned(feet), view.Feet, "đứng đúng chỗ lúc rời trận");
                Assert.LessOrEqual(Vector2.Distance(feet, view.Feet), MapSpec.ClientPerServer * 2, "lệch tối đa một đơn vị server mỗi chiều");
                Assert.AreEqual(new Vector2(view.Body.X, view.Body.Y), view.Feet);
                Assert.AreEqual((MoveState.Stand, false), (view.Body.State, view.Body.FacingRight), "dáng, hướng lúc vào trận");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Offline_fight_ends_with_the_mob_walking_again_on_the_same_scene()
        {
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                var view = new MapView(rt, MapPacket.Read(OfflineAsset().bytes), null, null);
                Assume.That(view.Entities.Mobs.Count, Is.GreaterThan(0), "bản đồ có sẵn có quái");
                MapEntityLayer.MobView[] mobs = view.Entities.Mobs.ToArray();
                int speed = mobs[0].Walker.Speed;
                view.Fight(0);
                Assert.AreEqual(0, mobs[0].Walker.Speed, "đang đánh thì đứng yên");

                view.Resume(null);

                CollectionAssert.AreEqual(mobs, view.Entities.Mobs.ToArray(), "quái có sẵn giữ nguyên, không dựng lại");
                Assert.AreEqual(-1, view.Fighting);
                Assert.IsFalse(mobs[0].Fighting);
                Assert.AreEqual(speed, mobs[0].Walker.Speed, "đi lại như trước trận");
                Assert.IsTrue(mobs[0].Node.gameObject.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Back_from_a_battle_on_the_same_map_reuses_the_scene_and_another_map_builds_a_new_one()
        {
            TextAsset offline = OfflineAsset();
            LogAssert.ignoreFailingMessages = true; // dựng cảnh mới gọi Destroy cảnh cũ, EditMode báo lỗi
            var host = new GameObject("Host", typeof(RectTransform));
            WorldScreen world = null;
            try
            {
                world = new WorldScreen();
                world.Create(null, host.transform);
                world.Root.gameObject.SetActive(true);
                world.OnShow(); // Offline: bản đồ có sẵn
                MapView view = world.View;
                Assert.IsNotNull(view);
                GameObject scene = view.Root.gameObject;
                Transform viewport = scene.transform.parent;
                Assert.AreEqual(1, viewport.childCount);

                view.Teleport(view.Feet + new Vector2(96, 0));
                Vector2 feet = view.Feet;
                world.Pose.BeforeBattle(MoveState.Stand, false);

                // Vào trận: màn bản đồ ẩn. Hết trận: giữ cảnh, màn hiện lại.
                world.OnHide();
                world.Root.gameObject.SetActive(false);
                world.Attack.KeepView(false);
                Assert.IsNull(world.View, "tới lúc màn hiện lại mới có cảnh");
                world.Root.gameObject.SetActive(true);
                world.OnShow();
                world.Attack.DropKept();

                Assert.AreSame(view, world.View, "cùng bản đồ: dùng lại cảnh");
                Assert.AreSame(scene, world.View.Root.gameObject);
                Assert.AreEqual(1, viewport.childCount, "không có cảnh thứ hai");
                Assert.IsTrue(scene.activeInHierarchy);
                Assert.AreEqual(Returned(feet), world.View.Feet, "đứng đúng chỗ lúc rời trận");
                Assert.IsNotNull(world.View.Body);
                Assert.IsFalse(world.View.Body.FacingRight, "hướng lúc vào trận");
                Assert.IsTrue(world.Hud.PlayVisible);

                // Trong trận kế, server đưa sang bản đồ khác (gói bản đồ mới, kể cả cùng mã): cảnh cũ không dùng lại.
                world.OnHide();
                world.Root.gameObject.SetActive(false);
                world.Attack.KeepView(false);
                world.Enter(offline.bytes);
                world.Root.gameObject.SetActive(true);
                world.OnShow();
                world.Attack.DropKept();
                MapView rebuilt = world.View;
                Assert.IsNotNull(rebuilt);
                Assert.AreNotSame(view, rebuilt, "bản đồ mới: cảnh mới");
                Assert.AreNotSame(scene, rebuilt.Root.gameObject);

                // Đổi bản đồ lúc đang đứng trên bản đồ (không qua trận) vẫn dựng cảnh mới.
                world.Enter(offline.bytes);
                Assert.AreNotSame(rebuilt, world.View);
            }
            finally
            {
                world?.OnHide();
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Ground_items_follow_the_server_list_after_the_battle_without_dropping_the_ones_still_there()
        {
            LogAssert.ignoreFailingMessages = true; // hòm server đã xoá: Destroy trong EditMode báo lỗi
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var world = new WorldScreen();
                world.Create(null, host.transform);
                world.Root.gameObject.SetActive(true);
                world.Enter(OfflineAsset().bytes);
                MapView view = world.View;
                int map = view.Map.id;
                (RemotePlayers players, PacketRouter router, _) = Make();
                router.Dispatch(new Frame(Opcodes.S2C.Map, new byte[] { 1 }));
                router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(map, 0, 10)));
                world._players = players;
                int x = RemoteWorld.ToServer(view.Feet.x), y = RemoteWorld.ToServer(view.Feet.y);
                GroundItemInfo Item(ulong id) => new GroundItemInfo { Id = id, ItemId = 41, Name = "x", Quantity = 1, X = x, Y = y, Owner = 5, ProtectMs = 15_000, ExpireMs = 20_000 };
                router.Dispatch(new Frame(Opcodes.S2C.GroundAdd, GroundMessages.Items(map, new[] { Item(7), Item(8) })));
                world.SyncGround();
                Assert.AreEqual(new[] { "7", "8" }, view.Drops.Select(d => d.Uid).OrderBy(u => u).ToArray());
                GroundDrop stays = view.Drops.First(d => d.Uid == "8");

                // Trong lúc đánh: hòm 7 có người nhặt, trận của mình rơi hòm 9.
                router.Dispatch(new Frame(Opcodes.S2C.GroundRemove, GroundMessages.Remove(map, 7, 0)));
                router.Dispatch(new Frame(Opcodes.S2C.GroundAdd, GroundMessages.Items(map, new[] { Item(9) })));
                world.Attack.KeepView(false);

                Assert.AreSame(view, world.View);
                Assert.AreEqual(new[] { "8", "9" }, view.Drops.Select(d => d.Uid).OrderBy(u => u).ToArray(), "hòm đã mất thì bỏ, hòm mới thì thêm");
                Assert.AreSame(stays, view.Drops.First(d => d.Uid == "8"), "hòm còn đó giữ nguyên, không rơi lại từ đầu");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Online_return_reads_the_server_mobs_and_players_and_a_new_map_packet_rebuilds()
        {
            TextAsset offline = OfflineAsset();
            LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            WorldScreen world = null;
            try
            {
                // EditMode không chạy Awake: gắn tay phần của phiên mà màn bản đồ đọc.
                GameApp app = host.AddComponent<GameApp>();
                var router = new PacketRouter();
                Func<int, byte[], bool> send = (op, data) => true;
                var remote = new RemoteWorld(router, send);
                var players = new RemotePlayers(router, send);
                var services = new Services(null) { WorldData = new RemoteWorldSource(new RemoteCharacter(router, send), null, players) };
                typeof(Services).GetProperty(nameof(Services.World)).SetValue(services, remote);
                typeof(Services).GetProperty(nameof(Services.Players)).SetValue(services, players);
                typeof(GameApp).GetProperty(nameof(GameApp.Services)).SetValue(app, services);
                typeof(GameApp).GetProperty(nameof(GameApp.AutoFarm)).SetValue(app, new AutoFarmController(new NoTransport()));
                services.Character = new CharacterRecord { name = "NickMot", level = 10, element = 1 };

                int map = MapPacket.Read(offline.bytes).id;
                router.Dispatch(new Frame(Opcodes.S2C.Map, offline.bytes));
                router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(map, 0, 10)));
                router.Dispatch(new Frame(Opcodes.S2C.Mobs, WorldMessages.Mobs(new List<MobInfo> { Mob(1, 300), Mob(2, 600) })));
                router.Dispatch(new Frame(Opcodes.S2C.Players, PlayerMessages.Players(new[] { P(1001, 300, 600), P(1002, 400, 600) })));

                world = new WorldScreen();
                world.Create(app, host.transform);
                world.Root.gameObject.SetActive(true);
                world.OnShow();
                MapView view = world.View;
                Assert.IsNotNull(view, "bản đồ của server");
                Assert.AreEqual(new uint[] { 1, 2 }, view.Entities.Mobs.Select(m => m.Spawn).ToArray());
                CollectionAssert.AreEquivalent(new[] { 1001, 1002 }, view.Players.Players.Keys.ToArray());
                MapEntityLayer.MobView killed = view.Entities.Mobs[0];
                PlayerView stays = view.Players.Players[1001];

                // Trận: giết con 1; người 1002 rời khu, 1003 vào.
                world.OnHide();
                world.Root.gameObject.SetActive(false);
                router.Dispatch(new Frame(Opcodes.S2C.Mobs, WorldMessages.Mobs(new List<MobInfo> { Mob(1, 300, MobState.Dead), Mob(2, 600) })));
                router.Dispatch(new Frame(Opcodes.S2C.PlayerLeave, PlayerMessages.PlayerLeave(1002)));
                router.Dispatch(new Frame(Opcodes.S2C.PlayerEnter, PlayerMessages.PlayerEnter(P(1003, 350, 600))));
                world.Attack.KeepView(false);
                world.Root.gameObject.SetActive(true);
                world.OnShow();
                world.Attack.DropKept();

                Assert.AreSame(view, world.View, "cùng bản đồ: dùng lại cảnh");
                Assert.AreSame(killed, view.Entities.Mobs[0]);
                Assert.IsFalse(killed.Node.gameObject.activeSelf, "con vừa giết ẩn");
                Assert.IsTrue(view.Entities.Mobs[1].Node.gameObject.activeSelf);
                CollectionAssert.AreEquivalent(new[] { 1001, 1003 }, view.Players.Players.Keys.ToArray(), "người rời thì bỏ, người vào thì có");
                Assert.AreSame(stays, view.Players.Players[1001]);

                // Trận kế: thua, server đưa về bản đồ (gói Map mới). Cảnh cũ bỏ, dựng cảnh theo gói mới.
                world.OnHide();
                world.Root.gameObject.SetActive(false);
                router.Dispatch(new Frame(Opcodes.S2C.Map, (byte[])offline.bytes.Clone()));
                router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(map, 0, 10)));
                router.Dispatch(new Frame(Opcodes.S2C.Mobs, WorldMessages.Mobs(new List<MobInfo> { Mob(2, 600) })));
                world.Attack.KeepView(false);
                world.Root.gameObject.SetActive(true);
                world.OnShow();
                world.Attack.DropKept();

                Assert.IsNotNull(world.View);
                Assert.AreNotSame(view, world.View, "gói bản đồ mới: cảnh mới");
                Assert.AreEqual(new uint[] { 2 }, world.View.Entities.Mobs.Select(m => m.Spawn).ToArray());
            }
            finally
            {
                world?.OnHide();
                Object.DestroyImmediate(host);
            }
        }

        sealed class NoTransport : IAutoTransport
        {
            public bool Send(byte[] payload) => false;
            public void Toast(string text) { }
            public void KeyUp(int key) { }
            public bool PathWalking => false;
            public void StopPathWalk() { }
        }
    }
}
