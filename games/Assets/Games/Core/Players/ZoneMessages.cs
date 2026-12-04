using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Players
{
    /// <summary>Một khu trong danh sách khu (Zones, S2C 180).</summary>
    public readonly struct ZoneRow
    {
        /// <summary>Độ đông: 0 vắng, 1 đông, 2 rất đông (game-server/docs/rules/zones.md).</summary>
        public readonly int Zone, Crowd, Count, Max;

        public ZoneRow(int zone, int crowd, int count, int max)
        {
            Zone = zone;
            Crowd = crowd;
            Count = count;
            Max = max;
        }
    }

    /// <summary>
    /// Gói khu của bản đồ (bước 5 của docs/remake/client-server-plan.md). Luật: game-server/docs/rules/zones.md; vector
    /// byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class ZoneMessages
    {
        /// <summary>ZoneList (C2S 180): không có dữ liệu.</summary>
        public static byte[] ZoneList() => new byte[0];

        /// <summary>ZoneSwitch (C2S 181): <c>u8 khu</c>.</summary>
        public static byte[] ZoneSwitch(int zone) => new PacketWriter().U8(zone).ToArray();

        /// <summary>Zones (S2C 180): <c>u8 n</c>, mỗi khu <c>u8 khu, u8 độ đông, u8 số người, u8 tối đa</c>.</summary>
        public static List<ZoneRow> Zones(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U8();
            var list = new List<ZoneRow>(n);
            for (int i = 0; i < n; i++) list.Add(new ZoneRow(r.U8(), r.U8(), r.U8(), r.U8()));
            r.End();
            return list;
        }

        public static byte[] Zones(IReadOnlyList<ZoneRow> rows)
        {
            var w = new PacketWriter().U8(rows.Count);
            foreach (ZoneRow z in rows) w.U8(z.Zone).U8(z.Crowd).U8(z.Count).U8(z.Max);
            return w.ToArray();
        }

        /// <summary>Zone (S2C 181): <c>u16 bản đồ, u8 khu, u8 số khu</c>; đi ngay sau Map và sau khi đổi khu.</summary>
        public static (int map, int zone, int zoneCount) Zone(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U16(), r.U8(), r.U8());
            r.End();
            return v;
        }

        public static byte[] Zone(int map, int zone, int zoneCount) => new PacketWriter().U16(map).U8(zone).U8(zoneCount).ToArray();
    }
}
