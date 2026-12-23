using System;
using Games.Core.Snow;
using Games.UI.Screens;

namespace Games
{
    /// <summary>Cửa sổ Sự kiện Noel ở chế độ Online: lệnh gửi qua <see cref="RemoteSnow"/>.</summary>
    public sealed class RemoteSnowHandler : ISnowHandler
    {
        readonly RemoteSnow _snow;

        public RemoteSnowHandler(RemoteSnow snow) => _snow = snow ?? throw new ArgumentNullException(nameof(snow));

        public bool Waiting => _snow.Waiting;

        static string Sent(bool ok) => ok ? "" : RemoteWorldSource.Lost;

        public string Craft(uint item, int quantity) => Sent(_snow.Craft(item, quantity));
        public string Free() => Sent(_snow.Free());
        public string Buy(int quantity) => Sent(_snow.Buy(quantity));
        public string Build(int quantity) => Sent(_snow.Build(quantity));
        public string Claim(SnowTrack track, uint id) => Sent(_snow.Claim(track, id));
        public string AskRanking() => Sent(_snow.AskRanking());
    }
}
