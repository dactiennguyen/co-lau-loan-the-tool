using System.Collections.Generic;

namespace Games.Core.Auth
{
    /// <summary>
    /// Nơi giữ mã ghi nhớ đăng nhập của máy này qua các lần mở app (game-server/docs/rules/remember.md). Mã thay cho mật khẩu: lộ mã thì
    /// chỉ mất một máy và thu hồi được, nên máy không còn giữ mật khẩu. Bản Unity ghi vào PlayerPrefs (đã mã hoá) khi bật "Ghi nhớ đăng
    /// nhập"; không bật thì không giữ gì và mã chỉ sống trong phiên của <see cref="RemoteAuthService"/>.
    /// </summary>
    public interface ILoginTokenStore
    {
        /// <summary>Mã đang giữ cho tài khoản này; null khi không có.</summary>
        string? Find(string? username);

        /// <summary>
        /// Server vừa cấp mã cho tài khoản (sau một lần đăng nhập đúng mật khẩu). Trả mã mà nơi giữ thôi giữ vì lần ghi này, kèm tài
        /// khoản của nó: mã trước của chính tài khoản, hay mã của tài khoản khác khi nơi giữ chỉ nhớ một tài khoản; null khi không có.
        /// Người gọi báo server xoá mã đó (ForgetDevice), không thì nó sống ở server tới khi tự hết hạn.
        /// </summary>
        (string Username, string Token)? Save(string username, string token);

        /// <summary>Mã của tài khoản không còn dùng (server từ chối, người chơi bỏ ghi nhớ).</summary>
        void Remove(string? username);
    }

    /// <summary>Giữ mã trong bộ nhớ (test, công cụ): mất khi tắt app.</summary>
    public sealed class MemoryLoginTokenStore : ILoginTokenStore
    {
        readonly Dictionary<string, string> _tokens = new Dictionary<string, string>();

        public string? Find(string? username) => _tokens.TryGetValue(AccountRules.Normalize(username), out string token) ? token : null;

        public (string Username, string Token)? Save(string username, string token)
        {
            string key = AccountRules.Normalize(username);
            bool had = _tokens.TryGetValue(key, out string old);
            _tokens[key] = token;
            if (had && old != token) return (username, old);
            return null;
        }

        public void Remove(string? username) => _tokens.Remove(AccountRules.Normalize(username));
    }
}
