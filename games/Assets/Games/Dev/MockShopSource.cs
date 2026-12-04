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
                    Slot = (uint)r.slot, ItemId = (uint)r.item, Name = ItemArt.Catalog?.Name(r.item) ?? "", Currency = r.currency, Price = (ulong)r.price,
                });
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
            long have = row.Currency == 1 ? s.Money.XuLock : row.Currency == 2 ? s.Money.Luong : s.Money.Xu;
            string money = row.Currency >= 0 && row.Currency < MoneyNames.Length ? MoneyNames[row.Currency] : "Xu";
            if (have < cost) return "Không đủ " + money + " để thực hiện";
            var it = new ItemStack { ItemId = (int)row.ItemId, Quantity = quantity, Locked = row.Currency == 1 };
            if (d != null && d.durability > 0) it.Durability = d.durability;
            if (!MockWorld.AddToBag(s, it)) return "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";
            if (row.Currency == 1) s.Money.XuLock -= cost;
            else if (row.Currency == 2) s.Money.Luong -= cost;
            else s.Money.Xu -= cost;
            return "Bạn vừa mua thành công! " + quantity + " " + (d?.name ?? row.Name);
        }
    }
}
