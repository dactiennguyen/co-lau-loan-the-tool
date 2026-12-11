using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Map;
using Games.Core.Net;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Bản đồ thế giới chế độ Online (docs/app/map-travel.md): gói WorldMap, EnterRegion của <see cref="RemoteWorld"/>, Vào thành của
    /// <see cref="RemoteWorldSource"/>, đổ cấp/khoá vào HUD (<see cref="WorldGate.ApplyWorldMap"/>). Không cần server.
    /// </summary>
    public class MapTravelTests
    {
        /// <summary>Cờ khoá như gói "M99" của Tiheo2 cấp 105, nhiệm vụ 49 (MT1 03/12): M3, M6, M9, M16, M17 khoá.</summary>
        static WorldMapInfo Tiheo2(bool open, int current)
        {
            var info = new WorldMapInfo { Open = open, Current = current };
            int[] levels = { 0, 10, 130, 20, 40, 110, 100, 50, 120, 30, 70, 80, 60, 90, 30, 0, 0, 30, 30, 30, 30, 30, 30, 30, 20 };
            var locked = new HashSet<int> { 3, 6, 9, 16, 17 };
            for (int i = 0; i < levels.Length; i++) info.Rows.Add(new WorldMapRow(levels[i], locked.Contains(i + 1)));
            return info;
        }

        [Test]
        public void World_map_packet_is_heard_and_requests_are_sent()
        {
            var sent = new List<(int op, byte[] payload)>();
            var router = new PacketRouter();
            var world = new RemoteWorld(router, (op, payload) =>
            {
                sent.Add((op, payload));
                return true;
            });
            WorldMapInfo heard = null;
            int asked = 0;
            world.WorldMapReceived += i => heard = i;
            world.RegionRequested += () => asked++;

            Assert.IsTrue(world.RequestWorldMap());
            Assert.IsTrue(world.EnterRegion(14));
            Assert.IsFalse(world.EnterRegion(-1), "dòng âm không gửi");
            Assert.IsFalse(world.EnterRegion(WorldMapInfo.NoRow), "255 là không có dòng");
            Assert.AreEqual(2, sent.Count);
            Assert.AreEqual((Opcodes.C2S.WorldMap, 0), (sent[0].op, sent[0].payload.Length));
            Assert.AreEqual(Opcodes.C2S.EnterRegion, sent[1].op);
            CollectionAssert.AreEqual(new byte[] { 14 }, sent[1].payload);
            Assert.AreEqual(1, asked, "chỉ lần gửi được mới hiện hộp chờ");

            byte[] bytes = WorldMessages.WorldMap(Tiheo2(true, WorldMapInfo.NoRow));
            router.Dispatch(new Frame(Opcodes.S2C.WorldMap, bytes));
            Assert.IsNotNull(heard);
            Assert.AreSame(heard, world.WorldMap);
            Assert.IsTrue(heard.Open);
            Assert.AreEqual(-1, heard.Current, "255: đứng ngoài Bản đồ thế giới");
            Assert.AreEqual((130, true), (heard.Rows[2].Level, heard.Rows[2].Locked));
            world.Reset();
            Assert.IsNull(world.WorldMap);
        }

        [Test]
        public void Enter_region_goes_to_the_server_when_online()
        {
            var sent = new List<int>();
            var world = new RemoteWorld(new PacketRouter(), (op, payload) =>
            {
                sent.Add(op);
                return true;
            });
            var source = new RemoteWorldSource(new RemoteCharacter(new PacketRouter(), (op, p) => true), null) { World = world };
            Assert.AreEqual("", source.EnterRegion(new HudState(), 2), "đã gửi: kết quả về bằng Map hay Notice");
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.EnterRegion }, sent);

            var lost = new RemoteWorld(new PacketRouter(), (op, payload) => false);
            Assert.AreEqual(RemoteWorldSource.Lost, new RemoteWorldSource(new RemoteCharacter(new PacketRouter(), (op, p) => true), null) { World = lost }
                .EnterRegion(new HudState(), 2));
            Assert.AreEqual(RemoteWorldSource.NotConnected, new RemoteWorldSource(new RemoteCharacter(new PacketRouter(), (op, p) => true), null)
                .EnterRegion(new HudState(), 2));
        }

        [Test]
        public void Server_locks_and_levels_replace_the_mock_ones()
        {
            var s = new HudState();
            s.WorldMap.Regions.Add(new WorldMapState.WorldRegion { Level = 999, Locked = true });
            WorldGate.ApplyWorldMap(s, Tiheo2(false, 0), 13);
            Assert.AreEqual(25, s.WorldMap.Regions.Count);
            Assert.AreEqual(12, s.WorldMap.CurrentRegion, "vùng đang đứng theo bản đồ đang hiện (M13 Phong Nguyên)");
            Assert.IsTrue(WorldMapRules.LockedOf(s, 2));
            Assert.IsFalse(WorldMapRules.LockedOf(s, 6), "Nguyệt Đàm mở ở nhiệm vụ 49");
            Assert.IsTrue(WorldMapRules.LockedOf(s, 15));
            Assert.AreEqual(110, WorldMapRules.LevelOf(s, 5));
            Assert.IsFalse(WorldMapRules.EnterEnabled(5, WorldMapRules.LockedOf(s, 5)));

            WorldGate.ApplyWorldMap(s, Tiheo2(false, 0), 22);
            Assert.AreEqual(-1, s.WorldMap.CurrentRegion, "Luyện Ngục 5 không có trên 17 vùng: không có dấu nhân vật");
            WorldGate.ApplyWorldMap(s, Tiheo2(false, 0), 30);
            Assert.AreEqual(17, s.WorldMap.CurrentRegion, "M30 Tuyết Lĩnh (dòng 29): ô thêm 10/12");
            WorldGate.ApplyWorldMap(s, Tiheo2(false, 4), -1);
            Assert.AreEqual(4, s.WorldMap.CurrentRegion, "chưa có bản đồ: theo gói");
            WorldGate.ApplyWorldMap(s, null, 1);
            Assert.AreEqual(0, s.WorldMap.Regions.Count, "server chưa gửi: không giữ khoá mẫu");
            Assert.AreEqual(0, s.WorldMap.CurrentRegion);
        }
    }
}
