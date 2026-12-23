using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Games.Core.Common;
using Games.Core.Text;

namespace Games.Core.Auth
{
    [Serializable]
    public sealed class AccountRecord
    {
        public string username = "";
        public string fullName = "";
        public string birthDate = "";
        public string email = "";
        public string salt = "";
        public string hash = "";
        public int iterations;
        public long createdAt;
        public List<CharacterRecord> characters = new List<CharacterRecord>();
    }

    public sealed class Session
    {
        public string Username = null!;
        public string FullName = null!;
        public string Token = null!;
        public DateTime StartedAt;
    }

    public sealed class AuthResult
    {
        public bool Ok;
        public string? Error;
        public Session? Session;
        /// <summary>Server hỏi xác minh Gmail; null khi không hỏi. Bắt buộc thì <see cref="Ok"/> là false tới khi xác minh xong.</summary>
        public EmailVerifyAsk? Verify;
        /// <summary>Đăng nhập không được và lúc này phải nhập mã xác nhận (ô mã của màn Đăng nhập đang có ảnh).</summary>
        public bool Captcha;
        /// <summary>Đăng nhập bằng mã ghi nhớ của máy không được (không còn mã, server đã thu hồi hay mã hết hạn): phải gõ lại mật khẩu.</summary>
        public bool PasswordNeeded;

        public static AuthResult Fail(string? error) => new AuthResult { Ok = false, Error = error };
        public static AuthResult Success(Session s) => new AuthResult { Ok = true, Session = s };
    }

    public interface IAccountStore
    {
        AccountRecord Find(string username);
        void Save(AccountRecord account);
    }

    public interface IAuthService
    {
        Task<AuthResult> Register(RegisterForm form);
        /// <param name="captchaId">mã của ảnh đang hiện ở ô mã xác nhận (0: không hiện ô), kèm <paramref name="captcha"/> người chơi gõ.</param>
        Task<AuthResult> Login(string username, string password, uint captchaId = 0, string? captcha = null);
        Task<List<CharacterRecord>> Characters(Session session);
        Task<string?> CreateCharacter(Session session, CharacterRecord character);
    }

    public sealed class MemoryAccountStore : IAccountStore
    {
        readonly Dictionary<string, AccountRecord> _accounts = new Dictionary<string, AccountRecord>();
        public AccountRecord? Find(string username) => _accounts.TryGetValue(username, out AccountRecord a) ? a : null;
        public void Save(AccountRecord account) => _accounts[account.username] = account;
    }

    public sealed class LocalAuthService : IAuthService
    {
        readonly IAccountStore _store;
        readonly int _delayMs;

        public LocalAuthService(IAccountStore store, int delayMs = 0)
        {
            _store = store;
            _delayMs = delayMs;
        }

        public bool Relaxed { get; set; }

        public async Task<AuthResult> Register(RegisterForm form)
        {
            await Wait();
            if (Relaxed) return AuthResult.Success(NewSession(FindOrCreate(form.Username, form)));
            AccountError error = AccountRules.CheckRegister(form, DateTime.Now);
            if (error != AccountError.None) return AuthResult.Fail(AccountErrorText.Of(error));
            string u = AccountRules.Normalize(form.Username);
            if (_store.Find(u) != null) return AuthResult.Fail(L.T("auth.error.username_taken"));
            byte[] salt = new byte[AuthSpec.SaltBytes];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            var account = new AccountRecord
            {
                username = u,
                fullName = AccountRules.NormalizeFullName(form.FullName),
                birthDate = form.BirthDate!.Value.ToString(AccountSpec.DateFormat, System.Globalization.CultureInfo.InvariantCulture),
                email = AccountRules.NormalizeEmail(form.Email),
                salt = Convert.ToBase64String(salt),
                hash = Convert.ToBase64String(Hash(form.Password, salt, AuthSpec.Iterations)),
                iterations = AuthSpec.Iterations,
                createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            _store.Save(account);
            return AuthResult.Success(NewSession(account));
        }

        AccountRecord FindOrCreate(string username, RegisterForm? form)
        {
            string u = AccountRules.Normalize(username);
            if (u.Length == 0) u = AuthSpec.TrialPrefix + DateTime.Now.ToString(AuthSpec.TrialTimeFormat);
            AccountRecord a = _store.Find(u);
            if (a != null) return a;
            byte[] salt = new byte[AuthSpec.SaltBytes];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            a = new AccountRecord
            {
                username = u,
                fullName = AccountRules.NormalizeFullName(form?.FullName),
                birthDate = form?.BirthDate?.ToString(AccountSpec.DateFormat, System.Globalization.CultureInfo.InvariantCulture) ?? "",
                email = AccountRules.NormalizeEmail(form?.Email),
                salt = Convert.ToBase64String(salt),
                hash = Convert.ToBase64String(Hash(form?.Password ?? "", salt, AuthSpec.Iterations)),
                iterations = AuthSpec.Iterations,
                createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            _store.Save(a);
            return a;
        }

        /// <summary>Chế độ Offline không có mã xác nhận: hai tham số mã bỏ qua.</summary>
        public async Task<AuthResult> Login(string username, string password, uint captchaId = 0, string? captcha = null)
        {
            await Wait();
            if (Relaxed) return AuthResult.Success(NewSession(FindOrCreate(username, new RegisterForm { Password = password ?? "" })));
            string u = AccountRules.Normalize(username);
            if (u.Length == 0) return AuthResult.Fail(L.T("auth.error.username_empty"));
            if (string.IsNullOrEmpty(password)) return AuthResult.Fail(L.T("auth.error.password_empty"));
            AccountRecord a = _store.Find(u);
            if (a == null || !Verify(a, password)) return AuthResult.Fail(L.T("auth.error.wrong_login"));
            return AuthResult.Success(NewSession(a));
        }

        public async Task<List<CharacterRecord>> Characters(Session session)
        {
            await Wait();
            AccountRecord a = _store.Find(session.Username);
            return a == null ? new List<CharacterRecord>() : a.characters.ConvertAll(c => c.Clone());
        }

        public async Task<string?> CreateCharacter(Session session, CharacterRecord character)
        {
            await Wait();
            if (Relaxed)
            {
                if (string.IsNullOrWhiteSpace(character.name)) character.name = AuthSpec.TrialCharacterName;
            }
            else
            {
                AccountError error = AccountRules.CheckCharacterName(character.name);
                if (error != AccountError.None) return AccountErrorText.Of(error);
                if (CharacterOptionSpec.ElementIds.IndexOf(character.element) < 0) return L.T("auth.error.no_element");
            }
            AccountRecord a = _store.Find(session.Username);
            if (a == null) return L.T("auth.error.session_expired");
            foreach (CharacterRecord c in a.characters)
                if (c.serverId == character.serverId)
                    return L.T("auth.error.character_exists");
            character.name = character.name.Trim();
            a.characters.Add(character);
            _store.Save(a);
            return null;
        }

        static bool Verify(AccountRecord a, string password)
        {
            byte[] expected = Convert.FromBase64String(a.hash);
            byte[] actual = Hash(password, Convert.FromBase64String(a.salt), a.iterations);
            if (expected.Length != actual.Length) return false;
            int diff = 0;
            for (int i = 0; i < expected.Length; i++) diff |= expected[i] ^ actual[i];
            return diff == 0;
        }

        static byte[] Hash(string password, byte[] salt, int iterations)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                return kdf.GetBytes(AuthSpec.HashBytes);
        }

        static Session NewSession(AccountRecord a)
        {
            byte[] token = new byte[AuthSpec.TokenBytes];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(token);
            return new Session { Username = a.username, FullName = a.fullName, Token = Convert.ToBase64String(token), StartedAt = DateTime.UtcNow };
        }

        Task Wait() => _delayMs > 0 ? Task.Delay(_delayMs) : Task.CompletedTask;
    }

    [Serializable]
    public sealed class ServerInfo
    {
        public string id = "";
        public string name = "";
    }
}
