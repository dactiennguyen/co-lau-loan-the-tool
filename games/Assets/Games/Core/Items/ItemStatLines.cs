using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Items
{
    /// <summary>
    /// Khối chỉ số ở cuối mọi bản ghi món (Bag, BagSlots, Equipment, thư, Chợ trời, đồ trên đất, SmithQuote, SmithResult):
    /// <c>u8 n, n × {u8 mã chỉ số, u32 giá trị}</c>. Mã theo bảng <c>it0</c> của game gốc (1 cường lực, 2 nội lực, 3 thân pháp,
    /// 4 thể lực, 5 sức tấn công, 6 phòng thủ, 7 né tránh, 8 % chí mạng, 9 sinh lực, 16 chính xác), giá trị là tổng đã cộng
    /// cường hoá, như <c>n × {mã; giá trị}</c> cuối bản ghi món của game gốc (docs/app/events/12-skills-items.md).
    /// Món không phải trang bị: n = 0.
    /// </summary>
    public static class ItemStatLines
    {
        public static List<KeyValuePair<int, int>> Read(PacketReader r)
        {
            int n = r.U8();
            var list = new List<KeyValuePair<int, int>>(n);
            for (int i = 0; i < n; i++)
            {
                int code = r.U8();
                uint v = r.U32();
                list.Add(new KeyValuePair<int, int>(code, v > int.MaxValue ? int.MaxValue : (int)v));
            }
            return list;
        }

        public static PacketWriter Write(PacketWriter w, IReadOnlyList<KeyValuePair<int, int>>? stats)
        {
            int n = stats?.Count ?? 0;
            w.U8(n);
            if (stats != null)
                for (int i = 0; i < n; i++) w.U8(stats[i].Key).U32((uint)System.Math.Max(0, stats[i].Value));
            return w;
        }
    }
}
