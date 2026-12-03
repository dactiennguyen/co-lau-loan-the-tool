using System;
using System.Security.Cryptography;
using System.Text;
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

        /// <summary>Mật khẩu của <see cref="LastUser"/> khi bật Ghi nhớ đăng nhập. Không lưu chữ thường: mã hoá bằng
        /// <see cref="RememberVault"/> với khoá theo máy, nên chép PlayerPrefs sang máy khác không đọc được. Rỗng là chưa lưu
        /// (hay không giải được).</summary>
        public static string LastPassword
        {
            get
            {
                try { return RememberVault.Open(PlayerPrefs.GetString(AppSpec.Prefs.LastPassword, ""), DeviceKey()); }
                catch (Exception e) { Debug.LogWarning("Không đọc được mật khẩu ghi nhớ: " + e.Message); return ""; }
            }
            set
            {
                // Lưu ngay sau khi đăng nhập thành công: lỗi mã hoá không được chặn việc vào game, chỉ bỏ không lưu.
                try
                {
                    if (string.IsNullOrEmpty(value)) PlayerPrefs.DeleteKey(AppSpec.Prefs.LastPassword);
                    else PlayerPrefs.SetString(AppSpec.Prefs.LastPassword, RememberVault.Seal(value, DeviceKey()));
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Không lưu được mật khẩu ghi nhớ: " + e.Message);
                    PlayerPrefs.DeleteKey(AppSpec.Prefs.LastPassword);
                }
                PlayerPrefs.Save();
            }
        }

        /// <summary>Xoá tài khoản đã ghi nhớ (tên và mật khẩu) và tắt Ghi nhớ đăng nhập.</summary>
        public static void Forget()
        {
            PlayerPrefs.DeleteKey(AppSpec.Prefs.LastUser);
            PlayerPrefs.DeleteKey(AppSpec.Prefs.LastPassword);
            Remember = false;
        }

        static string DeviceKey() => SystemInfo.deviceUniqueIdentifier ?? "";
    }

    /// <summary>
    /// Mã hoá mật khẩu ghi nhớ: AES-256-CBC, khoá = SHA-256 của chuỗi riêng của máy, IV ngẫu nhiên mỗi lần lưu. Chuỗi lưu là
    /// base64 của IV ‖ bản mã. Chỉ chặn đọc trộm PlayerPrefs hay chép sang máy khác, không chặn người dùng chính máy đó.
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
