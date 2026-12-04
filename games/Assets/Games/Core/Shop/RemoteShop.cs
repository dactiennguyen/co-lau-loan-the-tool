using System;
using Games.Core.Net;

namespace Games.Core.Shop
{
    /// <summary>
    /// Cửa hàng NPC của chế độ Online (bước 3 của docs/remake/client-server-plan.md): gửi OpenShop 18, Buy 19, Sell 20; nhận
    /// Shop 22. Kết quả mua bán về bằng gói nhân vật (CharacterInfo, Bag/BagSlots) và Notice ("Bạn vừa mua thành công! …"),
    /// không có gói riêng. Gói Shop tới khi không ai nghe thì giữ lại cho <see cref="TakeShop"/>. Event chạy trên luồng gọi
    /// Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteShop
    {
        readonly Func<int, byte[], bool> _send;
        ShopList? _unclaimed;

        public RemoteShop(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteShop(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.Shop, f =>
            {
                ShopList list = ShopMessages.Shop(f.Payload);
                Last = list;
                if (Received != null) Received(list);
                else _unclaimed = list;
            });
        }

        /// <summary>Gói Shop gần nhất của phiên này; null khi chưa mở cửa hàng nào.</summary>
        public ShopList? Last { get; private set; }

        /// <summary>Server gửi các cửa hàng của một NPC (trả lời OpenShop, hay Buy khi admin vừa đổi giá).</summary>
        public event Action<ShopList>? Received;

        public bool Open(uint npc) => _send(Opcodes.C2S.OpenShop, ShopMessages.OpenShop(npc));

        public bool Buy(uint npc, int shop, uint slot, int quantity) => _send(Opcodes.C2S.Buy, ShopMessages.Buy(npc, shop, slot, quantity));

        public bool Sell(uint npc, int bagSlot, int quantity) => _send(Opcodes.C2S.Sell, ShopMessages.Sell(npc, bagSlot, quantity));

        /// <summary>Lấy và xoá gói Shop tới lúc chưa ai nghe; null nếu không có.</summary>
        public ShopList? TakeShop()
        {
            ShopList? v = _unclaimed;
            _unclaimed = null;
            return v;
        }

        /// <summary>Đăng xuất, mất kết nối: quên cửa hàng của phiên cũ.</summary>
        public void Reset()
        {
            _unclaimed = null;
            Last = null;
        }
    }
}
