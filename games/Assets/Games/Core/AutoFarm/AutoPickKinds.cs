using System.Collections.Generic;
using Games.Core.Items;

namespace Games.Core.AutoFarm
{
    /// <summary>
    /// Loại đồ rơi của các ô "Tự nhặt" (bit của mặt nạ <c>auto_pick_kinds_2</c>; số bit đã lưu trong máy người chơi, đừng đổi). Bit 3
    /// từng là một loại tiền đã bỏ: không dùng lại, mặt nạ đã lưu còn bit đó thì bỏ qua.
    /// </summary>
    public enum AutoPickKind
    {
        Item = 0,
        Stone = 1,
        Xu = 2,
        Material = 4,
    }

    // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
    /// <summary>Phân loại đồ rơi theo mã món cho các ô của Cài đặt › NHẶT ĐỒ (phần thêm của bản làm lại).</summary>
    public static class AutoPickKinds
    {
        /// <summary>Mặt nạ có mọi loại.</summary>
        public const int All = (1 << (int)AutoPickKind.Item) | (1 << (int)AutoPickKind.Stone) | (1 << (int)AutoPickKind.Xu) | (1 << (int)AutoPickKind.Material);

        /// <summary>Thứ tự ô trong cửa sổ: Đồ (một hàng, dưới là lọc trang bị); Nguyên liệu, Đá, Xu.</summary>
        public static readonly IReadOnlyList<AutoPickKind> Order =
            new[] { AutoPickKind.Item, AutoPickKind.Material, AutoPickKind.Stone, AutoPickKind.Xu };

        /// <summary>Xu và Kim → Xu; đá cấp 1…12 → Đá; <see cref="ItemKinds.IsMaterial"/> → Nguyên liệu; còn lại là Đồ.</summary>
        public static AutoPickKind Of(int itemId)
        {
            if (itemId == ItemSpec.Xu || itemId == ItemSpec.Kim) return AutoPickKind.Xu;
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
