using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Items;
using Games.Core.Text;

namespace Games.Core.Shop
{
    /// <summary>
    /// Luật thuần của cửa hàng NPC (captures/evidence-shop-0212/README.md; luật server game-server/docs/rules/shops.md):
    /// <list type="bullet">
    /// <item>Dòng menu nào mở cửa hàng: server đặt tên cửa hàng = dòng menu đổi xuống dòng thành dấu cách, và trả "chức năng này
    /// chưa mở" nếu gửi NpcChoose cho dòng đó, nên client tự nhận dòng và gửi OpenShop.</item>
    /// <item>Bảng tên của cửa sổ: tên bảng của game gốc theo mã (<see cref="ShopSpec.Titles"/>).</item>
    /// <item>Bấm Mua (<c>sqhr.i17</c>; 1.2.0 <c>sqhw.i17</c>): dòng hết lượt tuần chỉ báo "Đã hết lượt mua tuần này"; món không
    /// chồng được mua 1 cái luôn; chồng được thì hỏi số lượng, tối đa <c>max(1, min(chồng, tiền ÷ giá))</c>
    /// (<c>com.g.e.sqhy.a(IIIIJ)</c>), dòng trả bằng vật phẩm thì <c>max(1, chồng)</c>, rồi cắt theo lượt tuần còn lại.</item>
    /// <item>Giới hạn tuần, vật phẩm trả (1.2.0 <c>com.mh.t.sqaa</c>): docs/app/hud-windows.md#cửa-hàng-lôi-đài-giới-hạn-tuần.</item>
    /// </list>
    /// </summary>
    public static class ShopRules
    {
        /// <summary>Mã cửa hàng theo dòng menu đã chuẩn hoá (chữ của server, <see cref="ServerTextSpec.Shop.MenuShops"/>).</summary>
        static IReadOnlyDictionary<string, int> Known => ServerTextSpec.Shop.MenuShops;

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
        public static int ShopId(string label, ShopList? known = null, bool prefix = false)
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
            if (tab.Id >= 0 && tab.Id < ShopSpec.Titles.Count) return ShopSpec.Titles[tab.Id];
            return string.IsNullOrEmpty(tab.Name) ? ShopSpec.DefaultTitle : Normalize(tab.Name);
        }

        /// <summary>Có mở hộp số lượng không (<c>com.g.e.sqhy.a(ZI)</c>: <c>sqfe.f &amp;&amp; chồng &gt; 1</c>, <c>sqfe.f</c> = 1).</summary>
        public static bool AsksQuantity(int stack) => stack > 1;

        /// <summary>
        /// Tiền đang có theo loại tiền của dòng (<c>sqhy.a(IJJJ)</c>; 1.2.0 <c>com.g.e.sqid.a(IJJJ)</c> 0x2e075c8): Xu, Xu khóa,
        /// Lượng; dòng trả bằng vật phẩm là số món đó trong túi (<paramref name="payItems"/>, <see cref="PayCount"/>; game gốc trả −1).
        /// </summary>
        public static long Money(ShopCurrency currency, long xu, long xuLock, long luong, long payItems = 0) => currency switch
        {
            ShopCurrency.Xu => xu,
            ShopCurrency.XuLock => xuLock,
            ShopCurrency.Luong => luong,
            ShopCurrency.Item => payItems,
            _ => 0,
        };

        /// <summary>
        /// Số món <paramref name="itemId"/> trong túi (<c>com.mh.t.sqaa.a(Array, I)J</c> 0x1f91154): cộng <c>max(1, số lượng)</c> của
        /// mọi ô cùng mã.
        /// </summary>
        public static long PayCount(IEnumerable<ItemStack> bag, int itemId)
        {
            long n = 0;
            if (bag == null || itemId <= 0) return 0;
            foreach (ItemStack it in bag)
                if (it != null && it.ItemId == itemId) n += Math.Max(1, it.Quantity);
            return n;
        }

        /// <summary>Số lượng tối đa của hộp số lượng (<c>sqhy.a(IIIIJ)</c>): <c>max(1, min(chồng, tiền ÷ giá))</c>.</summary>
        public static int MaxQuantity(int stack, ulong price, long money)
        {
            int cap = Math.Max(1, stack);
            if (price == 0) return cap;
            long can = money <= 0 ? 0 : (long)Math.Min((ulong)money / price, (ulong)int.MaxValue);
            return Math.Max(1, (int)Math.Min(cap, can));
        }

        /// <summary>
        /// Số lượng tối đa của hộp số lượng cho một dòng (<c>com.g.e.sqhw.i17</c> 0x2dfffc4): <c>com.g.e.sqid.a(IIIIJ)</c> 0x2e07918
        /// bỏ qua tiền khi dòng trả bằng vật phẩm (<c>sqt.e</c> ≥ 0: chỉ <c>max(1, chồng)</c>, server kiểm số vật phẩm), rồi
        /// <see cref="CapWeekly"/>.
        /// </summary>
        public static int MaxQuantity(ShopRow row, int stack, long money)
        {
            int n = row != null && row.Currency == ShopCurrency.Item ? Math.Max(1, stack) : MaxQuantity(stack, row?.Price ?? 0, money);
            return CapWeekly(n, row);
        }

        /// <summary>
        /// Món mua về bị khoá giao dịch nên ô vẽ ổ khoá: dòng Xu khóa (luật server game-server/docs/rules/shops.md) và dòng trả bằng
        /// vật phẩm. Game gốc vẽ ổ khoá theo cờ của món server gửi (<c>com.mh.t.sqt.a(Batch, x, y)</c> 0x1f72660: <c>x == 0 &amp;&amp;
        /// !g</c>); gói Shop của bản làm lại không có cờ đó, nên suy theo loại tiền, khớp ảnh máy shop5.png (ô Xu khóa) và
        /// cua-hang-loi-dai.png (mọi ô).
        /// </summary>
        public static bool BuysLocked(ShopRow row) => row != null && (row.Currency == ShopCurrency.XuLock || row.Currency == ShopCurrency.Item);

        /// <summary>Dòng có giới hạn tuần (<c>com.mh.t.sqaa.a(sqt)</c> 0x1f8d0fc: <c>A &gt; 0</c>).</summary>
        public static bool Weekly(ShopRow row) => row != null && row.Limit > 0;

        /// <summary>
        /// Hết lượt mua tuần này (<c>sqaa.b(sqt)</c> 0x1f8d434: <c>A &gt; 0 &amp;&amp; z ≤ 0</c>): bấm Mua chỉ báo
        /// <see cref="ShopSpec.WeeklyLimit"/> (<c>sqhw.i17</c>), ô tối đi.
        /// </summary>
        public static bool SoldOut(ShopRow row) => Weekly(row) && row.Left <= 0;

        /// <summary>Giới hạn số lượng theo lượt còn lại (<c>sqaa.a(I, sqt)</c> 0x1f8f960): <c>min(n, max(1, z))</c> khi có giới hạn.</summary>
        public static int CapWeekly(int n, ShopRow row) => Weekly(row) ? Math.Min(n, Math.Max(1, row.Left)) : n;

        /// <summary>Chữ góc dưới-phải của ô (<c>sqaa.c(sqt)</c> 0x1f8d8ec): "z/A", "Hết" khi z ≤ 0, null khi không giới hạn tuần.</summary>
        public static string CellText(ShopRow row)
        {
            if (!Weekly(row)) return null;
            return row.Left >= 1 ? row.Left + "/" + row.Limit : ShopSpec.SoldOut;
        }

        /// <summary>Dòng "Còn mua tuần này: z/A" của ô thông tin (<c>sqaa.d(sqt)</c> 0x1f8e998, z âm thành 0).</summary>
        public static string WeeklyLine(ShopRow row) => ShopSpec.WeeklyLeft + Math.Max(0, row.Left) + "/" + row.Limit;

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
        /// Các dòng của ô thông tin (<c>com.g.a.sql.a(Batch, sqq, x, y, w, h)</c>; 1.2.0 <c>com.g.a.sqm.a2</c> 0x28455bc), theo thứ tự
        /// trên ảnh máy (shop5.png thuốc, batu-shop-bought.png nón) và giả lập 1.2.0: tên; "Hệ:" (trang bị: icon hệ của người mua,
        /// server cho trang bị mang hệ người mua); "Yêu cầu cấp: N" (đỏ khi cấp nhân vật thấp hơn); "Độ bền: a/a"; lời mô tả; "Giá
        /// mua: N" + icon tiền; dòng có giới hạn tuần thêm "Còn mua tuần này: z/A" (<c>sqb.t</c> xanh đậm) và "Làm mới lượt mua: sáng
        /// thứ Hai" (<c>sqb.a</c> xám); "Đồ giành cho NAM/NỮ" (đỏ); dòng búa sửa (đỏ). Gói Shop không có chỉ số nên không có dòng chỉ
        /// số xanh.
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
            if (Weekly(row))
            {
                lines.Add(new ShopInfoLine(ShopLine.WeeklyLeft, WeeklyLine(row)));
                lines.Add(new ShopInfoLine(ShopLine.WeeklyReset, ShopSpec.WeeklyReset));
            }
            if (gear && d!.gender >= 0 && d.gender < ItemSpec.AnyGender)
                lines.Add(new ShopInfoLine(ShopLine.Gender, d.gender == 0 ? L.T("item.info.gender_male") : L.T("item.info.gender_female"), true));
            if (d != null && d.durability > 0) lines.Add(new ShopInfoLine(ShopLine.Repair, ItemSlotRules.RepairLine(d.hammers), true));
            return lines;
        }
    }

    public enum ShopLine { Name, Element, Level, Durability, Description, Price, WeeklyLeft, WeeklyReset, Gender, Repair }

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
