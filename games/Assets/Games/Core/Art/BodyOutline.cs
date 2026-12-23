using System;
using System.Collections.Generic;

namespace Games.Core.Art
{
    /// <summary>Chỗ có hình của một tấm ảnh, một bit mỗi điểm ảnh; hàng 0 là hàng dưới cùng (như texture).</summary>
    public sealed class AlphaMap
    {
        readonly ulong[] _bits;

        public AlphaMap(int width, int height)
        {
            Width = width;
            Height = height;
            _bits = new ulong[((long)width * height + 63) / 64];
        }

        public int Width { get; }
        public int Height { get; }

        public void Set(int x, int y)
        {
            long i = (long)y * Width + x;
            _bits[i >> 6] |= 1UL << (int)(i & 63);
        }

        public bool this[int x, int y]
        {
            get
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) return false;
                long i = (long)y * Width + x;
                return (_bits[i >> 6] & (1UL << (int)(i & 63))) != 0;
            }
        }
    }

    /// <summary>Viền ngoài khép kín, bước 1 điểm ảnh tấm, toạ độ khung nhân vật (y xuống). Điểm 0 là điểm cao nhất;
    /// đi theo chiều để pháp tuyến (dọc.y, −dọc.x) hướng ra ngoài.</summary>
    public sealed class BoltContour
    {
        public BoltContour(float[] x, float[] y)
        {
            X = x;
            Y = y;
        }

        public float[] X { get; }
        public float[] Y { get; }
        public int Count => X.Length;
    }

    /// <summary>
    /// Bóng người (và cánh) ghép từ các mảnh hình đang vẽ, rồi lấy viền ngoài cho sét +19/+20 bám theo: lấp khe lõm bằng
    /// phép đóng hình tròn, lấp lỗ, giữ khối lớn nhất, đi theo cạnh, làm trơn Gauss rồi chia lại bước 1.
    /// docs/app/character-sprites.md#vũ-khí-17-20
    /// </summary>
    public sealed class Silhouette
    {
        readonly struct Piece
        {
            public readonly AlphaMap Map;
            public readonly int SrcX, SrcBottom, Width, Height, X, Y;

            public Piece(AlphaMap map, int srcX, int srcBottom, int width, int height, int x, int y)
            {
                Map = map;
                SrcX = srcX;
                SrcBottom = srcBottom;
                Width = width;
                Height = height;
                X = x;
                Y = y;
            }
        }

        readonly List<Piece> _pieces = new List<Piece>();
        // Bộ nhớ nháp giữ qua các lần Trace (chỉ nới ra), để tính viền không sinh rác: mỗi lần chỉ cấp hai mảng kết quả.
        bool[] _grid = Array.Empty<bool>(), _outside = Array.Empty<bool>();
        long[] _dist = Array.Empty<long>(), _line = Array.Empty<long>(), _lineOut = Array.Empty<long>();
        int[] _hull = Array.Empty<int>(), _label = Array.Empty<int>(), _first = Array.Empty<int>(), _second = Array.Empty<int>();
        double[] _cuts = Array.Empty<double>(), _sx = Array.Empty<double>(), _sy = Array.Empty<double>(), _along = Array.Empty<double>();
        double[] _kernel = Array.Empty<double>();
        float[] _px = Array.Empty<float>(), _py = Array.Empty<float>();
        readonly List<int> _stack = new List<int>(), _loop = new List<int>();

        public void Clear() => _pieces.Clear();

        /// <summary>Một mảnh: ô (<paramref name="srcX"/>, <paramref name="srcBottom"/>, rộng, cao) của ảnh (gốc dưới-trái), vẽ ở
        /// góc trên-trái (<paramref name="x"/>, <paramref name="y"/>) của khung, không co giãn.</summary>
        public void Add(AlphaMap? map, int srcX, int srcBottom, int width, int height, int x, int y)
        {
            if (map == null || width <= 0 || height <= 0) return;
            _pieces.Add(new Piece(map, srcX, srcBottom, width, height, x, y));
        }

        /// <summary>Viền ngoài; null khi không có điểm nào.</summary>
        public BoltContour? Trace(int close, float smooth)
        {
            if (_pieces.Count == 0) return null;
            int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
            foreach (Piece p in _pieces)
            {
                left = Math.Min(left, p.X);
                top = Math.Min(top, p.Y);
                right = Math.Max(right, p.X + p.Width);
                bottom = Math.Max(bottom, p.Y + p.Height);
            }
            int pad = close + 3;
            left -= pad;
            top -= pad;
            int w = right + pad - left, h = bottom + pad - top, cells = w * h;
            bool[] grid = Room(ref _grid, cells);
            Array.Clear(grid, 0, cells);
            bool any = false;
            foreach (Piece p in _pieces)
                for (int j = 0; j < p.Height; j++)
                {
                    int row = (p.Y + j - top) * w + p.X - left, src = p.SrcBottom + p.Height - 1 - j;
                    for (int i = 0; i < p.Width; i++)
                        if (p.Map[p.SrcX + i, src])
                        {
                            grid[row + i] = true;
                            any = true;
                        }
                }
            if (!any) return null;
            Close(grid, w, h, close);
            FillHoles(grid, w, h);
            KeepLargest(grid, w, h);
            return Walk(grid, w, h) ? Smooth(w + 1, left, top, smooth) : null;
        }

        static T[] Room<T>(ref T[] buffer, int size)
        {
            if (buffer.Length < size) buffer = new T[size];
            return buffer;
        }

        /// <summary>Đóng hình bằng đĩa bán kính r (nở rồi co), như scipy binary_closing.</summary>
        void Close(bool[] grid, int w, int h, int r)
        {
            long r2 = (long)r * r;
            int cells = w * h;
            long[] d = Distance(grid, w, h, true);
            for (int i = 0; i < cells; i++) grid[i] = d[i] <= r2;
            d = Distance(grid, w, h, false);
            for (int i = 0; i < cells; i++) grid[i] = d[i] > r2;
        }

        /// <summary>Bình phương khoảng cách tới ô gần nhất có giá trị <paramref name="to"/> (Felzenszwalb, tách hai chiều).</summary>
        long[] Distance(bool[] grid, int w, int h, bool to)
        {
            const long far = long.MaxValue / 4;
            int cells = w * h, n = Math.Max(w, h);
            long[] d = Room(ref _dist, cells), line = Room(ref _line, n), outLine = Room(ref _lineOut, n);
            int[] v = Room(ref _hull, n);
            double[] z = Room(ref _cuts, n + 1);
            for (int i = 0; i < cells; i++) d[i] = grid[i] == to ? 0 : far;
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++) line[y] = d[y * w + x];
                Pass(line, outLine, h, v, z);
                for (int y = 0; y < h; y++) d[y * w + x] = outLine[y];
            }
            for (int y = 0; y < h; y++)
            {
                Array.Copy(d, y * w, line, 0, w);
                Pass(line, outLine, w, v, z);
                Array.Copy(outLine, 0, d, y * w, w);
            }
            return d;
        }

        static void Pass(long[] f, long[] result, int n, int[] v, double[] z)
        {
            const long far = long.MaxValue / 4;
            int k = -1;
            for (int q = 0; q < n; q++)
            {
                if (f[q] >= far) continue;
                double s = double.NegativeInfinity;
                while (k >= 0)
                {
                    int p = v[k];
                    s = ((f[q] + (long)q * q) - (f[p] + (long)p * p)) / (2.0 * (q - p));
                    if (s > z[k]) break;
                    k--;
                }
                k++;
                v[k] = q;
                z[k] = k == 0 ? double.NegativeInfinity : s;
                z[k + 1] = double.PositiveInfinity;
            }
            if (k < 0)
            {
                for (int q = 0; q < n; q++) result[q] = far;
                return;
            }
            int j = 0;
            for (int q = 0; q < n; q++)
            {
                while (z[j + 1] < q) j++;
                long dq = q - v[j];
                result[q] = dq * dq + f[v[j]];
            }
        }

        void FillHoles(bool[] grid, int w, int h)
        {
            int cells = w * h;
            bool[] outside = Room(ref _outside, cells);
            Array.Clear(outside, 0, cells);
            List<int> stack = _stack;
            stack.Clear();
            for (int x = 0; x < w; x++)
            {
                stack.Add(x);
                stack.Add((h - 1) * w + x);
            }
            for (int y = 0; y < h; y++)
            {
                stack.Add(y * w);
                stack.Add(y * w + w - 1);
            }
            while (stack.Count > 0)
            {
                int i = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
                if (grid[i] || outside[i]) continue;
                outside[i] = true;
                int x = i % w, y = i / w;
                if (x > 0) stack.Add(i - 1);
                if (x < w - 1) stack.Add(i + 1);
                if (y > 0) stack.Add(i - w);
                if (y < h - 1) stack.Add(i + w);
            }
            for (int i = 0; i < cells; i++) grid[i] = !outside[i];
        }

        void KeepLargest(bool[] grid, int w, int h)
        {
            int cells = w * h;
            int[] label = Room(ref _label, cells);
            Array.Clear(label, 0, cells);
            List<int> stack = _stack;
            stack.Clear();
            int best = 0, bestSize = 0, next = 0;
            for (int start = 0; start < cells; start++)
            {
                if (!grid[start] || label[start] != 0) continue;
                int id = ++next, size = 0;
                stack.Add(start);
                label[start] = id;
                while (stack.Count > 0)
                {
                    int i = stack[stack.Count - 1];
                    stack.RemoveAt(stack.Count - 1);
                    size++;
                    int x = i % w, y = i / w;
                    if (x > 0) Visit(i - 1, id);
                    if (x < w - 1) Visit(i + 1, id);
                    if (y > 0) Visit(i - w, id);
                    if (y < h - 1) Visit(i + w, id);
                }
                if (size > bestSize) (best, bestSize) = (id, size);
            }
            for (int i = 0; i < cells; i++) grid[i] = label[i] == best;

            void Visit(int j, int id)
            {
                if (!grid[j] || label[j] != 0) return;
                label[j] = id;
                stack.Add(j);
            }
        }

        /// <summary>Nối các cạnh giữa ô trong và ô ngoài thành vòng (vào <see cref="_loop"/>), bắt đầu ở đỉnh có x nhỏ nhất
        /// (rồi y nhỏ nhất). false khi không khép được vòng.</summary>
        bool Walk(bool[] grid, int w, int h)
        {
            int vw = w + 1, vertices = vw * (h + 1);
            int[] first = Room(ref _first, vertices), second = Room(ref _second, vertices);
            for (int i = 0; i < vertices; i++) first[i] = second[i] = -1;
            int start = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!grid[y * w + x]) continue;
                    if (y == 0 || !grid[(y - 1) * w + x]) Link(x, y, x + 1, y);
                    if (x == w - 1 || !grid[y * w + x + 1]) Link(x + 1, y, x + 1, y + 1);
                    if (y == h - 1 || !grid[(y + 1) * w + x]) Link(x + 1, y + 1, x, y + 1);
                    if (x == 0 || !grid[y * w + x - 1]) Link(x, y + 1, x, y);
                }
            List<int> loop = _loop;
            loop.Clear();
            if (start < 0) return false;
            loop.Add(start);
            int at = Take(start);
            while (at != start && at >= 0 && loop.Count <= vertices)
            {
                loop.Add(at);
                at = Take(at);
            }
            return at == start;

            void Link(int fromX, int fromY, int toX, int toY)
            {
                int a = fromY * vw + fromX;
                if (first[a] < 0) first[a] = toY * vw + toX;
                else second[a] = toY * vw + toX;
                if (start < 0 || fromX < start % vw || (fromX == start % vw && fromY < start / vw)) start = a;
            }

            int Take(int v)
            {
                int t = second[v];
                if (t >= 0)
                {
                    second[v] = -1;
                    return t;
                }
                t = first[v];
                first[v] = -1;
                return t;
            }
        }

        /// <summary>Làm trơn Gauss (vòng kín <see cref="_loop"/>), chia lại bước 1, đặt điểm 0 ở chỗ cao nhất, quay chiều cho
        /// pháp tuyến hướng ra.</summary>
        BoltContour Smooth(int vw, int left, int top, float sigma)
        {
            List<int> loop = _loop;
            int n = loop.Count, radius = (int)(4 * sigma + .5f);
            double[] kernel = Room(ref _kernel, 2 * radius + 1), sx = Room(ref _sx, n), sy = Room(ref _sy, n), along = Room(ref _along, n + 1);
            double sum = 0;
            for (int i = -radius; i <= radius; i++) sum += kernel[i + radius] = Math.Exp(-.5 * i * i / (sigma * sigma));
            for (int i = 0; i < n; i++)
            {
                double x = 0, y = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int v = loop[((i + k) % n + n) % n];
                    x += kernel[k + radius] * (v % vw);
                    y += kernel[k + radius] * (v / vw);
                }
                sx[i] = x / sum + left;
                sy[i] = y / sum + top;
            }
            along[0] = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                along[i + 1] = along[i] + Math.Sqrt((sx[j] - sx[i]) * (sx[j] - sx[i]) + (sy[j] - sy[i]) * (sy[j] - sy[i]));
            }
            int count = Math.Max(3, (int)along[n]);
            float[] px = Room(ref _px, count), py = Room(ref _py, count);
            int seg = 0;
            for (int i = 0; i < count; i++)
            {
                double s = along[n] * i / count;
                while (seg < n - 1 && along[seg + 1] <= s) seg++;
                int j = (seg + 1) % n;
                double len = along[seg + 1] - along[seg], t = len > 0 ? (s - along[seg]) / len : 0;
                px[i] = (float)(sx[seg] + (sx[j] - sx[seg]) * t);
                py[i] = (float)(sy[seg] + (sy[j] - sy[seg]) * t);
            }
            double area = 0;
            for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                area += px[i] * py[j] - px[j] * py[i];
            }
            if (area < 0)
            {
                Array.Reverse(px, 0, count);
                Array.Reverse(py, 0, count);
            }
            int high = 0;
            for (int i = 1; i < count; i++)
                if (py[i] < py[high]) high = i;
            return new BoltContour(Roll(px, count, high), Roll(py, count, high));
        }

        static float[] Roll(float[] a, int count, int by)
        {
            var r = new float[count];
            for (int i = 0; i < count; i++) r[i] = a[(i + by) % count];
            return r;
        }
    }
}
