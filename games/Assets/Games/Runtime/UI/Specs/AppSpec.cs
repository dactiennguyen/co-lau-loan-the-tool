using System.Collections.Generic;
using Games.Core.Auth;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeappgameappcs
    public static class AppSpec
    {
        public const string Version = "0.1.0";
        public const string DefaultTitle = "Tên Game";
        public const int FakeNetworkDelayMs = 350;
        public const int TargetFrameRate = 60;
        public const string AccountsFile = "accounts.json";

        public static List<ServerInfo> Servers() => new List<ServerInfo>
        {
            new ServerInfo { id = "s1", name = "Máy chủ 1", load = 2 },
            new ServerInfo { id = "s2", name = "Máy chủ 2", load = 1 },
            new ServerInfo { id = "s3", name = "Máy chủ 3", load = 1, isNew = true },
            new ServerInfo { id = "s0", name = "Máy chủ bảo trì", load = 0 },
        };

        public static class Prefs
        {
            public const string Remember = "remember";
            public const string LastUser = "lastUser";
            public const string LastServer = "lastServer";
        }
    }
}
