using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Items
{
    // docs/app/events/13-drops-items.md#bảng-vật-phẩm-it1
    public static class ItemSpec
    {
        public const int AnyGender = 2;

        /// <summary>Đá cấp 1…12: <c>com.mh.sqx.a(I)Z</c> 0x1efce78 đúng với mã 411–422.</summary>
        public const int StoneFirst = 411, StoneLast = 422;

        /// <summary>Da, Quặng, Gỗ, Linh Thạch Bậc 1…6.</summary>
        public const int TierMaterialFirst = 592, TierMaterialLast = 615;

        /// <summary>Kim Thạch, Huyết Thạch, Lông Vũ, Vuốt Quỷ, ba Linh Châu (Hỏa, Lôi, Thủy), Băng Tâm.</summary>
        public static readonly HashSet<int> OtherMaterials = new HashSet<int> { 9, 10, 13, 14, 18, 19, 20, 21 };

        /// <summary>Mã món tiền rơi trên đất (game-server wallet: <c>MONEY_XU</c>, <c>MONEY_XU_KHOA</c>, <c>MONEY_LUONG</c>).</summary>
        public const int Xu = 40, XuKhoa = 41, Luong = 42;

        /// <summary>
        /// Icon gần nghĩa cho đồ mẫu 1–4 của server (game gốc không có): hai bình lấy Hoàn Linh Dược, Kim Đan Dược; Kiếm gỗ lấy
        /// Kiếm Hào Kiệt; Áo vải lấy Áo Hào Kiệt. Admin dùng cùng bảng (<c>admin/vite.config.ts</c>, <c>SAMPLE_ICONS</c>).
        /// </summary>
        public static class SampleIcon
        {
            public const int HpPotion = 0, MpPotion = 1, WoodenSword = 115, ClothArmor = 79;
        }

        // docs/app/hud-windows.md#biểu-tượng-hệ-trong-bảng-vật-phẩm
        public const int ElementCellShift = 1;

        // docs/app/hud-windows.md#phẩm-chất-của-món
        public static class Quality
        {
            public const Common.Quality Max = Common.Quality.Epic;
            public static readonly IReadOnlyList<string> Names = new TextList(
                "item.quality.common", "item.quality.rare", "item.quality.precious", "item.quality.epic");
            public static readonly IReadOnlyCollection<int> Types = new HashSet<int> { 0, 1, 2, 3, 8, 9 };
        }

        // docs/app/inventory.md#dòng-bộ-đồ-comgasqeb
        public static class Set
        {
            public const int Need = 4, Need2 = 6;
            public const int SameElementBit = 1;
            public static readonly IReadOnlyCollection<int> Types = new HashSet<int> { 0, 1, 2, 3, 8, 9 };
            public static string Match => L.T("item.set.match");
            public static string MatchEnd => L.T("item.set.match_end");
            public static string Header => L.T("item.set.header");
            public const string Slash = "/", Close = ")";
            public static string Full => L.T("item.set.full");
            public static string FullEnd => L.T("item.set.full_end");
            public static string FullMore => L.T("item.set.full_more");
            public const string Plus = "+";
            public static string Attack => L.T("item.set.attack");
            public static string AttackAnd => L.T("item.set.attack_and");
            public static string Hp => L.T("item.set.hp");
            public const string NamedOpen = " (", PartOpen = "(", PartClose = ") ", StatJoin = ", ";
            public static string SameElementOnly => L.T("item.set.same_element_only");
        }

        public static string DefaultTypeName => L.T("item.type.default");
        public static readonly IReadOnlyDictionary<int, string> TypeNames = new TextMap
        {
            { 0, "item.type.hat" },
            { 1, "item.type.armor" },
            { 2, "item.type.weapon" },
            { 3, "item.type.ring" },
            { 4, "item.type.wings" },
            { 5, "item.type.pet" },
            { 6, "item.type.costume" },
            { 7, "item.type.title" },
            { 8, "item.type.shoes" },
            { 9, "item.type.necklace" },
            { 10, "item.type.stone" },
            { 20, "item.type.potion" },
            { 21, "item.type.hammer" },
            { 23, "item.type.exp" },
            { 24, "item.type.reset_points" },
            { 29, "item.type.egg" },
        };

        public static readonly IReadOnlyDictionary<int, int> EquipSlots = new Dictionary<int, int>
        {
            [0] = 0,
            [1] = 1,
            [2] = 4,
            [3] = 5,
            [4] = 6,
            [5] = 7,
            // Cải trang (loại 6, 1.2.1): ô J[6] của game gốc là ô thứ tư cột trái (ảnh chờ tóc, chỉ số 2), docs/app/hud-windows.md#ô-cải-trang.
            [6] = 2,
            [7] = 3,
            [8] = 8,
            [9] = 9,
        };
    }
}
