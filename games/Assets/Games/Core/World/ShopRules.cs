using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Specs;

namespace Games.Core.World
{
    /// <summary>
    /// Luật thuần của cửa hàng NPC (captures/evidence-shop-0212/README.md; luật server game-server/docs/rules/shops.md):
    /// <list type="bullet">
    /// <item>Dòng menu nào mở cửa hàng: server đặt tên cửa hàng = dòng menu đổi xuống dòng thành dấu cách, và trả "chức năng này
    /// chưa mở" nếu gửi NpcChoose cho dòng đó, nên client tự nhận dòng và gửi OpenShop.</item>
    /// <item>Bảng tên của cửa sổ: tên bảng của game gốc theo mã (<see cref="ShopSpec.Titles"/>).</item>
    /// <item>Bấm Mua (<c>sqhr.i17</c>): món không chồng được mua 1 cái luôn; chồng được thì hỏi số lượng, tối đa
    /// <c>max(1, min(chồng, tiền ÷ giá))</c> (<c>com.g.e.sqhy.a(IIIIJ)</c>).</item>
    /// </list>
    /// </summary>
    public static class ShopRules
    {
        /// <summary>Mã cửa hàng theo dòng menu đã chuẩn hoá của Lái Buôn (106) và Bà Tư Hạnh (103), như <c>[[shop]]</c> của world.toml.</summary>
        static readonly Dictionary<string, int> Known = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Vũ khí [Xu]"] = 0, ["Vũ khí [Xu khóa]"] = 7, ["Dược phẩm"] = 6, ["Cửa hàng [Lượng]"] = 8,
            ["Nón Nam [Xu]"] = 1, ["Nón Nữ [Xu]"] = 2, ["Giáp Nam [Xu]"] = 3, ["Giáp Nữ [Xu]"] = 4, ["Nhẫn [Xu]"] = 5,
            ["Nón Nam [Xu khóa]"] = 9, ["Nón Nữ [Xu khóa]"] = 10, ["Giáp Nam [Xu khóa]"] = 11, ["Giáp Nữ [Xu khóa]"] = 12, ["Nhẫn [Xu khóa]"] = 13,
            // Open beta (đo 03/12, docs/app/events/15-shops.md): dòng "Nhẫn" đổi tên "Trang sức" (thêm Dây chuyền); giữ tên cũ
            // cho server chưa cập nhật.
            ["Trang sức [Xu]"] = 5, ["Trang sức [Xu khóa]"] = 13,
        };

        /// <summary>Dòng menu thành tên cửa hàng: xuống dòng thành dấu cách, gộp dấu cách, cắt hai đầu.</summary>
        public static string Normalize(string label)
        {
            if (string.IsNullOrEmpty(label)) return "";
            string s = label.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Trim();
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            return s;
        }

        /// <summary>
        /// Mã cửa hàng của dòng menu; −1 nếu dòng không mở cửa hàng. <paramref name="known"/>: gói Shop đã nhận của NPC này (cửa
        /// hàng admin thêm, cửa hàng 65535 của bộ mẫu) để nhận cả tên không có trong bảng. <paramref name="prefix"/>: nhận cả dòng
        /// là đầu tên cửa hàng ("Vũ khí" → "Vũ khí [Xu]"), cho menu Offline chỉ có một tầng.
        /// </summary>
        public static int ShopId(string label, ShopList known = null, bool prefix = false)
        {
            string name = Normalize(label);
            if (name.Length == 0) return -1;
            if (known != null)
                foreach (ShopTab t in known.Shops)
                    if (Normalize(t.Name) == name) return t.Id;
            if (Known.TryGetValue(name, out int id)) return id;
            if (prefix && known != null)
                foreach (ShopTab t in known.Shops)
                    if (Normalize(t.Name).StartsWith(name + " ", StringComparison.Ordinal)) return t.Id;
            return -1;
        }

        /// <summary>Bảng tên của cửa sổ: tên của game gốc với mã 0–13, không thì tên server gửi.</summary>
        public static string Title(ShopTab tab)
        {
            if (tab == null) return ShopSpec.DefaultTitle;
            if (tab.Id >= 0 && tab.Id < ShopSpec.Titles.Length) return ShopSpec.Titles[tab.Id];
            return string.IsNullOrEmpty(tab.Name) ? ShopSpec.DefaultTitle : Normalize(tab.Name);
        }

        /// <summary>Có mở hộp số lượng không (<c>com.g.e.sqhy.a(ZI)</c>: <c>sqfe.f &amp;&amp; chồng &gt; 1</c>, <c>sqfe.f</c> = 1).</summary>
        public static bool AsksQuantity(int stack) => stack > 1;

        /// <summary>Tiền đang có theo loại tiền của dòng (<c>sqhy.a(IJJJ)</c>): 0 Xu, 1 Xu khóa, 2 Lượng; loại khác 0.</summary>
        public static long Money(int currency, long xu, long xuLock, long luong) => currency switch
        {
            0 => xu,
            1 => xuLock,
            2 => luong,
            _ => 0,
        };

        /// <summary>Số lượng tối đa của hộp số lượng (<c>sqhy.a(IIIIJ)</c>): <c>max(1, min(chồng, tiền ÷ giá))</c>.</summary>
        public static int MaxQuantity(int stack, ulong price, long money)
        {
            int cap = Math.Max(1, stack);
            if (price == 0) return cap;
            long can = money <= 0 ? 0 : (long)Math.Min((ulong)money / price, (ulong)int.MaxValue);
            return Math.Max(1, (int)Math.Min(cap, can));
        }

        /// <summary>Chữ của ô số lượng thành số hợp lệ 1..<paramref name="max"/>; sai thì null (hộp hiện "Số lượng không chính xác!").</summary>
        public static int? ParseQuantity(string text, int max)
        {
            if (!int.TryParse((text ?? "").Trim(), out int n)) return null;
            if (n < 1 || n > Math.Max(1, max)) return null;
            return n;
        }

        /// <summary>Tổng tiền của <paramref name="quantity"/> món (dòng "Tổng: N" của <c>com.g.e.sqij</c>).</summary>
        public static ulong Total(ulong price, int quantity) => price * (ulong)Math.Max(0, quantity);

        /// <summary>Số nhóm nghìn bằng dấu chấm (<c>com.mh.sqaa.a(J, '.')</c>): 9550206 → "9.550.206".</summary>
        public static string Dots(ulong v) => v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');

        /// <summary>
        /// Các dòng của ô thông tin (<c>com.g.a.sql.a(Batch, sqq, x, y, w, h)</c>), theo thứ tự trên ảnh máy (shop5.png thuốc,
        /// batu-shop-bought.png nón): tên; "Hệ:" (trang bị: icon hệ của người mua, server cho trang bị mang hệ người mua); "Yêu cầu
        /// cấp: N" (đỏ khi cấp nhân vật thấp hơn); "Độ bền: a/a"; lời mô tả; "Giá mua: N" + icon tiền; "Đồ giành cho NAM/NỮ" (đỏ);
        /// dòng búa sửa (đỏ). Gói Shop không có chỉ số nên không có dòng chỉ số xanh; "Làm mới lượt mua" chỉ có với cửa hàng giới
        /// hạn tuần, server không có.
        /// </summary>
        public static List<ShopInfoLine> Info(ItemDef d, ShopRow row, int playerLevel)
        {
            var lines = new List<ShopInfoLine>();
            string name = d != null && d.name.Length > 0 ? d.name : row?.Name ?? "";
            lines.Add(new ShopInfoLine(ShopLine.Name, name));
            if (row == null) return lines;
            bool gear = d != null && d.IsEquipment;
            if (gear) lines.Add(new ShopInfoLine(ShopLine.Element, ShopSpec.Element));
            int level = d?.level ?? 1;
            lines.Add(new ShopInfoLine(ShopLine.Level, ShopSpec.Level + level, playerLevel < level));
            if (d != null && d.durability > 0) lines.Add(new ShopInfoLine(ShopLine.Durability, ShopSpec.Durability + d.durability + "/" + d.durability));
            if (d != null && d.description.Length > 0) lines.Add(new ShopInfoLine(ShopLine.Description, d.description));
            lines.Add(new ShopInfoLine(ShopLine.Price, ShopSpec.Price + Dots(row.Price)));
            if (gear && d.gender >= 0 && d.gender < ItemSpec.AnyGender)
                lines.Add(new ShopInfoLine(ShopLine.Gender, d.gender == 0 ? "Đồ giành cho NAM" : "Đồ giành cho NỮ", true));
            if (d != null && d.durability > 0) lines.Add(new ShopInfoLine(ShopLine.Repair, ItemSlotRules.RepairLine(d.hammers), true));
            return lines;
        }
    }

    public enum ShopLine { Name, Element, Level, Durability, Description, Price, Gender, Repair }

    /// <summary>Một dòng của ô thông tin cửa hàng; <see cref="Red"/>: chữ đỏ.</summary>
    public readonly struct ShopInfoLine
    {
        public readonly ShopLine Kind;
        public readonly string Text;
        public readonly bool Red;

        public ShopInfoLine(ShopLine kind, string text, bool red = false)
        {
            Kind = kind;
            Text = text ?? "";
            Red = red;
        }
    }
}
