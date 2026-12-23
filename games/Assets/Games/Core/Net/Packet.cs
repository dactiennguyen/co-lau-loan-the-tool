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

        /// <summary>Lấy <paramref name="n"/> byte kế tiếp: trả vị trí đầu của chúng trong gói. Số đọc thẳng từ gói, không chép ra mảng
        /// mới (mỗi gói đọc hàng chục số).</summary>
        int Advance(int n)
        {
            if (n < 0 || n > Remaining) throw new FormatException($"Gói thiếu byte: cần {n} ở byte {_at}, còn {Remaining}");
            int at = _at;
            _at += n;
            return at;
        }

        public int U8() => _data[Advance(1)];
        public int U16()
        {
            int i = Advance(2);
            return (_data[i] << 8) | _data[i + 1];
        }
        public uint U32()
        {
            int i = Advance(4);
            return ((uint)_data[i] << 24) | ((uint)_data[i + 1] << 16) | ((uint)_data[i + 2] << 8) | _data[i + 3];
        }
        public ulong U64() => ((ulong)U32() << 32) | U32();
        public string Str()
        {
            int n = U16();
            return Encoding.UTF8.GetString(_data, Advance(n), n);
        }
        public byte[] Raw(int n)
        {
            int at = Advance(n);
            byte[] b = new byte[n];
            Array.Copy(_data, at, b, 0, n);
            return b;
        }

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
