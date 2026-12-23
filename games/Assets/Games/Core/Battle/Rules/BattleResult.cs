using System;
using System.Globalization;
using System.Text;

namespace Games.Core.Battle.Rules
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
        /// <summary>
        /// Số của thanh thứ ba sau trận do server báo (thanh vàng trong CharacterInfo tới sau BattleEnd). Có thì hộp chạy tới đúng số
        /// này: mỗi lần server đã đổi thanh (trừ một mức đầy) là một lần quấn, không đổi thì không quấn dù số vượt mức đầy. null (gói
        /// của game gốc, Offline, CharacterInfo chưa tới): quấn theo phép chia dư của <c>sqdn.b(J)</c>.
        /// </summary>
        public long? PointsEnd;

        public int Gain => Won ? Exp - Bonus : 0;
    }

    // docs/app/battle-ui.md#đếm-dần-commhsqeh
    public static class ResultEase
    {
        public static int Progress(int tick)
        {
            int k = Math.Min(Math.Max(tick - BattleResultSpec.Delay, 0), BattleResultSpec.EaseTicks);
            int rest = BattleResultSpec.EaseTicks - k;
            return BattleResultSpec.PerMille - rest * rest * BattleResultSpec.PerMille / (BattleResultSpec.EaseTicks * BattleResultSpec.EaseTicks);
        }

        public static int Down(int value, int tick) => (int)(value - (long)value * Progress(tick) / BattleResultSpec.PerMille);

        public static long Up(long from, long amount, int tick) => from + amount * Progress(tick) / BattleResultSpec.PerMille;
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
            int hp = BattleResultSpec.TitleLine + BattleResultSpec.BarTopGap;
            int exp = hp + BattleResultSpec.BarH + BattleResultSpec.BarGap;
            int points = exp + BattleResultSpec.BarH + BattleResultSpec.BarGap;
            int rule = points + BattleResultSpec.BarH + BattleResultSpec.AfterBars;
            int label = rule + BattleResultSpec.LabelGap;
            int pointsRow = BattleResultSpec.TitleLine + label + BattleResultSpec.FirstRowGap;
            int expRow = pointsRow + BattleResultSpec.RowGap;
            int title = expRow + BattleResultSpec.TitleGap;
            int bonusRow = title + BattleResultSpec.LastRowGap;
            int h = BattleResultSpec.ExpIconH + bonusRow + BattleResultSpec.BottomPad;
            return new ResultLayout((stageW - BattleResultSpec.PanelW) >> 1, (stageH - h) >> 1, BattleResultSpec.PanelW, h, hp, exp, points, rule, label, pointsRow, expRow, title, bonusRow);
        }

        public (int x, int y) ExpSpark => (X + BattleResultSpec.BarX + BattleResultSpec.BarW / 2, Y + ExpY + BattleResultSpec.BarH / 2);
        public (int x, int y) PointsSpark => (X + BattleResultSpec.BarX + BattleResultSpec.BarW / 2, Y + PointsY + BattleResultSpec.BarH / 2);
        public (int x, int y) LevelSpark(int levelLineH) => (X + BattleResultSpec.LevelSparkX, Y + BattleResultSpec.LevelY + levelLineH);
        public (int x, int y) Stamp => (X + W - BattleResultSpec.StampInset, Y + H - BattleResultSpec.StampInset);
        public (int x, int y, int w, int h) Frame => (X - BattleResultSpec.FrameOut, Y, W + 2 * BattleResultSpec.FrameOut, H);
        public int TextY(int row) => Y + row - BattleResultSpec.BodyLine + BattleResultSpec.TextLift;
    }

    // docs/app/battle-ui.md#lấp-lánh-commhsqdd
    public sealed class ResultSparkle
    {
        public readonly int X, Y;
        public int Frame { get; private set; }
        public int Radius { get; private set; } = BattleResultSpec.Spark.RadiusStart;
        public int Repeats { get; private set; } = BattleResultSpec.Spark.Repeats;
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
                if (Frame >= BattleResultSpec.Spark.LastFrame) _shrinking = true;
                return;
            }
            _half = !_half;
            if (_half) return;
            Frame--;
            Radius += BattleResultSpec.Spark.RadiusStep;
            if (Frame >= 0) return;
            Frame = 0;
            if (Repeats > 0)
            {
                Repeats--;
                Radius = BattleResultSpec.Spark.RadiusStart;
                _shrinking = false;
            }
            else _stopped = true;
        }

        public (int x, int y) Dot(int i)
        {
            int r = Radius >> 1;
            return (X + ((BattleResultSpec.Spark.Cos[i] * r) >> BattleResultSpec.Spark.TrigShift), Y + ((BattleResultSpec.Spark.Sin[i] * r) >> BattleResultSpec.Spark.TrigShift));
        }
    }

    // docs/app/battle-ui.md#hộp-kết-quả-sau-trận-commhsqdn
    public sealed class ResultDialogModel
    {
        readonly int[] _from, _to;
        /// <summary>EXP before the battle (<c>sqdn.W</c>).</summary>
        readonly long _expStart;
        /// <summary>Third bar value before the battle (<c>sqdn.X</c>).</summary>
        readonly long _pointsStart;
        /// <summary>EXP the bar runs up by: gain + bonus (<c>sqdn.Y</c>).</summary>
        readonly long _expAdd;
        /// <summary>Third bar amount it runs up by: money + extra (<c>sqdn.Z</c>).</summary>
        readonly long _pointsAdd;
        /// <summary>Third bar value the server reported after the battle (<see cref="BattleReward.PointsEnd"/>); null = wrap like <c>sqdn.b(J)</c>.</summary>
        readonly long? _pointsEnd;
        /// <summary>Times the server took one full bar away during this battle: the only wraps the bar makes when <see cref="_pointsEnd"/> is known.</summary>
        readonly long _pointsTrades;
        readonly ResultLayout _layout;
        readonly int _levelLine;
        int _index;

        public readonly bool Won;
        /// <summary>EXP gained, shown on the EXP row (<c>sqdn.Q</c>).</summary>
        public readonly int ExpGain;
        /// <summary>Money gained, shown on the bean row (<c>sqdn.R</c>).</summary>
        public readonly int MoneyGain;
        /// <summary>Bonus EXP, shown on the bonus row (<c>sqdn.S</c>).</summary>
        public readonly int BonusGain;
        public readonly long Hp, HpMax, PointsMax;
        /// <summary>Numbers drawn on the EXP, bean and bonus rows; count down to 0 (<c>sqdn.T</c>, <c>U</c>, <c>V</c>).</summary>
        public int ExpShown, MoneyShown, BonusShown;
        /// <summary>Ticks stepped so far (<c>sqdn.N</c>).</summary>
        public int StepCount;
        public int Level;
        /// <summary>EXP bounds of the current level, from the reward's From/To table (<c>sqdn.K</c>, <c>L</c>).</summary>
        public int LevelExpFrom, LevelExpTo;
        public int LevelUps, Wraps;
        public long ExpValue, PointsValue;
        public ResultSparkle? ExpSpark, PointsSpark, LevelSpark;
        public Action<string>? Sound;
        public int Trough = BattleResultSpec.TroughW;

        public ResultDialogModel(BattleReward r, ResultLayout layout, int levelLine)
        {
            _layout = layout;
            _levelLine = levelLine;
            Won = r.Won;
            _from = r.From ?? new int[0];
            _to = r.To ?? new int[0];
            int k = r.Gain;
            ExpGain = k;
            MoneyGain = r.Money;
            BonusGain = r.Bonus;
            _expStart = r.Before.Exp;
            _pointsStart = r.Before.Points;
            _expAdd = (long)k + BonusGain;
            _pointsAdd = (long)MoneyGain + r.Extra;
            ExpShown = ExpGain;
            MoneyShown = MoneyGain;
            BonusShown = BonusGain;
            ExpValue = _expStart;
            PointsValue = _pointsStart;
            Level = r.Before.Level;
            LevelExpFrom = _from.Length > 0 ? _from[0] : 0;
            LevelExpTo = _to.Length > 0 ? _to[0] : 0;
            Hp = r.Now.Hp;
            HpMax = r.Now.HpMax;
            PointsMax = r.Now.PointsMax;
            _pointsEnd = r.PointsEnd;
            if (_pointsEnd is long end && PointsMax >= 1) _pointsTrades = Math.Max(0, (_pointsStart + _pointsAdd - end) / PointsMax);
        }

        public string Title => Won ? BattleResultSpec.Text.Reward : BattleResultSpec.Text.Penalty;

        public int Stamp => Won ? BattleResultSpec.WinSheet : BattleResultSpec.LoseSheet;

        public void Step()
        {
            StepCount++;
            ExpShown = ResultEase.Down(ExpGain, StepCount);
            MoneyShown = ResultEase.Down(MoneyGain, StepCount);
            BonusShown = ResultEase.Down(BonusGain, StepCount);
            SetExp(ResultEase.Up(_expStart, _expAdd, StepCount));
            SetPoints(ResultEase.Up(_pointsStart, _pointsAdd, StepCount));
            ExpSpark?.Step();
            PointsSpark?.Step();
            LevelSpark?.Step();
        }

        void SetExp(long v)
        {
            while (v > LevelExpTo)
            {
                if (_index + 1 >= _to.Length || _index + 1 >= _from.Length) break;
                _index++;
                LevelExpFrom = _from[_index];
                LevelExpTo = _to[_index];
                Level++;
                LevelUps++;
                if (ExpSpark != null) continue;
                ExpSpark = new ResultSparkle(_layout.ExpSpark.x, _layout.ExpSpark.y);
                LevelSpark = new ResultSparkle(_layout.LevelSpark(_levelLine).x, _layout.LevelSpark(_levelLine).y);
                ExpSpark.Start();
                LevelSpark.Start();
                Sound?.Invoke(BattleResultSpec.LevelUpSound);
            }
            ExpValue = Math.Max(LevelExpFrom, Math.Min(int.MaxValue, v));
        }

        void SetPoints(long v)
        {
            if (_pointsEnd is long end)
            {
                SetServerPoints(v, end);
                return;
            }
            if (PointsMax >= 1 && v >= PointsMax)
            {
                WrapPoints();
                v %= PointsMax;
            }
            PointsValue = Math.Max(0, v);
        }

        // docs/app/battle-ui.md#đếm-dần-commhsqeh
        /// <summary>
        /// Thanh chạy lên như game gốc nhưng chỉ quấn đúng số lần server đã đổi thanh, và dừng ở đúng số server báo: số vượt mức
        /// đầy mà server chưa đổi thì giữ nguyên (thanh đầy), mức đầy vừa đổi hay số trước trận đã cũ thì tick cuối vẫn về số thật.
        /// </summary>
        void SetServerPoints(long v, long end)
        {
            if (ResultEase.Progress(StepCount) >= BattleResultSpec.PerMille)
            {
                if (_pointsTrades > 0) WrapPoints();
                PointsValue = Math.Max(0, end);
                return;
            }
            long trades = PointsMax >= 1 ? Math.Min(_pointsTrades, v / PointsMax) : 0;
            if (trades > 0) WrapPoints();
            PointsValue = Math.Max(0, v - trades * PointsMax);
        }

        void WrapPoints()
        {
            if (PointsSpark == null)
            {
                PointsSpark = new ResultSparkle(_layout.PointsSpark.x, _layout.PointsSpark.y);
                PointsSpark.Start();
            }
            Wraps++;
        }

        // docs/app/battle-ui.md#khi-mức-tối-đa-bằng-0
        public bool HpStops => unchecked((int)HpMax) == 0;
        public bool PointsStops => unchecked((int)PointsMax) == 0;

        public int ExpPerMille => ResultBars.PerMille(ExpValue, LevelExpFrom, LevelExpTo);
        public int HpWidth => ResultBars.Width32(Hp, HpMax, Trough);
        public int ExpWidth => unchecked(Trough * ExpPerMille) / BattleResultSpec.PerMille;
        /// <summary>Số của server (<see cref="BattleReward.PointsEnd"/>): phần đầy kẹp trong rãnh; không có thì phép tính 32 bit của game gốc.</summary>
        public int PointsWidth => _pointsEnd != null
            ? ResultBars.Clamped(PointsValue, PointsMax, Trough)
            : ResultBars.Wrap(ResultBars.Width32(PointsValue, PointsMax, Trough), Trough);
        public string HpText => ResultText.Group(Hp) + BattleResultSpec.Text.Slash + ResultText.Group(HpMax);
        public string ExpText => ResultText.Percent(ExpPerMille);
        public string PointsText => ResultText.Group(PointsValue) + BattleResultSpec.Text.Slash + ResultText.Group(PointsMax);
    }

    // docs/app/battle-ui.md#bố-cục-hộp
    public static class ResultBars
    {
        public static int PerMille(long value, long from, long to)
        {
            long span = to - from + 1;
            if (span <= 0) return BattleResultSpec.PerMille;
            long p = (value - from) * BattleResultSpec.PerMille / span;
            return (int)Math.Max(0, Math.Min(BattleResultSpec.PerMille, p));
        }

        public static int Width32(long value, long max, int trough = BattleResultSpec.TroughW)
        {
            int m = unchecked((int)max);
            if (m == 0) return 0;
            int p = unchecked(trough * (int)value);
            return m == -1 ? unchecked(-p) : p / m;
        }

        public static int Wrap(int w, int trough = BattleResultSpec.TroughW) => w > trough ? w % trough : w;

        /// <summary>Bề rộng phần đầy kẹp trong 0…<paramref name="trough"/> (số lớn hơn mức đầy vẫn là thanh đầy, mức đầy ≤ 0 là thanh rỗng).</summary>
        public static int Clamped(long value, long max, int trough = BattleResultSpec.TroughW)
        {
            if (max <= 0 || value <= 0) return 0;
            if (value >= max) return trough;
            return value <= long.MaxValue / trough ? (int)(value * trough / max) : (int)(value / (max / trough));
        }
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
            if (v < BattleResultSpec.Text.GroupFrom) return v.ToString();
            string digits = v.ToString();
            var sb = new StringBuilder();
            int head = digits.Length % BattleResultSpec.Text.GroupSize;
            if (head == 0) head = BattleResultSpec.Text.GroupSize;
            sb.Append(digits, 0, head);
            for (int i = head; i < digits.Length; i += BattleResultSpec.Text.GroupSize) sb.Append(BattleResultSpec.Text.Group).Append(digits, i, BattleResultSpec.Text.GroupSize);
            return sb.ToString();
        }

        public static string Percent(int perMille) => perMille / 10 + BattleResultSpec.Text.Decimal + perMille % 10 + BattleResultSpec.Text.Percent;

        // docs/app/battle-ui.md#số-của-ba-dòng-commhsqdnd
        public static string Row(int n) => n >= 1 ? BattleResultSpec.Text.Plus + n.ToString(CultureInfo.InvariantCulture) : n == 0 ? BattleResultSpec.Text.Zero : n.ToString(CultureInfo.InvariantCulture);

        public static string Level(int level) => BattleResultSpec.Text.Level + level;
    }

    // docs/app/battle-ui.md#khi-nào-hộp-hiện
    public static class ResultRules
    {
        public static bool Shows(int kind, BattleReward reward) => reward != null && kind != BattleResultSpec.HiddenKind;
    }
}
