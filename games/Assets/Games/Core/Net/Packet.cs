using System;
using System.Collections.Generic;
using System.Text;

namespace Games.Core.Net
{
    public sealed class PacketReader
    {
        readonly byte[] _data;
        int _at;

        public PacketReader(byte[] data) => _data = data ?? throw new ArgumentNullException(nameof(data));

        public int Remaining => _data.Length - _at;
        public bool Done => _at == _data.Length;

        byte[] Take(int n)
        {
            if (n < 0 || n > Remaining) throw new FormatException($"Gói thiếu byte: cần {n} ở byte {_at}, còn {Remaining}");
            byte[] b = new byte[n];
            Array.Copy(_data, _at, b, 0, n);
            _at += n;
            return b;
        }

        public int U8() { byte[] b = Take(1); return b[0]; }
        public int U16() { byte[] b = Take(2); return (b[0] << 8) | b[1]; }
        public uint U32() { byte[] b = Take(4); return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3]; }
        public ulong U64() => ((ulong)U32() << 32) | U32();
        public string Str() => Encoding.UTF8.GetString(Take(U16()));
        public byte[] Raw(int n) => Take(n);

        public void End()
        {
            if (!Done) throw new FormatException($"Gói thừa {Remaining} byte");
        }
    }

    public sealed class PacketWriter
    {
        readonly List<byte> _bytes = new List<byte>();

        public PacketWriter U8(int v) { _bytes.Add((byte)v); return this; }
        public PacketWriter U16(int v) { _bytes.Add((byte)(v >> 8)); _bytes.Add((byte)v); return this; }
        public PacketWriter U32(uint v)
        {
            _bytes.Add((byte)(v >> 24)); _bytes.Add((byte)(v >> 16)); _bytes.Add((byte)(v >> 8)); _bytes.Add((byte)v);
            return this;
        }
        public PacketWriter U64(ulong v) => U32((uint)(v >> 32)).U32((uint)v);

        public PacketWriter Str(string s)
        {
            byte[] b = Encoding.UTF8.GetBytes(s ?? "");
            if (b.Length > ushort.MaxValue) throw new ArgumentException("Chuỗi quá 65.535 byte");
            U16(b.Length);
            _bytes.AddRange(b);
            return this;
        }
        public PacketWriter Raw(byte[] b) { _bytes.AddRange(b); return this; }
        public byte[] ToArray() => _bytes.ToArray();
    }
}
