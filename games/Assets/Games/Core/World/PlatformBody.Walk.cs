using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed partial class PlatformBody
    {
        void Walk(int dir, int vertical, bool jump)
        {
            if (Grounded)
            {
                if ((jump || vertical < 0) && TryGrabUp()) { _upUsed = true; return; }
                if (vertical > 0 && TryGrabDown()) return;
                if (jump && Is(HeadRow(), Col(X), TileSpec.Passable))
                {
                    _airH = 0;
                    _airV = JumpStrength;
                    Set(MoveState.Jump);
                    _upUsed = true;
                }
            }

            if (dir != 0)
            {
                if (Grounded) FacingRight = dir > 0;
                if (!BlockedAhead(dir, Grounded))
                {
                    X = Math.Max(PhysicsSpec.Width / 2, Math.Min(_width - PhysicsSpec.Width / 2, X + dir * RunSpeed));
                    if (Grounded) PushOutOfWall(dir);
                }
            }

            switch (State)
            {
                case MoveState.Stand:
                case MoveState.Run:
                case MoveState.Land:
                {
                    float? s = Surface(X, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap) ?? Surface(X - Inset, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap) ?? Surface(X + Inset, Y - PhysicsSpec.Snap, Y + PhysicsSpec.Snap);
                    if (s.HasValue)
                    {
                        Y = s.Value;
                        if (State != MoveState.Land || StateTicks + 1 >= PhysicsSpec.LandTicks) Set(dir != 0 ? MoveState.Run : MoveState.Stand);
                    }
                    else StartFall();
                    break;
                }
                case MoveState.Jump:
                {
                    int old = _airH;
                    _airH += _airV;
                    Y = Math.Max(PhysicsSpec.Height, Y - (Server(_airH) - Server(old)));
                    _airV -= PhysicsSpec.GravityUp;
                    if (_airV <= 0 || !Is(HeadRow(), Col(X), TileSpec.Passable)) StartFall();
                    break;
                }
                case MoveState.Fall:
                {
                    Y += Server(_airV);
                    _airV = Math.Min(_airV + PhysicsSpec.GravityDown, JumpStrength);
                    if (!TryLand()) ClampBottom();
                    break;
                }
            }
        }

        const float Inset = PhysicsSpec.Width / 2 - PhysicsSpec.GroundInset;

        void StartFall()
        {
            if (State != MoveState.Fall) _airV = PhysicsSpec.FallStart;
            Set(MoveState.Fall);
        }

        bool TryLand()
        {
            float left = X - PhysicsSpec.Width / 2, right = X + PhysicsSpec.Width / 2;
            int rowF = Row(Y);
            int rowP = Row(Y - Server(JumpStrength));
            float? land = null;
            if (Is(rowF, Col(right), TileSpec.SlopeUp)) land = (rowF + 1) * MapSpec.ClientTile - Mod(right);
            else if (Is(rowF, Col(left), TileSpec.SlopeDown)) land = rowF * MapSpec.ClientTile + Mod(left);
            else if (rowP != rowF && (Is(rowF, Col(left + Server(PhysicsSpec.GroundProbe)), TileSpec.Ground) || Is(rowF, Col(right - Server(PhysicsSpec.GroundProbe)), TileSpec.Ground))) land = rowF * MapSpec.ClientTile;
            if (!land.HasValue) return false;
            Y = land.Value;
            Set(MoveState.Land);
            return true;
        }
    }
}
