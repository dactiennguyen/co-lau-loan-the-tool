namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Hòm thư của server (chế độ Online, bước 6); null: Offline, chạy trên dữ liệu giả (<see cref="OfflineMailMarket"/>).</summary>
        public IHudMail MailHandler;

        /// <summary>Chợ trời của server (chế độ Online, bước 6); null: Offline.</summary>
        public IHudMarket MarketHandler;

        internal IHudMail Mail => MailHandler ?? OfflineMail;
        internal IHudMarket Market => MarketHandler ?? OfflineMail;

        OfflineMailMarket _offlineMail;
        OfflineMailMarket OfflineMail => _offlineMail ??= new OfflineMailMarket(() => WorldSource);

        /// <summary>Thư, chợ, túi hay tiền trong <see cref="State"/> vừa đổi vì gói server: vẽ lại chấm Thư và cửa sổ Hòm thư /
        /// Chợ trời đang mở (đang có hộp hỏi, bảng chi tiết hay đang gõ thì để tới khi xong, <see cref="RetryMailMarket"/>).</summary>
        public void MailMarketUpdated()
        {
            Refresh();
            _windows.RefreshMailMarket();
        }

        /// <summary>Mỗi khung hình: vẽ lại cửa sổ Hòm thư / Chợ trời đã hoãn.</summary>
        public void RetryMailMarket() => _windows.RetryMailMarket();
    }
}
