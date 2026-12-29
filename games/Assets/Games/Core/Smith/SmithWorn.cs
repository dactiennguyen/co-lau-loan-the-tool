using System.Collections.Generic;
using Games.Core.Items;

namespace Games.Core.Smith
{
    /// <summary>
    /// Cánh, cải trang đang mặc ở tab Hành trang của Pháp sư (game gốc phải cởi ra). Gói tin giữ nguyên: ô món là
    /// <c>u8</c>, ô túi luôn dưới 90, nên món đang mặc gửi mã <see cref="Base"/> + ô trang bị của server (cánh 207, cải trang 208).
    /// Chỉ dùng khi server có cờ <see cref="SmithMessages.FeatureWorn"/> (game-server/docs/rules/smith.md#đồ-đang-mặc).
    /// </summary>
    public static class SmithWorn
    {
        public const int Base = 200;

        /// <summary>Loại món (<c>type</c>) Pháp sư nhận khi đang mặc → ô trang bị của server (<c>EquipSlot::index</c>: 7 cánh, 8 cải trang).</summary>
        static readonly (int type, int server)[] Kinds = { (SmithSpec.WingType, 7), (SmithSpec.CostumeType, 8) };

        /// <summary>Ô này là mã của món đang mặc, không phải ô túi.</summary>
        public static bool IsWorn(int slot) => slot >= Base;

        /// <summary>Mã gửi server và ô trang bị của client (<see cref="ItemSpec.EquipSlots"/>) của từng loại nhận được, cánh trước.</summary>
        public static IEnumerable<(int code, int kind)> Slots()
        {
            foreach ((int type, int server) in Kinds) yield return (Base + server, ItemSpec.EquipSlots[type]);
        }

        /// <summary>Ô trang bị của client ứng với mã <paramref name="code"/>; −1 khi không phải mã món đang mặc.</summary>
        public static int Kind(int code)
        {
            foreach ((int c, int kind) in Slots())
                if (c == code) return kind;
            return -1;
        }

        /// <summary>Món ở ô <paramref name="slot"/>: ô túi, hay món đang mặc (<paramref name="equipped"/> theo ô trang bị của client).</summary>
        public static ItemStack? At(int slot, IReadOnlyList<ItemStack?> bag, IReadOnlyList<ItemStack?> equipped)
        {
            if (IsWorn(slot))
            {
                int kind = Kind(slot);
                return kind >= 0 && kind < equipped.Count ? equipped[kind] : null;
            }
            return slot >= 0 && slot < bag.Count ? bag[slot] : null;
        }
    }
}
