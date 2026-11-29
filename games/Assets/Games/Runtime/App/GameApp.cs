using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Games
{
    /// <summary>Lưu tài khoản ra file JSON trong thư mục dữ liệu của ứng dụng (chỉ để chạy thử trên máy).</summary>
    public sealed class FileAccountStore : IAccountStore
    {
        [Serializable]
        sealed class FileData { public List<AccountRecord> accounts = new List<AccountRecord>(); }

        readonly string path;
        FileData data;

        public FileAccountStore(string path = null)
        {
            this.path = path ?? Path.Combine(Application.persistentDataPath, "accounts.json");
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

    /// <summary>
    /// Điểm vào của game: dựng camera, canvas, các màn hình và chuyển giữa chúng.
    /// Có sẵn trong scene thì dùng cái đó; không có thì tự tạo khi bấm Play (xem <see cref="Boot"/>).
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        public const string Version = "0.1.0";

        [Tooltip("Tên hiện ở màn khởi động và đăng nhập")]
        public string title = "Tên Game";

        [Tooltip("Chờ giả như gọi server (ms), để thấy trạng thái đang xử lý")]
        public int fakeNetworkDelayMs = 350;

        [Tooltip("Chế độ thử giao diện: bỏ mọi kiểm tra ở đăng ký, đăng nhập, tạo nhân vật và ô đồng ý điều khoản. Tắt trước khi phát hành")]
        public bool skipValidation = true;

        public IAuthService Auth { get; private set; }
        public List<ServerInfo> Servers { get; } = new List<ServerInfo>
        {
            new ServerInfo { id = "s1", name = "Máy chủ 1", load = 2 },
            new ServerInfo { id = "s2", name = "Máy chủ 2", load = 1 },
            new ServerInfo { id = "s3", name = "Máy chủ 3", load = 1, isNew = true },
            new ServerInfo { id = "s0", name = "Máy chủ bảo trì", load = 0 },
        };

        /// <summary>Các lựa chọn của màn tạo nhân vật. Trong game do server gửi (s2c/8); ở đây là bộ tạm trên máy.</summary>
        public CharacterOptionSet CharacterOptions { get; set; } = CharacterOptionSet.Default();

        /// <summary>Phiên đang đăng nhập, máy chủ và nhân vật đang chọn.</summary>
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
            Application.targetFrameRate = 60;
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

        /// <summary>
        /// Vào màn nhân vật ngay sau đăng nhập/đăng ký: máy chủ là <paramref name="server"/>, hoặc máy chủ chơi lần trước,
        /// hoặc máy chủ đầu tiên đang mở. Có nhân vật ở máy chủ đó thì vào sảnh, chưa có thì vào tạo nhân vật.
        /// Không còn máy chủ nào mở thì về màn chọn máy chủ.
        /// </summary>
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
            if (Character != null) Show<LobbyScreen>();
            else Show<CharacterCreateScreen>();
        }

        public void Logout()
        {
            Session = null;
            Server = null;
            Character = null;
            Show<LoginScreen>();
        }

        /// <summary>Ghi nhớ giữa các lần mở game (chỉ tên tài khoản và máy chủ, không giữ mật khẩu).</summary>
        public static class Prefs
        {
            public static bool Remember
            {
                get => PlayerPrefs.GetInt("remember", 1) == 1;
                set { PlayerPrefs.SetInt("remember", value ? 1 : 0); PlayerPrefs.Save(); }
            }

            public static string LastUser
            {
                get => PlayerPrefs.GetString("lastUser", "");
                set { PlayerPrefs.SetString("lastUser", value ?? ""); PlayerPrefs.Save(); }
            }

            public static string LastServer
            {
                get => PlayerPrefs.GetString("lastServer", "");
                set { PlayerPrefs.SetString("lastServer", value ?? ""); PlayerPrefs.Save(); }
            }
        }
    }
}
