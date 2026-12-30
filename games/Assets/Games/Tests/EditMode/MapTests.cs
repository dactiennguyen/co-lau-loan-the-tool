using System;
using System.Linq;
using Games.Core.Map;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class MapTests
    {
        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        static MapLayout Tiny() => new MapLayout
        {
            tileset = 1,
            far = 10019,
            near = 10020,
            rows = 1,
            cols = 2,
            tiles = new byte[] { 7, 0 },
            types = new byte[] { 27, 15 },
            extra = new byte[] { 1, 1 },
        };

        [Test]
        public void Map_packet_reads_the_bytes_the_server_writes()
        {
            byte[] payload =
            {
                0, 1, 0, 3, (byte)'L', (byte)'a', (byte)'g', 0x13, 0x80, 0x02, 0xE0, 0, 200, 0x01, 0x90,
                0, 1, 0, 0, 0, 102, 0, 1, (byte)'A', 0x01, 0x60, 0x02, 0x60,
                0, 0,
                1, 0, 1, 0x27, 0x23, 0x27, 0x24, 0, 1, 0, 2, 7, 0, 27, 15, 1, 1,
            };
            MapData m = MapPacket.Read(payload);
            Assert.AreEqual(1, m.id);
            Assert.AreEqual("Lag", m.name);
            Assert.AreEqual((4992, 736, 200, 400), (m.width, m.height, m.x, m.y));
            Assert.AreEqual(1, m.places.Count);
            Assert.AreEqual((MapPlace.Npc, 102u, "A", 352, 608), (m.places[0].type, m.places[0].id, m.places[0].name, m.places[0].x, m.places[0].y));
            Assert.AreEqual((1, 10019, 10020, 1, 2), (m.layout.tileset, m.layout.far, m.layout.near, m.layout.rows, m.layout.cols));
            CollectionAssert.AreEqual(new byte[] { 7, 0 }, m.layout.tiles);
            Assert.AreEqual(96f, m.Width, "rộng vẽ theo lưới: 2 ô × 48");
            CollectionAssert.AreEqual(payload, MapPacket.Write(m), "ghi lại ra đúng byte của server");
        }

        [Test]
        public void Map_packet_without_layout_and_broken_packets()
        {
            var m = new MapData { id = 2, name = "Rừng Tre", width = 2400, height = 800, x = 96, y = 400 };
            m.places.Add(new MapPlace { type = MapPlace.Portal, id = 2, name = "Đường về Làng", x = 32, y = 400 });
            byte[] bytes = MapPacket.Write(m);
            MapData back = MapPacket.Read(bytes);
            Assert.IsNull(back.layout);
            Assert.AreEqual("Rừng Tre", back.name);
            Assert.AreEqual(MapPlace.Portal, back.places[0].type);
            Assert.AreEqual(3600f, back.Width, "không có lưới thì vẽ theo cỡ server × 1,5");
            Assert.Throws<FormatException>(() => MapPacket.Read(bytes.Take(bytes.Length - 1).ToArray()), "thiếu byte");
            Assert.Throws<FormatException>(() => MapPacket.Read(bytes.Concat(new byte[] { 0 }).ToArray()), "thừa byte");
        }

        [Test]
        public void Tile_codes_count_tileset_cells_row_by_row_from_1()
        {
            Assert.AreEqual((0, 0), MapLayout.Cell(1, 10));
            Assert.AreEqual((9, 0), MapLayout.Cell(10, 10));
            Assert.AreEqual((0, 1), MapLayout.Cell(11, 10));
            Assert.AreEqual((9, 13), MapLayout.Cell(140, 10));
            Assert.AreEqual(27, Tiny().AirType(), "hai mã cùng số lần: lấy mã gặp trước");
        }

        [Test]
        public void GroundOfM30M31M33M34PicksTheCellByPlace()
        {
            const int cells = 840;
            Assert.AreEqual(224, MapGround.Cell(20, 1, 0, 0, cells));
            Assert.AreEqual(221, MapGround.Cell(21, 1, 0, 0, cells));
            Assert.AreEqual(218, MapGround.Cell(24, 1, 0, 0, cells));
            Assert.AreEqual(222, MapGround.Cell(25, 1, 0, 0, cells));
            Assert.AreEqual(224 + 4 * 36 + 2 * 12 + 11, MapGround.Cell(20, 6, 5, 23, cells));
            Assert.AreEqual(MapGround.Cell(20, 19, 4, 7, cells), MapGround.Cell(20, 21, 4, 7, cells));
            Assert.AreEqual(224 + MapGround.Count - 1, MapGround.Cell(20, 35, 2, 11, cells));
            Assert.LessOrEqual(224 + MapGround.Count - 1, cells);
        }

        [Test]
        public void OtherCodesTilesetsAndOldSheetsKeepTheirCell()
        {
            Assert.AreEqual(41, MapGround.Cell(20, 41, 3, 3, 840));
            Assert.AreEqual(36, MapGround.Cell(21, 36, 3, 3, 840));
            Assert.AreEqual(6, MapGround.Cell(3, 6, 3, 3, 840));
            Assert.AreEqual(6, MapGround.Cell(20, 6, 3, 3, 224));
        }

        [Test]
        public void Server_layout_of_M1_is_the_captured_village()
        {
            string file = System.IO.Path.Combine(MapsDir(), "M1.bin");
            if (!System.IO.File.Exists(file)) Assert.Ignore("Không thấy " + file + " (đặt CLLT_MAPS_DIR)");
            var m = MapLayout.ReadFile(System.IO.File.ReadAllBytes(file));
            Assert.AreEqual((1, 10019, 10020, 23, 156), (m.tileset, m.far, m.near, m.rows, m.cols));
            Assert.AreEqual(140, m.tiles.Max(b => (int)b), "tileset 1 = 10 × 14 ô 96 px");
            Assert.AreEqual(7, m.Tile(21, 0), "hàng 21 là mặt đất");
            Assert.AreEqual(15, m.AirType());
            Assert.Throws<FormatException>(() => MapLayout.ReadFile(new byte[] { 1, 2, 3, 4, 5 }));
        }

        [Test]
        public void Offline_map_is_a_map_packet_of_M1()
        {
            TextAsset asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>("OfflineMap");
            Assert.NotNull(asset, "Resources/OfflineMap.bytes (npm run export:maps)");
            MapData m = MapPacket.Read(asset.bytes);
            Assert.AreEqual((1, "Làng Thanh Khê", 4992, 736), (m.id, m.name, m.width, m.height));
            Assert.AreEqual((1, 23, 156), (m.layout.tileset, m.layout.rows, m.layout.cols));
            Assert.AreEqual(7, m.places.Count(p => p.type == MapPlace.Npc));
            Assert.AreEqual(3, m.places.Count(p => p.type == MapPlace.Portal));
            CollectionAssert.AreEqual(asset.bytes, MapPacket.Write(m), "đọc rồi ghi lại ra đúng gói");
        }
    }
}
