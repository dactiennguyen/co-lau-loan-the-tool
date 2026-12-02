using System;
using System.Globalization;
using System.Text;
using Games.Core.Net;
using S = Games.Core.Specs.BattleResultSpec;

namespace Games.Core.Battle
{
    // docs/app/battle-ui.md#hộp-kết-quả-sau-trận-commhsqdn
    public struct ResultStats
    {
        public int Level;
        public long Exp, Points, PointsMax, Hp, HpMax;
    }

    // docs/app/battle-ui.md#dữ-liệu-của-hộp
    public sealed class BattleReward
    {
        public bool Won;
        public int Exp, Money, Bonus, Extra;
        public int[] From = new int[0], To = new int[0];
        public ResultStats Before, Now;

        public int Gain => Won ? Exp - Bonus : 0;

        // docs/app/battle-screen.md#dữ-liệu-gói-hết-trận
        public static BattleReward Read(bool won, PacketReader r)
        {
            var w = new BattleReward { Won = won, Exp = (int)r.U32(), Money = (int)r.U32(), Bonus = (int)r.U32() };
            int n = (int)r.U32();
            w.From = new int[n];
            w.To = new int[n];
            for (int k = 0; k < n; k++)
            {
                w.From[k] = (int)r.U32();
                w.To[k] = (int)r.U32();
            }
            return w;
        }
    }

    // docs/app/battle-ui.md#đếm-dần-commhsqeh
    public static class ResultEase
    {
        public static int Progress(int tick)
        {
            int k = Math.Min(Math.Max(tick - S.Delay, 0), S.EaseTicks);
            int rest = S.EaseTicks - k;
            return S.PerMille - rest * rest * S.PerMille / (S.EaseTicks * S.EaseTicks);
        }

        public static int Down(int value, int tick) => (int)(value - (long)value * Progress(tick) / S.PerMille);

        public static long Up(long from, long amount, int tick) => from + amount * Progress(tick) / S.PerMille;
    }

    // docs/app/battle-ui.md#bố-cục-hộp
    public readonly struct ResultLayout
    {
        public readonly int X, Y, W, H;
        public readonly int HpY, ExpY, PointsY, RuleY, LabelY, PointsRowY, ExpRowY, TitleY, BonusRowY;

        ResultLayout(int x, int y, int w, int h, int hp, int exp, int points, int rule, int label, int pointsRow, int expRow, int title, int bonusRow)
        {
            X = x; Y = y; W = w; H = h;
            HpY = hp; ExpY = exp; PointsY = points; RuleY = rule; LabelY = label;
            PointsRowY = pointsRow; ExpRowY = expRow; TitleY = title; BonusRowY = bonusRow;
        }

        public static ResultLayout At(int stageW, int stageH)
        {
            int hp = S.TitleLine + S.BarTopGap;
            int exp = hp + S.BarH + S.BarGap;
            int points = exp + S.BarH + S.BarGap;
            int rule = points + S.BarH + S.AfterBars;
            int label = rule + S.LabelGap;
            int pointsRow = S.TitleLine + label + S.FirstRowGap;
            int expRow = pointsRow + S.RowGap;
            int title = expRow + S.TitleGap;
            int bonusRow = title + S.LastRowGap;
            int h = S.ExpIconH + bonusRow + S.BottomPad;
            return new ResultLayout((stageW - S.PanelW) >> 1, (stageH - h) >> 1, S.PanelW, h, hp, exp, points, rule, label, pointsRow, expRow, title, bonusRow);
        }

        public (int x, int y) ExpSpark => (X + S.BarX + S.BarW / 2, Y + ExpY + S.BarH / 2);
        public (int x, int y) PointsSpark => (X + S.BarX + S.BarW / 2, Y + PointsY + S.BarH / 2);
        public (int x, int y) LevelSpark(int levelLineH) => (X + S.LevelSparkX, Y + S.LevelY + levelLineH);
        public (int x, int y) Stamp => (X + W - S.StampInset, Y + H - S.StampInset);
        public (int x, int y, int w, int h) Frame => (X - S.FrameOut, Y, W + 2 * S.FrameOut, H);
        public int TextY(int row) => Y + row - S.BodyLine + S.TextLift;
    }

    // docs/app/battle-ui.md#lấp-lánh-commhsqdd
    public sealed class ResultSparkle
    {
        public readonly int X, Y;
        public int Frame { get; private set; }
        public int Radius { get; private set; } = S.Spark.RadiusStart;
        public int Repeats { get; private set; } = S.Spark.Repeats;
        public bool Visible => !_stopped;
        bool _shrinking, _stopped = true, _half;

        public ResultSparkle(int x, int y)
        {
            X = x;
            Y = y;
        }

        public void Start() => _stopped = false;

        public void Step()
        {
            if (_stopped) return;
            if (!_shrinking)
            {
                Frame++;
                if (Frame >= S.Spark.LastFrame) _shrinking = true;
                return;
            }
            _half = !_half;
            if (_half) return;
            Frame--;
            Radius += S.Spark.RadiusStep;
            if (Frame >= 0) return;
            Frame = 0;
            if (Repeats > 0)
            {
                Repeats--;
                Radius = S.Spark.RadiusStart;
                _shrinking = false;
            }
            else _stopped = true;
        }

        public (int x, int y) Dot(int i)
        {
            int r = Radius >> 1;
            return (X + ((S.Spark.Cos[i] * r) >> S.Spark.TrigShift), Y + ((S.Spark.Sin[i] * r) >> S.Spark.TrigShift));
        }
    }

    // docs/app/battle-ui.md#hộp-kết-quả-sau-trận-commhsqdn
    public sealed class ResultDialogModel
    {
        readonly int[] _from, _to;
        readonly long _w, _x, _y, _z;
        readonly ResultLayout _layout;
        readonly int _levelLine;
        int _index;

        public readonly bool Won;
        public readonly int Q, R, S0;
        public readonly long Hp, HpMax, PointsMax;
        public int T, U, V, N, Level, K, L, LevelUps, Wraps;
        public long ExpValue, PointsValue;
        public ResultSparkle ExpSpark, PointsSpark, LevelSpark;
        public Action<string> Sound;
        public int Trough = S.TroughW;

        public ResultDialogModel(BattleReward r, ResultLayout layout, int levelLine)
        {
            _layout = layout;
            _levelLine = levelLine;
            Won = r.Won;
            _from = r.From ?? new int[0];
            _to = r.To ?? new int[0];
            int k = r.Gain;
            Q = k;
            R = r.Money;
            S0 = r.Bonus;
            _w = r.Before.Exp;
            _x = r.Before.Points;
            _y = (long)k + S0;
            _z = (long)R + r.Extra;
            T = Q;
            U = R;
            V = S0;
            ExpValue = _w;
            PointsValue = _x;
            Level = r.Before.Level;
            K = _from.Length > 0 ? _from[0] : 0;
            L = _to.Length > 0 ? _to[0] : 0;
            Hp = r.Now.Hp;
            HpMax = r.Now.HpMax;
            PointsMax = r.Now.PointsMax;
        }

        public string Title => Won ? S.Text.Reward : S.Text.Penalty;

        public int Stamp => Won ? S.WinSheet : S.LoseSheet;

        public void Step()
        {
            N++;
            T = ResultEase.Down(Q, N);
            U = ResultEase.Down(R, N);
            V = ResultEase.Down(S0, N);
            SetExp(ResultEase.Up(_w, _y, N));
            SetPoints(ResultEase.Up(_x, _z, N));
            ExpSpark?.Step();
            PointsSpark?.Step();
            LevelSpark?.Step();
        }

        void SetExp(long v)
        {
            while (v > L)
            {
                if (_index + 1 >= _to.Length || _index + 1 >= _from.Length) break;
                _index++;
                K = _from[_index];
                L = _to[_index];
                Level++;
                LevelUps++;
                if (ExpSpark != null) continue;
                ExpSpark = new ResultSparkle(_layout.ExpSpark.x, _layout.ExpSpark.y);
                LevelSpark = new ResultSparkle(_layout.LevelSpark(_levelLine).x, _layout.LevelSpark(_levelLine).y);
                ExpSpark.Start();
                LevelSpark.Start();
                Sound?.Invoke(S.LevelUpSound);
            }
            ExpValue = Math.Max(K, Math.Min(int.MaxValue, v));
        }

        void SetPoints(long v)
        {
            if (PointsMax >= 1 && v >= PointsMax)
            {
                if (PointsSpark == null)
                {
                    PointsSpark = new ResultSparkle(_layout.PointsSpark.x, _layout.PointsSpark.y);
                    PointsSpark.Start();
                }
                Wraps++;
                v %= PointsMax;
            }
            PointsValue = Math.Max(0, v);
        }

        // docs/app/battle-ui.md#khi-mức-tối-đa-bằng-0
        public bool HpStops => unchecked((int)HpMax) == 0;
        public bool PointsStops => unchecked((int)PointsMax) == 0;

        public int ExpPerMille => ResultBars.PerMille(ExpValue, K, L);
        public int HpWidth => ResultBars.Width32(Hp, HpMax, Trough);
        public int ExpWidth => unchecked(Trough * ExpPerMille) / S.PerMille;
        public int PointsWidth => ResultBars.Wrap(ResultBars.Width32(PointsValue, PointsMax, Trough), Trough);
        public string HpText => ResultText.Group(Hp) + S.Text.Slash + ResultText.Group(HpMax);
        public string ExpText => ResultText.Percent(ExpPerMille);
        public string PointsText => ResultText.Group(PointsValue) + S.Text.Slash + ResultText.Group(PointsMax);
    }

    // docs/app/battle-ui.md#bố-cục-hộp
    public static class ResultBars
    {
        public static int PerMille(long value, long from, long to)
        {
            long span = to - from + 1;
            if (span <= 0) return S.PerMille;
            long p = (value - from) * S.PerMille / span;
            return (int)Math.Max(0, Math.Min(S.PerMille, p));
        }

        public static int Width32(long value, long max, int trough = S.TroughW)
        {
            int m = unchecked((int)max);
            if (m == 0) return 0;
            int p = unchecked(trough * (int)value);
            return m == -1 ? unchecked(-p) : p / m;
        }

        public static int Wrap(int w, int trough = S.TroughW) => w > trough ? w % trough : w;
    }

    // docs/app/battle-ui.md#bố-cục-hộp
    public static class ResultRule
    {
        public static (float x, float y, float w, float h) Rect(int[] seg, float pixel)
        {
            int x0 = Math.Min(seg[1], seg[3]), y0 = Math.Min(seg[2], seg[4]);
            int dx = Math.Abs(seg[3] - seg[1]), dy = Math.Abs(seg[4] - seg[2]);
            return dx >= dy ? (x0, y0, dx, pixel) : (x0, y0, pixel, dy);
        }
    }

    // docs/app/battle-ui.md#bố-cục-hộp
    public static class ResultText
    {
        public static string Group(long v)
        {
            if (v < S.Text.GroupFrom) return v.ToString();
            string digits = v.ToString();
            var sb = new StringBuilder();
            int head = digits.Length % S.Text.GroupSize;
            if (head == 0) head = S.Text.GroupSize;
            sb.Append(digits, 0, head);
            for (int i = head; i < digits.Length; i += S.Text.GroupSize) sb.Append(S.Text.Group).Append(digits, i, S.Text.GroupSize);
            return sb.ToString();
        }

        public static string Percent(int perMille) => perMille / 10 + S.Text.Decimal + perMille % 10 + S.Text.Percent;

        // docs/app/battle-ui.md#số-của-ba-dòng-commhsqdnd
        public static string Row(int n) => n >= 1 ? S.Text.Plus + n.ToString(CultureInfo.InvariantCulture) : n == 0 ? S.Text.Zero : n.ToString(CultureInfo.InvariantCulture);

        public static string Level(int level) => S.Text.Level + level;
    }

    // docs/app/battle-ui.md#khi-nào-hộp-hiện
    public static class ResultRules
    {
        public static bool Shows(int kind, BattleReward reward) => reward != null && kind != S.HiddenKind;
    }
}
