using Games.Core.Art;
using Games.Core.Pet;
using Games.Core.Players;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed partial class MapView
    {
        readonly PetSmoothing _heroSmooth = new PetSmoothing(), _cameraSmooth = new PetSmoothing();
        readonly WingBob _heroBob = new WingBob();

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

        /// <summary>Chỗ vẽ hình nhân vật (thân, cánh, tên): chân đã làm mượt cộng độ nhún khi có cánh.</summary>
        // docs/app/character-sprites.md#nhún-khi-có-cánh
        public Vector2 DrawnBody => DrawnFeet + new Vector2(0, _heroBob.Offset);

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
            _heroBob.Tick(Body.Flying, Body.State);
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
