using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Items
{
    /// <summary>Mười loại bảo thạch, thứ tự như poster (docs/remake/bao-thach-plan.md). 0 là lỗ trống.</summary>
    public enum GemKind
    {
        None = 0,
        Power = 1,
        Agility = 2,
        Inner = 3,
        Vitality = 4,
        Attack = 5,
        Defense = 6,
        Hp = 7,
        Crit = 8,
        Evasion = 9,
        Accuracy = 10,
    }

    /// <summary>Một lỗ của món đồ: loại và cấp viên đá khảm trong đó; <see cref="Empty"/> là lỗ trống.</summary>
    public readonly struct GemSocket
    {
        public readonly GemKind Kind;
        public readonly int Level;

        public GemSocket(GemKind kind, int level)
        {
            Kind = kind;
            Level = level;
        }

        public static GemSocket Empty => default;
        public bool Filled => Kind != GemKind.None && Level > 0;
    }

    /// <summary>
    /// Đuôi đá của bản ghi món (giao thức 21, docs/remake/bao-thach-impl.md mục 4), ngay trước dòng chỉ số (<see cref="ItemStatLines"/>):
    /// <c>u8 số lỗ, u8 số sao, số lỗ × {u8 loại (0 = lỗ trống, 1–10 như <see cref="GemKind"/>), u8 cấp}</c>. Đá rời: 0 lỗ, 0 sao, cấp ở cấp
    /// cường hoá của bản ghi.
    /// </summary>
    public static class ItemGemTail
    {
        public static void Read(PacketReader r, out int holes, out int stars, List<GemSocket> gems)
        {
            holes = r.U8();
            stars = r.U8();
            gems.Clear();
            for (int i = 0; i < holes; i++)
            {
                int kind = r.U8(), level = r.U8();
                gems.Add(kind == 0 || level == 0 ? GemSocket.Empty : new GemSocket((GemKind)kind, level));
            }
        }

        /// <summary>Đọc rồi bỏ (bản ghi app không giữ đá: đồ trên đất).</summary>
        public static void Skip(PacketReader r) => Read(r, out _, out _, new List<GemSocket>());

        /// <summary>Lỗ ngoài danh sách <paramref name="gems"/> ghi là lỗ trống.</summary>
        public static PacketWriter Write(PacketWriter w, int holes, int stars, IReadOnlyList<GemSocket>? gems)
        {
            w.U8(holes).U8(stars);
            for (int i = 0; i < holes; i++)
            {
                GemSocket g = gems != null && i < gems.Count ? gems[i] : GemSocket.Empty;
                if (g.Filled) w.U8((int)g.Kind).U8(g.Level);
                else w.U8(0).U8(0);
            }
            return w;
        }
    }
}
