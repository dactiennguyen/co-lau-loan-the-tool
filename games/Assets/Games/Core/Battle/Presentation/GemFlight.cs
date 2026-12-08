using System;

namespace Games.Core.Battle.Presentation
{
    public readonly struct GemTarget
    {
        public readonly int X, Y, W, H;

        public GemTarget(int x, int y, int w, int h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        public static GemTarget Bar(int x, int y, int w, int h) =>
            new GemTarget(x + w / 2, y + h / 2, w - BattleParticleSpec.Burst.BarTrim, h - BattleParticleSpec.Burst.BarTrim);

        public static GemTarget Fighter(int x, int y, int w, int h) =>
            new GemTarget(x + w / 2, y + h / 2, w / BattleParticleSpec.Burst.FighterShrink, h / BattleParticleSpec.Burst.FighterShrink);
    }

    public sealed class CrystalFlight
    {
        public int X, Y, Frame;
        public bool Visible = true;
        readonly int _midX, _midY, _toX, _toY;
        int _vx, _vy;
        bool _homing;

        public CrystalFlight(int x, int y, int toX, int toY, int stageWidth, Func<int, int> next)
        {
            X = x;
            Y = y;
            _toX = toX;
            _toY = toY;
            int s = BattleParticleSpec.SwingBase + next(BattleParticleSpec.SwingRandom);
            int adx = Math.Abs(x - toX), ady = Math.Abs(y - toY);
            int sign = toX < stageWidth / 2 ? 1 : -1;
            if (adx > ady)
            {
                _midX = x + sign * s;
                _midY = y - adx + ady - s;
            }
            else
            {
                _midX = x + sign * (ady - adx + s);
                _midY = y - s;
            }
            _vx = Step(x, _midX, BattleParticleSpec.SwingStep) + next(BattleParticleSpec.SpeedRandom);
            _vy = Step(y, _midY, BattleParticleSpec.SwingStep) + next(BattleParticleSpec.SpeedRandom);
        }

        public bool Done => !Visible;
        public int MidX => _midX;
        public int MidY => _midY;

        public void Tick()
        {
            if (!Visible) return;
            if (!_homing)
            {
                if (Gem.Toward(ref X, ref Y, _midX, _midY, _vx, _vy))
                {
                    _homing = true;
                    _vx = _vy = BattleParticleSpec.HomeSpeed;
                }
                return;
            }
            _vx++;
            _vy++;
            Frame = Math.Min(BattleParticleSpec.HomeSteps, Frame + 1);
            if (Gem.Toward(ref X, ref Y, _toX, _toY, _vx, _vy)) Visible = false;
        }

        static int Step(int a, int b, int n) => Gem.Step(a, b, n);
    }

    public sealed class GemBurst
    {
        public sealed class Bit
        {
            public int X, Y, Phase, Tx, Ty, Vx, Vy, Age;
            public bool Visible = true;
        }

        public readonly Bit[] Bits = new Bit[BattleParticleSpec.Burst.Count];
        public int Wait { get; private set; }

        public GemBurst(int x, int y, GemTarget box, Func<int, int> next, Func<int> any, int delay = BattleParticleSpec.Burst.Delay)
        {
            Wait = delay;
            for (int i = 0; i < Bits.Length; i++)
            {
                var b = new Bit
                {
                    X = x + any() % BattleParticleSpec.Burst.StartJitter,
                    Y = y + any() % BattleParticleSpec.Burst.StartJitter,
                };
                b.Tx = box.X + Spread(any(), box.W / 2);
                b.Ty = box.Y + Spread(any(), box.H / 2);
                b.Vx = Gem.Step(b.X, b.Tx, BattleParticleSpec.Burst.StepX) + next(BattleParticleSpec.SpeedRandom);
                b.Vy = Gem.Step(b.Y, b.Ty, BattleParticleSpec.Burst.StepY) + next(BattleParticleSpec.SpeedRandom);
                b.Phase = next(BattleParticleSpec.Burst.Phase);
                Bits[i] = b;
            }
        }

        static int Spread(int r, int half) => half == 0 ? 0 : r % half;

        public bool Shown => Wait <= 0;

        public bool Done
        {
            get
            {
                foreach (Bit b in Bits) if (b.Visible) return false;
                return true;
            }
        }

        public void Tick()
        {
            if (Wait > 0)
            {
                Wait--;
                return;
            }
            foreach (Bit b in Bits)
            {
                if (!b.Visible) continue;
                b.Age++;
                if (Gem.Toward(ref b.X, ref b.Y, b.Tx, b.Ty, b.Vx, b.Vy)) b.Visible = false;
            }
        }
    }

    // docs/app/battle-screen.md#dùng-bình-trong-trận
    public static class PotionSpray
    {
        /// <summary>Chỗ xuất phát của <see cref="BattleParticleSpec.Potion.Sprays"/> chùm, từ hình chữ nhật thanh (x, y, w): một cột bên
        /// phải thanh, từ <c>y − 50</c> xuống mỗi chùm 12, hai đầu lùi ra xa hơn.</summary>
        public static (int x, int y)[] Sources(int x, int y, int w)
        {
            var at = new (int x, int y)[BattleParticleSpec.Potion.Sprays];
            for (int i = 0; i < at.Length; i++)
            {
                bool end = i == 0 || i == at.Length - 1;
                at[i] = (x + w + (end ? BattleParticleSpec.Potion.EdgeX : BattleParticleSpec.Potion.InnerX),
                    y - BattleParticleSpec.Potion.Rise + i * BattleParticleSpec.Potion.StepY);
            }
            return at;
        }
    }

    public static class Gem
    {
        public static int Step(int a, int b, int n) => Math.Max(1, Math.Abs(b - a) / n);

        public static bool Toward(ref int x, ref int y, int tx, int ty, int vx, int vy)
        {
            x = x < tx ? Math.Min(tx, x + vx) : Math.Max(tx, x - vx);
            y = y < ty ? Math.Min(ty, y + vy) : Math.Max(ty, y - vy);
            return x == tx && y == ty;
        }

        public static int Action(int sheetIndex) => BattleParticleSpec.CrystalActionBase + sheetIndex;
    }

    public sealed class BarMotion
    {
        public int Shown { get; private set; }
        public int Target { get; private set; }
        public int Max { get; private set; } = 1;

        public void Start(int from, int to, int max)
        {
            Shown = from;
            Target = to;
            Max = Math.Max(1, max);
        }

        public bool Moving => Shown != Target;

        public void Tick()
        {
            int d = Target - Shown;
            if (d == 0) return;
            if (d > 0 && d != Max && d * BattleBarSpec.Tenths > Max * BattleBarSpec.GrowSnapTenths) Shown = Target;
            else if (Math.Abs(d) <= BattleBarSpec.SnapWithin) Shown = Target;
            else Shown += Math.Sign(d) * Math.Max(1, Math.Abs(d) / BattleBarSpec.Divisor);
        }

        public int Width(int full) => (int)((long)Math.Max(0, Shown) * full / Max);
    }
}
