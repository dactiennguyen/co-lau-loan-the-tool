using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Games
{
    /// <summary>
    /// Mã hoá gói dữ liệu tải sau (games/README.md mục "Dữ liệu tải sau"): AES-128-CTR, mỗi file một nonce lấy từ tên file
    /// (tên gói có mã băm nên mỗi bản một nonce). CTR không thêm byte nào, khối nào cũng giải riêng được nên đọc nhảy chỗ được
    /// (<see cref="DecryptStream"/>, cho <c>AssetBundle.LoadFromStream</c>). Mã hoá và giải mã là cùng một phép XOR.
    /// Khoá nằm trong app nên chỉ chặn được công cụ đọc gói có sẵn (như game gốc: AES-128 với khoá trong lib).
    /// </summary>
    public static partial class ContentCrypto
    {
        public const int Block = 16;

        // Khoá dev (repo nguồn public nên ai cũng thấy). Bản build CI thay bằng khoá thật từ secret GAME_CONTENT_KEY:
        // CiBuild sinh file ContentKey.Build.cs (không commit) cài BuildKey, cùng một khoá cho cả gói dữ liệu và bản cài.
        static readonly byte[] DevA = { 0x5e, 0x91, 0x2c, 0xd4, 0x07, 0xb3, 0x68, 0xfa };
        static readonly byte[] DevB = { 0x3b, 0xc6, 0x1f, 0x84, 0xe2, 0x59, 0xa0, 0x7d };

        static partial void BuildKey(byte[] key);

        static byte[] Key()
        {
            var k = new byte[16];
            for (int i = 0; i < 8; i++)
            {
                k[i] = (byte)(DevA[i] ^ 0xa5);
                k[i + 8] = (byte)(DevB[i] ^ DevA[7 - i]);
            }
            BuildKey(k);
            return k;
        }

        /// <summary>Nonce 8 byte của một file: FNV-1a 64 bit của tên file (không có thư mục).</summary>
        public static ulong Nonce(string fileName)
        {
            ulong h = 14695981039346656037UL;
            foreach (byte b in Encoding.UTF8.GetBytes(fileName))
            {
                h ^= b;
                h *= 1099511628211UL;
            }
            return h;
        }

        /// <summary>
        /// Mã nhận diện khoá (8 ký tự hex: 4 byte đầu của AES(khoá, 0)). Kho trên máy để trong thư mục có mã này, nên đổi khoá
        /// (thêm hay đổi secret GAME_CONTENT_KEY) thì app tải lại chứ không mở gói mã hoá bằng khoá cũ.
        /// </summary>
        public static string KeyId
        {
            get
            {
                using (Aes aes = Aes.Create())
                {
                    aes.Mode = CipherMode.ECB;
                    aes.Padding = PaddingMode.None;
                    aes.Key = Key();
                    using (ICryptoTransform enc = aes.CreateEncryptor())
                    {
                        var block = new byte[Block];
                        enc.TransformBlock(new byte[Block], 0, Block, block, 0);
                        return BitConverter.ToString(block, 0, 4).Replace("-", "").ToLowerInvariant();
                    }
                }
            }
        }

        /// <summary>
        /// Bộ sinh dòng khoá: khối thứ n = AES(khoá, nonce ‖ n), cả hai số big-endian. Mỗi lần sinh đúng các khối cần cho
        /// đoạn đang đọc (tối đa <see cref="MaxBlocks"/> khối trong một lời gọi AES) và giữ lại để lần đọc kề sau dùng tiếp:
        /// Unity đọc gói bằng nhiều lần đọc nhỏ rải rác, sinh thừa thì chậm.
        /// </summary>
        public sealed class KeyStream : IDisposable
        {
            const int MaxBlocks = 256;

            readonly ICryptoTransform _aes;
            readonly byte[] _counters = new byte[MaxBlocks * Block];
            readonly byte[] _keys = new byte[MaxBlocks * Block];
            readonly byte[] _nonce = new byte[8];
            long _first = -1; // khối đầu đang giữ trong _keys
            int _count;       // số khối đang giữ

            public KeyStream(string fileName)
            {
                using (Aes aes = Aes.Create())
                {
                    aes.Mode = CipherMode.ECB;
                    aes.Padding = PaddingMode.None;
                    aes.Key = Key();
                    _aes = aes.CreateEncryptor();
                }
                ulong nonce = Nonce(fileName);
                for (int i = 0; i < 8; i++) _nonce[i] = (byte)(nonce >> (56 - 8 * i));
            }

            /// <summary>XOR <paramref name="count"/> byte của <paramref name="buffer"/> với dòng khoá tại vị trí <paramref name="position"/> trong file.</summary>
            public void Apply(byte[] buffer, int offset, int count, long position)
            {
                int i = 0;
                while (i < count)
                {
                    long pos = position + i;
                    long block = pos / Block;
                    int at = (int)(pos % Block);
                    int blocks = (int)Math.Min(MaxBlocks, ((long)at + count - i + Block - 1) / Block);
                    if (block < _first || block + blocks > _first + _count) Fill(block, blocks);
                    int start = (int)(block - _first) * Block + at;
                    int n = Math.Min(blocks * Block - at, count - i);
                    for (int j = 0; j < n; j++) buffer[offset + i + j] ^= _keys[start + j];
                    i += n;
                }
            }

            void Fill(long first, int blocks)
            {
                for (int b = 0; b < blocks; b++)
                {
                    int o = b * Block;
                    Buffer.BlockCopy(_nonce, 0, _counters, o, 8);
                    long index = first + b;
                    for (int i = 0; i < 8; i++) _counters[o + 8 + i] = (byte)(index >> (56 - 8 * i));
                }
                _aes.TransformBlock(_counters, 0, blocks * Block, _keys, 0);
                _first = first;
                _count = blocks;
            }

            public void Dispose() => _aes.Dispose();
        }

        /// <summary>
        /// Mã hoá (hay giải mã) cả file <paramref name="source"/> ra <paramref name="target"/>; nonce theo <paramref name="fileName"/>.
        /// <paramref name="progress"/> nhận số byte đã xong sau mỗi đoạn (gọi từ luồng đang chạy hàm này).
        /// </summary>
        public static void Transform(string source, string target, string fileName, Action<long> progress = null)
        {
            var buffer = new byte[1 << 20];
            using (var ks = new KeyStream(fileName))
            using (FileStream input = File.OpenRead(source))
            using (FileStream output = File.Create(target))
            {
                long pos = 0;
                int n;
                while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ks.Apply(buffer, 0, n, pos);
                    output.Write(buffer, 0, n);
                    pos += n;
                    progress?.Invoke(pos);
                }
                output.Flush(true); // xuống đĩa thật trước khi đổi tên thành file trong kho (mất điện không để lại file cụt)
            }
        }

        /// <summary>Luồng chỉ đọc, giải mã file đã mã hoá theo vị trí; tua được (cho <c>AssetBundle.LoadFromStream</c>).</summary>
        public sealed class DecryptStream : Stream
        {
            readonly FileStream _file;
            readonly KeyStream _keys;

            public DecryptStream(string path, string fileName)
            {
                _file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
                _keys = new KeyStream(fileName);
            }

            readonly object _lock = new object();

            public override int Read(byte[] buffer, int offset, int count)
            {
                lock (_lock)
                {
                    long pos = _file.Position;
                    int n = _file.Read(buffer, offset, count);
                    if (n > 0) _keys.Apply(buffer, offset, n, pos);
                    return n;
                }
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                lock (_lock) return _file.Seek(offset, origin);
            }
            public override bool CanRead => true;
            public override bool CanSeek => true;
            public override bool CanWrite => false;
            public override long Length => _file.Length;

            public override long Position
            {
                get { lock (_lock) return _file.Position; }
                set { lock (_lock) _file.Position = value; }
            }

            public override void Flush() { }
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _file.Dispose();
                    _keys.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
