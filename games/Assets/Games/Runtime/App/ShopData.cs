using Games.Core.Net;
using Games.UI.Screens;

namespace Games
{
    /// <summary>Cửa hàng NPC của chế độ Offline (dữ liệu giả); Online đi qua <see cref="RemoteShop"/>.</summary>
    public interface IShopSource
    {
        /// <summary>Các cửa hàng của NPC <paramref name="npc"/>, như gói Shop; null khi NPC không bán gì.</summary>
        ShopList Shops(uint npc);

        /// <summary>Mua <paramref name="quantity"/> món của dòng <paramref name="row"/>: trừ tiền, thêm vào túi; trả lời để hiện.</summary>
        string Buy(HudState s, ShopTab tab, ShopRow row, int quantity);
    }

    public static class ShopData
    {
        /// <summary>Cửa hàng giả của chế độ Offline (Games.Dev đăng ký); null thì Offline không mở cửa hàng.</summary>
        public static IShopSource Offline { get; set; }
    }
}
