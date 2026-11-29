using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Games.Core.Auth
{
    /// <summary>Các ô của form đăng ký, theo form đăng ký trong game (lớp com.g.e.sqfx của bản 1.1.1).</summary>
    public sealed class RegisterForm
    {
        public string username = "";
        public string password = "";
        public string confirm = "";
        public string fullName = "";
        public DateTime? birthDate;
        public string phone = "";
    }

    /// <summary>
    /// Luật nhập tên tài khoản, mật khẩu, họ tên, ngày sinh, số điện thoại, tên nhân vật. Trả null khi hợp lệ, hoặc câu báo lỗi.
    /// Độ dài và câu báo lỗi của form đăng ký lấy từ chuỗi trong thư viện của game (bản 1.1.1).
    /// </summary>
    public static class AccountRules
    {
        public const int UsernameMin = 6, UsernameMax = 50;
        public const int PasswordMin = 6, PasswordMax = 50;
        public const int FullNameMin = 3, FullNameMax = 100;
        public const int PhoneMax = 15;
        /// <summary>Ô năm của ngày sinh liệt kê từ năm nay lùi về trước bấy nhiêu năm.</summary>
        public const int BirthYears = 100;
        /// <summary>Tên nhân vật 5–15 ký tự, như game ("Tên nhân vật từ 5 đến 15 ký tự!").</summary>
        public const int CharacterMin = 5, CharacterMax = 15;
        public const string DateFormat = "yyyy-MM-dd";

        // Game chỉ kiểm độ dài; giới hạn ký tự là của bản này, để tên đăng nhập không có dấu cách hay dấu tiếng Việt.
        static readonly Regex UsernamePattern = new Regex("^[a-z0-9_]+$");

        public static string Normalize(string username) => (username ?? "").Trim().ToLowerInvariant();

        /// <summary>Bỏ khoảng trắng hai đầu, gộp nhiều dấu cách liền nhau, đưa chữ có dấu về dạng dựng sẵn (NFC).</summary>
        public static string NormalizeFullName(string fullName) =>
            Regex.Replace((fullName ?? "").Normalize(NormalizationForm.FormC).Trim(), @"\s+", " ");

        public static string CheckUsername(string username)
        {
            string u = Normalize(username);
            if (u.Length < UsernameMin || u.Length > UsernameMax)
                return $"Tên tài khoản từ {UsernameMin} đến {UsernameMax} ký tự!";
            if (!UsernamePattern.IsMatch(u)) return "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!";
            return null;
        }

        public static string CheckPassword(string password)
        {
            int n = (password ?? "").Length;
            if (n < PasswordMin || n > PasswordMax) return $"Mật khẩu từ {PasswordMin} đến {PasswordMax} ký tự!";
            return null;
        }

        public static string CheckConfirm(string password, string confirm) =>
            password != confirm ? "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!" : null;

        public static string CheckFullName(string fullName)
        {
            string n = NormalizeFullName(fullName);
            if (n.Length == 0) return "Vui lòng nhập họ và tên!";
            if (n.Length < FullNameMin || n.Length > FullNameMax)
                return $"Họ và tên từ {FullNameMin} đến {FullNameMax} ký tự!";
            return null;
        }

        public static string CheckBirthDate(DateTime? birthDate, DateTime today)
        {
            if (birthDate == null) return "Vui lòng chọn ngày sinh!";
            DateTime d = birthDate.Value.Date;
            if (d > today.Date) return "Ngày sinh không được sau hôm nay!";
            if (d.Year <= today.Year - BirthYears) return "Ngày sinh không hợp lệ!";
            return null;
        }

        public static string CheckPhone(string phone)
        {
            string p = (phone ?? "").Trim();
            if (p.Length == 0) return "Vui lòng nhập số điện thoại!";
            if (p.Length > PhoneMax) return $"Số điện thoại nhiều nhất {PhoneMax} chữ số!";
            foreach (char ch in p)
                if (ch < '0' || ch > '9') return "Số điện thoại chỉ gồm chữ số!";
            return null;
        }

        /// <summary>Lỗi đầu tiên theo thứ tự các ô trên form.</summary>
        public static string CheckRegister(RegisterForm f, DateTime today)
        {
            return CheckUsername(f.username) ?? CheckPassword(f.password) ?? CheckConfirm(f.password, f.confirm) ??
                   CheckFullName(f.fullName) ?? CheckBirthDate(f.birthDate, today) ?? CheckPhone(f.phone);
        }

        public static string CheckCharacterName(string name)
        {
            string n = (name ?? "").Trim();
            if (n.Length == 0) return "Chưa nhập tên nhân vật";
            if (n.Length < CharacterMin || n.Length > CharacterMax)
                return $"Tên nhân vật từ {CharacterMin} đến {CharacterMax} ký tự!";
            // Giới hạn ký tự là của bản này; game chỉ báo độ dài.
            foreach (char ch in n)
                if (!char.IsLetterOrDigit(ch) && ch != ' ') return "Tên nhân vật chỉ gồm chữ, số và dấu cách!";
            return null;
        }
    }
}
