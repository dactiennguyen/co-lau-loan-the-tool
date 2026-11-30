using System;
using S = Games.Core.Specs.BattleFighterSpec.Spark;

namespace Games.Core.Battle
{
    public sealed class HitSpark
    {
        readonly int _toX, _toY;
        readonly Random _rng;
        int _wait, _fall;
        bool _landed;

        public int X { get; private set; }
        public int Y { get; private set; }
        public int Frame { get; private set; }
        public bool Done { get; private set; }
        public bool Visible => !Done && _wait <= 0;

        public HitSpark(int x, int y, int toX, int toY, int wait, int frame, Random rng)
        {
            X = x;
            Y = y;
            _toX = toX;
            _toY = toY;
            _wait = wait;
            Frame = frame;
            _rng = rng;
        }

        public static HitSpark Spawn(int edgeX, int midY, int wait, Random rng) =>
            new HitSpark(edgeX, midY, edgeX - S.BackX + rng.Next(S.SpreadX), midY + rng.Next(int.MinValue, int.MaxValue) % S.SpreadY,
                wait, rng.Next(S.StartTicks), rng);

        public void Step()
        {
            if (Done) return;
            Frame++;
            if (_wait > 0)
            {
                _wait--;
                return;
            }
            if (_landed)
            {
                Y += _fall++;
                if (Y >= _toY + S.Floor)
                {
                    Y = _toY + S.Floor;
                    Done = true;
                }
                return;
            }
            X = Toward(X, _toX, S.GlideX);
            int y = Toward(Y, _toY, S.GlideY);
            if (y == _toY && X == _toX)
            {
                _landed = true;
                Y = _toY + S.Land;
                _fall = S.Fall;
                return;
            }
            Y = y;
        }

        int Toward(int a, int b, int n)
        {
            int d = Math.Abs(b - a);
            if (d == 0) return a;
            int step = FighterMotion.Speed(a, b, n) + _rng.Next(S.Jitter);
            return a < b ? Math.Min(b, a + step) : Math.Max(b, a - step);
        }
    }
}
