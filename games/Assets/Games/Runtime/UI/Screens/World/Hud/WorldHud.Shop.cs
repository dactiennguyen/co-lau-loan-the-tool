using Games.Core.Shop;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>
        /// Mở (hay vẽ lại với gói mới) cửa sổ cửa hàng NPC <c>com.g.e.sqhr</c> với cửa hàng <paramref name="tab"/> của
        /// <paramref name="list"/>; <paramref name="pick"/>: dòng chọn sẵn (−1: chưa chọn, hiện "Chọn vật phẩm…").
        /// </summary>
        public void ShowShop(ShopList list, int tab, ShopBuy buy, int pick = -1) => _windows.Shop(list, tab, buy, pick);

        /// <summary>Mã cửa hàng đang mở; −1 khi cửa sổ cửa hàng đóng.</summary>
        public int OpenShopId => _windows.ShopOpen;

        /// <summary>Mã NPC của cửa hàng đang mở; 0 khi đóng.</summary>
        public uint ShopNpc => _windows.ShopNpc;
    }
}
