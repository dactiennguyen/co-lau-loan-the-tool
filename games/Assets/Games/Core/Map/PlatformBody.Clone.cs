using System;
using System.Reflection;

namespace Games.Core.Map
{
    // docs/app/quest-pathfind.md#bộ-tìm-đường-của-remake
    public sealed partial class PlatformBody
    {
        // Chỉ các trường cần chép sâu hay bỏ trống; trường giá trị đã được MemberwiseClone chép. Lọc theo kiểu một lần nên trường mới
        // thêm vào PlatformBody cũng được xử lý đúng mà không phải sửa ở đây.
        static readonly FieldInfo[] AllFields = typeof(PlatformBody).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        static readonly FieldInfo[] ArrayFields = Array.FindAll(AllFields, f => f.FieldType.IsArray);
        static readonly FieldInfo[] TickFields = Array.FindAll(AllFields, f => f.FieldType == typeof(FrameTicks));
        static readonly FieldInfo[] DelegateFields = Array.FindAll(AllFields, f => typeof(Delegate).IsAssignableFrom(f.FieldType));

        /// <summary>
        /// Bản sao để thử trước một chuỗi phím (tìm đường): mảng và bộ đếm tick được chép riêng, mọi delegate bỏ trống để
        /// bản sao không gọi ra màn hình, âm thanh hay bảng phím của bản thật. Lưới bản đồ dùng chung (chỉ đọc).
        /// </summary>
        public PlatformBody Clone()
        {
            var c = (PlatformBody)MemberwiseClone();
            foreach (FieldInfo f in ArrayFields)
                if (f.GetValue(this) is Array a) f.SetValue(c, a.Clone());
            foreach (FieldInfo f in TickFields)
                if (f.GetValue(this) is FrameTicks t) f.SetValue(c, t.Copy());
            foreach (FieldInfo f in DelegateFields) f.SetValue(c, null);
            return c;
        }

        /// <summary>Lưới bản đồ thân đang đứng (bộ tìm đường giữ đồ thị theo lưới, như <c>sql.d</c> theo mã bản đồ).</summary>
        public MapLayout Layout => _layout;

        /// <summary><c>sqcf.b()</c>: xoá cờ phím và hai đệm (tìm đường dừng hay tới nơi, sqa.a(String) 0x1a33100), không xoá bảng
        /// phím như <see cref="ReleaseKeys"/>.</summary>
        public void DropKeys() => ClearKeys();
    }
}
