using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Games.Core.Specs;

namespace Games.Core.Auth
{
    [Serializable]
    public sealed class Appearance
    {
        public int gender;
        public int face;
        public int hair;
        public int skin;
        public int hairTint;
        public int element;

        public Appearance Clone() => (Appearance)MemberwiseClone();
    }

    [Serializable]
    public sealed class CharacterRecord
    {
        public string name = "";
        public int level = 1;
        public string serverId = "";
        public int element;
        public Appearance appearance = new Appearance();
        public int hat, clothing, weapon;
        public bool hideHat;
        public int weaponLevel, weaponElement;
        public int wing, aura, pet;
        public bool flies;
        public Games.Core.Art.ClanTag clan;

        public CharacterRecord Clone()
        {
            var c = (CharacterRecord)MemberwiseClone();
            c.appearance = appearance?.Clone();
            if (clan != null) c.clan = new Games.Core.Art.ClanTag { id = clan.id, name = clan.name, icon = clan.icon, role = clan.role };
            return c;
        }
    }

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
        public string Username;
        public string FullName;
        public string Token;
        public DateTime StartedAt;
    }

    public sealed class AuthResult
    {
        public bool Ok;
        public string Error;
        public Session Session;

        public static AuthResult Fail(string error) => new AuthResult { Ok = false, Error = error };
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
        Task<AuthResult> Login(string username, string password);
        Task<List<CharacterRecord>> Characters(Session session);
        Task<string> CreateCharacter(Session session, CharacterRecord character);
    }

    public sealed class MemoryAccountStore : IAccountStore
    {
        readonly Dictionary<string, AccountRecord> _accounts = new Dictionary<string, AccountRecord>();
        public AccountRecord Find(string username) => _accounts.TryGetValue(username, out AccountRecord a) ? a : null;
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
            string error = AccountRules.CheckRegister(form, DateTime.Now);
            if (error != null) return AuthResult.Fail(error);
            string u = AccountRules.Normalize(form.Username);
            if (_store.Find(u) != null) return AuthResult.Fail("Tên tài khoản đã có người dùng");
            byte[] salt = new byte[AuthSpec.SaltBytes];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            var account = new AccountRecord
            {
                username = u,
                fullName = AccountRules.NormalizeFullName(form.FullName),
                birthDate = form.BirthDate.Value.ToString(AccountSpec.DateFormat, System.Globalization.CultureInfo.InvariantCulture),
                email = AccountRules.NormalizeEmail(form.Email),
                salt = Convert.ToBase64String(salt),
                hash = Convert.ToBase64String(Hash(form.Password, salt, AuthSpec.Iterations)),
                iterations = AuthSpec.Iterations,
                createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            _store.Save(account);
            return AuthResult.Success(NewSession(account));
        }

        AccountRecord FindOrCreate(string username, RegisterForm form)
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

        public async Task<AuthResult> Login(string username, string password)
        {
            await Wait();
            if (Relaxed) return AuthResult.Success(NewSession(FindOrCreate(username, new RegisterForm { Password = password ?? "" })));
            string u = AccountRules.Normalize(username);
            if (u.Length == 0) return AuthResult.Fail("Hãy nhập tên tài khoản");
            if (string.IsNullOrEmpty(password)) return AuthResult.Fail("Hãy nhập mật khẩu");
            AccountRecord a = _store.Find(u);
            if (a == null || !Verify(a, password)) return AuthResult.Fail("Sai tên tài khoản hoặc mật khẩu");
            return AuthResult.Success(NewSession(a));
        }

        public async Task<List<CharacterRecord>> Characters(Session session)
        {
            await Wait();
            AccountRecord a = _store.Find(session.Username);
            return a == null ? new List<CharacterRecord>() : a.characters.ConvertAll(c => c.Clone());
        }

        public async Task<string> CreateCharacter(Session session, CharacterRecord character)
        {
            await Wait();
            if (Relaxed)
            {
                if (string.IsNullOrWhiteSpace(character.name)) character.name = AuthSpec.TrialCharacterName;
            }
            else
            {
                string error = AccountRules.CheckCharacterName(character.name);
                if (error != null) return error;
                if (Array.IndexOf(CharacterOptionSpec.ElementIds, character.element) < 0) return "Chưa chọn Hệ";
            }
            AccountRecord a = _store.Find(session.Username);
            if (a == null) return "Phiên đăng nhập đã hết, hãy đăng nhập lại";
            foreach (CharacterRecord c in a.characters)
                if (c.serverId == character.serverId)
                    return "Tài khoản đã có nhân vật ở máy chủ này";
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
