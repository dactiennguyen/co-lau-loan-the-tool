using System;
using System.Collections.Generic;
using System.Globalization;

namespace Games.Core.Items
{
    /// <summary>
    /// Một món trong bảng vật phẩm của game (file <c>it1</c>, docs/app/events/13-drops-items.md#bảng-vật-phẩm; repo:
    /// data/items.json). Bảng chỉ có phần chung của món; chỉ số, hệ, cường hoá, phẩm chất, độ bền nằm trong từng bản ghi vật
    /// phẩm (<see cref="ItemStack"/>).
    /// </summary>
    public sealed class ItemDef
    {
        public int id, type, icon = -1, graphic = -1, elementBits, level = 1, gender = 2, stack = 1, durability;
        public string name = "", description = "";

        /// <summary>Mặc được (nón, áo, vũ khí, nhẫn, cánh, thú cưng/Huyết Châu, danh hiệu, giày, dây chuyền).</summary>
        public bool IsEquipment => ItemCatalog.EquipKind(type) >= 0;
        public bool Stackable => stack > 1;
    }

    /// <summary>
    /// Một bản ghi vật phẩm (túi đồ, ô trang bị, thư, chợ): như bản ghi trong <c>s2c/9</c>, <c>s2c/1187</c>
    /// (docs/app/events/12-skills-items.md#bản-ghi-vật-phẩm): mã, số lượng, độ bền (-1: không có), hệ (1 Hỏa, 2 Lôi, 4 Thủy;
    /// 0 không có), cường hoá (<c>field0</c>), khoá giao dịch (<c>field1</c> = 0), phẩm chất (<c>field4</c>), các dòng chỉ số.
    /// </summary>
    public sealed class ItemStack
    {
        public int itemId, quantity = 1, durability = -1, element, plus, quality;
        public bool locked;
        /// <summary>Các dòng chỉ số (mã chỉ số it0, giá trị).</summary>
        public List<KeyValuePair<int, int>> stats = new List<KeyValuePair<int, int>>();

        public ItemStack Clone()
        {
            var c = (ItemStack)MemberwiseClone();
            c.stats = new List<KeyValuePair<int, int>>(stats);
            return c;
        }

        public ItemStack Stat(int stat, int value)
        {
            stats.Add(new KeyValuePair<int, int>(stat, value));
            return this;
        }
    }

    /// <summary>Đọc <c>Resources/ItemCatalog.txt</c> (src/cli/export-item-art.ts): dòng <c>S</c> là mẫu chỉ số, dòng <c>I</c> là một món.</summary>
    public sealed class ItemCatalog
    {
        /// <summary>Tên phẩm chất theo <c>field4</c> (chuỗi "Thường", "Hiếm", "Quý", "Sử Thi" trong .so; com.mh.s.sqm "Phẩm chất: ").</summary>
        public static readonly string[] QualityNames = { "Thường", "Hiếm", "Quý", "Sử Thi" };

        /// <summary>Tên loại (data/items.json <c>types</c>).</summary>
        public static string TypeName(int type)
        {
            switch (type)
            {
                case 0: return "Nón";
                case 1: return "Áo";
                case 2: return "Vũ khí";
                case 3: return "Nhẫn";
                case 4: return "Cánh";
                case 5: return "Thú cưng";
                case 7: return "Danh hiệu";
                case 8: return "Giày";
                case 9: return "Dây chuyền";
                case 10: return "Đá nâng cấp";
                case 20: return "Bình";
                case 21: return "Búa";
                case 23: return "Tăng Kinh Nghiệm";
                case 24: return "Tẩy điểm";
                case 29: return "Trứng, bảo rương";
                default: return "Vật phẩm";
            }
        }

        /// <summary>
        /// Ô trang bị trong cửa sổ Bản thân theo loại món, tính bằng chỉ số ảnh chờ (equip_slot_placeholders: 0 nón, 1 áo, 2 tóc,
        /// 3 huy hiệu, 4 vũ khí, 5 nhẫn, 6 cánh, 7 thú, 8 giày, 9 dây chuyền). -1: không mặc được.
        /// Theo <c>com.g.h.sqp</c> (clinit 0x30a4538): ô thứ i (cột trái 0–4 rồi cột phải 5–9) giữ món loại <c>a[i]</c> =
        /// {0, 1, 8, 6, 7, 2, 3, 9, 4, 5} và vẽ ảnh chờ <c>h[i]</c> = {0, 1, 8, 2, 3, 4, 5, 9, 6, 7}; nên loại t → ảnh chờ h[a⁻¹(t)]:
        /// danh hiệu (7) nằm ô 4, ảnh chờ huy hiệu (3); loại 6 (không món nào trong bảng) là ô tóc. [Đo code]
        /// </summary>
        public static int EquipKind(int type)
        {
            switch (type)
            {
                case 0: return 0;
                case 1: return 1;
                case 2: return 4;
                case 3: return 5;
                case 4: return 6;
                case 5: return 7;
                case 7: return 3;
                case 8: return 8;
                case 9: return 9;
                default: return -1;
            }
        }

        readonly Dictionary<int, ItemDef> items = new Dictionary<int, ItemDef>();
        readonly Dictionary<int, string> statFormats = new Dictionary<int, string>();

        public int Count => items.Count;
        public IEnumerable<ItemDef> All => items.Values;

        public ItemDef Get(int id) => items.TryGetValue(id, out ItemDef d) ? d : null;

        public string Name(int id) => Get(id)?.name ?? "Vật phẩm " + id;

        /// <summary>
        /// Một dòng chỉ số theo mẫu it0, như com.mh.s.sqj.a() vẽ trong bảng chi tiết: <c>"# phòng thủ"</c> → <c>"+ 7 phòng thủ"</c>,
        /// <c>"#% chí mạng"</c> → <c>"+ 3% chí mạng"</c>: <c>com.mh.s.sqj.a()</c> (0x1ed4f60) thay "#" bằng "+ " + số, số âm "- " + |số|. [Đo code]
        /// </summary>
        public string StatText(int stat, int value)
        {
            string number = (value >= 0 ? "+ " : "- ") + Math.Abs(value).ToString(CultureInfo.InvariantCulture);
            if (!statFormats.TryGetValue(stat, out string f) || string.IsNullOrEmpty(f)) return number + " (chỉ số " + stat + ")";
            int at = f.IndexOf('#');
            return at < 0 ? number + " " + f : f.Substring(0, at) + number + f.Substring(at + 1);
        }

        public static ItemCatalog Parse(string text)
        {
            var c = new ItemCatalog();
            if (string.IsNullOrEmpty(text)) return c;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split('\t');
                if (p[0] == "S" && p.Length >= 3 && int.TryParse(p[1], out int stat)) c.statFormats[stat] = p[2];
                else if (p[0] == "I" && p.Length >= 12)
                {
                    int N(int i) => int.Parse(p[i], CultureInfo.InvariantCulture);
                    var d = new ItemDef
                    {
                        id = N(1), type = N(2), icon = N(3), graphic = N(4), elementBits = N(5), level = N(6), gender = N(7),
                        stack = N(8), durability = N(9), name = p[10], description = p[11].Replace("\\n", "\n"),
                    };
                    c.items[d.id] = d;
                }
                else throw new FormatException("Dòng bảng vật phẩm sai: " + line);
            }
            return c;
        }
    }
}
