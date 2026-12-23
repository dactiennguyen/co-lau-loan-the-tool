using Games.Core.Shop;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>Cửa sổ cửa hàng: gói Shop mới của cùng cửa hàng (sau khi mua) giữ dòng đang chọn, kể cả ô cửa hàng 0.</summary>
    public class ShopWindowTests
    {
        static ShopList List(params uint[] slots)
        {
            var tab = new ShopTab { Id = 6, Name = "Dược phẩm" };
            foreach (uint slot in slots)
                tab.Rows.Add(new ShopRow { Slot = slot, ItemId = 10002, Name = "Búa Sửa Chữa", Currency = ShopCurrency.XuLock, Price = 500 });
            var list = new ShopList { Npc = 106, NpcName = "Lái Buôn" };
            list.Shops.Add(tab);
            return list;
        }

        [Test]
        public void A_refreshed_shop_keeps_the_picked_row_even_at_slot_0()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // vẽ lại bằng Object.Destroy báo lỗi trong EditMode
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                ShopBuy buy = (t, r, q) => null;
                hud.ShowShop(List(0, 4), 6, buy, pick: 0);
                Assert.AreEqual(0, hud.Windows.ShopPicked);
                // Gói mới (sau khi mua), thứ tự dòng đổi: vẫn chọn dòng ô 0.
                hud.ShowShop(List(4, 0), 6, buy);
                Assert.AreEqual(1, hud.Windows.ShopPicked, "ô 0 là ô thật");
                hud.ShowShop(List(4, 0), 6, buy, pick: 0);
                hud.ShowShop(List(0, 4), 6, buy);
                Assert.AreEqual(1, hud.Windows.ShopPicked);
                // Mở cửa hàng khác: không giữ.
                var other = List(0, 4);
                other.Npc = 103;
                hud.ShowShop(other, 6, buy);
                Assert.AreEqual(-1, hud.Windows.ShopPicked);
            }
            finally
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
