using System;
using Games.Core.Specs;

namespace Games.Core.Battle
{
    public struct PieceDraw
    {
        public bool Visible;
        public int Action, Frame;
        public float X, Y, Shift;
        public float ScaleX, ScaleY;
        public float PivotY;
        public float Clip;
    }

    public sealed class PieceMotion
    {
        const int Cell = BattleBoardSpec.Cell;

        public int Row { get; private set; } = BattleBoardSpec.RowHidden;
        /// <summary>Piece centre now (<c>sqck.A</c>, <c>B</c>).</summary>
        public int X, Y;
        /// <summary>Centre the piece moves to (<c>sqck.p</c>, <c>q</c>).</summary>
        public int TargetX, TargetY;
        public int Delay;
        public int Sheet = -1;
        public int Code = -1;
        int _clearAt, _velocity, _bounce = -1, _box;
        float _amplitude;
        int _morphCode = -1, _morphIn;

        public bool Busy => _morphIn > 0 || Delay > 0 || Row == BattleBoardSpec.RowClear || Row == BattleBoardSpec.RowFall ||
                            Row == BattleBoardSpec.RowSwap || (Row == BattleBoardSpec.RowBox && _box >= 0) || _bounce >= 0;

        public int Bounce => _bounce;
        public int Velocity => _velocity;
        public int Box => _box;

        public static int SheetOf(int code)
        {
            if (code == BattleBoardSpec.FireSwordCode) return BattleBoardSpec.FireSwordSheet;
            if (code == BattleBoardSpec.GoldCode) return BattleBoardSpec.GoldSheet;
            if (code < 0) return -1;
            int kind = code % BattleBoardSpec.LevelStride, level = code / BattleBoardSpec.LevelStride;
            if (level > 2 || kind >= BattleBoardSpec.SheetOfCode.Length) return -1;
            return BattleBoardSpec.SheetOfCode[kind];
        }

        public static int CellX(int col) => col * Cell + BattleBoardSpec.Half;
        public static int CellY(int row) => row * Cell + BattleBoardSpec.Half;

        public void Place(int col, int row, int code)
        {
            Code = code;
            Sheet = SheetOf(code);
            X = TargetX = CellX(col);
            Y = TargetY = CellY(row);
            Delay = 0;
            _velocity = 0;
            _bounce = -1;
            Row = Sheet >= 0 ? BattleBoardSpec.RowIdle : BattleBoardSpec.RowHidden;
        }

        public void Hide()
        {
            Row = BattleBoardSpec.RowHidden;
            _bounce = -1;
            Delay = 0;
        }

        public void Clear(int delay)
        {
            Row = BattleBoardSpec.RowClear;
            Delay = delay;
            _clearAt = 0;
            _bounce = -1;
        }

        public void Fall(int fromCol, int fromRow, int toCol, int toRow, int code, int delay)
        {
            Code = code;
            Sheet = SheetOf(code);
            X = CellX(fromCol);
            Y = CellY(fromRow);
            TargetX = CellX(toCol);
            TargetY = CellY(toRow);
            Delay = delay;
            _velocity = 0;
            _bounce = -1;
            Row = BattleBoardSpec.RowFall;
        }

        public void Slide(int toCol, int toRow)
        {
            TargetX = CellX(toCol);
            TargetY = CellY(toRow);
            Delay = 0;
            _bounce = -1;
            Row = BattleBoardSpec.RowSwap;
        }

        public void BoxClear(int delay)
        {
            Row = BattleBoardSpec.RowBox;
            _box = BattleBoardSpec.BoxSize;
            Delay = delay;
            _bounce = -1;
        }

        public void Morph(int code, int delay)
        {
            _morphCode = code;
            _morphIn = Math.Max(1, delay);
        }

        public void Step()
        {
            if (_morphIn > 0 && --_morphIn == 0)
            {
                Code = _morphCode;
                Sheet = SheetOf(_morphCode);
            }
            if (_bounce >= 0 && ++_bounce >= BattleBoardSpec.BounceTicks) _bounce = -1;
            if (Delay >= 1)
            {
                Delay--;
                return;
            }
            switch (Row)
            {
                case BattleBoardSpec.RowClear:
                    if (++_clearAt >= BattleBoardSpec.ClearFrames.Length) Row = BattleBoardSpec.RowHidden;
                    break;
                case BattleBoardSpec.RowFall:
                    _velocity += BattleBoardSpec.FallStep;
                    Y += _velocity;
                    if (Y >= TargetY)
                    {
                        Y = TargetY;
                        Row = BattleBoardSpec.RowIdle;
                        _amplitude = Math.Min(BattleBoardSpec.BounceMax, _velocity * BattleBoardSpec.BounceGain);
                        _bounce = 0;
                        _velocity = 0;
                    }
                    break;
                case BattleBoardSpec.RowSwap:
                    X = Toward(X, TargetX, BattleBoardSpec.SwapStep);
                    Y = Toward(Y, TargetY, BattleBoardSpec.SwapStep);
                    if (X == TargetX && Y == TargetY) Row = BattleBoardSpec.RowIdle;
                    break;
                case BattleBoardSpec.RowBox:
                    if (_box >= 0) _box -= BattleBoardSpec.BoxStep;
                    break;
            }
        }

        static int Toward(int a, int b, int step) => a < b ? Math.Min(b, a + step) : Math.Max(b, a - step);

        public PieceDraw Draw(float alpha = 0)
        {
            alpha = Clamp01(alpha);
            var d = new PieceDraw { X = X, Y = Y, ScaleX = 1, ScaleY = 1, PivotY = Y, Clip = -1, Action = Row, Frame = 0 };
            d.Visible = Sheet >= 0 && Row != BattleBoardSpec.RowHidden && !(Row == BattleBoardSpec.RowBox && _box < 0);
            if (!d.Visible) return d;
            if (Row == BattleBoardSpec.RowClear)
            {
                d.Frame = BattleBoardSpec.ClearFrames[Delay > 0 ? 0 : Math.Min(_clearAt, BattleBoardSpec.ClearFrames.Length - 1)];
                return d;
            }
            if (Row == BattleBoardSpec.RowBox)
            {
                d.Clip = Delay > 0 ? BattleBoardSpec.BoxSize : _box;
                return d;
            }
            if (Row == BattleBoardSpec.RowFall)
            {
                if (Delay > 0) return d;
                d.Shift = Math.Min(TargetY - Y, (_velocity + BattleBoardSpec.FallStep) * alpha);
                d.ScaleY = Stretch(BattleGeometry.Round(_velocity + BattleBoardSpec.FallStep * alpha));
                d.ScaleX = Widen(d.ScaleY);
                d.PivotY = Y;
                return d;
            }
            if (Row == BattleBoardSpec.RowSwap)
            {
                d.X = X + Math.Sign(TargetX - X) * Math.Min(Math.Abs(TargetX - X), BattleBoardSpec.SwapStep * alpha);
                d.Y = Y + Math.Sign(TargetY - Y) * Math.Min(Math.Abs(TargetY - Y), BattleBoardSpec.SwapStep * alpha);
                return d;
            }
            if (_bounce >= 0)
            {
                float t = Clamp01((alpha + _bounce) / BattleBoardSpec.BounceTicks);
                float w = Wobble(t, _amplitude);
                d.ScaleY = 1 - BattleBoardSpec.BounceSquash * w;
                d.ScaleX = Widen(d.ScaleY);
                d.Shift = w;
                d.PivotY = Y + BattleBoardSpec.Half;
            }
            return d;
        }

        public static (float top, float height) Span(PieceDraw d)
        {
            float top = d.PivotY + (d.Y - BattleBoardSpec.Half - d.PivotY) * d.ScaleY + d.Shift;
            return (top, BattleBoardSpec.Cell * d.ScaleY);
        }

        public static float Wobble(float t, float amplitude)
        {
            if (t <= 0 || t >= 1) return 0;
            return amplitude * (float)(Math.Exp(-BattleBoardSpec.BounceDecay * t) * Math.Sin(BattleBoardSpec.BounceFrequency * Math.PI * t));
        }

        public static float Stretch(int v) => 1 + Math.Min(BattleBoardSpec.StretchMax, BattleBoardSpec.StretchGain * v);

        public static float Widen(float sy) => 1 + BattleBoardSpec.WidthGain * (1 - sy);

        public static int DropTicks(int distance)
        {
            int s = 0, n = 0, v = BattleBoardSpec.FallStep;
            while (s < distance)
            {
                s += v;
                n++;
                v += BattleBoardSpec.FallStep;
            }
            return n;
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }
}
