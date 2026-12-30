using System.Collections.Generic;
using Games.Core.Items;

namespace Games.Core.Smith
{
    /// <summary>
    /// Đồ đang mặc ở bảng chọn của Pháp sư (game gốc phải cởi ra). Gói tin giữ nguyên: ô món là <c>u8</c>, ô túi luôn
    /// dưới 90, nên món đang mặc gửi mã <see cref="Base"/> + ô trang bị của server (vũ khí 200 … dây chuyền 205, cánh 207, cải trang
    /// 208). Cánh, cải trang dùng khi server có cờ <see cref="SmithMessages.FeatureWorn"/>, sáu ô còn lại khi có thêm
    /// <see cref="SmithMessages.FeatureWornGear"/> (game-server/docs/rules/smith.md#đồ-đang-mặc).
    /// </summary>
    public static class SmithWorn
    {
        public const int Base = 200;

        /// <summary>
        /// Loại món (<c>type</c>) Pháp sư nhận khi đang mặc → ô trang bị của server (<c>EquipSlot::index</c>), theo thứ tự hiện ở bảng
        /// chọn. Thú cưng (6) không nâng ở Pháp sư.
        /// </summary>
        static readonly (int type, int server)[] Kinds =
        {
            (SmithSpec.WeaponType, 0), (SmithSpec.ArmorType, 1), (SmithSpec.HatType, 2), (SmithSpec.ShoesType, 3), (SmithSpec.RingType, 4),
            (SmithSpec.NecklaceType, 5), (SmithSpec.WingType, 7), (SmithSpec.CostumeType, 8),
        };

        /// <summary>Cánh, cải trang: server có <see cref="SmithMessages.FeatureWorn"/> là nhận; các ô khác cần thêm <see cref="SmithMessages.FeatureWornGear"/>.</summary>
        static bool WingOrCostume(int type) => type == SmithSpec.WingType || type == SmithSpec.CostumeType;

        /// <summary>Ô này là mã của món đang mặc, không phải ô túi.</summary>
        public static bool IsWorn(int slot) => slot >= Base;

        /// <summary>
        /// Mã gửi server và ô trang bị của client (<see cref="ItemSpec.EquipSlots"/>) của từng loại server nhận: cánh, cải trang, thêm vũ khí,
        /// áo, nón, giày, nhẫn, dây chuyền khi <paramref name="gear"/> (cờ <see cref="SmithMessages.FeatureWornGear"/>).
        /// </summary>
        public static IEnumerable<(int code, int kind)> Slots(bool gear)
        {
            foreach ((int type, int server) in Kinds)
                if (gear || WingOrCostume(type)) yield return (Base + server, ItemSpec.EquipSlots[type]);
        }

        /// <summary>Ô trang bị của client ứng với mã <paramref name="code"/> server nhận (<see cref="Slots"/>); −1 khi không phải.</summary>
        public static int Kind(int code, bool gear)
        {
            foreach ((int c, int kind) in Slots(gear))
                if (c == code) return kind;
            return -1;
        }

        /// <summary>
        /// Món ở ô <paramref name="slot"/>: ô túi, hay món đang mặc (<paramref name="equipped"/> theo ô trang bị của client) ở mã server nhận
        /// (<paramref name="gear"/> như <see cref="Slots"/>).
        /// </summary>
        public static ItemStack? At(int slot, IReadOnlyList<ItemStack?> bag, IReadOnlyList<ItemStack?> equipped, bool gear)
        {
            if (IsWorn(slot))
            {
                int kind = Kind(slot, gear);
                return kind >= 0 && kind < equipped.Count ? equipped[kind] : null;
            }
            return slot >= 0 && slot < bag.Count ? bag[slot] : null;
        }
    }
}
