using Games.Core.Auth;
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

        public Services(IAuthService auth) => Auth = auth;

        public static Services Local(int fakeNetworkDelayMs, bool relaxed)
        {
            var store = new FileAccountStore();
            Debug.Log($"Tài khoản chạy thử lưu ở {store.FilePath}");
            if (relaxed) Debug.LogWarning("Chế độ thử giao diện đang bật (GameApp.skipValidation): mọi kiểm tra đăng ký/đăng nhập/tạo nhân vật bị bỏ qua.");
            return new Services(new LocalAuthService(store, fakeNetworkDelayMs) { Relaxed = relaxed });
        }
    }
}
