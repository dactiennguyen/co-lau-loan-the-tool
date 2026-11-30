using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games
{
    public sealed class FileAccountStore : IAccountStore
    {
        [Serializable]
        sealed class FileData { public List<AccountRecord> accounts = new List<AccountRecord>(); }

        readonly string path;
        FileData data;

        public FileAccountStore(string path = null)
        {
            this.path = path ?? Path.Combine(Application.persistentDataPath, AppSpec.AccountsFile);
        }

        public string FilePath => path;

        FileData Data
        {
            get
            {
                if (data != null) return data;
                try { data = File.Exists(path) ? JsonUtility.FromJson<FileData>(File.ReadAllText(path)) : null; }
                catch (Exception e) { Debug.LogWarning($"Không đọc được {path}: {e.Message}"); }
                return data ??= new FileData();
            }
        }

        public AccountRecord Find(string username) => Data.accounts.Find(a => a.username == username);

        public void Save(AccountRecord account)
        {
            int i = Data.accounts.FindIndex(a => a.username == account.username);
            if (i >= 0) Data.accounts[i] = account; else Data.accounts.Add(account);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(Data, true));
        }
    }

    public sealed class GameApp : MonoBehaviour
    {
        public const string Version = AppSpec.Version;

        [Tooltip("Tên hiện ở màn khởi động và đăng nhập")]
        public string title = AppSpec.DefaultTitle;

        [Tooltip("Chờ giả như gọi server (ms), để thấy trạng thái đang xử lý")]
        public int fakeNetworkDelayMs = AppSpec.FakeNetworkDelayMs;

        [Tooltip("Chế độ thử giao diện: bỏ mọi kiểm tra ở đăng ký, đăng nhập, tạo nhân vật và ô đồng ý điều khoản. Tắt trước khi phát hành")]
        public bool skipValidation = true;

        public IAuthService Auth { get; private set; }
        public List<ServerInfo> Servers { get; } = AppSpec.Servers();

        public CharacterOptionSet CharacterOptions { get; set; } = CharacterOptionSet.Default();

        public Session Session { get; set; }
        public ServerInfo Server { get; set; }
        public CharacterRecord Character { get; set; }

        readonly Dictionary<Type, UiScreen> screens = new Dictionary<Type, UiScreen>();
        UiScreen current;
        RectTransform screenLayer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindObjectOfType<GameApp>() == null) new GameObject("GameApp").AddComponent<GameApp>();
        }

        void Awake()
        {
            Application.targetFrameRate = AppSpec.TargetFrameRate;
            ThemeLoader.Apply(UiKit.Theme);
            var store = new FileAccountStore();
            Debug.Log($"Tài khoản chạy thử lưu ở {store.FilePath}");
            Auth = new LocalAuthService(store, fakeNetworkDelayMs) { Relaxed = skipValidation };
            if (skipValidation) Debug.LogWarning("Chế độ thử giao diện đang bật (GameApp.skipValidation): mọi kiểm tra đăng ký/đăng nhập/tạo nhân vật bị bỏ qua.");

            if (Camera.main == null)
            {
                var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
                cam.tag = "MainCamera";
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UiKit.Theme.background;
                cam.orthographic = true;
            }

            UiKit.EnsureEventSystem();
            Canvas canvas = UiKit.Canvas("UI");
            canvas.transform.SetParent(transform, false);
            Image bg = UiKit.Image("Background", canvas.transform, UiKit.Theme.background, UiKit.Theme.backgroundSprite);
            UiKit.Stretch(bg.rectTransform);
            if (UiKit.Theme.backgroundSprite != null) bg.preserveAspect = false;
            screenLayer = UiKit.Stretch(UiKit.Node("Screens", canvas.transform));
        }

        void Start() => Show<SplashScreen>();

        void Update() => current?.Tick();

        public T Get<T>() where T : UiScreen, new()
        {
            if (screens.TryGetValue(typeof(T), out UiScreen s)) return (T)s;
            var screen = new T();
            screen.Create(this, screenLayer);
            screens[typeof(T)] = screen;
            return screen;
        }

        public T Show<T>() where T : UiScreen, new()
        {
            T next = Get<T>();
            Controls.GameInput.Release();
            if (current != null)
            {
                current.OnHide();
                current.Root.gameObject.SetActive(false);
            }
            current = next;
            next.Root.gameObject.SetActive(true);
            next.OnShow();
            return next;
        }

        public async Task EnterGame(ServerInfo server = null)
        {
            server ??= Servers.Find(s => s.id == Prefs.LastServer && s.load > 0) ?? Servers.Find(s => s.load > 0);
            if (server == null || server.load == 0)
            {
                Show<ServerSelectScreen>();
                return;
            }
            Server = server;
            Prefs.LastServer = server.id;
            List<CharacterRecord> characters = await Auth.Characters(Session);
            Character = characters.Find(c => c.serverId == server.id);
            if (Character != null) Show<WorldScreen>();
            else Show<CharacterCreateScreen>();
        }

        public void Logout()
        {
            Session = null;
            Server = null;
            Character = null;
            Show<LoginScreen>();
        }

        public static class Prefs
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

            public static string LastServer
            {
                get => PlayerPrefs.GetString(AppSpec.Prefs.LastServer, "");
                set { PlayerPrefs.SetString(AppSpec.Prefs.LastServer, value ?? ""); PlayerPrefs.Save(); }
            }
        }
    }
}
