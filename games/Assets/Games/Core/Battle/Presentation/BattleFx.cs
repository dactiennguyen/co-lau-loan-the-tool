using System;
using System.Collections.Generic;
using Games.Core.Battle.Rules;

namespace Games.Core.Battle.Presentation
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

        // docs/app/battle-screen.md#chữ-nổi-sát-thương-hồi-máu
        public static bool Shows(int hpChange, int dam) => hpChange < 0 && dam >= 1;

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
                list.Add((g, BattleGeometry.Round(mid - BattleNumberSpec.GlyphW / 2f)));
                pen += adv - 1;
            }
            return list;
        }

        public static bool Alive(int age) => age < BattleNumberSpec.Life;

        public static int Rise(int startY, int age) => startY - age * BattleNumberSpec.Rise;

        // docs/app/battle-screen.md#chữ-nổi-sát-thương-hồi-máu
        public static (int x, int y) Anchor(int x, int top, int w, int age) => (x + w / 2, Rise(top, age));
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

        public const int CountCon = -1, CountLuot = -2;

        public struct CountPart
        {
            public int Glyph;
            public float X, Top, W, H, SrcX, SrcW;
        }

        // docs/app/battle-screen.md#còn-n-lượt
        public static List<CountPart> CountParts(string digits, out float height)
        {
            var parts = new List<CountPart> { new CountPart { Glyph = CountCon, W = BattleCountSpec.ConW, H = BattleCountSpec.ConH } };
            float x = BattleCountSpec.ConW + BattleCountSpec.Gap;
            float digitTop = BattleCountSpec.Baseline - BattleCountSpec.DigitAscent * BattleCountSpec.DigitScale;
            foreach (char c in digits)
            {
                int g = BattleNumbers.Glyph(c);
                if (g < 0) continue;
                float adv = BattleNumberSpec.Advance[g];
                parts.Add(new CountPart
                {
                    Glyph = g, X = x, Top = digitTop, W = adv * BattleCountSpec.DigitScale, H = BattleNumberSpec.GlyphH * BattleCountSpec.DigitScale,
                    SrcX = g * BattleNumberSpec.GlyphW + (BattleNumberSpec.GlyphW - adv) / 2, SrcW = adv,
                });
                x += (adv - BattleCountSpec.DigitOverlap) * BattleCountSpec.DigitScale;
            }
            if (parts.Count > 1) x += BattleCountSpec.DigitOverlap * BattleCountSpec.DigitScale;
            x += BattleCountSpec.Gap;
            parts.Add(new CountPart { Glyph = CountLuot, X = x, Top = BattleCountSpec.Baseline - BattleCountSpec.LuotAscent, W = BattleCountSpec.LuotW, H = BattleCountSpec.LuotH });
            float width = x + BattleCountSpec.LuotW, top = float.MaxValue, bottom = float.MinValue;
            foreach (CountPart p in parts)
            {
                top = Math.Min(top, p.Top);
                bottom = Math.Max(bottom, p.Top + p.H);
            }
            height = bottom - top;
            for (int i = 0; i < parts.Count; i++)
            {
                CountPart p = parts[i];
                p.X -= width / 2;
                p.Top -= top + height / 2;
                parts[i] = p;
            }
            return parts;
        }
    }

    public static class BattleClock
    {
        // docs/app/battle-screen.md#đồng-hồ-lượt
        public static int Seconds(int remainingMs) =>
            remainingMs <= 0 ? 0 : remainingMs / BattleClockSpec.SecondMs + (remainingMs % BattleClockSpec.SecondMs != 0 ? 1 : 0);

        public static int PlateTop(int cy) => BattleGeometry.Round(cy - BattleClockSpec.PlateHalfH);

        public static int DigitTop(int cy) => BattleGeometry.Round(PlateTop(cy) + BattleClockSpec.CircleY + BattleClockSpec.DigitDrop);


        public static bool Red(int remainingMs) => Seconds(remainingMs) < BattleClockSpec.RedBelow;

        public static int Shown(int remainingMs, int previous) => remainingMs >= 0 ? Seconds(remainingMs) : previous;

        public static bool RedSeconds(int seconds) => seconds < BattleClockSpec.RedBelow;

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
        public readonly VsSpark Spark = new VsSpark();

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
            Spark.Step();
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

        // docs/app/battle-transition.md#chân-dung-trong-hộp
        public static int PortraitX(int boxX, int frameW) => boxX + (BattleVsSpec.PortraitW - frameW) / 2 + BattleVsSpec.PortraitShift;

        public static int PortraitY(int frameH, int drop = 0) => BattleVsSpec.PortraitInset + (BattleVsSpec.PortraitH - frameH) / 2 + drop;
    }

    // docs/app/battle-screen.md#chữ-nổi-sát-thương-hồi-máu
    public sealed class FighterText
    {
        public string Key { get; private set; }
        public int X { get; private set; }
        public int Y { get; private set; }
        public int Age { get; private set; } = -1;
        public bool Showing => Age >= 0;
        public int DrawY => Y - Age;

        public static (int x, int y) Anchor(int x, int top, int w) => (x + w / 2, top + BattleFighterSpec.Fx.TextDrop);

        public bool Set(string key, int x, int y, bool replace)
        {
            if (Showing && !replace) return false;
            Key = key;
            X = x;
            Y = y;
            Age = 0;
            return true;
        }

        public void Step()
        {
            if (Age < 0 || ++Age <= BattleFighterSpec.Fx.TextTicks) return;
            Age = -1;
            Key = null;
        }
    }

    public sealed class VsSpark
    {
        public int Ticks { get; private set; }
        public int Frame { get; private set; }
        public int Spread { get; private set; }
        public bool Burst { get; private set; }
        public bool Done { get; private set; }

        public void Step()
        {
            if (Done) return;
            Ticks++;
            if (Ticks % 2 == 0) return;
            if (!Burst)
            {
                Frame++;
                if (Frame < BattleSparkSpec.LastFrame) return;
                Frame = BattleSparkSpec.LastFrame;
                Burst = true;
                return;
            }
            Spread += BattleSparkSpec.Spread;
            Frame--;
            if (Frame >= 0) return;
            Frame = 0;
            Done = true;
        }

        public int Count => Done ? 0 : Burst ? BattleSparkSpec.Dx.Length : 1;

        public (int dx, int dy) Offset(int i) => Burst ? (BattleSparkSpec.Dx[i] * Spread, BattleSparkSpec.Dy[i] * Spread) : (0, 0);
    }
}
