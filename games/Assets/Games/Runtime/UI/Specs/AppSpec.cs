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
            public const string LastPassword = "lastPassword";
            /// <summary>Bước đang làm khi app ở tiền cảnh (<c>CrashReports.Step</c>); xoá khi app vào nền.</summary>
            public const string LastStep = "crash.step";
        }

        public static class Freeze
        {
            public const long UtcMs = 1796018400000;
            public const float FrameSeconds = 1f / TargetFrameRate;
        }
    }
}
