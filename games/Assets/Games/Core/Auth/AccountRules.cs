using System;
using System.Text;
using System.Text.RegularExpressions;
using Games.Core.Specs;

namespace Games.Core.Auth
{
    public sealed class RegisterForm
    {
        public string Username = "";
        public string Password = "";
        public string Confirm = "";
        public string FullName = "";
        public DateTime? BirthDate;
        public string Email = "";
    }

    public static class AccountRules
    {
        static readonly Regex UsernamePattern = new Regex(AccountSpec.UsernamePattern);
        static readonly Regex GmailLocalPattern = new Regex(AccountSpec.GmailLocalPattern);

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

        public static string NormalizeEmail(string email) => (email ?? "").Trim().ToLowerInvariant();

        public static string CheckEmail(string email)
        {
            string e = NormalizeEmail(email);
            if (e.Length == 0) return "Vui lòng nhập email!";
            if (!e.EndsWith(AccountSpec.GmailDomain, StringComparison.Ordinal)) return "Chỉ nhận email Gmail (đuôi @gmail.com)!";
            string local = e.Substring(0, e.Length - AccountSpec.GmailDomain.Length);
            if (local.Length < AccountSpec.GmailLocalMin || local.Length > AccountSpec.GmailLocalMax || !GmailLocalPattern.IsMatch(local))
                return "Địa chỉ Gmail không hợp lệ!";
            return null;
        }

        public static string CheckRegister(RegisterForm f, DateTime today)
        {
            return CheckUsername(f.Username) ?? CheckPassword(f.Password) ?? CheckConfirm(f.Password, f.Confirm) ??
                   CheckFullName(f.FullName) ?? CheckBirthDate(f.BirthDate, today) ?? CheckEmail(f.Email);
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
