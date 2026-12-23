using System;

namespace Games.Core.Map
{
    // docs/app/events/06-map-mobs.md#nhịp-đổi-trạng-thái
    public sealed partial class PlatformBody
    {
        int _dirBits;

        static int Bit(int dir) => dir < 0 ? PhysicsSpec.DirLeft : PhysicsSpec.DirRight;

        void Walk(int dir, int vertical)
        {
            switch (State)
            {
                case MoveState.Stand: StandTick(dir, vertical); break;
                case MoveState.Run: RunTick(dir, vertical); break;
                case MoveState.Land: LandTick(dir); break;
                case MoveState.Jump: JumpTick(dir); break;
                case MoveState.Fall: FallTick(dir); break;
            }
        }

        // docs/app/events/06-map-mobs.md#giữ-lên-lúc-chạm-đất
        bool StartFromGround(int vertical)
        {
            if (vertical < 0 && TryGrabUp()) return true;
            if (vertical > 0 && TryGrabDown()) return true;
            if ((JumpBuffer <= 0 && vertical >= 0) || !Is(HeadRow(), Col(X), TileSpec.Passable)) return false;
            _airH = 0;
            _airV = JumpStrength;
            Set(MoveState.Jump);
            ConsumeUp();
            return true;
        }

        // docs/app/events/06-map-mobs.md#cờ-phím
        void ConsumeUp()
        {
            _keys[PhysicsSpec.Keys.Up] = false;
            JumpBuffer = 0;
        }

        void StandTick(int dir, int vertical)
        {
            if (StartFromGround(vertical)) return;
            if (dir != 0)
            {
                FacingRight = dir > 0;
                _dirBits = Bit(dir);
                Set(MoveState.Run);
                return;
            }
            float? s = Ground();
            if (s.HasValue) Y = s.Value;
            else StartFall();
        }

        void RunTick(int dir, int vertical)
        {
            if (vertical < 0 && StopAtLadder()) return;
            if (dir == 0)
            {
                ConsumeUp();
                Set(MoveState.Stand);
                return;
            }
            FacingRight = dir > 0;
            if (Turn(dir))
            {
                ConsumeUp();
                return;
            }
            float? s = Ground();
            if (!s.HasValue)
            {
                ConsumeUp();
                StartFall();
                return;
            }
            if (StartFromGround(vertical)) return;
            Y = s.Value;
            StepX(dir, true);
            s = Ground();
            if (s.HasValue) Y = s.Value;
        }

        void LandTick(int dir)
        {
            float? s = Ground();
            if (!s.HasValue)
            {
                StartFall();
                return;
            }
            Y = s.Value;
            if (StateTicks + 1 < PhysicsSpec.LandTicks) return;
            if (dir == 0)
            {
                Set(MoveState.Stand);
                return;
            }
            FacingRight = dir > 0;
            _dirBits = Bit(dir);
            Set(MoveState.Run);
        }

        void JumpTick(int dir)
        {
            int old = _airH;
            _airH += _airV;
            Y = Math.Max(PhysicsSpec.Height, Y - (Server(_airH) - Server(old)));
            _airV -= PhysicsSpec.GravityUp;
            if (_airV <= 0)
            {
                StartFall();
                return;
            }
            // docs/app/events/06-map-mobs.md#đụng-trần
            if (!Is(HeadRow(), Col(X), TileSpec.Passable)) StartFall();
            AirStep(dir);
        }

        void FallTick(int dir)
        {
            Y += Server(_airV);
            _airV = Math.Min(_airV + PhysicsSpec.GravityDown, JumpStrength);
            int land = Landing();
            if (land != Landed) ClampBottom();
            if (land == Airborne) AirStep(dir);
        }

        bool Turn(int dir)
        {
            int bit = Bit(dir);
            if (_dirBits == bit) return false;
            _dirBits = bit;
            return true;
        }

        // docs/app/events/06-map-mobs.md (sqlp.k): trên không bấm hướng khác k thì tick đó chỉ đổi k, tức quay mặt, không bước.
        void AirStep(int dir)
        {
            if (dir == 0) return;
            if (Turn(dir))
            {
                FacingRight = dir > 0;
                return;
            }
            StepX(dir, false);
        }

        void StepX(int dir, bool grounded)
        {
            if (BlockedAhead(dir, grounded)) return;
            X = Math.Max(PhysicsSpec.Width / 2, Math.Min(_width - PhysicsSpec.Width / 2, X + dir * RunSpeed));
            if (grounded) PushOutOfWall(dir);
        }

        float? Ground() =>
            Surface(X, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap)
            ?? Surface(X - Inset, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap)
            ?? Surface(X + Inset, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap);

        const float Inset = PhysicsSpec.Width / 2 - PhysicsSpec.GroundInset;

        void StartFall()
        {
            if (State != MoveState.Fall) _airV = PhysicsSpec.FallStart;
            Set(MoveState.Fall);
        }

        const int Airborne = 0, Landed = 1, Held = 2;

        int Landing()
        {
            float left = X - PhysicsSpec.Width / 2, right = X + PhysicsSpec.Width / 2;
            int rowF = Row(Y);
            int rowP = Row(Y - Server(JumpStrength));
            float land;
            if (Is(rowF, Col(right), TileSpec.SlopeUp)) land = (rowF + 1) * MapSpec.ClientTile - Mod(right);
            else if (Is(rowF, Col(left), TileSpec.SlopeDown)) land = rowF * MapSpec.ClientTile + Mod(left);
            else if (Is(rowF, Col(left + Server(PhysicsSpec.GroundProbe)), TileSpec.Ground) || Is(rowF, Col(right - Server(PhysicsSpec.GroundProbe)), TileSpec.Ground))
            {
                if (rowP == rowF) return Held;
                land = rowF * MapSpec.ClientTile;
            }
            else return Airborne;
            Y = land;
            Set(MoveState.Land);
            LandSound();
            return Landed;
        }
    }
}
