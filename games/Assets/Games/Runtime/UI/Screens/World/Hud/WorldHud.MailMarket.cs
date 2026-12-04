namespace Games.UI.Screens
{
    /// <summary>Hòm thư và Chợ trời của HUD: dịch vụ của server (Online) hay bộ giả trên dữ liệu của <see cref="WorldHud.WorldSource"/>
    /// (Offline). <see cref="WorldHud"/> giữ một đối tượng và chuyển tiếp <c>MailHandler</c>, <c>MarketHandler</c>, <c>Mail</c>, <c>Market</c>.</summary>
    sealed class WorldHudMailMarket
    {
        internal WorldHudMailMarket(WorldHud host) => Host = host;

        WorldHud Host { get; }

        /// <summary>Hòm thư của server (chế độ Online, bước 6); null: Offline, chạy trên dữ liệu giả (<see cref="OfflineMailMarket"/>).</summary>
        internal IHudMail MailHandler;

        /// <summary>Chợ trời của server (chế độ Online, bước 6); null: Offline.</summary>
        internal IHudMarket MarketHandler;

        internal IHudMail Mail => MailHandler ?? Offline;
        internal IHudMarket Market => MarketHandler ?? Offline;

        OfflineMailMarket _offline;
        OfflineMailMarket Offline => _offline ??= new OfflineMailMarket(() => Host.WorldSource);
    }
}
