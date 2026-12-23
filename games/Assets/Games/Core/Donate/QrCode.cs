using System;
using System.Text;

namespace Games.Core.Donate
{
    /// <summary>
    /// Mã QR (ISO/IEC 18004) kiểu byte, mức sửa lỗi M, cỡ 1–10 (tối đa 213 byte): đủ cho một mã VietQR. <see cref="this"/> trả true ở ô
    /// đen.
    /// </summary>
    public sealed class QrCode
    {
        const int MaxVersion = 10;
        // Mức M, cỡ 1…10: số codeword sửa lỗi mỗi khối, số khối, tổng codeword.
        static readonly int[] EccPerBlock = { 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 };
        static readonly int[] Blocks = { 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
        static readonly int[] Total = { 26, 44, 70, 100, 134, 172, 196, 242, 292, 346 };
        static readonly int[][] Align =
        {
            new int[0], new[] { 6, 18 }, new[] { 6, 22 }, new[] { 6, 26 }, new[] { 6, 30 }, new[] { 6, 34 },
            new[] { 6, 22, 38 }, new[] { 6, 24, 42 }, new[] { 6, 26, 46 }, new[] { 6, 28, 50 },
        };

        readonly bool[,] _dark, _fixed;

        public int Size { get; }

        public bool this[int x, int y] => _dark[y, x];

        /// <summary>Mã của <paramref name="text"/> (UTF-8) ở cỡ nhỏ nhất vừa; null khi quá dài.</summary>
        public static QrCode? Make(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text ?? "");
            for (int v = 1; v <= MaxVersion; v++)
            {
                int capacity = Total[v - 1] - EccPerBlock[v - 1] * Blocks[v - 1];
                if (4 + CountBits(v) + data.Length * 8 <= capacity * 8) return new QrCode(v, data, capacity);
            }
            return null;
        }

        static int CountBits(int version) => version < 10 ? 8 : 16;

        QrCode(int version, byte[] data, int capacity)
        {
            Size = version * 4 + 17;
            _dark = new bool[Size, Size];
            _fixed = new bool[Size, Size];
            DrawFixed(version);
            DrawData(Interleave(version, Encode(version, data, capacity)));
            int best = 0, least = int.MaxValue;
            for (int mask = 0; mask < 8; mask++)
            {
                ApplyMask(mask);
                DrawFormat(mask);
                int penalty = Penalty();
                if (penalty < least) (best, least) = (mask, penalty);
                ApplyMask(mask); // XOR lần nữa là bỏ mặt nạ
            }
            ApplyMask(best);
            DrawFormat(best);
        }

        static byte[] Encode(int version, byte[] data, int capacity)
        {
            var bytes = new byte[capacity];
            int at = 0;
            void Put(int value, int bits)
            {
                for (int i = bits - 1; i >= 0; i--, at++) bytes[at >> 3] |= (byte)(((value >> i) & 1) << (7 - (at & 7)));
            }
            Put(4, 4); // kiểu byte
            Put(data.Length, CountBits(version));
            foreach (byte b in data) Put(b, 8);
            at = Math.Min(at + 4, capacity * 8); // dấu hết
            for (int i = (at + 7) / 8, pad = 0xEC; i < capacity; i++, pad ^= 0xEC ^ 0x11) bytes[i] = (byte)pad;
            return bytes;
        }

        // Chia khối (khối ngắn trước, khối dài hơn 1 sau), thêm sửa lỗi Reed–Solomon, rồi xen kẽ từng codeword.
        static byte[] Interleave(int version, byte[] data)
        {
            int blocks = Blocks[version - 1], ecc = EccPerBlock[version - 1], total = Total[version - 1];
            int shortLen = data.Length / blocks, shortBlocks = blocks - data.Length % blocks;
            byte[] divisor = Divisor(ecc);
            var parts = new byte[blocks][];
            var checks = new byte[blocks][];
            for (int b = 0, at = 0; b < blocks; b++)
            {
                int len = shortLen + (b < shortBlocks ? 0 : 1);
                parts[b] = new byte[len];
                Array.Copy(data, at, parts[b], 0, len);
                at += len;
                checks[b] = Remainder(parts[b], divisor);
            }
            var result = new byte[total];
            int n = 0;
            for (int i = 0; i <= shortLen; i++)
                foreach (byte[] part in parts)
                    if (i < part.Length) result[n++] = part[i];
            for (int i = 0; i < ecc; i++)
                foreach (byte[] check in checks) result[n++] = check[i];
            return result;
        }

        static byte Multiply(int a, int b)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((b >> i) & 1) * a;
            }
            return (byte)z;
        }

        static byte[] Divisor(int degree)
        {
            var result = new byte[degree];
            result[degree - 1] = 1;
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++)
                {
                    result[j] = Multiply(result[j], root);
                    if (j + 1 < degree) result[j] ^= result[j + 1];
                }
                root = Multiply(root, 2);
            }
            return result;
        }

        static byte[] Remainder(byte[] data, byte[] divisor)
        {
            var result = new byte[divisor.Length];
            foreach (byte b in data)
            {
                int factor = b ^ result[0];
                Array.Copy(result, 1, result, 0, result.Length - 1);
                result[result.Length - 1] = 0;
                for (int i = 0; i < result.Length; i++) result[i] ^= Multiply(divisor[i], factor);
            }
            return result;
        }

        void Fix(int x, int y, bool dark)
        {
            _dark[y, x] = dark;
            _fixed[y, x] = true;
        }

        void DrawFixed(int version)
        {
            for (int i = 0; i < Size; i++)
            {
                Fix(6, i, i % 2 == 0);
                Fix(i, 6, i % 2 == 0);
            }
            Finder(3, 3);
            Finder(Size - 4, 3);
            Finder(3, Size - 4);
            int[] align = Align[version - 1];
            int last = align.Length - 1;
            for (int i = 0; i <= last; i++)
                for (int j = 0; j <= last; j++)
                {
                    if (i == 0 && j == 0 || i == 0 && j == last || i == last && j == 0) continue; // trùng ba ô định vị
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            Fix(align[i] + dx, align[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                }
            DrawFormat(0); // giữ chỗ
            if (version < 7) return;
            int rem = version;
            for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
            int bits = version << 12 | rem;
            for (int i = 0; i < 18; i++)
            {
                bool dark = ((bits >> i) & 1) != 0;
                int a = Size - 11 + i % 3, b = i / 3;
                Fix(a, b, dark);
                Fix(b, a, dark);
            }
        }

        void Finder(int cx, int cy)
        {
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = cx + dx, y = cy + dy, ring = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    if (x >= 0 && x < Size && y >= 0 && y < Size) Fix(x, y, ring != 2 && ring != 4);
                }
        }

        void DrawFormat(int mask)
        {
            int data = mask; // mức M là 00
            int rem = data;
            for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            int bits = (data << 10 | rem) ^ 0x5412;
            bool Bit(int i) => ((bits >> i) & 1) != 0;
            for (int i = 0; i <= 5; i++) Fix(8, i, Bit(i));
            Fix(8, 7, Bit(6));
            Fix(8, 8, Bit(7));
            Fix(7, 8, Bit(8));
            for (int i = 9; i < 15; i++) Fix(14 - i, 8, Bit(i));
            for (int i = 0; i < 8; i++) Fix(Size - 1 - i, 8, Bit(i));
            for (int i = 8; i < 15; i++) Fix(8, Size - 15 + i, Bit(i));
            Fix(8, Size - 8, true);
        }

        void DrawData(byte[] data)
        {
            int i = 0;
            for (int right = Size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int vert = 0; vert < Size; vert++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j;
                        int y = ((right + 1) & 2) == 0 ? Size - 1 - vert : vert;
                        if (_fixed[y, x] || i >= data.Length * 8) continue;
                        _dark[y, x] = ((data[i >> 3] >> (7 - (i & 7))) & 1) != 0;
                        i++;
                    }
            }
        }

        void ApplyMask(int mask)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    if (_fixed[y, x]) continue;
                    bool flip = mask switch
                    {
                        0 => (x + y) % 2 == 0,
                        1 => y % 2 == 0,
                        2 => x % 3 == 0,
                        3 => (x + y) % 3 == 0,
                        4 => (x / 3 + y / 2) % 2 == 0,
                        5 => x * y % 2 + x * y % 3 == 0,
                        6 => (x * y % 2 + x * y % 3) % 2 == 0,
                        _ => ((x + y) % 2 + x * y % 3) % 2 == 0,
                    };
                    _dark[y, x] ^= flip;
                }
        }

        // Điểm phạt của chuẩn: dãy cùng màu từ 5 ô, khối 2×2, hình giống ô định vị, lệch tỉ lệ đen trắng.
        int Penalty()
        {
            int score = 0, dark = 0;
            for (int a = 0; a < Size; a++)
                for (int turn = 0; turn < 2; turn++)
                {
                    bool At(int i) => turn == 0 ? _dark[a, i] : _dark[i, a];
                    int run = 0;
                    for (int i = 0; i < Size; i++)
                    {
                        run = i > 0 && At(i) == At(i - 1) ? run + 1 : 1;
                        if (run == 5) score += 3;
                        else if (run > 5) score++;
                        if (i + 7 <= Size && At(i) && !At(i + 1) && At(i + 2) && At(i + 3) && At(i + 4) && !At(i + 5) && At(i + 6)
                            && (Light(i - 4) || Light(i + 7)))
                            score += 40;
                    }
                    bool Light(int from)
                    {
                        for (int i = from; i < from + 4; i++) if (i >= 0 && i < Size && At(i)) return false;
                        return true;
                    }
                }
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    bool c = _dark[y, x];
                    if (c) dark++;
                    if (x + 1 < Size && y + 1 < Size && c == _dark[y, x + 1] && c == _dark[y + 1, x] && c == _dark[y + 1, x + 1]) score += 3;
                }
            int total = Size * Size;
            return score + ((Math.Abs(dark * 20 - total * 10) + total - 1) / total - 1) * 10;
        }
    }
}
