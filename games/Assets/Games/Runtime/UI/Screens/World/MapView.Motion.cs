using Games.Core.Pet;
using Games.Core.Players;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed partial class MapView
    {
        readonly PetSmoothing _heroSmooth = new PetSmoothing(), _cameraSmooth = new PetSmoothing();

        public PlayerRoster Roster { get; }

        public bool HeroFlies => Body != null && Body.Flying;

        public Vector2 DrawnFeet
        {
            get
            {
                if (Body == null) return Feet;
                return Feet + Offset(_heroSmooth, Feet);
            }
        }

        // docs/app/checklist/verify-07-08-09.md#sửa-sau-xác-minh-vòng-3
        void WorldTick()
        {
            SelectTick();
            Entities?.Tick();
            TickDrops();
            TickBubbles();
        }

        void HeroStepped()
        {
            Feet = new Vector2(Body.X, Body.Y);
            _heroSmooth.Record(Mathf.RoundToInt(Body.PrevX), Mathf.RoundToInt(Body.PrevY), Body.Steps);
            Vector2 before = CameraFor(new Vector2(Body.PrevX, Body.PrevY));
            _cameraSmooth.Record(Mathf.RoundToInt(before.x), Mathf.RoundToInt(before.y), Body.Steps);
            CheckAttackHit();
            FindGate();
            Players?.HeroStepped(Feet, (int)Body.State, Body.FacingRight);
        }

        Vector2 SmoothCamera(Vector2 raw) => Body == null ? raw : raw + Offset(_cameraSmooth, raw);

        Vector2 Offset(PetSmoothing s, Vector2 current)
        {
            int x = Mathf.RoundToInt(current.x), y = Mathf.RoundToInt(current.y);
            return new Vector2(s.X(x, Body.Alpha, Body.Steps) - x, s.Y(y, Body.Alpha, Body.Steps) - y);
        }
    }
}
