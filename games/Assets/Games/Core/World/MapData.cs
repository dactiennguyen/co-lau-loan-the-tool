using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.World
{
    /// <summary>
    /// Một bản đồ như server gửi trong gói Map (opcode 14, game-server/README.md): mã, tên, cỡ, chỗ đứng của nhân vật, NPC,
    /// cổng, và lưới ô <see cref="layout"/> để vẽ. Client không giữ dữ liệu bản đồ nào, chỉ giữ ảnh tileset và ảnh nền.
    /// Toạ độ theo đơn vị server: ô 32 đơn vị = 48 đơn vị client (stage 1068 × 500 của game gốc); x, y là chỗ chân.
    /// </summary>
    public sealed class MapData
    {
        public const int ServerTile = 32;
        public const float ClientPerServer = 1.5f;
        public const float ClientTile = ServerTile * ClientPerServer;

        public int id;
        public string name = "";
        /// <summary>Cỡ bản đồ server dùng để kiểm đi lại (world.toml), đơn vị server.</summary>
        public int width, height;
        /// <summary>Chỗ chân nhân vật, đơn vị server.</summary>
        public int x, y;
        public List<MapPlace> places = new List<MapPlace>();
        /// <summary>Lưới ô; null khi server không gửi lưới cho bản đồ này.</summary>
        public MapLayout layout;

        /// <summary>Rộng, cao để vẽ (đơn vị client): theo lưới nếu có, không thì theo cỡ của server.</summary>
        public float Width => layout != null ? layout.cols * ClientTile : width * ClientPerServer;
        public float Height => layout != null ? layout.rows * ClientTile : height * ClientPerServer;
    }

    /// <summary>NPC hoặc cổng trong gói Map: mã, tên, chỗ chân (đơn vị server).</summary>
    public sealed class MapPlace
    {
        public const int Portal = 0, Npc = 2;
        public int type;
        public uint id;
        public string name = "";
        public int x, y;
    }

    /// <summary>
    /// Lưới ô của một bản đồ (game-server/src/layout.rs): <see cref="rows"/> × <see cref="cols"/> ô 32 đơn vị server, lưu theo
    /// hàng từ trên xuống. <see cref="tiles"/>: mã n ≥ 1 là ô n − 1 của ảnh tileset <see cref="tileset"/> đếm theo hàng, mỗi ô
    /// 96 × 96 điểm ảnh (ảnh ×2, vẽ nửa cỡ). <see cref="types"/>: loại ô, mã nhiều nhất là không khí (15, 11 hay 72 tuỳ map).
    /// <see cref="extra"/>: lớp 3, chưa rõ nghĩa. Số liệu đo trong docs/app/events/06-map-mobs.md#vẽ-bản-đồ.
    /// </summary>
    public sealed class MapLayout
    {
        /// <summary>Cỡ một ô trên ảnh tileset (điểm ảnh).</summary>
        public const int TilesetCell = 96;

        public int tileset, far, near, rows, cols;
        public byte[] tiles = new byte[0], types = new byte[0], extra = new byte[0];

        public int Tile(int row, int col) =>
            row < 0 || col < 0 || row >= rows || col >= cols ? 0 : tiles[row * cols + col];

        public int Type(int row, int col) =>
            row < 0 || col < 0 || row >= rows || col >= cols ? AirType() : types[row * cols + col];

        int air = -1;

        /// <summary>Mã "không khí" của lớp loại ô: mã gặp nhiều nhất (M1 15, M4/M8/M11 11, M7/M12/M15 72).</summary>
        public int AirType()
        {
            if (air >= 0) return air;
            var count = new int[256];
            int best = 0;
            foreach (byte v in types)
                if (++count[v] > count[best]) best = v;
            return air = best;
        }

        /// <summary>Ô thứ <paramref name="code"/> − 1 trên tileset rộng <paramref name="columns"/> ô: (cột, hàng) từ góc trên-trái.</summary>
        public static (int col, int row) Cell(int code, int columns) => ((code - 1) % columns, (code - 1) / columns);

        /// <summary>Phần lưới trong gói Map: tileset, nền xa, nền gần, số hàng, số cột, rồi ba lớp.</summary>
        public static MapLayout Read(PacketReader r)
        {
            var l = new MapLayout { tileset = r.U16(), far = r.U16(), near = r.U16(), rows = r.U16(), cols = r.U16() };
            int n = l.rows * l.cols;
            if (n == 0) throw new FormatException("Lưới bản đồ rỗng");
            l.tiles = r.Raw(n);
            l.types = r.Raw(n);
            l.extra = r.Raw(n);
            return l;
        }

        public void Write(PacketWriter w) =>
            w.U16(tileset).U16(far).U16(near).U16(rows).U16(cols).Raw(tiles).Raw(types).Raw(extra);

        /// <summary>
        /// File <c>game-server/data/maps/&lt;mã&gt;.bin</c> của server: <c>"CLMP"</c>, <c>u8</c> 1, rồi như phần lưới của gói.
        /// Client không dùng file này lúc chạy; chỉ công cụ mock và test đọc để dựng gói như server.
        /// </summary>
        public static MapLayout ReadFile(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 5 || bytes[0] != 'C' || bytes[1] != 'L' || bytes[2] != 'M' || bytes[3] != 'P')
                throw new FormatException("Không phải file lưới bản đồ (thiếu \"CLMP\")");
            if (bytes[4] != 1) throw new FormatException("Phiên bản file lưới " + bytes[4] + " chưa biết");
            var body = new byte[bytes.Length - 5];
            Array.Copy(bytes, 5, body, 0, body.Length);
            var r = new PacketReader(body);
            MapLayout l = Read(r);
            r.End();
            return l;
        }
    }

    /// <summary>Gói Map của server (opcode 14), đọc và ghi theo đúng thứ tự trong game-server/src/server/mod.rs (map_body).</summary>
    public static class MapPacket
    {
        public const int Opcode = 14;

        public static MapData Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            var m = new MapData { id = r.U16(), name = r.Str(), width = r.U16(), height = r.U16(), x = r.U16(), y = r.U16() };
            foreach (int type in new[] { MapPlace.Npc, MapPlace.Portal })
                for (int n = r.U16(); n > 0; n--)
                    m.places.Add(new MapPlace { type = type, id = r.U32(), name = r.Str(), x = r.U16(), y = r.U16() });
            int hasLayout = r.U8();
            if (hasLayout == 1) m.layout = MapLayout.Read(r);
            else if (hasLayout != 0) throw new FormatException("Cờ lưới " + hasLayout + " không hợp lệ");
            r.End();
            return m;
        }

        public static byte[] Write(MapData m)
        {
            var w = new PacketWriter().U16(m.id).Str(m.name).U16(m.width).U16(m.height).U16(m.x).U16(m.y);
            foreach (int type in new[] { MapPlace.Npc, MapPlace.Portal })
            {
                List<MapPlace> list = m.places.FindAll(p => p.type == type);
                w.U16(list.Count);
                foreach (MapPlace p in list) w.U32(p.id).Str(p.name).U16(p.x).U16(p.y);
            }
            w.U8(m.layout != null ? 1 : 0);
            m.layout?.Write(w);
            return w.ToArray();
        }
    }
}
