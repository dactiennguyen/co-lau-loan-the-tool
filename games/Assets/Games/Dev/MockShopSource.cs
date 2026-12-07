using System.Collections.Generic;
using Games.Core.Shop;
using Games.UI;
using Games.Core.Items;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    /// <summary>
    /// Cửa hàng giả của chế độ Offline: hàng của <see cref="MockShopsData"/> (sinh từ [[shop]] của world.toml), mua thì trừ tiền
    /// của HUD và thêm vào túi, với lời như server (game-server/docs/rules/shops.md).
    /// </summary>
    public sealed class MockShopSource : IShopSource
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.Shop = new MockShopSource();

        static readonly string[] MoneyNames = { "Xu", "Xu khóa", "Lượng" };

        /// <summary>Cửa hàng Lôi Đài giả (Đấu Trường xếp hạng đợt 2): NPC, mã cửa hàng, tên, vật phẩm trả (Lệnh bài Lôi Đài).</summary>
        public const uint ArenaNpc = 169;
        public const int ArenaShop = 14, ArenaToken = 716;
        const string ArenaName = "Cửa hàng Lôi Đài";

        /// <summary>
        /// Dòng của Cửa hàng Lôi Đài giả (ô, vật phẩm, giá Lệnh bài, giới hạn tuần) theo bảng của server; lượt còn lại giữ trong phiên
        /// Offline (<see cref="ArenaLeft"/>), mẫu có dòng 2/3 và một dòng 0/1 để thấy ô hết lượt.
        /// </summary>
        static readonly (uint slot, int item, long price, int limit, int left)[] ArenaRows =
        {
            (1000000003, 415, 3, 3, 2),
            (1000000012, 416, 10, 3, 3),
            (1000000004, 21, 10, 10, 10),
            (1000000005, 16, 20, 3, 2),
            (1000000008, 7, 36, 1, 0),
        };

        static readonly Dictionary<uint, int> ArenaLeft = new Dictionary<uint, int>();

        static ShopTab ArenaTab()
        {
            var tab = new ShopTab { Id = ArenaShop, Name = ArenaName, PayItem = ArenaToken, Weekly = true };
            foreach (var r in ArenaRows)
            {
                int left = ArenaLeft.TryGetValue(r.slot, out int l) ? l : r.left;
                tab.Rows.Add(new ShopRow
                {
                    Slot = r.slot, ItemId = (uint)r.item, Name = ItemArt.Catalog?.Name(r.item) ?? "", Currency = ShopCurrency.Item, Price = (ulong)r.price,
                    Left = left, Limit = r.limit,
                });
            }
            return tab;
        }

        /// <summary>Gói Shop giả của NPC theo thứ tự cửa hàng trong world.toml; null khi NPC không bán gì.</summary>
        public static ShopList List(uint npc)
        {
            ShopList list = null;
            foreach (var r in MockShopsData.Rows)
            {
                if (r.npc != npc) continue;
                list ??= new ShopList { Npc = npc };
                ShopTab tab = list.Find(r.shop);
                if (tab == null) list.Shops.Add(tab = new ShopTab { Id = r.shop, Name = r.name });
                tab.Rows.Add(new ShopRow
                {
                    Slot = (uint)r.slot, ItemId = (uint)r.item, Name = ItemArt.Catalog?.Name(r.item) ?? "", Currency = (ShopCurrency)r.currency, Price = (ulong)r.price,
                });
            }
            if (npc == ArenaNpc)
            {
                list ??= new ShopList { Npc = npc };
                list.Shops.Add(ArenaTab());
            }
            return list;
        }

        public ShopList Shops(uint npc) => List(npc);

        public string Buy(HudState s, ShopTab tab, ShopRow row, int quantity)
        {
            ItemDef d = ItemArt.Catalog?.Get((int)row.ItemId);
            int stack = d?.stack ?? 1;
            if (quantity < 1 || quantity > System.Math.Max(1, stack)) return "Số lượng không chính xác!";
            long cost = (long)row.Price * quantity;
            if (row.Currency == ShopCurrency.Item) return BuyWithItem(s, tab, row, d, quantity, cost);
            long have = row.Currency == ShopCurrency.XuLock ? s.Money.XuLock : row.Currency == ShopCurrency.Luong ? s.Money.Luong : s.Money.Xu;
            string money = (int)row.Currency < MoneyNames.Length ? MoneyNames[(int)row.Currency] : "Xu";
            if (have < cost) return "Không đủ " + money + " để thực hiện";
            var it = new ItemStack { ItemId = (int)row.ItemId, Quantity = quantity, Locked = row.Currency == ShopCurrency.XuLock };
            if (d != null && d.durability > 0) it.Durability = d.durability;
            if (!MockWorld.AddToBag(s, it)) return "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";
            if (row.Currency == ShopCurrency.XuLock) s.Money.XuLock -= cost;
            else if (row.Currency == ShopCurrency.Luong) s.Money.Luong -= cost;
            else s.Money.Xu -= cost;
            return "Bạn vừa mua thành công! " + quantity + " " + (d?.name ?? row.Name);
        }

        /// <summary>
        /// Mua bằng vật phẩm của cửa hàng (lời như server, game-server/docs/rules/arena.md): hết lượt tuần, vượt lượt còn lại, thiếu
        /// vật phẩm; mua được thì trừ vật phẩm trong túi, món về túi bị khoá, giảm lượt tuần.
        /// </summary>
        static string BuyWithItem(HudState s, ShopTab tab, ShopRow row, ItemDef d, int quantity, long cost)
        {
            string name = d?.name ?? row.Name;
            if (ShopRules.SoldOut(row)) return ShopSpec.WeeklyLimit;
            if (ShopRules.Weekly(row) && quantity > row.Left) return "Tuần này chỉ còn mua được " + row.Left + " " + name;
            int pay = (int)tab.PayItem;
            if (ShopRules.PayCount(s.Items.Bag, pay) < cost) return "Không đủ " + (ItemArt.Catalog?.Name(pay) ?? "vật phẩm") + " để thực hiện";
            var it = new ItemStack { ItemId = (int)row.ItemId, Quantity = quantity, Locked = true };
            if (d != null && d.durability > 0) it.Durability = d.durability;
            if (!MockWorld.AddToBag(s, it)) return "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";
            long rest = cost;
            for (int i = s.Items.Bag.Count - 1; i >= 0 && rest > 0; i--)
            {
                ItemStack b = s.Items.Bag[i];
                if (b == null || b.ItemId != pay) continue;
                long take = System.Math.Min(rest, b.Quantity);
                b.Quantity -= (int)take;
                rest -= take;
                if (b.Quantity <= 0) s.Items.Bag.RemoveAt(i);
            }
            if (ShopRules.Weekly(row)) ArenaLeft[row.Slot] = row.Left - quantity;
            return "Đã mua " + name;
        }
    }
}
