using Games.Core.Auth;
using Games.Core.Net;
using Games.UI.Specs;
using UnityEngine;

namespace Games
{
    public sealed class Services
    {
        public IAuthService Auth { get; set; }
        public Session Session { get; set; }
        public CharacterRecord Character { get; set; }
        public CharacterOptionSet CharacterOptions { get; set; } = CharacterOptionSet.Default();
        public ServerInfo Server { get; } = new ServerInfo { id = AppSpec.Server.Id, name = AppSpec.Server.Name };

        /// <summary>Chế độ đang chạy (Offline / Online) và server.</summary>
        public NetConfig Net { get; private set; } = new NetConfig();

        /// <summary>Kết nối tới server; null ở chế độ Offline.</summary>
        public NetSession Network { get; private set; }

        /// <summary>Bản đồ, quái, nhiệm vụ từ server (bước 2); null ở chế độ Offline.</summary>
        public RemoteWorld World { get; private set; }

        /// <summary>Nhân vật, túi đồ từ server (bước 3); null ở chế độ Offline.</summary>
        public RemoteCharacter RemoteCharacter { get; private set; }

        /// <summary>Người chơi khác, chat, khu, đồ trên đất từ server (bước 5); null ở chế độ Offline.</summary>
        public RemotePlayers Players { get; private set; }

        /// <summary>Phúc lợi từ server (bước 6: mã quà tặng); null ở chế độ Offline.</summary>
        public RemoteWelfare Welfare { get; private set; }

        /// <summary>Trận đấu trên server (bước 4); null ở chế độ Offline.</summary>
        public RemoteBattle Battle { get; private set; }

        public Services(IAuthService auth) => Auth = auth;

        /// <summary>
        /// Dựng dịch vụ theo chế độ (docs/remake/client-server-plan.md). Offline: tài khoản lưu trên máy và dữ liệu giả.
        /// Online: đăng nhập, tạo nhân vật (bước 1), bản đồ, vị trí, quái, NPC, nhiệm vụ (bước 2), chỉ số, túi đồ, đồ mặc
        /// (bước 3), trận đấu (bước 4), người chơi khác, chat, khu, đồ trên đất (bước 5), mã quà tặng (bước 6) trên server; các hệ thống còn lại vẫn giả cho tới các bước sau.
        /// </summary>
        public static Services Create(NetConfig net, int fakeNetworkDelayMs, bool relaxed)
        {
            Services services;
            if (net.Mode == NetMode.Online)
            {
                var network = new NetSession(net.Uri);
                // RemoteWorld đăng ký gói trước EnterGame: server gửi Map, Mobs, Quests liền sau EnterResult.
                services = new Services(null)
                {
                    Network = network, World = new RemoteWorld(network.Client), RemoteCharacter = new RemoteCharacter(network.Client),
                    Players = new RemotePlayers(network.Client), Welfare = new RemoteWelfare(network.Client),
                };
                RemoteCharacter character = services.RemoteCharacter;
                services.Battle = new RemoteBattle(network.Client, () => character.Info);
                services.Auth = new RemoteAuthService(network.Client, services.Server.id);
            }
            else
            {
                services = Local(fakeNetworkDelayMs, relaxed);
            }
            services.Net = net;
            Debug.Log($"Chế độ: {net}");
            return services;
        }

        public static Services Local(int fakeNetworkDelayMs, bool relaxed)
        {
            var store = new FileAccountStore();
            Debug.Log($"Tài khoản chạy thử lưu ở {store.FilePath}");
            if (relaxed) Debug.LogWarning("Chế độ thử giao diện đang bật (GameApp.skipValidation): mọi kiểm tra đăng ký/đăng nhập/tạo nhân vật bị bỏ qua.");
            return new Services(new LocalAuthService(store, fakeNetworkDelayMs) { Relaxed = relaxed });
        }
    }
}
