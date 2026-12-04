using System.Collections.Generic;
using Games.Core.Items;

namespace Games.Core.AutoFarm
{
    /// <summary>Loại đồ rơi của các ô "Tự nhặt" (bit của mặt nạ <c>auto_pick_kinds</c>).</summary>
    public enum AutoPickKind
    {
        Item = 0,
        Stone = 1,
        Xu = 2,
        XuKhoa = 3,
    }

    // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
    /// <summary>Phân loại đồ rơi theo mã món cho các ô nhặt của cửa sổ Tự động (phần thêm của bản làm lại).</summary>
    public static class AutoPickKinds
    {
        public const int Count = 4;

        /// <summary>Thứ tự ô trong cửa sổ: Đồ, Đá, Xu, Xu khóa.</summary>
        public static readonly IReadOnlyList<AutoPickKind> Order = new[] { AutoPickKind.Item, AutoPickKind.Stone, AutoPickKind.Xu, AutoPickKind.XuKhoa };

        /// <summary>Xu và Lượng → Xu; Xu khóa; đá cấp 1…12 → Đá; còn lại là Đồ.</summary>
        public static AutoPickKind Of(int itemId)
        {
            if (itemId == ItemSpec.XuKhoa) return AutoPickKind.XuKhoa;
            if (itemId == ItemSpec.Xu || itemId == ItemSpec.Luong) return AutoPickKind.Xu;
            return ItemKinds.IsStone(itemId) ? AutoPickKind.Stone : AutoPickKind.Item;
        }

        public static int Bit(AutoPickKind k) => 1 << (int)k;

        /// <summary>Món <paramref name="itemId"/> thuộc loại đang tích trong <paramref name="mask"/>.</summary>
        public static bool Allows(int mask, int itemId) => (mask & Bit(Of(itemId))) != 0;
    }
}
