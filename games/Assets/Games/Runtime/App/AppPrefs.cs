using System;
using System.Security.Cryptography;
using System.Text;
using Games.Core.Auth;
using Games.Core.Device;
using Games.UI.Specs;
using UnityEngine;

namespace Games
{
    public static class AppPrefs
    {
        public static bool Remember
        {
            get => PlayerPrefs.GetInt(AppSpec.Prefs.Remember, 1) == 1;
            set { PlayerPrefs.SetInt(AppSpec.Prefs.Remember, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static string LastUser
        {
            get => PlayerPrefs.GetString(AppSpec.Prefs.LastUser, "");
            set { PlayerPrefs.SetString(AppSpec.Prefs.LastUser, value ?? ""); PlayerPrefs.Save(); }
        }

        /// <summary>
        /// Mật khẩu của <see cref="LastUser"/> mà bản trước giao thức 19 lưu khi bật Ghi nhớ đăng nhập (và bản này khi gặp server chưa có
        /// mã ghi nhớ). Chỉ được ghi sau một lần đăng nhập trên server chưa có mã ghi nhớ (<c>RememberedLogin.Keep</c>); đăng nhập trên
        /// server giao thức 19 trở lên thì khoá này bị xoá, có được cấp mã (<see cref="LoginToken"/>) hay không. Không lưu chữ thường: mã
        /// hoá bằng <see cref="RememberVault"/> với khoá theo máy. Rỗng là chưa lưu (hay không giải được).
        /// </summary>
        public static string LastPassword
        {
            get => ReadSealed(AppSpec.Prefs.LastPassword);
            set => WriteSealed(AppSpec.Prefs.LastPassword, value);
        }

        /// <summary>
        /// Mã ghi nhớ đăng nhập của <see cref="LastUser"/> (<see cref="PrefsLoginTokens"/>): server cấp sau một lần đăng nhập đúng mật
        /// khẩu, thay cho mật khẩu ở các lần sau, thu hồi được. Mã hoá bằng <see cref="RememberVault"/> với khoá theo máy, nên chép
        /// PlayerPrefs sang máy khác không đọc được. Rỗng là chưa có (hay không giải được).
        /// </summary>
        public static string LoginToken
        {
            get => ReadSealed(AppSpec.Prefs.LoginToken);
            set => WriteSealed(AppSpec.Prefs.LoginToken, value);
        }

        /// <summary>Xoá tài khoản đã ghi nhớ (tên, mã ghi nhớ, mật khẩu của bản cũ) và tắt Ghi nhớ đăng nhập. Mã ở server do
        /// <c>RemoteAuthService.ForgetDevice</c> xoá: gọi nó trước hàm này.</summary>
        public static void Forget()
        {
            PlayerPrefs.DeleteKey(AppSpec.Prefs.LastUser);
            PlayerPrefs.DeleteKey(AppSpec.Prefs.LastPassword);
            PlayerPrefs.DeleteKey(AppSpec.Prefs.LoginToken);
            Remember = false;
        }

        static string ReadSealed(string key)
        {
            try { return RememberVault.Open(PlayerPrefs.GetString(key, ""), DeviceKey()); }
            catch (Exception e) { Debug.LogWarning($"Không đọc được dữ liệu ghi nhớ ({key}): {e.GetType().Name}"); return ""; }
        }

        static void WriteSealed(string key, string value)
        {
            // Lưu ngay sau khi đăng nhập thành công: lỗi mã hoá không được chặn việc vào game, chỉ bỏ không lưu.
            try
            {
                if (string.IsNullOrEmpty(value)) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key, RememberVault.Seal(value, DeviceKey()));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Không lưu được dữ liệu ghi nhớ ({key}): {e.GetType().Name}");
                PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        static string DeviceKey() => SystemInfo.deviceUniqueIdentifier ?? "";
    }

    /// <summary>
    /// Nơi giữ mã ghi nhớ đăng nhập của máy trong PlayerPrefs (games/README.md#ghi-nhớ-đăng-nhập). Chỉ ghi khi đang bật "Ghi nhớ đăng
    /// nhập" (<see cref="AppPrefs.Remember"/>, màn Đăng nhập đặt theo ô tick trước khi gửi); không bật thì mã chỉ sống trong phiên của
    /// <see cref="RemoteAuthService"/>. Máy ghi nhớ một tài khoản (<see cref="AppPrefs.LastUser"/>).
    /// </summary>
    public sealed class PrefsLoginTokens : ILoginTokenStore
    {
        public string Find(string username)
        {
            if (AccountRules.Normalize(username).Length == 0 || !Same(AppPrefs.LastUser, username)) return null;
            string token = AppPrefs.LoginToken;
            return token.Length > 0 ? token : null;
        }

        public (string Username, string Token)? Save(string username, string token)
        {
            // Máy chỉ có một chỗ: mã đang nằm ở đó (của tài khoản này hay tài khoản khác) sắp bị thay hay bị bỏ, trả về để người gọi báo
            // server xoá.
            string oldToken = AppPrefs.LoginToken;
            (string Username, string Token)? dropped = null;
            if (oldToken.Length > 0 && oldToken != token) dropped = (AppPrefs.LastUser, oldToken);
            if (!AppPrefs.Remember)
            {
                AppPrefs.LoginToken = "";
                return dropped;
            }
            AppPrefs.LastUser = username;
            AppPrefs.LoginToken = token;
            // Máy đã có mã ghi nhớ: xoá mật khẩu bản trước lưu, từ đây máy không giữ mật khẩu.
            AppPrefs.LastPassword = "";
            return dropped;
        }

        public void Remove(string username)
        {
            if (Same(AppPrefs.LastUser, username)) AppPrefs.LoginToken = "";
        }

        /// <summary>Mã máy đã băm như trong DeviceReport, gửi kèm lúc xin mã ghi nhớ để server thay mã cũ của cùng máy; đọc lỗi thì rỗng.</summary>
        public static string DeviceId()
        {
            try { return DeviceMachine.HashId(SystemInfo.deviceUniqueIdentifier); }
            catch (Exception) { return ""; }
        }

        static bool Same(string a, string b) => AccountRules.Normalize(a) == AccountRules.Normalize(b);
    }

    /// <summary>
    /// Mã hoá dữ liệu ghi nhớ đăng nhập (mã ghi nhớ; mật khẩu của bản cũ): AES-256-CBC, khoá = SHA-256 của chuỗi riêng của máy, IV ngẫu
    /// nhiên mỗi lần lưu. Chuỗi lưu là base64 của IV ‖ bản mã. Chỉ chặn đọc trộm PlayerPrefs hay chép sang máy khác, không chặn người
    /// dùng chính máy đó (chuỗi muối nằm trong mã nguồn công khai): vì vậy thứ được lưu là mã ghi nhớ thu hồi được, không phải mật khẩu.
    /// </summary>
    public static class RememberVault
    {
        const string Salt = "ahlt-remember-v1|";

        public static string Seal(string plain, string device)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            using (Aes aes = Make(device))
            {
                aes.GenerateIV();
                byte[] data = Encoding.UTF8.GetBytes(plain);
                byte[] ct;
                using (ICryptoTransform enc = aes.CreateEncryptor()) ct = enc.TransformFinalBlock(data, 0, data.Length);
                var all = new byte[aes.IV.Length + ct.Length];
                Buffer.BlockCopy(aes.IV, 0, all, 0, aes.IV.Length);
                Buffer.BlockCopy(ct, 0, all, aes.IV.Length, ct.Length);
                return Convert.ToBase64String(all);
            }
        }

        /// <summary>Giải <see cref="Seal"/>; chuỗi hỏng hay khoá sai (máy khác) thì trả rỗng.</summary>
        public static string Open(string sealedText, string device)
        {
            if (string.IsNullOrEmpty(sealedText)) return "";
            try
            {
                byte[] all = Convert.FromBase64String(sealedText);
                if (all.Length <= 16) return "";
                using (Aes aes = Make(device))
                {
                    var iv = new byte[16];
                    Buffer.BlockCopy(all, 0, iv, 0, 16);
                    aes.IV = iv;
                    using (ICryptoTransform dec = aes.CreateDecryptor())
                        return Encoding.UTF8.GetString(dec.TransformFinalBlock(all, 16, all.Length - 16));
                }
            }
            catch (Exception e) when (e is FormatException || e is CryptographicException || e is ArgumentException)
            {
                return "";
            }
        }

        static Aes Make(string device)
        {
            Aes aes = Aes.Create();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            // SHA256Managed thay SHA256.Create(): Create đi qua CryptoConfig (tìm lớp bằng tên), bản IL2CPP cắt code có thể mất lớp.
            using (var sha = new SHA256Managed()) aes.Key = sha.ComputeHash(Encoding.UTF8.GetBytes(Salt + device));
            return aes;
        }
    }
}
