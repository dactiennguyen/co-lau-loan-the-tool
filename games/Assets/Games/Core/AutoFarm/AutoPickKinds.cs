using System.Collections.Generic;
using Games.Core.Items;

namespace Games.Core.AutoFarm
{
    /// <summary>Loại đồ rơi của các ô "Tự nhặt" (bit của mặt nạ <c>auto_pick_kinds_2</c>; số bit đã lưu trong máy người chơi, đừng đổi).</summary>
    public enum AutoPickKind
    {
        Item = 0,
        Stone = 1,
        Xu = 2,
        XuKhoa = 3,
        Material = 4,
    }

    // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
    /// <summary>Phân loại đồ rơi theo mã món cho các ô của Cài đặt › NHẶT ĐỒ (phần thêm của bản làm lại).</summary>
    public static class AutoPickKinds
    {
        public const int Count = 5;

        /// <summary>Thứ tự ô trong cửa sổ: Đồ (một hàng, dưới là lọc trang bị); Nguyên liệu, Đá; Xu, Xu khóa.</summary>
        public static readonly IReadOnlyList<AutoPickKind> Order =
            new[] { AutoPickKind.Item, AutoPickKind.Material, AutoPickKind.Stone, AutoPickKind.Xu, AutoPickKind.XuKhoa };

        /// <summary>Xu và Ken → Xu; Xu khóa; đá cấp 1…12 → Đá; <see cref="ItemKinds.IsMaterial"/> → Nguyên liệu; còn lại là Đồ.</summary>
        public static AutoPickKind Of(int itemId)
        {
            if (itemId == ItemSpec.XuKhoa) return AutoPickKind.XuKhoa;
            if (itemId == ItemSpec.Xu || itemId == ItemSpec.Luong) return AutoPickKind.Xu;
            if (ItemKinds.IsStone(itemId)) return AutoPickKind.Stone;
            return ItemKinds.IsMaterial(itemId) ? AutoPickKind.Material : AutoPickKind.Item;
        }

        /// <summary>Mặt nạ lưu từ hồi Nguyên liệu còn chung ô Đồ: ô Nguyên liệu theo ô Đồ, các ô khác giữ nguyên.</summary>
        public static int FromItemWithMaterial(int mask) =>
            (mask & Bit(AutoPickKind.Item)) != 0 ? mask | Bit(AutoPickKind.Material) : mask & ~Bit(AutoPickKind.Material);

        public static int Bit(AutoPickKind k) => 1 << (int)k;

        /// <summary>Món <paramref name="itemId"/> thuộc loại đang tích trong <paramref name="mask"/>.</summary>
        public static bool Allows(int mask, int itemId) => (mask & Bit(Of(itemId))) != 0;
    }
}
