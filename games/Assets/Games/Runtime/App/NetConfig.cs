using System;
using Games.Core.Net;
using UnityEngine;

namespace Games
{
    /// <summary>Offline: dữ liệu giả của Games.Dev, không cần server. Online: nối game server theo URI.</summary>
    public enum NetMode
    {
        Offline,
        Online,
    }

    /// <summary>
    /// Chế độ chạy và địa chỉ server (games/README.md mục "Kết nối server").
    /// <list type="bullet">
    /// <item>Bản build CI: <c>CiBuild</c> ghi <c>Resources/NetConfig.json</c> theo loại bản build: <c>dev</c> (mặc định
    /// Offline, server Dev) hay <c>production</c> (Online, server Production).</item>
    /// <item>Không có file (Editor, build tay): Offline, server Local.</item>
    /// <item>Editor (menu Games › Mạng hay nút ở màn Đăng nhập) và bản dev (<c>CLLT_MOCK</c>, chỉ nút ở màn Đăng nhập)
    /// đổi được, lưu trong PlayerPrefs; bản production bỏ qua phần đổi này.</item>
    /// </list>
    /// </summary>
    [Serializable]
    public sealed class NetConfig
    {
        public const string ResourceName = "NetConfig";
        public const string DevUri = "tcp://server-dev.thapnhisuquan.com:39218";
        public const string ProductionUri = "tcp://server.thapnhisuquan.com:39217";
        /// <summary>Trang web của game (deploy/Caddyfile): bản production và bản dev.</summary>
        public const string ProductionWeb = "https://thapnhisuquan.com";
        public const string DevWeb = "https://dev.thapnhisuquan.com";
        /// <summary>Trang Quên mật khẩu trên web (gửi mã tới Gmail, game-server/docs/rules/recover.md).</summary>
        public const string ForgotPath = "/quen-mat-khau";
        /// <summary>Trang Tài khoản trên web: đổi Gmail (game-server/docs/rules/verify.md#trên-web).</summary>
        public const string AccountPath = "/tai-khoan";

        const string PrefMode = "cllt.net.mode";
        const string PrefUri = "cllt.net.uri";

        /// <summary><c>editor</c>, <c>dev</c> hay <c>production</c>.</summary>
        public string flavor = "editor";
        public string mode = nameof(NetMode.Offline);
        public string serverUri = ServerUri.Local;

        public NetMode Mode => string.Equals(mode, nameof(NetMode.Online), StringComparison.OrdinalIgnoreCase)
            ? NetMode.Online
            : NetMode.Offline;

        /// <summary>Trang web cùng môi trường với bản build: bản production mở web production, bản dev và Editor mở web dev.</summary>
        public string WebBase => flavor == "production" ? ProductionWeb : DevWeb;

        public ServerUri Uri => ServerUri.TryParse(serverUri, out ServerUri u, out _) ? u : ServerUri.Parse(ServerUri.Local);

        /// <summary>Đổi chế độ và server lúc chạy: Editor và bản dev có, bản production không.</summary>
        public static bool CanOverride =>
#if UNITY_EDITOR || CLLT_MOCK
            true;
#else
            false;
#endif

        /// <summary>Cấu hình ghi trong bản build (Resources/NetConfig.json), không tính lựa chọn đã lưu.</summary>
        public static NetConfig BuiltIn()
        {
            var cfg = new NetConfig();
            TextAsset asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null) return cfg;
            try
            {
                JsonUtility.FromJsonOverwrite(asset.text, cfg);
            }
            catch (Exception)
            {
                return new NetConfig();
            }
            return ServerUri.TryParse(cfg.serverUri, out _, out _) ? cfg : new NetConfig();
        }

        public static NetConfig Load()
        {
            var cfg = new NetConfig();
            TextAsset asset = Resources.Load<TextAsset>(ResourceName);
            if (asset != null)
            {
                try
                {
                    JsonUtility.FromJsonOverwrite(asset.text, cfg);
                }
                catch (Exception e)
                {
                    Debug.LogError($"Resources/{ResourceName}.json sai, dùng mặc định Offline: {e.Message}");
                    cfg = new NetConfig();
                }
            }
            if (CanOverride)
            {
                if (PlayerPrefs.HasKey(PrefMode)) cfg.mode = PlayerPrefs.GetString(PrefMode);
                if (PlayerPrefs.HasKey(PrefUri)) cfg.serverUri = PlayerPrefs.GetString(PrefUri);
            }
            if (!ServerUri.TryParse(cfg.serverUri, out _, out string error))
            {
                Debug.LogError($"{error}: dùng {ServerUri.Local}");
                cfg.serverUri = ServerUri.Local;
            }
            return cfg;
        }

        /// <summary>Lưu lựa chọn của menu Games › Mạng (chỉ Editor và bản dev đọc lại).</summary>
        public static void SaveOverride(NetMode mode, string uri)
        {
            PlayerPrefs.SetString(PrefMode, mode.ToString());
            if (!string.IsNullOrEmpty(uri)) PlayerPrefs.SetString(PrefUri, uri);
            else PlayerPrefs.DeleteKey(PrefUri); // về server ghi trong bản build
            PlayerPrefs.Save();
        }

        public static void ClearOverride()
        {
            PlayerPrefs.DeleteKey(PrefMode);
            PlayerPrefs.DeleteKey(PrefUri);
            PlayerPrefs.Save();
        }

        public override string ToString() => Mode == NetMode.Online ? $"Online {Uri} ({flavor})" : $"Offline ({flavor})";
    }
}
