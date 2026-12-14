using System.Collections.Generic;
using Games.Core.Art;

namespace Games.Core.Players
{
    public struct PlayerMove
    {
        public int Id, X, Y, State;
        public bool FacingRight;
        public long TimeMs;
    }

    public struct PlayerPose
    {
        public int X, Y;
        public int State;
        public bool FacingRight, Moving;
    }

    public sealed class PlayerTrack
    {
        readonly List<PlayerMove> _keys = new List<PlayerMove>();
        long _last, _sampled = long.MinValue;
        bool _hasLast;

        public int Count => _keys.Count;

        public PlayerMove this[int i] => _keys[i];

        public static long Retime(long time, int state, long previous)
        {
            if (state == PlayerTrackSpec.Stand) return System.Math.Max(time, previous + PlayerTrackSpec.Retime.StandGap);
            long gap = time - previous;
            if (gap > PlayerTrackSpec.Retime.MaxGap) return time;
            long d = System.Math.Max(-PlayerTrackSpec.Retime.Clamp, System.Math.Min(PlayerTrackSpec.Retime.Clamp, gap - PlayerTrackSpec.Retime.Step));
            return previous + PlayerTrackSpec.Retime.Step + d / PlayerTrackSpec.Retime.Divisor;
        }

        public static long QueueLead(int state) =>
            state >= 0 && state < PlayerTrackSpec.Retime.QueueLeadStateBits && (PlayerTrackSpec.Retime.QueueLeadShortStates >> state & 1) != 0
                ? PlayerTrackSpec.Retime.QueueLeadShort : PlayerTrackSpec.Retime.QueueLeadLong;

        // docs/app/map-players.md#toạ-độ-client
        public static PlayerMove ToClient(PlayerMove m)
        {
            m.X = MapPlayer.Client(m.X);
            m.Y = MapPlayer.Client(m.Y);
            return m;
        }

        public int Queued => _keys.Count > 0 && _keys[0].TimeMs <= _sampled ? _keys.Count - 1 : _keys.Count;

        public void Push(PlayerMove m)
        {
            if (_hasLast)
            {
                long time = m.TimeMs;
                // Công thức gốc, rồi kéo về nếu trễ quá PlayerTrackSpec.Retime.MaxLag so với lúc nhận (khác gốc, docs/app/map-players.md#chỉnh-thời-điểm).
                m.TimeMs = System.Math.Min(Retime(time, m.State, _last), time + PlayerTrackSpec.Retime.MaxLag);
                if (time - _last > PlayerTrackSpec.Retime.MaxGap && Queued == 1)
                {
                    PlayerMove q = _keys[_keys.Count - 1];
                    q.TimeMs = System.Math.Max(q.TimeMs, time - QueueLead(q.State));
                    _keys[_keys.Count - 1] = q;
                }
            }
            _last = m.TimeMs;
            _hasLast = true;
            int i = _keys.Count;
            while (i > 0 && _keys[i - 1].TimeMs > m.TimeMs) i--;
            _keys.Insert(i, m);
        }

        public PlayerPose Sample(long nowMs)
        {
            if (_keys.Count == 0) return default;
            long t = nowMs - PlayerTrackSpec.DelayMs;
            _sampled = t;
            while (_keys.Count > 1 && _keys[1].TimeMs <= t) _keys.RemoveAt(0);
            PlayerMove a = _keys[0];
            if (_keys.Count == 1 || t <= a.TimeMs)
                return new PlayerPose { X = a.X, Y = a.Y, State = a.State, FacingRight = a.FacingRight };
            PlayerMove b = _keys[1];
            float k = b.TimeMs > a.TimeMs ? (t - a.TimeMs) / (float)(b.TimeMs - a.TimeMs) : 1;
            return new PlayerPose
            {
                X = (int)(a.X + (b.X - a.X) * k),
                Y = (int)(a.Y + (b.Y - a.Y) * k),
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
            PlayerTrackSpec.LeaveLadder => MotionSpec.LadderMotion,
            PlayerTrackSpec.LadderMove => MotionSpec.LadderMotion,
            _ => MotionSpec.StandMotion,
        };

        public static IReadOnlyList<int> Steps(int state) => state switch
        {
            PlayerTrackSpec.Run => MotionSpec.RunSteps,
            PlayerTrackSpec.Slash => MotionSpec.AttackSteps,
            PlayerTrackSpec.Jump => MotionSpec.JumpUp,
            PlayerTrackSpec.Fall => MotionSpec.FallDown,
            PlayerTrackSpec.Land => MotionSpec.Landing,
            PlayerTrackSpec.Ladder => MotionSpec.LadderClimb,
            PlayerTrackSpec.LeaveLadder => MotionSpec.LadderHold,
            PlayerTrackSpec.LadderMove => MotionSpec.LadderClimb,
            _ => MotionSpec.Stand,
        };

        // docs/app/checklist/01-map.md#rea-tĩnh-0312
        public static int Shown(int sampled, ref int leaveTicks, int lastSampled)
        {
            if (sampled != PlayerTrackSpec.LeaveLadder) return sampled;
            leaveTicks = lastSampled == sampled ? leaveTicks + 1 : 1;
            return leaveTicks >= PlayerTrackSpec.LeaveTicks ? PlayerTrackSpec.Stand : sampled;
        }

        public static bool Loops(int state) => state == PlayerTrackSpec.Stand || state == PlayerTrackSpec.Run;
    }
}
