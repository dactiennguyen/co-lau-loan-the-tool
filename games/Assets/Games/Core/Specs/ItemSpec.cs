using System.Collections.Generic;

namespace Games.Core.Specs
{
    // docs/app/events/13-drops-items.md#bảng-vật-phẩm-it1
    public static class ItemSpec
    {
        public const int AnyGender = 2;
        public static readonly string[] QualityNames = { "Thường", "Hiếm", "Quý", "Sử Thi" };

        public const string DefaultTypeName = "Vật phẩm";
        public static readonly Dictionary<int, string> TypeNames = new Dictionary<int, string>
        {
            [0] = "Nón",
            [1] = "Áo",
            [2] = "Vũ khí",
            [3] = "Nhẫn",
            [4] = "Cánh",
            [5] = "Thú cưng",
            [7] = "Danh hiệu",
            [8] = "Giày",
            [9] = "Dây chuyền",
            [10] = "Đá nâng cấp",
            [20] = "Bình",
            [21] = "Búa",
            [23] = "Tăng Kinh Nghiệm",
            [24] = "Tẩy điểm",
            [29] = "Trứng, bảo rương",
        };

        public static readonly Dictionary<int, int> EquipSlots = new Dictionary<int, int>
        {
            [0] = 0,
            [1] = 1,
            [2] = 4,
            [3] = 5,
            [4] = 6,
            [5] = 7,
            [7] = 3,
            [8] = 8,
            [9] = 9,
        };
    }
}
