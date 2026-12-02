using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed partial class PlatformBody
    {
        public int LadderDir = PhysicsSpec.DirUp;
        public bool Climbing;
        public int LadderMode, LadderFrame;
        public int LadderStep => LadderMode == 1 ? LadderFrame % LadderSpec.ClimbPoses + 1 : 0;
        int _leaveStep;

        void LadderAnim()
        {
            switch (State)
            {
                case MoveState.GrabLadder:
                    if (LadderFrame == LadderSpec.ClimbFrames - 1) Set(MoveState.Ladder);
                    LadderFrame = (LadderFrame + 1) % LadderSpec.ClimbFrames;
                    break;
                case MoveState.Ladder:
                    if (Climbing) LadderFrame = (LadderFrame + 1) % LadderSpec.ClimbFrames;
                    break;
                case MoveState.LeaveLadder:
                    LadderFrame = (LadderFrame + 1) % LadderSpec.HoldFrames;
                    break;
            }
        }

        bool LadderAtMid() => Is((int)Math.Floor((Y - PhysicsSpec.Height / 2) / MapSpec.ClientTile), Col(X), TileSpec.Ladder);

        // docs/app/events/06-map-mobs.md#cờ-phím
        void ReleaseSides()
        {
            _keys[PhysicsSpec.Keys.Right] = _keys[PhysicsSpec.Keys.Left] = false;
            JumpBuffer = 0;
        }

        bool TryGrabUp()
        {
            if (!LadderAtMid()) return false;
            X = CenterOn(Col(X));
            ReleaseSides();
            LadderDir = PhysicsSpec.DirUp;
            Set(MoveState.GrabLadder);
            return true;
        }

        bool StopAtLadder()
        {
            if (!LadderAtMid()) return false;
            X = CenterOn(Col(X));
            ReleaseSides();
            Set(MoveState.Stand);
            return true;
        }

        bool TryGrabDown()
        {
            int col = Col(X), row = (int)Math.Floor((Y + Server(PhysicsSpec.BelowProbe)) / MapSpec.ClientTile);
            if (!Is(row, col, TileSpec.Ladder)) return false;
            X = CenterOn(col);
            Y = row * MapSpec.ClientTile + PhysicsSpec.Height;
            LadderDir = PhysicsSpec.DirDown;
            Set(MoveState.GrabLadder);
            return true;
        }

        static float CenterOn(int col) => col * MapSpec.ClientTile + (int)(MapSpec.ClientTile - PhysicsSpec.Width) / 2 + PhysicsSpec.Width / 2;

        void OnLadderTick(int dir, int vertical)
        {
            int col = Col(X);
            Climbing = vertical != 0;
            if (vertical < 0)
            {
                if (LadderDir == PhysicsSpec.DirDown) LadderFrame = (LadderFrame + 1) % LadderSpec.ClimbFrames;
                LadderDir = PhysicsSpec.DirUp;
                Y -= RunSpeed;
                int upper = Row(Y - PhysicsSpec.Height + Server(LadderSpec.TopProbe));
                if (!Is(upper, col, TileSpec.Ladder))
                {
                    _leaveStep = (int)(Y - (upper + 1) * MapSpec.ClientTile) / LadderSpec.LeaveDivisor;
                    ClampTop();
                    Leave(dir);
                    return;
                }
                int feet = Row(Y), top = Row(Y - PhysicsSpec.Height);
                if (Is(top, col, TileSpec.Ladder) && Is(feet, col, TileSpec.Ground))
                {
                    _leaveStep = (int)(Y - (feet + 1) * MapSpec.ClientTile) / LadderSpec.LeaveDivisor;
                    Leave(dir);
                    return;
                }
            }
            else if (vertical > 0)
            {
                if (LadderDir == PhysicsSpec.DirUp) LadderFrame = (LadderFrame + LadderSpec.ClimbFrames - 1) % LadderSpec.ClimbFrames;
                LadderDir = PhysicsSpec.DirDown;
                Y += RunSpeed;
                int feet = Row(Y);
                if (!Is(feet, col, TileSpec.Ladder) || Is(feet, col, TileSpec.Ground))
                {
                    Y = feet * MapSpec.ClientTile;
                    _leaveStep = 0;
                    ClampBottom();
                    Leave(dir);
                    return;
                }
            }
            ClampTop();
            ClampBottom();
            if (dir != 0) StepOff(dir);
        }

        // docs/app/events/06-map-mobs.md#cờ-phím
        void Leave(int dir)
        {
            Set(MoveState.LeaveLadder);
            if (dir != 0) StepOff(dir);
        }

        // docs/app/events/06-map-mobs.md#cờ-phím
        void StepOff(int dir)
        {
            X = Math.Max(PhysicsSpec.Width / 2, Math.Min(_width - PhysicsSpec.Width / 2, X + dir * LadderSpec.StepOff));
            FacingRight = dir > 0;
            _keys[PhysicsSpec.Keys.Up] = _keys[PhysicsSpec.Keys.Down] = false;
            _dirBits = Bit(dir);
            StartFall();
        }

        // docs/app/events/06-map-mobs.md#cờ-phím
        void LeaveLadderTick()
        {
            if (LadderDir == PhysicsSpec.DirUp) Y -= _leaveStep;
            ClampTop();
            if (LadderFrame != LadderSpec.HoldFrames - 1) return;
            _leaveStep = 0;
            float top = Row(Y - PhysicsSpec.Height) * MapSpec.ClientTile;
            Y = top + PhysicsSpec.Height;
            Set(MoveState.Stand);
            ClearKeys();
            ClearKeyTable();
            if (!Is(Row(Y), Col(X), TileSpec.Ground)) StartFall();
        }
    }
}
