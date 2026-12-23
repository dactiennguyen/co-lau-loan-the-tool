using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Craft;

namespace Games.UI.Screens
{
    /// <summary>Chế tạo trên HUD: dịch vụ đang dùng (server, hay nguồn giả theo <see cref="WorldHud.State"/>) và mở cửa sổ Chế tạo.
    /// <see cref="WorldHud"/> giữ một đối tượng và chuyển tiếp <c>CraftServer</c>, <c>CraftCharacter</c>, <c>Craft</c>, <c>OpenCraft</c>.</summary>
    sealed class WorldHudCraft
    {
        internal WorldHudCraft(WorldHud host) => Host = host;

        WorldHud Host { get; }

        /// <summary>Chế tạo của server (Online); null: nguồn giả <see cref="OfflineMocks.Craft"/> trên túi của HUD.</summary>
        internal ICraftService Server;

        /// <summary>Nhân vật đang chơi (cấp, giới tính cho nguồn giả Offline).</summary>
        internal Func<CharacterRecord> Character;

        ICraftService _offline;
        HudState _offlineFor;

        /// <summary>Chế tạo đang dùng: server, hay nguồn giả của <see cref="WorldHud.State"/> hiện tại; null khi không có (bản build Offline).</summary>
        internal ICraftService Service
        {
            get
            {
                if (Server != null) return Server;
                if (_offline == null || !ReferenceEquals(_offlineFor, Host.State))
                {
                    _offline = Host.Mocks?.Craft?.Invoke(Host.State, Character ?? (() => null));
                    _offlineFor = Host.State;
                }
                return _offline;
            }
        }

        /// <summary>Mở cửa sổ Chế tạo của một nút menu (công thức của cửa sổ đó).</summary>
        internal void Open(CraftKind kind, IEnumerable<CraftRecipe> recipes)
        {
            ICraftService service = Service;
            if (service == null)
            {
                UiKit.Toast(Host._root, WorldHud.NotConnected);
                return;
            }
            Host._windows.Craft(new CraftBench(kind, recipes), service);
        }
    }
}
