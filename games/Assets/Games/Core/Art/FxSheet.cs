using System;

namespace Games.Core.Art
{
    /// <summary>Chữ nhật cắt trên tấm ảnh (điểm ảnh, gốc trên-trái).</summary>
    public readonly struct FxFrame
    {
        public readonly int x, y, width, height;
        public FxFrame(int x, int y, int width, int height) { this.x = x; this.y = y; this.width = width; this.height = height; }
    }

    /// <summary>Một mảnh của bước: vẽ khung <see cref="frame"/> ở (<see cref="dx"/>, <see cref="dy"/>) trong hộp động tác.</summary>
    public readonly struct FxPiece
    {
        public readonly int frame, dx, dy;
        public FxPiece(int frame, int dx, int dy) { this.frame = frame; this.dx = dx; this.dy = dy; }
    }

    /// <summary>
    /// Một động tác của tấm <c>.fx</c>: hộp <see cref="width"/> × <see cref="height"/> (điểm ảnh tấm), cờ neo kiểu J2ME
    /// <see cref="anchor"/>, các bước (mỗi bước một hay nhiều mảnh) và bảng nhịp → bước (−1 là nhịp không vẽ).
    /// </summary>
    public sealed class FxAction
    {
        /// <summary>Cờ neo J2ME, như <c>sqdx.a(sql, …)</c> (0xb1053c) đọc: 1 giữa ngang, 8 phải, 2 giữa dọc, 32 đáy.</summary>
        public const int HCenter = 1, VCenter = 2, Left = 4, Right = 8, Top = 16, Bottom = 32;

        public int id, width, height, anchor, extra;
        public bool loop;
        public FxPiece[][] steps = new FxPiece[0][];
        public short[] ticks = new short[0];

        /// <summary>Số nhịp của một vòng.</summary>
        public int Length => ticks.Length;

        /// <summary>Bước ở nhịp <paramref name="tick"/> (đếm từ 0): lặp thì quay vòng, không lặp thì dừng ở nhịp cuối; −1 là không vẽ.</summary>
        public int StepAt(long tick)
        {
            if (ticks.Length == 0) return -1;
            if (tick < 0) tick = 0;
            long i = loop ? tick % ticks.Length : Math.Min(tick, ticks.Length - 1);
            int step = ticks[i];
            return step >= 0 && step < steps.Length ? step : -1;
        }

        /// <summary>
        /// Góc trên-trái của hộp khi neo ở (<paramref name="x"/>, <paramref name="y"/>), hộp đã chia <paramref name="divisor"/>
        /// (<c>sqdx.c</c>): giữa ngang trừ nửa rộng, phải trừ cả rộng, giữa dọc trừ nửa cao, đáy trừ cả cao (0xb115a4…0xb1176c). [Đo code]
        /// </summary>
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

    /// <summary>
    /// File <c>.fx</c> của tấm quái, NPC và hiệu ứng (<c>N + 9</c> đi với ảnh <c>N.png</c>; docs/app/events/06-map-mobs.md#ảnh-quái,
    /// docs/app/map-entities.md). Big-endian, đọc hết tới byte cuối ở cả 86 tấm quái, 39 tấm NPC và các tấm hiệu ứng:
    /// <code>
    /// u8 2; i32 mã tấm; u16 rộng; u16 cao; u8 0; u16 số khung; số khung × (u16 x, y, w, h)
    /// u8 số động tác; mỗi động tác: u8 id; u16 rộng hộp; u16 cao hộp; u8 neo; u8 lặp; u16 phụ; u8 số bước;
    ///   số bước × (u8 số mảnh; số mảnh × (u16 khung; i16 dx; i16 dy)); u16 n; n × i16 bước của mỗi nhịp (−1 không vẽ)
    /// </code>
    /// Trong game là <c>com.mh.sqdu</c> (khung <c>m</c>/<c>n</c>) và <c>sqdv</c> (động tác), vẽ bằng <c>com.mh.sqdx</c>.
    /// </summary>
    public sealed class FxSheet
    {
        /// <summary>Một nhịp = một tick 40 ms của bộ đếm <c>sqfa.o</c>, lớp chung của NPC, quái và nhân vật (Frida: <c>sqfa.o</c> của <c>sqci</c> tăng ~40 ms mỗi bước, docs/app/character-sprites.md#nhịp-động-tác; tick <c>com.mh.sqes</c> 0.04 ở 0xbdbbe0). [Đo code + Frida]</summary>
        public const float TickSeconds = 0.04f;

        public int version, sheet, width, height;
        public FxFrame[] frames = new FxFrame[0];
        public FxAction[] actions = new FxAction[0];

        /// <summary>Động tác có mã <paramref name="id"/>, hoặc null.</summary>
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
            if (s.version != 2) throw new FormatException("Phiên bản .fx " + s.version + " chưa biết");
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
