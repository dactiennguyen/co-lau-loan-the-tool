using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed class FrameTicks
    {
        float _pending;

        public float Pending => _pending;

        public float Alpha => _pending / PhysicsSpec.Tick;

        public int Advance(float seconds)
        {
            if (seconds > 0) _pending += Math.Min(seconds, PhysicsSpec.MaxFrameSeconds);
            int n = 0;
            while (_pending >= PhysicsSpec.Tick && n < PhysicsSpec.MaxTicksPerFrame)
            {
                _pending -= PhysicsSpec.Tick;
                n++;
            }
            if (_pending >= PhysicsSpec.Tick) _pending %= PhysicsSpec.Tick;
            return n;
        }

        public void Reset() => _pending = 0;
    }
}
