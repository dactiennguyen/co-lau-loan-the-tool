using System;
using Games.Core.Specs;

namespace Games.Core.Art
{
    public readonly struct FxFrame
    {
        public readonly int x, y, width, height;
        public FxFrame(int x, int y, int width, int height) { this.x = x; this.y = y; this.width = width; this.height = height; }
    }

    public readonly struct FxPiece
    {
        public readonly int frame, dx, dy;
        public FxPiece(int frame, int dx, int dy) { this.frame = frame; this.dx = dx; this.dy = dy; }
    }

    public sealed class FxAction
    {
        public const int HCenter = 1, VCenter = 2, Left = 4, Right = 8, Top = 16, Bottom = 32;

        public int id, width, height, anchor, extra;
        public bool loop;
        public FxPiece[][] steps = new FxPiece[0][];
        public short[] ticks = new short[0];

        public int Length => ticks.Length;

        public int StepAt(long tick)
        {
            if (ticks.Length == 0) return -1;
            if (tick < 0) tick = 0;
            long i = loop ? tick % ticks.Length : Math.Min(tick, ticks.Length - 1);
            int step = ticks[i];
            return step >= 0 && step < steps.Length ? step : -1;
        }

        public (int x, int y) Origin(int x, int y, int divisor = 1)
        {
            int w = width / Math.Max(1, divisor), h = height / Math.Max(1, divisor);
            if ((anchor & HCenter) != 0) x -= w >> 1;
            else if ((anchor & Right) != 0) x -= w;
            if ((anchor & VCenter) != 0) y -= h >> 1;
            else if ((anchor & Bottom) != 0) y -= h;
            return (x, y);
        }
    }

    public sealed class FxSheet
    {
        public const float TickSeconds = FxSpec.TickSeconds;

        public int version, sheet, width, height;
        public FxFrame[] frames = new FxFrame[0];
        public FxAction[] actions = new FxAction[0];

        public FxAction Action(int id)
        {
            foreach (FxAction a in actions)
                if (a.id == id) return a;
            return null;
        }

        public static FxSheet Read(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            var r = new Reader(bytes);
            var s = new FxSheet { version = r.U8() };
            if (s.version != FxSpec.FileVersion) throw new FormatException("Phiên bản .fx " + s.version + " chưa biết");
            s.sheet = r.I32();
            s.width = r.U16();
            s.height = r.U16();
            r.U8();
            s.frames = new FxFrame[r.U16()];
            for (int i = 0; i < s.frames.Length; i++) s.frames[i] = new FxFrame(r.U16(), r.U16(), r.U16(), r.U16());
            s.actions = new FxAction[r.U8()];
            for (int i = 0; i < s.actions.Length; i++)
            {
                var a = new FxAction { id = r.U8(), width = r.U16(), height = r.U16(), anchor = r.U8(), loop = r.U8() != 0, extra = r.U16() };
                a.steps = new FxPiece[r.U8()][];
                for (int k = 0; k < a.steps.Length; k++)
                {
                    a.steps[k] = new FxPiece[r.U8()];
                    for (int p = 0; p < a.steps[k].Length; p++)
                    {
                        int frame = r.U16(), dx = r.I16(), dy = r.I16();
                        if (frame >= s.frames.Length) throw new FormatException($"Khung {frame} ngoài bảng ({s.frames.Length})");
                        a.steps[k][p] = new FxPiece(frame, dx, dy);
                    }
                }
                a.ticks = new short[r.U16()];
                for (int k = 0; k < a.ticks.Length; k++) a.ticks[k] = (short)r.I16();
                s.actions[i] = a;
            }
            if (!r.Done) throw new FormatException("Thừa " + (bytes.Length - r.At) + " byte sau .fx");
            return s;
        }

        sealed class Reader
        {
            readonly byte[] b;
            public int At;
            public Reader(byte[] b) { this.b = b; }
            public bool Done => At == b.Length;

            void Need(int n)
            {
                if (At + n > b.Length) throw new FormatException("Hết dữ liệu .fx ở byte " + At);
            }

            public int U8() { Need(1); return b[At++]; }
            public int U16() { Need(2); int v = b[At] << 8 | b[At + 1]; At += 2; return v; }
            public int I16() => (short)U16();
            public int I32() { Need(4); int v = b[At] << 24 | b[At + 1] << 16 | b[At + 2] << 8 | b[At + 3]; At += 4; return v; }
        }
    }
}
