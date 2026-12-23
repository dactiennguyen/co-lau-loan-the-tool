using Games.Core.Map;
using Games.Core.Snow;

namespace Games.UI.Screens
{
    // Sự kiện Noel (docs/app/hud-windows.md#sự-kiện-noel): NPC của sự kiện đứng trên bản đồ theo SnowInfo; chọn dòng của NPC thì server gửi
    // SnowInfo có thẻ để mở cửa sổ, rồi NpcClose.
    public sealed partial class WorldScreen
    {
        RemoteSnow _snow;
        bool _snowDirty;
        SnowInfo _snowPlaced;
        MapView _snowPlacedOn;

        /// <summary>Sự kiện đang giữ; <see cref="SnowInfo.Off"/> khi không có hay Offline.</summary>
        internal SnowInfo SnowNow => _snow != null ? _snow.Info : SnowInfo.Off;

        void AttachSnow(RemoteSnow snow)
        {
            if (_snow == snow) return;
            if (_snow != null)
            {
                _snow.Changed -= MarkSnow;
                _snow.Opened -= OnSnowOpen;
            }
            _snow = snow;
            _hud.SnowHandler = snow != null ? new RemoteSnowHandler(snow) : null;
            if (_snow == null) return;
            _snow.Changed += MarkSnow;
            _snow.Opened += OnSnowOpen;
            _snowDirty = true; // gói lúc vào game tới trước khi màn bản đồ nghe
        }

        void MarkSnow() => _snowDirty = true;

        void OnSnowOpen(SnowTab tab)
        {
            ApplySnow();
            string name = tab switch
            {
                SnowTab.Craft => "snow-craft",
                SnowTab.Boxes => "snow-boxes",
                SnowTab.Build => "snow-build",
                _ => null,
            };
            if (name != null) WorldElder.OpenFromNpc(_view?.Entities, _hud.Open, name);
        }

        void ApplySnow()
        {
            if (_snow == null) return;
            // Gói Map và SnowInfo tới trước sau tuỳ lúc: đặt lại NPC khi một trong hai đổi.
            if (_view != null && (_snowPlaced != _snow.Info || _snowPlacedOn != _view))
            {
                (_snowPlaced, _snowPlacedOn) = (_snow.Info, _view);
                _view.SetEventNpc(EventNpc(_snow.Info, _view.Map.id), _snow.Info.Npc.MobGap);
            }
            if (!_snowDirty) return;
            _snowDirty = false;
            _hud.State.Snow = _snow.Info;
            _hud.State.SnowLimits = _snow.Limits;
            _hud.State.SnowRanking = _snow.Ranking;
            _hud.SnowUpdated();
        }

        /// <summary>Chỗ của NPC sự kiện khi nó đứng ở bản đồ <paramref name="map"/>, null khi không.</summary>
        internal static MapPlace EventNpc(SnowInfo i, int map) =>
            i.State == SnowState.Off || i.Npc.Map != map ? null : new MapPlace { type = MapPlace.Npc, id = i.Npc.Id, name = i.Npc.Name, x = i.Npc.X, y = i.Npc.Y };
    }
}
