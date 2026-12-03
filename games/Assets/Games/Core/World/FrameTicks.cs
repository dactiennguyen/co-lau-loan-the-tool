using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    // docs/app/checklist/01-map.md#sửa-sau-xác-minh-lần-4
    public sealed class FrameTicks
    {
        float _pending;

        public float Pending => _pending;

        public FrameTicks Copy() => (FrameTicks)MemberwiseClone();

        public float Alpha => _pending / PhysicsSpec.Tick;

        public int Advance(float seconds)
        {
            if (seconds <= 0) return 0;
            _pending += Math.Min(seconds, PhysicsSpec.MaxFrameSeconds);
            int n = (int)Math.Floor(_pending / PhysicsSpec.Tick);
            _pending -= n * PhysicsSpec.Tick;
            return Math.Min(n, PhysicsSpec.MaxTicksPerFrame);
        }

        public void Reset() => _pending = 0;
    }
}
