using Games.Core.Text;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeappgameappcs
    public static class AppSpec
    {
        /// <summary>Phiên bản bản build (<c>PlayerSettings.bundleVersion</c>, CiBuild ghi <c>0.1.&lt;số lần chạy&gt;</c>), hiện ở màn Đăng nhập.</summary>
        public static string Version => UnityEngine.Application.version;
        public static string DefaultTitle => L.T("app.title");
        public const int FakeNetworkDelayMs = 350;
        public const int TargetFrameRate = 60;
        public const string AccountsFile = "accounts.json";

        public static class Server
        {
            public const string Id = "s1";
            public static string Name => L.T("app.server.name");
        }

        public static class Prefs
        {
            public const string Remember = "remember";
            public const string LastUser = "lastUser";
            /// <summary>Mật khẩu đã ghi nhớ của bản trước giao thức 19 (và khi gặp server cũ); máy có mã ghi nhớ thì khoá này bị xoá.</summary>
            public const string LastPassword = "lastPassword";
            /// <summary>Mã ghi nhớ đăng nhập của <see cref="LastUser"/> (game-server/docs/rules/remember.md), đã mã hoá theo máy.</summary>
            public const string LoginToken = "loginToken";
            /// <summary>Bước đang làm khi app ở tiền cảnh (<c>CrashReports.Step</c>); xoá khi app vào nền.</summary>
            public const string LastStep = "crash.step";
            /// <summary>Chốt chặn crash của Kiểm tra thiết bị (<c>Games.Core.Device.DeviceCrashPolicy</c>): số lần chết giữa lúc kiểm của bản
            /// app trong <see cref="DeviceCheckVersion"/>. Cờ "đang kiểm" là file <c>dev_chk_running</c>, không nằm trong PlayerPrefs.</summary>
            public const string DeviceCheckCrashes = "dev_chk_crashes";
            public const string DeviceCheckVersion = "dev_chk_version";
            /// <summary>Mã máy ngẫu nhiên khi nền tảng không đọc được mã máy (<c>Games.Core.Device.DeviceIdentity</c>); không xoá khi đăng xuất.</summary>
            public const string DeviceFallbackId = "device_fallback_id";
        }

        public static class Freeze
        {
            public const long UtcMs = 1796018400000;
            public const float FrameSeconds = 1f / TargetFrameRate;
        }
    }
}
