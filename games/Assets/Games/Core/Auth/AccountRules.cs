using System;
using System.Text;
using System.Text.RegularExpressions;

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
        /// <summary>Mã của ảnh xác nhận đang hiện (<see cref="CaptchaImage.Id"/>); 0 khi không có ô mã.</summary>
        public uint CaptchaId;
        /// <summary>Chữ người chơi gõ trong ô mã xác nhận.</summary>
        public string Captcha = "";
    }

    public static class AccountRules
    {
        static readonly Regex UsernamePattern = new Regex(AccountSpec.UsernamePattern);
        static readonly Regex GmailLocalPattern = new Regex(AccountSpec.GmailLocalPattern);

        public static string Normalize(string? username) => (username ?? "").Trim().ToLowerInvariant();

        public static string NormalizeFullName(string? fullName) =>
            Regex.Replace((fullName ?? "").Normalize(NormalizationForm.FormC).Trim(), @"\s+", " ");

        public static AccountError CheckUsername(string username)
        {
            string u = Normalize(username);
            if (u.Length < AccountSpec.UsernameMin || u.Length > AccountSpec.UsernameMax) return AccountError.UsernameLength;
            if (!UsernamePattern.IsMatch(u)) return AccountError.UsernameChars;
            return AccountError.None;
        }

        public static AccountError CheckPassword(string password)
        {
            int n = (password ?? "").Length;
            if (n < AccountSpec.PasswordMin || n > AccountSpec.PasswordMax) return AccountError.PasswordLength;
            return AccountError.None;
        }

        public static AccountError CheckConfirm(string password, string confirm) =>
            password != confirm ? AccountError.ConfirmMismatch : AccountError.None;

        public static AccountError CheckFullName(string fullName)
        {
            string n = NormalizeFullName(fullName);
            if (n.Length == 0) return AccountError.FullNameEmpty;
            if (n.Length < AccountSpec.FullNameMin || n.Length > AccountSpec.FullNameMax) return AccountError.FullNameLength;
            return AccountError.None;
        }

        public static AccountError CheckBirthDate(DateTime? birthDate, DateTime today)
        {
            if (birthDate == null) return AccountError.BirthDateEmpty;
            DateTime d = birthDate.Value.Date;
            if (d > today.Date) return AccountError.BirthDateFuture;
            if (d.Year <= today.Year - AccountSpec.BirthYears) return AccountError.BirthDateInvalid;
            return AccountError.None;
        }

        public static string NormalizeEmail(string? email) => (email ?? "").Trim().ToLowerInvariant();

        public static AccountError CheckEmail(string email)
        {
            string e = NormalizeEmail(email);
            if (e.Length == 0) return AccountError.EmailEmpty;
            if (!e.EndsWith(AccountSpec.GmailDomain, StringComparison.Ordinal)) return AccountError.EmailNotGmail;
            string local = e.Substring(0, e.Length - AccountSpec.GmailDomain.Length);
            if (local.Length < AccountSpec.GmailLocalMin || local.Length > AccountSpec.GmailLocalMax || !GmailLocalPattern.IsMatch(local))
                return AccountError.EmailInvalid;
            return AccountError.None;
        }

        /// <summary>Lỗi đầu tiên theo thứ tự các ô của màn Đăng ký.</summary>
        public static AccountError CheckRegister(RegisterForm f, DateTime today)
        {
            AccountError e = CheckUsername(f.Username);
            if (e == AccountError.None) e = CheckPassword(f.Password);
            if (e == AccountError.None) e = CheckConfirm(f.Password, f.Confirm);
            if (e == AccountError.None) e = CheckFullName(f.FullName);
            if (e == AccountError.None) e = CheckBirthDate(f.BirthDate, today);
            if (e == AccountError.None) e = CheckEmail(f.Email);
            return e;
        }

        public static AccountError CheckCharacterName(string name)
        {
            string n = (name ?? "").Trim();
            if (n.Length == 0) return AccountError.CharacterNameEmpty;
            if (n.Length < AccountSpec.CharacterMin || n.Length > AccountSpec.CharacterMax) return AccountError.CharacterNameLength;
            foreach (char ch in n)
                if (!IsCharacterNameChar(ch)) return AccountError.CharacterNameChars;
            return AccountError.None;
        }

        /// <summary>Chữ không dấu hoa, thường và số (game-server/docs/rules/characters.md): ô nhập tên chặn ký tự khác khi gõ.</summary>
        public static bool IsCharacterNameChar(char ch) =>
            (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9');
    }
}
