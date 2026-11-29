using System.Text.RegularExpressions;

namespace Games.Core.Auth
{
    /// <summary>Luật nhập tên tài khoản, mật khẩu, tên nhân vật. Trả null khi hợp lệ, hoặc câu báo lỗi.</summary>
    public static class AccountRules
    {
        public const int UsernameMin = 4, UsernameMax = 20;
        public const int PasswordMin = 6, PasswordMax = 64;
        public const int CharacterMin = 2, CharacterMax = 14;

        static readonly Regex UsernamePattern = new Regex("^[a-z0-9_]+$");

        public static string Normalize(string username) => (username ?? "").Trim().ToLowerInvariant();

        public static string CheckUsername(string username)
        {
            string u = Normalize(username);
            if (u.Length == 0) return "Hãy nhập tên tài khoản";
            if (u.Length < UsernameMin || u.Length > UsernameMax)
                return $"Tên tài khoản dài {UsernameMin}–{UsernameMax} ký tự";
            if (!UsernamePattern.IsMatch(u)) return "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới";
            return null;
        }

        public static string CheckPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return "Hãy nhập mật khẩu";
            if (password.Length < PasswordMin) return $"Mật khẩu ít nhất {PasswordMin} ký tự";
            if (password.Length > PasswordMax) return $"Mật khẩu nhiều nhất {PasswordMax} ký tự";
            return null;
        }

        public static string CheckRegister(string username, string password, string confirm)
        {
            return CheckUsername(username) ?? CheckPassword(password) ??
                   (password != confirm ? "Mật khẩu nhập lại không khớp" : null);
        }

        public static string CheckCharacterName(string name)
        {
            string n = (name ?? "").Trim();
            if (n.Length == 0) return "Hãy nhập tên nhân vật";
            if (n.Length < CharacterMin || n.Length > CharacterMax)
                return $"Tên nhân vật dài {CharacterMin}–{CharacterMax} ký tự";
            foreach (char ch in n)
                if (!char.IsLetterOrDigit(ch) && ch != ' ') return "Tên nhân vật chỉ gồm chữ, số và dấu cách";
            return null;
        }
    }
}
