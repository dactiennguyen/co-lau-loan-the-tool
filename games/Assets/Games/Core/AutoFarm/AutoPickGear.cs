using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
    /// <summary>Lọc thêm trang bị trong ô "Đồ" của Cài đặt › NHẶT ĐỒ: theo đồ nam, đồ nữ và phẩm chất (phần thêm của bản làm lại). Món không có phẩm
    /// chất, món dùng chung hai giới hay món bảng vật phẩm không có thì không bị lọc.</summary>
    public static class AutoPickGear
    {
        /// <summary>Thứ tự ô trong cửa sổ; bit của mặt nạ <c>auto_pick_qualities</c> là số phẩm chất trên gói tin, đừng đổi.</summary>
        public static readonly IReadOnlyList<Quality> Order = new[] { Quality.Common, Quality.Rare, Quality.Precious, Quality.Epic };

        public static int Bit(Quality q) => 1 << (int)q;

        /// <summary>Nhẫn Luyện Ngục luôn được nhặt: hầu hết rơi ở phẩm chất Thường nhưng là đồ ghép và đồ mặc khi vào Luyện Ngục, không phải đồ rác.</summary>
        public static bool AllowsQuality(int mask, ItemDef? item, Quality quality) =>
            item == null || SmithBench.IsHellRing(item.id) || !ItemSlotRules.HasQuality(item.type, quality) || (mask & Bit(quality)) != 0;

        /// <summary>Hai ô "Đồ nam", "Đồ nữ": bit của mặt nạ <c>auto_pick_genders</c> là giới trong bảng vật phẩm (0 nam, 1 nữ), đừng đổi.</summary>
        public const int Male = 0, Female = 1;

        public static int GenderBit(int gender) => 1 << gender;

        public static bool AllowsGender(int mask, ItemDef? item) =>
            item == null || item.gender < 0 || item.gender >= ItemSpec.AnyGender || (mask & GenderBit(item.gender)) != 0;
    }
}
