using System;
using Games.Core.Common;
using Games.Core.Mail;
using Games.Core.Shop;
using Games.Core.Text;

namespace Games.UI.Screens
{
    // Chế độ Online (bước 6): Hòm thư và Chợ trời của server. Gói tới thì đánh dấu, mỗi khung hình đổ vào HUD một lần rồi vẽ lại
    // cửa sổ đang mở; câu báo (thư mới, mua được, gửi thư được) tới lúc màn ẩn (trong trận) thì hiện khi màn hiện lại.
    sealed class WorldMailMarket
    {
        RemoteMailMarket _mailMarket;
        bool _mailMarketDirty;

        public WorldMailMarket(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        internal void Attach(RemoteMailMarket mm)
        {
            if (_mailMarket == mm) return;
            if (_mailMarket != null) _mailMarket.Changed -= MarkMailMarket;
            _mailMarket = mm;
            Host._hud.MailHandler = mm;
            Host._hud.MarketHandler = mm;
            if (_mailMarket == null) return;
            _mailMarket.Changed += MarkMailMarket;
            _mailMarketDirty = true;
        }

        /// <summary>Nút Chợ trời, Bán vật phẩm, Đang bán của NPC trên bản đồ vừa mở (cả Offline lẫn Online).</summary>
        internal void Hook()
        {
            if (Host._view?.Entities != null) AttachMenu(Host._view.Entities, Host._hud.ShowMarket);
        }

        /// <summary>
        /// Bắt các nút chợ trước <see cref="MapEntityLayer.PickOverride"/> đang có: hộp thoại đóng, <paramref name="open"/> mở cửa sổ ở đúng tab.
        /// Không gửi NpcChoose vì server trả "chức năng này chưa mở" cho các nút này (game-server/docs/rules/npc-menu.md); cửa sổ tự gửi
        /// MarketOpen như nút Chợ trời trong menu.
        /// </summary>
        internal static void AttachMenu(MapEntityLayer e, Action<int> open)
        {
            Func<uint, string, bool?> inner = e.PickOverride;
            e.PickOverride = (npc, label) =>
            {
                int tab = ServerTextSpec.Market.MenuTabs.IndexOf(ShopRules.Normalize(label));
                if (tab < 0) return inner?.Invoke(npc, label);
                open(tab);
                return false;
            };
        }

        void MarkMailMarket() => _mailMarketDirty = true;

        /// <summary>Đổ thư, chợ của server vào HUD khi có gói mới (hay <paramref name="force"/>: nguồn giả vừa đổ dữ liệu mẫu).</summary>
        internal void Apply(bool force)
        {
            if (_mailMarket == null) return;
            WorldHud hud = Host._hud;
            HudState s = hud.State;
            foreach (MailHeader h in _mailMarket.Mail.TakeArrived()) Host.ToastText(MailMarketText.NewMail(h.Title));
            foreach (string text in _mailMarket.Market.TakeSaid()) Host.ToastText(text);
            foreach ((bool sent, string text) in _mailMarket.Mail.TakeSendResults())
            {
                // Không gửi được: server gửi thêm Notice cùng lời (đã hiện); được: không có Notice nên client báo.
                if (!sent) continue;
                Host.ToastText(text);
                s.Mail.ClearForm();
                _mailMarket.Mail.RequestSent();
            }
            if (_mailMarketDirty || force)
            {
                _mailMarketDirty = false;
                _mailMarket.Apply(s);
                hud.MailMarketUpdated();
            }
            hud.RetryMailMarket();
        }
    }
}
