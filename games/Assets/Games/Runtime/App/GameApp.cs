using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;

namespace Games
{
    public sealed class GameApp : MonoBehaviour
    {
        [Tooltip("Tên hiện ở màn khởi động và đăng nhập")]
        public string title = AppSpec.DefaultTitle;

        [Tooltip("Chờ giả như gọi server (ms), để thấy trạng thái đang xử lý")]
        public int fakeNetworkDelayMs = AppSpec.FakeNetworkDelayMs;

        [Tooltip("Chế độ thử giao diện: bỏ mọi kiểm tra ở đăng ký, đăng nhập, tạo nhân vật và ô đồng ý điều khoản. Tắt trước khi phát hành")]
        public bool skipValidation = true;

        public Services Services { get; private set; }
        public ScreenRouter Screens { get; private set; }

        public IAuthService Auth => Services.Auth;
        public ServerInfo Server => Services.Server;
        public CharacterOptionSet CharacterOptions => Services.CharacterOptions;
        public Session Session { get => Services.Session; set => Services.Session = value; }
        public CharacterRecord Character { get => Services.Character; set => Services.Character = value; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindObjectOfType<GameApp>() == null) new GameObject("GameApp").AddComponent<GameApp>();
        }

        void Awake()
        {
            Application.targetFrameRate = AppSpec.TargetFrameRate;
            ThemeLoader.Apply(UiKit.Theme);
            Services = Services.Local(fakeNetworkDelayMs, skipValidation);
            Screens = new ScreenRouter(this, UiRoot.Build(transform));
        }

        void Start() => Show<SplashScreen>();

        void Update()
        {
            Screens.Tick();
            GameTicker.Main.Advance();
        }

        public T Get<T>() where T : UiScreen, new() => Screens.Get<T>();

        public T Show<T>() where T : UiScreen, new() => Screens.Show<T>();

        public async Task EnterGame()
        {
            List<CharacterRecord> characters = await Auth.Characters(Session);
            Character = characters.Find(c => c.serverId == Server.id);
            if (Character != null) Show<WorldScreen>();
            else Show<CharacterCreateScreen>();
        }

        public void Logout()
        {
            Session = null;
            Character = null;
            Show<LoginScreen>();
        }
    }
}
