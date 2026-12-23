using Games.Core.Items;
using Games.Core.Shop;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa hàng NPC (bước 3 của docs/remake/client-server-plan.md; captures/evidence-shop-0212/README.md). Server trả "chức năng
    /// này chưa mở" cho NpcChoose của dòng cửa hàng, nên bấm dòng đó thì client gửi OpenShop (Online) hay mở cửa hàng giả
    /// (Offline); gói Shop mở cửa sổ ở đúng cửa hàng đã bấm.
    /// </summary>
    sealed class WorldShop
    {
        RemoteShop _shop;
        int _shopWant = -1;
        uint _shopWantNpc;

        public WorldShop(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        internal void Attach(RemoteShop shop)
        {
            if (_shop == shop) return;
            if (_shop != null) _shop.Received -= OnShop;
            _shop = shop;
            _shopWant = -1;
            if (_shop == null) return;
            _shop.Received += OnShop;
            ShopList missed = _shop.TakeShop();
            if (missed != null) OnShop(missed);
        }

        /// <summary>Gắn việc nhận dòng cửa hàng vào hộp thoại NPC của bản đồ vừa mở (cả Offline lẫn Online).</summary>
        internal void Hook()
        {
            if (Host._view?.Entities != null) Host._view.Entities.PickOverride = PickShop;
        }

        /// <summary>Dòng menu <paramref name="label"/> của NPC <paramref name="npc"/> có phải cửa hàng không; phải thì mở.</summary>
        bool? PickShop(uint npc, string label)
        {
            if (Host._remote != null)
            {
                if (_shop == null) return null;
                ShopList known = _shop.Last != null && _shop.Last.Npc == npc ? _shop.Last : null;
                int id = ShopRules.ShopId(label, known);
                if (id < 0) return null;
                _shopWant = id;
                _shopWantNpc = npc;
                if (_shop.Open(npc)) return true; // hộp chờ tới gói Shop hay Notice (đứng xa NPC)
                _shopWant = -1;
                Host.ToastText(RemoteWorldSource.Lost);
                return false;
            }
            IShopSource offline = Host.Mocks?.Shop;
            ShopList list = offline?.Shops(npc);
            if (list == null) return null;
            int tab = ShopRules.ShopId(label, list, true);
            if (tab < 0) return null;
            HudState s = Host._hud.State;
            Host._hud.ShowShop(list, tab, (t, r, q) => offline.Buy(s, t, r, q));
            return false;
        }

        /// <summary>
        /// Gói Shop: tắt hộp chờ; mở cửa hàng vừa bấm, hay vẽ lại cửa hàng đang mở (server gửi lại sau "Cửa hàng vừa cập nhật, hãy
        /// mở lại"). Gói không ai chờ thì bỏ.
        /// </summary>
        void OnShop(ShopList list)
        {
            NpcDialog.Replied();
            WorldHud hud = Host._hud;
            int tab = _shopWant >= 0 && _shopWantNpc == list.Npc ? _shopWant : hud.ShopNpc == list.Npc ? hud.OpenShopId : -1;
            _shopWant = -1;
            if (tab < 0) return;
            RemoteShop shop = _shop;
            uint npc = list.Npc;
            hud.ShowShop(ForClient(list), tab, (t, r, q) => shop != null && shop.Buy(npc, t.Id, r.Slot, q) ? null : RemoteWorldSource.Lost);
        }

        /// <summary>Bản sao của gói Shop với mã vật phẩm của client (<see cref="ServerItemIds.ClientItemId"/>); ô, mã cửa hàng giữ nguyên để gửi Buy.</summary>
        static ShopList ForClient(ShopList list)
        {
            var copy = new ShopList { Npc = list.Npc, NpcName = list.NpcName };
            foreach (ShopTab t in list.Shops)
            {
                uint pay = t.PayItem == 0 ? 0 : (uint)ServerItemIds.ClientItemId(t.PayItem);
                var tab = new ShopTab { Id = t.Id, Name = t.Name, PayItem = pay, Weekly = t.Weekly };
                foreach (ShopRow r in t.Rows)
                    tab.Rows.Add(new ShopRow
                    {
                        Slot = r.Slot, ItemId = (uint)ServerItemIds.ClientItemId(r.ItemId), Name = r.Name, Currency = r.Currency, Price = r.Price,
                        SellPrice = r.SellPrice, Left = r.Left, Limit = r.Limit,
                    });
                copy.Shops.Add(tab);
            }
            return copy;
        }
    }
}
