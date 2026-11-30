using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.World
{
    public struct PlayerMove
    {
        public int Id, X, Y, State;
        public bool FacingRight;
        public long TimeMs;
    }

    public struct PlayerPose
    {
        public float X, Y;
        public int State;
        public bool FacingRight, Moving;
    }

    public sealed class PlayerTrack
    {
        readonly List<PlayerMove> _keys = new List<PlayerMove>();

        public int Count => _keys.Count;

        public void Push(PlayerMove m)
        {
            int i = _keys.Count;
            while (i > 0 && _keys[i - 1].TimeMs > m.TimeMs) i--;
            _keys.Insert(i, m);
        }

        public PlayerPose Sample(long nowMs)
        {
            if (_keys.Count == 0) return default;
            long t = nowMs - PlayerTrackSpec.DelayMs;
            while (_keys.Count > 1 && _keys[1].TimeMs <= t) _keys.RemoveAt(0);
            PlayerMove a = _keys[0];
            if (_keys.Count == 1 || t <= a.TimeMs)
                return new PlayerPose { X = a.X, Y = a.Y, State = a.State, FacingRight = a.FacingRight };
            PlayerMove b = _keys[1];
            float k = b.TimeMs > a.TimeMs ? (t - a.TimeMs) / (float)(b.TimeMs - a.TimeMs) : 1;
            return new PlayerPose
            {
                X = a.X + (b.X - a.X) * k,
                Y = a.Y + (b.Y - a.Y) * k,
                State = a.State,
                FacingRight = a.FacingRight,
                Moving = true,
            };
        }

        public static int Motion(int state) => state switch
        {
            PlayerTrackSpec.Run => MotionSpec.RunMotion,
            PlayerTrackSpec.Slash => MotionSpec.SlashMotion,
            PlayerTrackSpec.Jump => MotionSpec.JumpMotion,
            PlayerTrackSpec.Fall => MotionSpec.FallMotion,
            PlayerTrackSpec.Land => MotionSpec.FallMotion,
            PlayerTrackSpec.Ladder => MotionSpec.LadderMotion,
            PlayerTrackSpec.LadderMove => MotionSpec.LadderMotion,
            _ => MotionSpec.StandMotion,
        };

        public static int[] Steps(int state) => state switch
        {
            PlayerTrackSpec.Run => MotionSpec.RunSteps,
            PlayerTrackSpec.Slash => MotionSpec.AttackSteps,
            PlayerTrackSpec.Jump => MotionSpec.JumpUp,
            PlayerTrackSpec.Fall => MotionSpec.FallDown,
            PlayerTrackSpec.Land => MotionSpec.Landing,
            PlayerTrackSpec.Ladder => MotionSpec.LadderHold,
            PlayerTrackSpec.LadderMove => MotionSpec.LadderHold,
            _ => MotionSpec.Stand,
        };

        public static bool Loops(int state) => state == PlayerTrackSpec.Stand || state == PlayerTrackSpec.Run;
    }
}
