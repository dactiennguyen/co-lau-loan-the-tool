using System;
using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.Battle
{
    public static class BattleNumbers
    {
        public static int Glyph(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c == '+') return BattleNumberSpec.Plus;
            if (c == '-') return BattleNumberSpec.Minus;
            if (c == 'x') return BattleNumberSpec.Times;
            return -1;
        }

        public static int ColorRow(int flag, bool powerFull, int value)
        {
            if (value >= 0) return BattleNumberSpec.RowRed;
            if (flag == BattleNumberSpec.FlagGreen) return powerFull ? BattleNumberSpec.RowPurple : BattleNumberSpec.RowGreen;
            if (flag == BattleNumberSpec.FlagGold) return powerFull ? BattleNumberSpec.RowOrange : BattleNumberSpec.RowGold;
            return powerFull ? BattleNumberSpec.RowBlue : BattleNumberSpec.RowRed;
        }

        public static string Damage(int dam) => BattleNumberSpec.Negative + dam;

        public static float Width(string text)
        {
            float total = 0;
            int n = 0;
            foreach (char c in text)
            {
                int g = Glyph(c);
                if (g < 0) continue;
                total += BattleNumberSpec.Advance[g];
                n++;
            }
            return n == 0 ? 0 : total - (n - 1);
        }

        public static List<(int glyph, int x)> Layout(string text, float centerX)
        {
            var list = new List<(int, int)>();
            float pen = centerX - Width(text) / 2;
            foreach (char c in text)
            {
                int g = Glyph(c);
                if (g < 0) continue;
                float adv = BattleNumberSpec.Advance[g];
                float mid = pen + adv / 2;
                list.Add((g, (int)Math.Round(mid - BattleNumberSpec.GlyphW / 2f, MidpointRounding.AwayFromZero)));
                pen += adv - 1;
            }
            return list;
        }

        public static bool Alive(int age) => age < BattleNumberSpec.Life;

        public static int Rise(int startY, int age) => startY - age * BattleNumberSpec.Rise;
    }

    public static class BattleBanners
    {
        public static bool PopStyle(int kind) => kind == BattleBannerSpec.Mine || kind == BattleBannerSpec.Theirs;

        public static float Scale(int kind, float ticks)
        {
            if (PopStyle(kind))
            {
                float ms = ticks * BattleFlowSpec.TickMs;
                if (ms >= BattleBannerSpec.PopMs) return 1;
                float u = Math.Min(1, ms / BattleBannerSpec.PopMs) - 1;
                return BattleBannerSpec.PopFrom - BattleBannerSpec.PopRange * (1 + BattleBannerSpec.PopCubic * u * u * u + BattleBannerSpec.PopSquare * u * u);
            }
            float v = Math.Min(1, ticks / BattleBannerSpec.OtherTicks);
            return BattleBannerSpec.OtherFrom - BattleBannerSpec.OtherRange * (1 - (1 - v) * (1 - v));
        }

        public static float Alpha(int kind, float ticks, int duration)
        {
            if (PopStyle(kind))
            {
                float ms = ticks * BattleFlowSpec.TickMs;
                if (ms >= BattleBannerSpec.FadeFromMs) return Clamp01(1 - (ms - BattleBannerSpec.FadeFromMs) / BattleBannerSpec.FadeMs);
                return Math.Min(1, ms / BattleBannerSpec.PopMs);
            }
            float fadeIn = Math.Min(1, ticks / BattleBannerSpec.FadeInTicks);
            if (kind == BattleBannerSpec.Waiting)
                return Math.Min(fadeIn, BattleBannerSpec.BlinkBase - BattleBannerSpec.BlinkRange * (float)Math.Cos(2 * Math.PI * ticks / BattleBannerSpec.BlinkTicks));
            if (duration < 0) return fadeIn;
            return Math.Min(fadeIn, Clamp01((duration - ticks) / BattleBannerSpec.FadeOutTicks));
        }

        public static float Shift(int kind, float ticks)
        {
            if (!PopStyle(kind)) return 0;
            float ms = ticks * BattleFlowSpec.TickMs;
            return ms < BattleBannerSpec.FadeFromMs ? 0 : BattleBannerSpec.Shift * Clamp01((ms - BattleBannerSpec.FadeFromMs) / BattleBannerSpec.FadeMs);
        }

        public static int Duration(int kind) => kind switch
        {
            BattleBannerSpec.Mine => BattleBannerSpec.TurnTicks,
            BattleBannerSpec.Theirs => BattleBannerSpec.TurnTicks,
            BattleBannerSpec.NoMove => BattleBannerSpec.NoMoveTicks,
            BattleBannerSpec.Count => BattleBannerSpec.CountTicks,
            _ => -1,
        };

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }

    public static class BattleClock
    {
        public static int Seconds(int remainingMs) => (int)Math.Round(Math.Max(0, remainingMs) / (double)BattleClockSpec.SecondMs, MidpointRounding.AwayFromZero);

        public static bool Red(int remainingMs) => Seconds(remainingMs) < BattleClockSpec.RedBelow;

        public static float Scale(int remainingMs)
        {
            if (!Red(remainingMs)) return 1;
            int r = Math.Max(0, remainingMs) % BattleClockSpec.SecondMs;
            if (r == 0) r = BattleClockSpec.SecondMs;
            float u = Math.Min(1, Math.Max(0, (BattleClockSpec.SecondMs - r) / BattleClockSpec.PulseMs));
            return 1 + BattleClockSpec.Pulse * (1 - u);
        }
    }

    public static class BattleEndBanner
    {
        public static int Length => BattleEndSpec.Intro.Length + BattleEndSpec.Hold;

        public static int Frame(int tick)
        {
            if (tick < 0 || tick >= Length) return -1;
            return tick < BattleEndSpec.Intro.Length ? BattleEndSpec.Intro[tick] : BattleEndSpec.HoldFrame;
        }
    }

    public static class BattleIq
    {
        public static string Name(int n)
        {
            for (int i = 0; i < BattleVsSpec.IqBelow.Length; i++)
                if (n < BattleVsSpec.IqBelow[i]) return BattleVsSpec.IqNames[i];
            return n == BattleVsSpec.IqFast ? BattleVsSpec.IqFastName : BattleVsSpec.IqTopName;
        }
    }

    public sealed class CrystalPath
    {
        public int X, Y;
        readonly int _midX, _midY, _toX, _toY;
        int _speed;
        public bool ReachedMid { get; private set; }
        public bool Done { get; private set; }
        public int Age { get; private set; }

        public CrystalPath(int x, int y, int toX, int toY, Random rng)
        {
            X = x;
            Y = y;
            _toX = toX;
            _toY = toY;
            int swing = BattleParticleSpec.SwingBase + rng.Next(BattleParticleSpec.SwingRandom);
            _midX = (x + toX) / 2;
            _midY = (y + toY) / 2;
            if (Math.Abs(toX - x) < Math.Abs(toY - y)) _midX += swing;
            else _midY -= swing;
        }

        public void Step()
        {
            if (Done) return;
            Age++;
            if (!ReachedMid)
            {
                _speed++;
                X = Toward(X, _midX, _speed);
                Y = Toward(Y, _midY, _speed);
                ReachedMid = X == _midX && Y == _midY;
                return;
            }
            X = Toward(X, _toX, Math.Max(1, Math.Abs(_toX - X) / BattleParticleSpec.HomeDivisor));
            Y = Toward(Y, _toY, Math.Max(1, Math.Abs(_toY - Y) / BattleParticleSpec.HomeDivisor));
            Done = X == _toX && Y == _toY;
        }

        static int Toward(int a, int b, int step) => a < b ? Math.Min(b, a + step) : Math.Max(b, a - step);
    }

    public sealed class VsDialogModel
    {
        public int Slide { get; private set; } = BattleVsSpec.Slide;
        int _step = BattleVsSpec.SlideStep;
        public int Hold { get; private set; } = BattleVsSpec.Hold;
        public int Left { get; private set; } = BattleVsSpec.Timeout;
        public int Offset { get; private set; }
        public int Ticks { get; private set; }
        public bool Ready;
        public bool Closed { get; private set; }
        public bool TimedOut { get; private set; }

        public void Step()
        {
            if (Closed) return;
            Ticks++;
            if (Slide > 0)
            {
                Slide -= _step;
                Offset += _step;
                _step = Math.Max(1, _step - 1);
                if (Slide < 0)
                {
                    Offset += Slide;
                    Slide = 0;
                }
            }
            else
            {
                Hold--;
                if (Hold <= 0)
                {
                    if (Ready) Closed = true;
                    Hold = 0;
                }
            }
            if (Closed) return;
            Left--;
            if (Left < 0)
            {
                Closed = true;
                TimedOut = true;
            }
        }

        public void Expire()
        {
            Closed = true;
            TimedOut = true;
        }
    }
}
