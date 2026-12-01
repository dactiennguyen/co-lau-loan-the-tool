using System;
using S = Games.Core.Specs.BattleFighterSpec.Spark;

namespace Games.Core.Battle
{
    public sealed class HitSpark
    {
        readonly Random _rng;
        int _toX, _toY, _wait, _stepX, _stepY;
        bool _falling;

        public int X { get; private set; }
        public int Y { get; private set; }
        public int ToX => _toX;
        public int ToY => _toY;
        public bool Falling => _falling;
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

        public static (int x, int y) Edge(int x, int y, int w, int h, bool right, int now, int max)
        {
            int fill = max == 0 ? 0 : w * Math.Max(0, Math.Min(now, max)) / max;
            return (right ? x + w - fill : x + fill, y + h / 2);
        }

        public void Step()
        {
            if (Done) return;
            Frame++;
            if (_wait > 0)
            {
                _wait--;
                return;
            }
            if (_falling)
            {
                _stepX++;
                _stepY++;
                if (Move()) Done = true;
                return;
            }
            _stepX = FighterMotion.Speed(X, _toX, S.GlideX) + _rng.Next(S.Jitter);
            _stepY = FighterMotion.Speed(Y, _toY, S.GlideY) + _rng.Next(S.Jitter);
            if (!Move()) return;
            _toX = X + _rng.Next(S.DriftX);
            _toY = Y + S.Floor + _rng.Next(S.FallSpread);
            _stepX = FighterMotion.Speed(X, _toX, S.FallX) + _rng.Next(S.Jitter);
            _stepY = FighterMotion.Speed(Y, _toY, S.FallY) + _rng.Next(S.Jitter);
            _falling = true;
            Move();
        }

        bool Move()
        {
            X = Toward(X, _toX, _stepX);
            Y = Toward(Y, _toY, _stepY);
            return X == _toX && Y == _toY;
        }

        static int Toward(int a, int b, int step) => a < b ? Math.Min(b, a + step) : Math.Max(b, a - step);
    }
}
