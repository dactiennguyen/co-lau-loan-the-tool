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
        /// của Hoàn Linh Dược (chưa có ảnh máy).
        /// </summary>
        public static readonly string[] ShopScreens = { "shop-6", "shop-6-pick", "shop-1-pick", "shop-6-ask" };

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
            uint npc = shop == 0 || shop == 6 || shop == 7 || shop == 8 ? 106u : 103u;
            ShopList list = MockShopSource.List(npc);
            if (list == null) throw new ArgumentException("Không có cửa hàng giả cho NPC " + npc);
            hud.ShowShop(list, shop, (t, r, q) => null, pick || ask ? 0 : -1);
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
