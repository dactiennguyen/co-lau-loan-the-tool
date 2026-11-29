using System;
using System.Collections.Generic;

namespace Games.Core.Auth
{
    /// <summary>
    /// Một lựa chọn trên một hàng của màn tạo nhân vật: tên hiện trên ô, bảng màu (hàng màu), tấm ảnh (hàng tóc, mặt)
    /// và giới tính dùng được.
    /// </summary>
    [Serializable]
    public sealed class CharacterChoice
    {
        /// <summary>Giới tính như trường <c>gender</c> của vật phẩm (data/items.json): 0 nam, 1 nữ; −1 là cả hai.</summary>
        public const int AnyGender = -1, Male = 0, Female = 1;

        public string name = "";
        public uint[] palette = new uint[0];
        /// <summary>Màu đại diện khi bảng màu không nói được màu nào là chính (bảng màu gốc nhiều màu); 0 là không có.</summary>
        public uint swatch;
        /// <summary>Số tấm ảnh nhân vật (tóc 50000…, mặt 60000…), 0 với hàng không có hình.</summary>
        public int sheet;
        public int gender = AnyGender;

        public CharacterChoice() { }
        public CharacterChoice(string name, params uint[] palette)
        {
            this.name = name;
            this.palette = palette ?? new uint[0];
        }

        /// <summary>Màu đại diện để tô hình xem trước: <see cref="swatch"/> nếu có, không thì màu đầu của bảng màu, hoặc trắng.</summary>
        public uint MainColor => swatch != 0 ? swatch : palette.Length > 0 ? palette[0] : 0xFFFFFFFF;

        /// <summary>
        /// Có đổi màu hình gốc không. Như khối ngoại hình của server: bảng một màu là màu đích để đổi;
        /// bảng nhiều màu (chính các màu gốc của hình) hoặc rỗng là giữ nguyên màu vẽ.
        /// </summary>
        public bool Recolors => palette.Length == 1;

        public bool FitsGender(int g) => gender == AnyGender || gender == g;
    }

    /// <summary>
    /// Các hàng của màn tạo nhân vật (lớp com.g.r.sqbp ở bản 1.1.1, com.g.t.sqbp ở 1.1.2). Chỉ số hàng bên dưới theo
    /// bảng chuỗi của game (Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ); màn hiện theo <see cref="DisplayOrder"/>.
    /// Kiểu tóc và khuôn mặt chia theo giới tính: đổi giới thì danh sách tóc, mặt đổi theo
    /// (docs/app/character-sprites.md#giới-tính). Trong game danh sách do server gửi (gói s2c/8, chưa bắt được);
    /// bộ mặc định dưới đây dựng từ khối ngoại hình của 237 người chơi.
    /// </summary>
    public sealed class CharacterOptionSet
    {
        public const int Gender = 0, Face = 1, Hair = 2, Skin = 3, HairColor = 4, Element = 5, Rows = 6;

        public static readonly string[] Titles = { "Giới Tính", "Khuôn Mặt", "Kiểu Tóc", "Màu Da", "Màu Tóc", "Hệ" };

        /// <summary>Thứ tự các hàng trên màn của game, từ trên xuống (đo trong game 1.1.2 bằng Frida).</summary>
        public static readonly int[] DisplayOrder = { Gender, Element, Face, Hair, HairColor, Skin };

        /// <summary>Mã hệ, như byte hệ của nhân vật trong s2c/9: 1 Hỏa, 2 Lôi, 4 Thủy.</summary>
        public static readonly int[] ElementIds = { 1, 2, 4 };
        public static readonly string[] ElementNames = { "Hỏa", "Lôi", "Thủy" };

        public readonly List<CharacterChoice>[] rows = new List<CharacterChoice>[Rows];

        public CharacterOptionSet()
        {
            for (int i = 0; i < Rows; i++) rows[i] = new List<CharacterChoice>();
        }

        /// <summary>Các lựa chọn của hàng dùng được với giới tính <paramref name="gender"/>.</summary>
        public List<CharacterChoice> Choices(int row, int gender) => rows[row].FindAll(c => c.FitsGender(gender));

        public int Count(int row, int gender) => rows[row].FindAll(c => c.FitsGender(gender)).Count;

        /// <summary>Lựa chọn thứ <paramref name="index"/> trong danh sách của giới tính đó (kẹp vào khoảng hợp lệ).</summary>
        public CharacterChoice Get(int row, int index, int gender)
        {
            List<CharacterChoice> list = Choices(row, gender);
            return list.Count == 0 ? new CharacterChoice() : list[Math.Max(0, Math.Min(index, list.Count - 1))];
        }

        /// <summary>Hàng không chia theo giới (giới tính, màu, hệ).</summary>
        public int Count(int row) => Count(row, CharacterChoice.Male);

        public CharacterChoice Get(int row, int index) => Get(row, index, CharacterChoice.Male);

        /// <summary>Giới tính của lựa chọn ở hàng Giới Tính: 0 nam, 1 nữ.</summary>
        public static int GenderOf(Appearance a) => a.gender == 1 ? CharacterChoice.Female : CharacterChoice.Male;

        /// <summary>Tên hệ theo mã hệ (1, 2, 4), hoặc chuỗi rỗng.</summary>
        public static string ElementName(int elementId)
        {
            int i = Array.IndexOf(ElementIds, elementId);
            return i < 0 ? "" : ElementNames[i];
        }

        /// <summary>Kiểm tra các chỉ số đã chọn nằm trong danh sách (tóc, mặt theo giới đã chọn). Trả null khi hợp lệ.</summary>
        public string Check(Appearance a)
        {
            int gender = GenderOf(a);
            int[] picked = { a.gender, a.face, a.hair, a.skin, a.hairTint, a.element };
            for (int row = 0; row < Rows; row++)
                if (picked[row] < 0 || picked[row] >= Count(row, gender)) return $"Chưa chọn {Titles[row]}";
            return null;
        }

        /// <summary>Bảng 9 màu gốc của tóc mà server gửi cho màu tóc "giữ nguyên" (khối ngoại hình).</summary>
        public static readonly uint[] HairKeep =
            { 0xFF525252, 0xFFBFBFBF, 0xFFFFFFFF, 0xFFA8A8A8, 0xFFBDC3FF, 0xFF3A3B59, 0xFF262640, 0xFF56566C, 0xFF77778D };

        /// <summary>Bảng 5 màu gốc của da mà server gửi cho màu da "giữ nguyên".</summary>
        public static readonly uint[] SkinKeep = { 0xFFF2F2F2, 0xFFFED3BA, 0xFF963903, 0xFFFB650E, 0xFFFC9255 };

        /// <summary>Tấm tóc và mặt theo giới: 237/237 người chơi đúng một nhóm (docs/app/character-sprites.md#giới-tính).</summary>
        public static readonly int[] MaleHair = { 50100, 50400, 50500 }, FemaleHair = { 50000, 50200, 50300 };
        public static readonly int[] MaleFaces = { 60300, 60400, 60500, 60600, 60700 }, FemaleFaces = { 60000, 60100, 60200, 60800, 60900 };

        public static CharacterOptionSet Default()
        {
            var set = new CharacterOptionSet();
            set.rows[Gender].Add(new CharacterChoice("Nam"));
            set.rows[Gender].Add(new CharacterChoice("Nữ"));
            void Sheets(int row, int[] sheets, int gender)
            {
                for (int i = 0; i < sheets.Length; i++)
                    set.rows[row].Add(new CharacterChoice("Kiểu " + (i + 1)) { sheet = sheets[i], gender = gender });
            }
            Sheets(Face, MaleFaces, CharacterChoice.Male);
            Sheets(Face, FemaleFaces, CharacterChoice.Female);
            Sheets(Hair, MaleHair, CharacterChoice.Male);
            Sheets(Hair, FemaleHair, CharacterChoice.Female);
            // Màu tóc và màu da: các màu đã thấy trong khối ngoại hình (server đánh số tóc 1, 2, 4, 9, 10, 13; da 1, 2, 4).
            // Lựa chọn đầu là số 1, giữ nguyên màu vẽ. Bảng đầy đủ, tên và thứ tự thật nằm trong s2c/8, chưa lưu được bản đủ.
            set.rows[Skin].Add(new CharacterChoice("Mặc định", SkinKeep) { swatch = 0xFFFFCCB1 });
            set.rows[Skin].Add(new CharacterChoice("Trắng hồng", 0xFFFFE9D4));
            set.rows[Skin].Add(new CharacterChoice("Trắng xám", 0xFFE2E1E6));
            // "Đen": tên đọc được trong 128 byte đầu của s2c/8, ngay sau bảng 9 màu gốc của tóc (docs/app/events/02-login.md).
            set.rows[HairColor].Add(new CharacterChoice("Đen", HairKeep) { swatch = 0xFF4E4C63 });
            set.rows[HairColor].Add(new CharacterChoice("Xanh nhạt", 0xFFD1F9FF));
            set.rows[HairColor].Add(new CharacterChoice("Đỏ", 0xFFCA1C19));
            set.rows[HairColor].Add(new CharacterChoice("Lam", 0xFF335AA3));
            set.rows[HairColor].Add(new CharacterChoice("Xanh ngọc", 0xFF49D2FF));
            set.rows[HairColor].Add(new CharacterChoice("Xanh lá", 0xFF278821));
            for (int i = 0; i < ElementNames.Length; i++) set.rows[Element].Add(new CharacterChoice(ElementNames[i]));
            return set;
        }
    }
}
