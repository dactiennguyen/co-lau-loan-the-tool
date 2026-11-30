using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed class PetSmoothing
    {
        int _x, _y;
        long _tick = PetSpec.Smooth.NoTick;

        public void Record(int x, int y, long tick)
        {
            _x = x;
            _y = y;
            _tick = tick;
        }

        public void Reset() => _tick = PetSpec.Smooth.NoTick;

        public static float Ease(float alpha) => alpha < 0 ? 0 : alpha > 1 ? 1 : alpha;

        public static int Offset(int previous, int current, float alpha, int limit)
        {
            int d = previous - current;
            if (d == 0 || Math.Abs(d) > limit) return 0;
            float v = (float)((1f - Ease(alpha)) * d);
            return (int)Math.Round((double)v);
        }

        public int X(int current, float alpha, long now) => _tick == now ? current + Offset(_x, current, alpha, PetSpec.Smooth.Limit) : current;

        public int Y(int current, float alpha, long now) => _tick == now ? current + Offset(_y, current, alpha, PetSpec.Smooth.Limit) : current;
    }
}
