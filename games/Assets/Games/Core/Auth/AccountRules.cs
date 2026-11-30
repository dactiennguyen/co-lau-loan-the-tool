using System;
using System.Text;
using System.Text.RegularExpressions;
using Games.Core.Specs;

namespace Games.Core.Auth
{
    public sealed class RegisterForm
    {
        public string username = "";
        public string password = "";
        public string confirm = "";
        public string fullName = "";
        public DateTime? birthDate;
        public string phone = "";
    }

    public static class AccountRules
    {
        public const int UsernameMax = AccountSpec.UsernameMax;
        public const int PasswordMax = AccountSpec.PasswordMax;
        public const int FullNameMax = AccountSpec.FullNameMax;
        public const int PhoneMax = AccountSpec.PhoneMax;
        public const int BirthYears = AccountSpec.BirthYears;
        public const int CharacterMax = AccountSpec.CharacterMax;

        static readonly Regex UsernamePattern = new Regex(AccountSpec.UsernamePattern);

        public static string Normalize(string username) => (username ?? "").Trim().ToLowerInvariant();

        public static string NormalizeFullName(string fullName) =>
            Regex.Replace((fullName ?? "").Normalize(NormalizationForm.FormC).Trim(), @"\s+", " ");

        public static string CheckUsername(string username)
        {
            string u = Normalize(username);
            if (u.Length < AccountSpec.UsernameMin || u.Length > AccountSpec.UsernameMax)
                return $"Tên tài khoản từ {AccountSpec.UsernameMin} đến {AccountSpec.UsernameMax} ký tự!";
            if (!UsernamePattern.IsMatch(u)) return "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!";
            return null;
        }

        public static string CheckPassword(string password)
        {
            int n = (password ?? "").Length;
            if (n < AccountSpec.PasswordMin || n > AccountSpec.PasswordMax) return $"Mật khẩu từ {AccountSpec.PasswordMin} đến {AccountSpec.PasswordMax} ký tự!";
            return null;
        }

        public static string CheckConfirm(string password, string confirm) =>
            password != confirm ? "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!" : null;

        public static string CheckFullName(string fullName)
        {
            string n = NormalizeFullName(fullName);
            if (n.Length == 0) return "Vui lòng nhập họ và tên!";
            if (n.Length < AccountSpec.FullNameMin || n.Length > AccountSpec.FullNameMax)
                return $"Họ và tên từ {AccountSpec.FullNameMin} đến {AccountSpec.FullNameMax} ký tự!";
            return null;
        }

        public static string CheckBirthDate(DateTime? birthDate, DateTime today)
        {
            if (birthDate == null) return "Vui lòng chọn ngày sinh!";
            DateTime d = birthDate.Value.Date;
            if (d > today.Date) return "Ngày sinh không được sau hôm nay!";
            if (d.Year <= today.Year - AccountSpec.BirthYears) return "Ngày sinh không hợp lệ!";
            return null;
        }

        public static string CheckPhone(string phone)
        {
            string p = (phone ?? "").Trim();
            if (p.Length == 0) return "Vui lòng nhập số điện thoại!";
            if (p.Length > AccountSpec.PhoneMax) return $"Số điện thoại nhiều nhất {AccountSpec.PhoneMax} chữ số!";
            foreach (char ch in p)
                if (ch < '0' || ch > '9') return "Số điện thoại chỉ gồm chữ số!";
            return null;
        }

        public static string CheckRegister(RegisterForm f, DateTime today)
        {
            return CheckUsername(f.username) ?? CheckPassword(f.password) ?? CheckConfirm(f.password, f.confirm) ??
                   CheckFullName(f.fullName) ?? CheckBirthDate(f.birthDate, today) ?? CheckPhone(f.phone);
        }

        public static string CheckCharacterName(string name)
        {
            string n = (name ?? "").Trim();
            if (n.Length == 0) return "Chưa nhập tên nhân vật";
            if (n.Length < AccountSpec.CharacterMin || n.Length > AccountSpec.CharacterMax)
                return $"Tên nhân vật từ {AccountSpec.CharacterMin} đến {AccountSpec.CharacterMax} ký tự!";
            foreach (char ch in n)
                if (!char.IsLetterOrDigit(ch) && ch != ' ') return "Tên nhân vật chỉ gồm chữ, số và dấu cách!";
            return null;
        }
    }
}
