using System;
using System.Reflection;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Shop;
using Games.Dev;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Cửa hàng NPC (captures/evidence-shop-0212/README.md), so với captures/phone-0212: shop-6 = shop4.png (Vật Phẩm, chưa
        /// chọn), shop-6-pick = shop5.png (Hoàn Linh Dược), shop-1-pick = batu-shop-bought.png (Nón Lá), shop-6-ask = hộp số lượng
        /// của Hoàn Linh Dược (chưa có ảnh máy). shop-14 = captures/arena-2026-12-04/cua-hang-loi-dai.png (Cửa hàng Lôi Đài, chưa
        /// chọn, 0 Lệnh bài); shop-14-pick: chọn dòng 2/3, 12 Lệnh bài; shop-14-sold: chọn dòng hết lượt 0/1 (chưa có ảnh máy).
        /// </summary>
        public static readonly string[] ShopScreens = { "shop-6", "shop-6-pick", "shop-1-pick", "shop-6-ask", "shop-14", "shop-14-pick", "shop-14-sold", "shop-8-charm" };

        static async Task<bool> ShopAt(GameApp app, LocalAuthService auth, string name)
        {
            await HudAt(app, auth, "hud");
            WorldScreen screen = app.Get<WorldScreen>();
            const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Instance;
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", Any).GetValue(screen);
            HudState s = hud.State;
            s.Money.Xu = 5943; s.Money.XuLock = 9550206; s.Money.Luong = 0;
            app.Character.level = 121;
            string[] parts = name.Split('-');
            int shop = int.Parse(parts[1]);
            bool pick = Array.IndexOf(parts, "pick") >= 0, ask = Array.IndexOf(parts, "ask") >= 0;
            uint npc = shop == MockShopSource.ArenaShop ? MockShopSource.ArenaNpc : shop == 0 || shop == 6 || shop == 7 || shop == 8 ? 106u : 103u;
            bool sold = Array.IndexOf(parts, "sold") >= 0;
            if (shop == MockShopSource.ArenaShop)
            {
                s.Items.Bag.RemoveAll(it => it != null && it.ItemId == MockShopSource.ArenaToken);
                if (pick || sold) s.Items.Bag.Add(new Games.Core.Items.ItemStack { ItemId = MockShopSource.ArenaToken, Quantity = 12, Locked = true });
            }
            ShopList list = MockShopSource.List(npc);
            if (list == null) throw new ArgumentException("Không có cửa hàng giả cho NPC " + npc);
            bool charm = Array.IndexOf(parts, "charm") >= 0;
            if (charm)
            {
                // Ẩn Binh Phù 7, 30 ngày (731, 732): chủ game tự thêm vào Cửa hàng [Ken] trong admin, dữ liệu giả không có sẵn.
                s.Money.Luong = 120;
                ulong[] price = { 5, 15 };
                for (int i = 0; i < price.Length; i++)
                    list.Find(shop).Rows.Insert(i, new ShopRow
                    {
                        Slot = (uint)(9000 + i), ItemId = (uint)(731 + i), Name = Games.UI.ItemArt.Catalog.Name(731 + i), Currency = ShopCurrency.Luong, Price = price[i],
                    });
            }
            int row0 = sold ? list.Find(shop).Rows.FindIndex(r => ShopRules.SoldOut(r)) : pick || ask || charm ? 0 : -1;
            hud.ShowShop(list, shop, (t, r, q) => null, row0);
            if (ask)
            {
                object windows = typeof(WorldHud).GetField("_windows", Any).GetValue(hud);
                object shopWindow = windows.GetType().GetField("_shop", Any).GetValue(windows);
                ShopRow row = list.Find(shop).Rows[0];
                shopWindow.GetType().GetMethod("ShopAsk", Any).Invoke(shopWindow, new object[] { list.Find(shop), row, "Hoàn Linh Dược", 6 });
            }
            await Task.Yield();
            return true;
        }
    }
}
