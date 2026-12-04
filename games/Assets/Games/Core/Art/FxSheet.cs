using System;
using Games.Core.Specs;

namespace Games.Core.Art
{
    public readonly struct FxFrame
    {
        public readonly int X, Y, Width, Height;
        public FxFrame(int x, int y, int width, int height) { X = x; Y = y; Width = width; Height = height; }
    }

    public readonly struct FxPiece
    {
        public readonly int Frame, Dx, Dy;
        public FxPiece(int frame, int dx, int dy) { Frame = frame; Dx = dx; Dy = dy; }
    }

    public sealed class FxAction
    {
        public const int HCenter = 1, VCenter = 2, Left = 4, Right = 8, Top = 16, Bottom = 32;

        public int Id, Width, Height, Anchor, Extra;
        public bool Loop;
        public FxPiece[][] Steps = new FxPiece[0][];
        public short[] Ticks = new short[0];

        public int Length => Ticks.Length;

        public int Hold => Extra >> FxSpec.HoldShift;

        public int StepAt(long tick)
        {
            if (Ticks.Length == 0) return -1;
            if (tick < 0) tick = 0;
            long i = Loop ? tick % Ticks.Length : Math.Min(tick, Ticks.Length - 1);
            int step = Ticks[i];
            return step >= 0 && step < Steps.Length ? step : -1;
        }

        public (int x, int y) Origin(int x, int y, int divisor = 1)
        {
            int w = Width / Math.Max(1, divisor), h = Height / Math.Max(1, divisor);
            if ((Anchor & HCenter) != 0) x -= w >> 1;
            else if ((Anchor & Right) != 0) x -= w;
            if ((Anchor & VCenter) != 0) y -= h >> 1;
            else if ((Anchor & Bottom) != 0) y -= h;
            return (x, y);
        }
    }

    public sealed class FxSheet
    {
        public int Version, Sheet, Width, Height;
        public FxFrame[] Frames = new FxFrame[0];
        public FxAction[] Actions = new FxAction[0];

        public FxAction Action(int id)
        {
            foreach (FxAction a in Actions)
                if (a.Id == id) return a;
            return null;
        }

        public static FxSheet Read(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            var r = new Reader(bytes);
            var s = new FxSheet { Version = r.U8() };
            if (s.Version != FxSpec.FileVersion) throw new FormatException("Phiên bản .fx " + s.Version + " chưa biết");
            s.Sheet = r.I32();
            s.Width = r.U16();
            s.Height = r.U16();
            r.U8();
            s.Frames = new FxFrame[r.U16()];
            for (int i = 0; i < s.Frames.Length; i++) s.Frames[i] = new FxFrame(r.U16(), r.U16(), r.U16(), r.U16());
            s.Actions = new FxAction[r.U8()];
            for (int i = 0; i < s.Actions.Length; i++)
            {
                var a = new FxAction { Id = r.U8(), Width = r.U16(), Height = r.U16(), Anchor = r.U8(), Loop = r.U8() != 0, Extra = r.U16() };
                a.Steps = new FxPiece[r.U8()][];
                for (int k = 0; k < a.Steps.Length; k++)
                {
                    a.Steps[k] = new FxPiece[r.U8()];
                    for (int p = 0; p < a.Steps[k].Length; p++)
                    {
                        int frame = r.U16(), dx = r.I16(), dy = r.I16();
                        if (frame >= s.Frames.Length) throw new FormatException($"Khung {frame} ngoài bảng ({s.Frames.Length})");
                        a.Steps[k][p] = new FxPiece(frame, dx, dy);
                    }
                }
                a.Ticks = new short[r.U16()];
                for (int k = 0; k < a.Ticks.Length; k++) a.Ticks[k] = (short)r.I16();
                s.Actions[i] = a;
            }
            if (!r.Done) throw new FormatException("Thừa " + (bytes.Length - r.At) + " byte sau .fx");
            return s;
        }

        sealed class Reader
        {
            readonly byte[] _bytes;
            public int At;
            public Reader(byte[] b) { _bytes = b; }
            public bool Done => At == _bytes.Length;

            void Need(int n)
            {
                if (At + n > _bytes.Length) throw new FormatException("Hết dữ liệu .fx ở byte " + At);
            }

            public int U8() { Need(1); return _bytes[At++]; }
            public int U16() { Need(2); int v = _bytes[At] << 8 | _bytes[At + 1]; At += 2; return v; }
            public int I16() => (short)U16();
            public int I32() { Need(4); int v = _bytes[At] << 24 | _bytes[At + 1] << 16 | _bytes[At + 2] << 8 | _bytes[At + 3]; At += 4; return v; }
        }
    }
}
