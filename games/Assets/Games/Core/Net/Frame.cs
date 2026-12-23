using System;
using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Net
{
    /// <summary>Một gói đã tách khỏi luồng TCP: mã gói và phần dữ liệu (không gồm 6 byte đầu).</summary>
    public readonly struct Frame
    {
        public readonly int Opcode;
        public readonly byte[] Payload;

        public Frame(int opcode, byte[] payload)
        {
            Opcode = opcode;
            Payload = payload ?? Array.Empty<byte>();
        }

        public PacketReader Reader() => new PacketReader(Payload);

        public override string ToString() => L.F("net.frame.text", ("opcode", Opcode), ("bytes", Payload.Length));
    }

    /// <summary>
    /// Khung gói của giao thức: <c>[u32 BE N][u16 BE opcode][N − 2 byte dữ liệu]</c>, N tính cả 2 byte opcode,
    /// 2 ≤ N ≤ 65 536 (game-server/README.md, mục "Giao thức").
    /// </summary>
    public static class FrameCodec
    {
        public const int HeaderBytes = 6;
        public const int MinLength = 2;
        public const int MaxLength = 65536;

        public static byte[] Encode(int opcode, byte[] payload)
        {
            payload = payload ?? Array.Empty<byte>();
            if (opcode < 0 || opcode > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(opcode));
            int n = payload.Length + 2;
            if (n > MaxLength) throw new ArgumentException($"Gói {opcode} quá lớn: {payload.Length} byte dữ liệu");
            var bytes = new byte[4 + n];
            bytes[0] = (byte)(n >> 24);
            bytes[1] = (byte)(n >> 16);
            bytes[2] = (byte)(n >> 8);
            bytes[3] = (byte)n;
            bytes[4] = (byte)(opcode >> 8);
            bytes[5] = (byte)opcode;
            Buffer.BlockCopy(payload, 0, bytes, HeaderBytes, payload.Length);
            return bytes;
        }
    }

    /// <summary>
    /// Tách gói từ luồng byte: TCP có thể cắt một gói làm nhiều lần đọc, hay gộp nhiều gói vào một lần. Độ dài sai
    /// (ngoài 2..65 536) thì ném <see cref="FormatException"/>: luồng đã lệch, phải đóng kết nối.
    /// </summary>
    public sealed class FrameDecoder
    {
        byte[] _buf = new byte[8192];
        int _len;

        public int Buffered => _len;

        public void Feed(byte[] data, int offset, int count, List<Frame> output)
        {
            if (count <= 0) return;
            if (_len + count > _buf.Length)
            {
                int size = _buf.Length;
                while (size < _len + count) size *= 2;
                Array.Resize(ref _buf, size);
            }
            Buffer.BlockCopy(data, offset, _buf, _len, count);
            _len += count;

            int at = 0;
            while (_len - at >= 4)
            {
                long n = ((long)_buf[at] << 24) | ((long)_buf[at + 1] << 16) | ((long)_buf[at + 2] << 8) | _buf[at + 3];
                if (n < FrameCodec.MinLength || n > FrameCodec.MaxLength)
                    throw new FormatException($"Độ dài gói sai: {n} (phải 2..65536)");
                if (_len - at < 4 + n) break;
                int opcode = (_buf[at + 4] << 8) | _buf[at + 5];
                var payload = new byte[n - 2];
                Buffer.BlockCopy(_buf, at + FrameCodec.HeaderBytes, payload, 0, payload.Length);
                output.Add(new Frame(opcode, payload));
                at += 4 + (int)n;
            }
            if (at > 0)
            {
                Buffer.BlockCopy(_buf, at, _buf, 0, _len - at);
                _len -= at;
            }
        }
    }
}
