using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Snow;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        /// <summary>Sự kiện Noel (docs/app/hud-windows.md#sự-kiện-noel); <see cref="SnowInfo.Off"/> khi không có sự kiện.</summary>
        public SnowInfo Snow = SnowInfo.Off;

        /// <summary>Giới hạn chế cả đợt của các loại hộp có giới hạn.</summary>
        public IReadOnlyList<SnowLimit> SnowLimits = new SnowLimit[0];

        /// <summary>Bảng xếp hạng Người Tuyết lần hỏi gần nhất; null khi chưa có.</summary>
        public SnowRanking SnowRanking;

        /// <summary>Số món mã server <paramref name="item"/> trong túi, gộp mọi chồng (khoá và không khoá).</summary>
        public long Carried(uint item)
        {
            int id = ServerItemIds.ClientItemId(item);
            long n = 0;
            foreach (ItemStack it in Items.Bag)
                if (it != null && it.ItemId == id) n += it.Quantity;
            return n;
        }

        /// <summary>Tiền theo mã của gói tin: 0 Xu, 1 Xu khóa, 2 Ken.</summary>
        public long Purse(int currency) => currency == 2 ? Money.Luong : currency == 1 ? Money.XuLock : Money.Xu;
    }
}
