using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace Games.Core.Auth
{
    /// <summary>
    /// Lựa chọn ở màn tạo nhân vật: chỉ số trên mỗi hàng của <see cref="CharacterOptionSet"/>, như game gửi sáu số
    /// (giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ). Màu thật lấy từ bảng lựa chọn.
    /// </summary>
    [Serializable]
    public sealed class Appearance
    {
        public int gender;
        public int face;
        public int hair;
        public int skin;
        public int hairTint;
        /// <summary>Chỉ số trên hàng Hệ; mã hệ (1, 2, 4) lưu ở <see cref="CharacterRecord.element"/>.</summary>
        public int element;

        public Appearance Clone() => (Appearance)MemberwiseClone();
    }

    [Serializable]
    public sealed class CharacterRecord
    {
        public string name = "";
        public int level = 1;
        public string serverId = "";
        /// <summary>Mã hệ: 1 Hỏa, 2 Lôi, 4 Thủy (như byte hệ trong s2c/9).</summary>
        public int element;
        public Appearance appearance = new Appearance();
        /// <summary>Tấm đồ đang mặc (trangBị[0..2] của s2c/1167; 0 là ô trống) và Ẩn Nón.</summary>
        public int hat, clothing, weapon;
        public bool hideHat;
        /// <summary>Cấp cường hoá (+N) và mã hệ của vũ khí: chọn hiệu ứng sáng (docs/app/character-sprites.md#hiệu-ứng-vũ-khí).</summary>
        public int weaponLevel, weaponElement;
        /// <summary>Sứ quân (cuối bản ghi s2c/1167, cập nhật bằng s2c/1267), hiện thành thẻ trên đầu; null hoặc id ≤ 0 là chưa vào.</summary>
        public Games.Core.Art.ClanTag clan;

        /// <summary>
        /// Bản sao sâu: dịch vụ trả bản sao để màn chơi (dữ liệu giả MockWorld, thử đồ) sửa thoải mái mà không ghi ngược vào tài
        /// khoản đã lưu.
        /// </summary>
        public CharacterRecord Clone()
        {
            var c = (CharacterRecord)MemberwiseClone();
            c.appearance = appearance?.Clone();
            if (clan != null) c.clan = new Games.Core.Art.ClanTag { id = clan.id, name = clan.name, icon = clan.icon, role = clan.role };
            return c;
        }
    }

    /// <summary>Tài khoản lưu trên máy: mật khẩu chỉ giữ dạng băm PBKDF2-SHA256 có muối.</summary>
    [Serializable]
    public sealed class AccountRecord
    {
        public string username = "";
        public string fullName = "";
        /// <summary>Năm-tháng-ngày, như game gửi (<see cref="AccountRules.DateFormat"/>).</summary>
        public string birthDate = "";
        public string phone = "";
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

    /// <summary>Nơi giữ tài khoản. Bản chạy trên máy lưu file; bản thật gọi server.</summary>
    public interface IAccountStore
    {
        AccountRecord Find(string username);
        void Save(AccountRecord account);
    }

    /// <summary>Đăng ký, đăng nhập, tạo nhân vật. Bản thật sẽ là một lớp gọi server cùng giao diện này.</summary>
    public interface IAuthService
    {
        Task<AuthResult> Register(RegisterForm form);
        Task<AuthResult> Login(string username, string password);
        Task<List<CharacterRecord>> Characters(Session session);
        Task<string> CreateCharacter(Session session, CharacterRecord character);
    }

    public sealed class MemoryAccountStore : IAccountStore
    {
        readonly Dictionary<string, AccountRecord> accounts = new Dictionary<string, AccountRecord>();
        public AccountRecord Find(string username) => accounts.TryGetValue(username, out var a) ? a : null;
        public void Save(AccountRecord account) => accounts[account.username] = account;
    }

    /// <summary>Đăng ký/đăng nhập không cần server, để chạy thử các màn hình trên máy.</summary>
    public sealed class LocalAuthService : IAuthService
    {
        public const int Iterations = 60000;
        readonly IAccountStore store;
        readonly int delayMs;

        /// <param name="delayMs">Chờ giả như gọi mạng, để thấy trạng thái "đang xử lý" trên màn hình.</param>
        public LocalAuthService(IAccountStore store, int delayMs = 0)
        {
            this.store = store;
            this.delayMs = delayMs;
        }

        /// <summary>
        /// Chế độ thử giao diện: bỏ mọi luật kiểm tra. Đăng ký nhận ô trống (tên trống thì tự đặt), tên đã có thì vào luôn
        /// tài khoản đó; đăng nhập luôn được (tài khoản chưa có thì tự tạo, không kiểm mật khẩu); tạo nhân vật nhận tên
        /// và hệ bất kỳ. Chỉ dùng khi chạy thử, không bao giờ bật cho người chơi thật.
        /// </summary>
        public bool Relaxed { get; set; }

        public async Task<AuthResult> Register(RegisterForm form)
        {
            await Wait();
            if (Relaxed) return AuthResult.Success(NewSession(FindOrCreate(form.username, form)));
            string error = AccountRules.CheckRegister(form, DateTime.Now);
            if (error != null) return AuthResult.Fail(error);
            string u = AccountRules.Normalize(form.username);
            if (store.Find(u) != null) return AuthResult.Fail("Tên tài khoản đã có người dùng");
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            var account = new AccountRecord
            {
                username = u,
                fullName = AccountRules.NormalizeFullName(form.fullName),
                birthDate = form.birthDate.Value.ToString(AccountRules.DateFormat, System.Globalization.CultureInfo.InvariantCulture),
                phone = form.phone.Trim(),
                salt = Convert.ToBase64String(salt),
                hash = Convert.ToBase64String(Hash(form.password, salt, Iterations)),
                iterations = Iterations,
                createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            store.Save(account);
            return AuthResult.Success(NewSession(account));
        }

        /// <summary>Chế độ thử: tài khoản theo tên (tên trống thì đặt "thu_" + giờ), chưa có thì tạo không cần luật nào.</summary>
        AccountRecord FindOrCreate(string username, RegisterForm form)
        {
            string u = AccountRules.Normalize(username);
            if (u.Length == 0) u = "thu_" + DateTime.Now.ToString("HHmmss");
            AccountRecord a = store.Find(u);
            if (a != null) return a;
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            a = new AccountRecord
            {
                username = u,
                fullName = AccountRules.NormalizeFullName(form?.fullName),
                birthDate = form?.birthDate?.ToString(AccountRules.DateFormat, System.Globalization.CultureInfo.InvariantCulture) ?? "",
                phone = (form?.phone ?? "").Trim(),
                salt = Convert.ToBase64String(salt),
                hash = Convert.ToBase64String(Hash(form?.password ?? "", salt, Iterations)),
                iterations = Iterations,
                createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            store.Save(a);
            return a;
        }

        public async Task<AuthResult> Login(string username, string password)
        {
            await Wait();
            if (Relaxed) return AuthResult.Success(NewSession(FindOrCreate(username, new RegisterForm { password = password ?? "" })));
            string u = AccountRules.Normalize(username);
            if (u.Length == 0) return AuthResult.Fail("Hãy nhập tên tài khoản");
            if (string.IsNullOrEmpty(password)) return AuthResult.Fail("Hãy nhập mật khẩu");
            AccountRecord a = store.Find(u);
            if (a == null || !Verify(a, password)) return AuthResult.Fail("Sai tên tài khoản hoặc mật khẩu");
            return AuthResult.Success(NewSession(a));
        }

        public async Task<List<CharacterRecord>> Characters(Session session)
        {
            await Wait();
            AccountRecord a = store.Find(session.Username);
            return a == null ? new List<CharacterRecord>() : a.characters.ConvertAll(c => c.Clone());
        }

        public async Task<string> CreateCharacter(Session session, CharacterRecord character)
        {
            await Wait();
            if (Relaxed)
            {
                if (string.IsNullOrWhiteSpace(character.name)) character.name = "Nhân Vật Thử";
            }
            else
            {
                string error = AccountRules.CheckCharacterName(character.name);
                if (error != null) return error;
                if (Array.IndexOf(CharacterOptionSet.ElementIds, character.element) < 0) return "Chưa chọn Hệ";
            }
            AccountRecord a = store.Find(session.Username);
            if (a == null) return "Phiên đăng nhập đã hết, hãy đăng nhập lại";
            foreach (CharacterRecord c in a.characters)
                if (c.serverId == character.serverId)
                    return "Tài khoản đã có nhân vật ở máy chủ này";
            character.name = character.name.Trim();
            a.characters.Add(character);
            store.Save(a);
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
                return kdf.GetBytes(32);
        }

        static Session NewSession(AccountRecord a)
        {
            byte[] token = new byte[24];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(token);
            return new Session { Username = a.username, FullName = a.fullName, Token = Convert.ToBase64String(token), StartedAt = DateTime.UtcNow };
        }

        Task Wait() => delayMs > 0 ? Task.Delay(delayMs) : Task.CompletedTask;
    }

    [Serializable]
    public sealed class ServerInfo
    {
        public string id = "";
        public string name = "";
        /// <summary>0 bảo trì, 1 vắng, 2 đông, 3 đầy.</summary>
        public int load = 1;
        public bool isNew;
    }
}
