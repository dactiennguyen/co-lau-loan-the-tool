using System.Collections.Generic;

namespace Games.Core.Items
{
    // docs/app/events/13-drops-items.md#bảng-vật-phẩm-it1
    public static class ItemSpec
    {
        public const int AnyGender = 2;

        /// <summary>Đá cấp 1…12: <c>com.mh.sqx.a(I)Z</c> 0x1efce78 đúng với mã 411–422.</summary>
        public const int StoneFirst = 411, StoneLast = 422;

        // docs/app/hud-windows.md#biểu-tượng-hệ-trong-bảng-vật-phẩm
        public const int ElementCellShift = 1;

        // docs/app/hud-windows.md#phẩm-chất-của-món
        public static class Quality
        {
            public const Common.Quality Max = Common.Quality.Epic;
            public static readonly IReadOnlyList<string> Names = new string[] { "Thường", "Hiếm", "Quý", "Sử Thi" };
            public static readonly IReadOnlyCollection<int> Types = new HashSet<int> { 0, 1, 2, 3, 8, 9 };
        }

        // docs/app/inventory.md#dòng-bộ-đồ-comgasqeb
        public static class Set
        {
            public const int Need = 4, Need2 = 6;
            public const int SameElementBit = 1;
            public static readonly IReadOnlyCollection<int> Types = new HashSet<int> { 0, 1, 2, 3, 8, 9 };
            public const string Match = "Đúng hệ nhân vật: +", MatchEnd = "% chỉ số trang bị";
            public const string Header = "Bộ cùng hệ (", Slash = "/", Close = ")";
            public const string Full = "Đủ ", FullEnd = " món: ", FullMore = " món: thêm ";
            public const string Plus = "+", Attack = "% tấn công", AttackAnd = "% tấn công, +", Hp = "% sinh lực";
            public const string NamedOpen = " (", PartOpen = "(", PartClose = ") ", StatJoin = ", ";
            public const string SameElementOnly = "Chỉ tính món đúng hệ";
        }

        public const string DefaultTypeName = "Vật phẩm";
        public static readonly IReadOnlyDictionary<int, string> TypeNames = new Dictionary<int, string>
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

        public static readonly IReadOnlyDictionary<int, int> EquipSlots = new Dictionary<int, int>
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
