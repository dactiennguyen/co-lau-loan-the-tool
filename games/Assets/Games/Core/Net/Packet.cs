using System;
using System.Collections.Generic;
using System.Text;

namespace Games.Core.Net
{
    /// <summary>
    /// Đọc dữ liệu một gói của server bản làm lại (game-server/src/protocol.rs): số nguyên big-endian, chuỗi là
    /// <c>u16</c> số byte rồi UTF-8. Thiếu byte thì ném <see cref="FormatException"/>.
    /// </summary>
    public sealed class PacketReader
    {
        readonly byte[] data;
        int at;

        public PacketReader(byte[] data) => this.data = data ?? throw new ArgumentNullException(nameof(data));

        public int Remaining => data.Length - at;
        public bool Done => at == data.Length;

        byte[] Take(int n)
        {
            if (n < 0 || n > Remaining) throw new FormatException($"Gói thiếu byte: cần {n} ở byte {at}, còn {Remaining}");
            var b = new byte[n];
            Array.Copy(data, at, b, 0, n);
            at += n;
            return b;
        }

        public int U8() { byte[] b = Take(1); return b[0]; }
        public int U16() { byte[] b = Take(2); return (b[0] << 8) | b[1]; }
        public uint U32() { byte[] b = Take(4); return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3]; }
        public string Str() => Encoding.UTF8.GetString(Take(U16()));
        /// <summary><paramref name="n"/> byte nguyên trạng, cặp với <c>Writer::raw</c> của server.</summary>
        public byte[] Raw(int n) => Take(n);

        /// <summary>Ném lỗi nếu gói còn thừa byte (server coi gói thừa byte là sai, client cũng vậy).</summary>
        public void End()
        {
            if (!Done) throw new FormatException($"Gói thừa {Remaining} byte");
        }
    }

    /// <summary>Ghi dữ liệu một gói theo cùng quy ước với <see cref="PacketReader"/>.</summary>
    public sealed class PacketWriter
    {
        readonly List<byte> bytes = new List<byte>();

        public PacketWriter U8(int v) { bytes.Add((byte)v); return this; }
        public PacketWriter U16(int v) { bytes.Add((byte)(v >> 8)); bytes.Add((byte)v); return this; }
        public PacketWriter U32(uint v)
        {
            bytes.Add((byte)(v >> 24)); bytes.Add((byte)(v >> 16)); bytes.Add((byte)(v >> 8)); bytes.Add((byte)v);
            return this;
        }
        public PacketWriter Str(string s)
        {
            byte[] b = Encoding.UTF8.GetBytes(s ?? "");
            if (b.Length > ushort.MaxValue) throw new ArgumentException("Chuỗi quá 65.535 byte");
            U16(b.Length);
            bytes.AddRange(b);
            return this;
        }
        public PacketWriter Raw(byte[] b) { bytes.AddRange(b); return this; }
        public byte[] ToArray() => bytes.ToArray();
    }
}
