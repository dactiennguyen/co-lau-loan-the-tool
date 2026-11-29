using System;
using System.Collections.Generic;

namespace Games.Core.Auth
{
    /// <summary>Một lựa chọn trên một hàng của màn tạo nhân vật: tên hiện trên ô ‹ › và bảng màu ARGB (có thể rỗng).</summary>
    [Serializable]
    public sealed class CharacterChoice
    {
        public string name = "";
        public uint[] palette = new uint[0];

        public CharacterChoice() { }
        public CharacterChoice(string name, params uint[] palette)
        {
            this.name = name;
            this.palette = palette ?? new uint[0];
        }

        /// <summary>Màu đại diện để tô hình xem trước (màu đầu của bảng màu), hoặc trắng khi không có.</summary>
        public uint MainColor => palette.Length > 0 ? palette[0] : 0xFFFFFFFF;
    }

    /// <summary>
    /// Các hàng của màn tạo nhân vật, theo màn trong game (lớp com.g.r.sqbp, bản 1.1.1): sáu hàng theo thứ tự
    /// Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ; tạo nhân vật gửi tên và sáu số (chỉ số của mỗi hàng).
    /// Trong game, danh sách lựa chọn do server gửi (gói s2c/8: tên lựa chọn và bảng màu); bộ mặc định dưới đây là
    /// bộ tạm để chạy trên máy, sau này thay bằng bộ đọc từ server.
    /// </summary>
    public sealed class CharacterOptionSet
    {
        public const int Gender = 0, Face = 1, Hair = 2, Skin = 3, HairColor = 4, Element = 5, Rows = 6;

        public static readonly string[] Titles = { "Giới Tính", "Khuôn Mặt", "Kiểu Tóc", "Màu Da", "Màu Tóc", "Hệ" };

        /// <summary>Mã hệ, như byte hệ của nhân vật trong s2c/9: 1 Hỏa, 2 Lôi, 4 Thủy.</summary>
        public static readonly int[] ElementIds = { 1, 2, 4 };
        public static readonly string[] ElementNames = { "Hỏa", "Lôi", "Thủy" };

        public readonly List<CharacterChoice>[] rows = new List<CharacterChoice>[Rows];

        public CharacterOptionSet()
        {
            for (int i = 0; i < Rows; i++) rows[i] = new List<CharacterChoice>();
        }

        public int Count(int row) => rows[row].Count;

        public CharacterChoice Get(int row, int index) =>
            rows[row].Count == 0 ? new CharacterChoice() : rows[row][Math.Max(0, Math.Min(index, rows[row].Count - 1))];

        /// <summary>Tên hệ theo mã hệ (1, 2, 4), hoặc chuỗi rỗng.</summary>
        public static string ElementName(int elementId)
        {
            int i = Array.IndexOf(ElementIds, elementId);
            return i < 0 ? "" : ElementNames[i];
        }

        /// <summary>Kiểm tra các chỉ số đã chọn nằm trong danh sách. Trả null khi hợp lệ.</summary>
        public string Check(Appearance a)
        {
            int[] picked = { a.gender, a.face, a.hair, a.skin, a.hairTint, a.element };
            for (int row = 0; row < Rows; row++)
                if (picked[row] < 0 || picked[row] >= Count(row)) return $"Chưa chọn {Titles[row]}";
            return null;
        }

        public static CharacterOptionSet Default()
        {
            var set = new CharacterOptionSet();
            set.rows[Gender].Add(new CharacterChoice("Nam"));
            set.rows[Gender].Add(new CharacterChoice("Nữ"));
            for (int i = 1; i <= 4; i++) set.rows[Face].Add(new CharacterChoice("Kiểu " + i));
            for (int i = 1; i <= 5; i++) set.rows[Hair].Add(new CharacterChoice("Kiểu " + i));
            set.rows[Skin].Add(new CharacterChoice("Sáng", 0xFFF6D7BC));
            set.rows[Skin].Add(new CharacterChoice("Hồng", 0xFFF1C9A5));
            set.rows[Skin].Add(new CharacterChoice("Ngăm", 0xFFE0AC84));
            set.rows[Skin].Add(new CharacterChoice("Nâu", 0xFFC68B62));
            set.rows[Skin].Add(new CharacterChoice("Đậm", 0xFF8D5A3B));
            set.rows[HairColor].Add(new CharacterChoice("Đen", 0xFF2B1B10));
            set.rows[HairColor].Add(new CharacterChoice("Nâu đậm", 0xFF5A3A22));
            set.rows[HairColor].Add(new CharacterChoice("Nâu", 0xFF9C6B3C));
            set.rows[HairColor].Add(new CharacterChoice("Vàng", 0xFFD8C08A));
            set.rows[HairColor].Add(new CharacterChoice("Đỏ", 0xFF8E2F2F));
            set.rows[HairColor].Add(new CharacterChoice("Lam", 0xFF3A3F6B));
            set.rows[HairColor].Add(new CharacterChoice("Bạc", 0xFFB9B9C2));
            for (int i = 0; i < ElementNames.Length; i++) set.rows[Element].Add(new CharacterChoice(ElementNames[i]));
            return set;
        }
    }
}
