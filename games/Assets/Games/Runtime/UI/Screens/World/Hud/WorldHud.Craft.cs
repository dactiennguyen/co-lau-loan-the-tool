using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.World;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Chế tạo của server (Online); null: nguồn giả <see cref="CraftSource.Offline"/> trên túi của HUD.</summary>
        public ICraftService CraftServer;

        /// <summary>Nhân vật đang chơi (cấp, giới tính cho nguồn giả Offline).</summary>
        public Func<CharacterRecord> CraftCharacter;

        ICraftService _offlineCraft;
        HudState _offlineCraftFor;

        /// <summary>Chế tạo đang dùng: server, hay nguồn giả của <see cref="State"/> hiện tại; null khi không có (bản build Offline).</summary>
        public ICraftService Craft
        {
            get
            {
                if (CraftServer != null) return CraftServer;
                if (_offlineCraft == null || !ReferenceEquals(_offlineCraftFor, State))
                {
                    _offlineCraft = CraftSource.Offline?.Invoke(State, CraftCharacter ?? (() => null));
                    _offlineCraftFor = State;
                }
                return _offlineCraft;
            }
        }

        /// <summary>Số món mã <paramref name="id"/> trong túi.</summary>
        public long CountInBag(uint id)
        {
            long n = 0;
            foreach (ItemStack it in State.BagItems)
                if (it != null && it.ItemId == id) n += Math.Max(1, it.Quantity);
            return n;
        }

        /// <summary>Mở cửa sổ Chế tạo của một nút menu (công thức của cửa sổ đó).</summary>
        public void OpenCraft(CraftKind kind, IEnumerable<CraftRecipe> recipes)
        {
            ICraftService service = Craft;
            if (service == null)
            {
                UiKit.Toast(_root, NotConnected);
                return;
            }
            _windows.Craft(new CraftBench(kind, recipes), service);
        }

        /// <summary>Đổi Băng Tâm ngay (nút Đổi 1 bình / 5 bình / hết = 0), không cửa sổ: lời báo của server hiện qua Notice.</summary>
        public void CraftNow(int recipe, int times)
        {
            ICraftService service = Craft;
            if (service == null)
            {
                UiKit.Toast(_root, NotConnected);
                return;
            }
            bool offline = !(service is RemoteCraft);
            void Say(string text) => UiKit.Toast(_root, text);
            void Done(CraftResultRow _) => Refresh();
            if (offline)
            {
                service.Said += Say;
                service.Refused += Say;
                service.Crafted += Done;
            }
            if (!service.Craft(recipe, times)) UiKit.Toast(_root, RemoteWorldSource.Lost);
            if (offline)
            {
                service.Said -= Say;
                service.Refused -= Say;
                service.Crafted -= Done;
            }
        }

        /// <summary>Lời báo của menu Chế tạo (toast trên HUD).</summary>
        public void CraftToast(string text) => UiKit.Toast(_root, text);

        /// <summary>Cửa sổ Chế tạo đang mở (mock, test); null khi không mở.</summary>
        internal CraftBench CraftBench => _windows.CraftBench;
    }
}
