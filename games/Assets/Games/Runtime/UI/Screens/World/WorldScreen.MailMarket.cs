using Games.Core.Net;
using Games.Core.World;

namespace Games.UI.Screens
{
    // Chế độ Online (bước 6): Hòm thư và Chợ trời của server. Gói tới thì đánh dấu, mỗi khung hình đổ vào HUD một lần rồi vẽ lại
    // cửa sổ đang mở; câu báo (thư mới, mua được, gửi thư được) tới lúc màn ẩn (trong trận) thì hiện khi màn hiện lại.
    public sealed partial class WorldScreen
    {
        RemoteMailMarket _mailMarket;
        bool _mailMarketDirty;

        void AttachMailMarket(RemoteMailMarket mm)
        {
            if (_mailMarket == mm) return;
            if (_mailMarket != null) _mailMarket.Changed -= MarkMailMarket;
            _mailMarket = mm;
            _hud.MailHandler = mm;
            _hud.MarketHandler = mm;
            if (_mailMarket == null) return;
            _mailMarket.Changed += MarkMailMarket;
            _mailMarketDirty = true;
        }

        void MarkMailMarket() => _mailMarketDirty = true;

        /// <summary>Đổ thư, chợ của server vào HUD khi có gói mới (hay <paramref name="force"/>: nguồn giả vừa đổ dữ liệu mẫu).</summary>
        void ApplyMailMarket(bool force = false)
        {
            if (_mailMarket == null) return;
            HudState s = _hud.State;
            foreach (MailHeader h in _mailMarket.Mail.TakeArrived()) Toast(MailMarketText.NewMail(h.Title));
            foreach (string text in _mailMarket.Market.TakeSaid()) Toast(text);
            foreach ((bool sent, string text) in _mailMarket.Mail.TakeSendResults())
            {
                // Không gửi được: server gửi thêm Notice cùng lời (đã hiện); được: không có Notice nên client báo.
                if (!sent) continue;
                Toast(text);
                s.ClearMailForm();
                _mailMarket.Mail.RequestSent();
            }
            if (_mailMarketDirty || force)
            {
                _mailMarketDirty = false;
                _mailMarket.Apply(s);
                _hud.MailMarketUpdated();
            }
            _hud.RetryMailMarket();
        }
    }
}
