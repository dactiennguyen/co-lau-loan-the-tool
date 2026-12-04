using System;
using System.Collections.Generic;
using Games.Core.Net;
using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed class MapData
    {
        public int id;
        public string name = "";
        public int width, height;
        public int x, y;
        public List<MapPlace> places = new List<MapPlace>();
        public MapLayout layout;

        public float Width => layout != null ? layout.cols * MapSpec.ClientTile : width * MapSpec.ClientPerServer;
        public float Height => layout != null ? layout.rows * MapSpec.ClientTile : height * MapSpec.ClientPerServer;
    }

    public sealed class MapPlace
    {
        public const int Portal = 0, Vortex = 1, Npc = 2;
        public int type;
        public uint id;
        public string name = "";
        public int x, y;
        public int w = MapSpec.ServerTile, h = MapSpec.ServerTile;
    }

    public sealed class MapLayout
    {
        public int tileset, far, near, rows, cols;
        public byte[] tiles = new byte[0], types = new byte[0], extra = new byte[0];

        public int Tile(int row, int col) =>
            row < 0 || col < 0 || row >= rows || col >= cols ? 0 : tiles[row * cols + col];

        public int Type(int row, int col) =>
            row < 0 || col < 0 || row >= rows || col >= cols ? AirType() : types[row * cols + col];

        int _air = -1;

        public int AirType()
        {
            if (_air >= 0) return _air;
            int[] count = new int[256];
            int best = 0;
            foreach (byte v in types)
                if (++count[v] > count[best]) best = v;
            return _air = best;
        }

        public static (int col, int row) Cell(int code, int columns) => ((code - 1) % columns, (code - 1) / columns);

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

        public static MapLayout ReadFile(byte[] bytes)
        {
            int header = MapSpec.FileMagic.Length + 1;
            if (bytes == null || bytes.Length < header || !HasMagic(bytes))
                throw new FormatException("Không phải file lưới bản đồ (thiếu \"CLMP\")");
            if (bytes[header - 1] != MapSpec.FileVersion) throw new FormatException("Phiên bản file lưới " + bytes[header - 1] + " chưa biết");
            byte[] body = new byte[bytes.Length - header];
            Array.Copy(bytes, header, body, 0, body.Length);
            var r = new PacketReader(body);
            MapLayout l = Read(r);
            r.End();
            return l;
        }

        static bool HasMagic(byte[] bytes)
        {
            for (int i = 0; i < MapSpec.FileMagic.Length; i++)
                if (bytes[i] != MapSpec.FileMagic[i]) return false;
            return true;
        }
    }

    public static class MapPacket
    {
        public const int Opcode = 14;

        public static MapData Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            var m = new MapData { id = r.U16(), name = r.Str(), width = r.U16(), height = r.U16(), x = r.U16(), y = r.U16() };
            for (int n = r.U16(); n > 0; n--)
                m.places.Add(new MapPlace { type = MapPlace.Npc, id = r.U32(), name = r.Str(), x = r.U16(), y = r.U16() });
            for (int n = r.U16(); n > 0; n--)
            {
                var p = new MapPlace { id = r.U32(), name = r.Str(), x = r.U16(), y = r.U16() };
                p.type = PortalType(r.U8());
                m.places.Add(p);
            }
            int hasLayout = r.U8();
            if (hasLayout == 1) m.layout = MapLayout.Read(r);
            else if (hasLayout != 0) throw new FormatException("Cờ lưới " + hasLayout + " không hợp lệ");
            r.End();
            return m;
        }

        // Byte hình của cổng (giao thức 4), như byte loại jn.a của bản ghi s2c/11 game gốc: 0 biển (sqfu), 1 vòng xoáy (sqii).
        static int PortalType(int look)
        {
            if (look != MapPlace.Portal && look != MapPlace.Vortex) throw new FormatException("Hình cổng " + look + " không hợp lệ");
            return look;
        }

        public static byte[] Write(MapData m)
        {
            PacketWriter w = new PacketWriter().U16(m.id).Str(m.name).U16(m.width).U16(m.height).U16(m.x).U16(m.y);
            List<MapPlace> npcs = m.places.FindAll(p => p.type == MapPlace.Npc);
            w.U16(npcs.Count);
            foreach (MapPlace p in npcs) w.U32(p.id).Str(p.name).U16(p.x).U16(p.y);
            List<MapPlace> gates = m.places.FindAll(p => p.type != MapPlace.Npc);
            w.U16(gates.Count);
            foreach (MapPlace p in gates) w.U32(p.id).Str(p.name).U16(p.x).U16(p.y).U8(p.type);
            w.U8(m.layout != null ? 1 : 0);
            m.layout?.Write(w);
            return w.ToArray();
        }
    }
}
