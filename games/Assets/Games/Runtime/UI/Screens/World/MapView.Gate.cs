using System;
using Games.Core.Specs;
using Games.Core.World;

namespace Games.UI.Screens
{
    // docs/app/events/06-map-mobs.md#qua-cổng
    sealed partial class MapView
    {
        public MapEntityLayer.GateSpot GateNear { get; private set; }
        public event Action<MapPlace> GateEntered;

        void FindGate()
        {
            if (Body == null || Entities == null) return;
            float left = Body.X - PhysicsSpec.Width / 2, top = Body.Y - PhysicsSpec.Height;
            if (GateNear != null && !PortalPlacement.Touches(GateNear.Record, left, top)) GateNear = null;
            if (GateNear != null) return;
            foreach (MapEntityLayer.GateSpot g in Entities.GateSpots)
                if (PortalPlacement.Touches(g.Record, left, top)) { GateNear = g; return; }
        }

        public bool GateKey(int key) =>
            GateNear != null && Body != null
            && PortalPlacement.EntersByKey(GateNear.Place.type, GateNear.Dir, key, Body.X - PhysicsSpec.Width / 2, GateNear.Left, GateNear.Width)
            && EnterGate();

        public bool EnterGate()
        {
            if (GateNear == null) return false;
            GateEntered?.Invoke(GateNear.Place);
            return true;
        }
    }
}
