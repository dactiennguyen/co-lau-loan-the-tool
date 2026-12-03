using Games.Core.Net;
using Games.Core.World;

namespace Games.UI.Screens
{
    // docs/app/events/06-map-mobs.md#chờ-qua-cổng
    public sealed partial class WorldScreen
    {
        GateWait _gateWait;

        GateWait Gate => _gateWait ??= new GateWait
        {
            OnGate = () => _view?.GateNear != null,
            Restored = () =>
            {
                _view?.Body?.DropKeyFlags();
                _view?.Body?.Stand();
            },
        };

        void EnterServerGate(MapPlace gate)
        {
            if (_view == null || gate == null) return;
            RemoteWorld remote = _remote;
            Gate.Enter(Root, () =>
            {
                if (_view.Body != null)
                    remote.FlushMove(_view.Feet.x, _view.Feet.y, (int)_view.Body.State, _view.Body.FacingRight, (long)(GameClock.UnscaledTimeAsDouble * 1000));
                return remote.UsePortal(gate.id);
            });
        }

        void TrackGate()
        {
            if (_view != null && _view.GateNear == null) _gateWait?.Left();
        }
    }
}
