using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.Common;
using Games.Core.Text;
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

        [Tooltip("Chế độ thử giao diện: bỏ mọi kiểm tra ở đăng ký, đăng nhập, tạo nhân vật và ô đồng ý điều khoản. Chỉ có tác dụng ở chế độ Offline (Online luôn kiểm, server là chuẩn)")]
        public bool skipValidation = true;

        bool _skipValidationWanted;
        string _notice;
        bool _noticeBox;

        public Services Services { get; private set; }
        public ScreenRouter Screens { get; private set; }

        /// <summary>
        /// Tự động ngoài bản đồ (<c>com.mh.a.sqb</c>) của cả phiên chạy game: màn bản đồ, màn trận, thanh và cửa sổ Tự động dùng chung;
        /// <see cref="EndSession"/> đặt lại khi đăng xuất, mất kết nối. Gói, lời báo, đường đi đi qua màn bản đồ (<see cref="PlugAuto"/>).
        /// </summary>
        public AutoFarmController AutoFarm { get; private set; }

        /// <summary>Nhạc nền theo màn (<see cref="ScreenRouter.Show{T}"/> đổi bài).</summary>
        public GameMusic Music { get; private set; }

        /// <summary>Màn treo máy và giữ màn hình sáng khi tự động (docs/app/auto-power-saver.md).</summary>
        public PowerSaverOverlay PowerSaver { get; private set; }

        /// <summary>Lệnh hệ thống của bản máy tính: ẩn cửa sổ, không cho máy ngủ khi treo (docs/app/auto-power-saver.md).</summary>
        public DesktopWindow Desktop { get; } = new DesktopWindow();

        /// <summary>Bấm X khi đang tự động trên máy tính: hỏi Ẩn / Tắt hẳn (docs/app/auto-power-saver.md).</summary>
        public QuitPrompt QuitPrompt { get; private set; }

        readonly AutoLink _autoLink = new AutoLink();

        /// <summary>Ẩn nút đổi chế độ ở màn Đăng nhập (<see cref="NetModeSwitch"/>) khi chụp mock-ui, vì game gốc không có dòng này.</summary>
        internal bool HideNetModeSwitch { get; set; }

        public IAuthService Auth => Services.Auth;
        public ServerInfo Server => Services.Server;
        public CharacterOptionSet CharacterOptions => Services.CharacterOptions;
        public Session Session { get => Services.Session; set => Services.Session = value; }
        public CharacterRecord Character
        {
            get => Services.Character;
            set
            {
                Services.Character = value;
                CrashReports.SetCharacter(value);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindObjectOfType<GameApp>() == null) new GameObject("GameApp").AddComponent<GameApp>();
        }

        void Awake()
        {
            Application.targetFrameRate = AppSpec.TargetFrameRate;
            StageMode.ApplyScreen();
            ThemeLoader.Apply(UiKit.Theme);
            _skipValidationWanted = skipValidation;
            NetConfig net = NetConfig.Load();
            CrashReports.Init(net);
            AutoFarm = new AutoFarmController(_autoLink);
            Music = new GameMusic(gameObject);
            BuildServices(net);
            RectTransform screens = UiRoot.Build(transform);
            Screens = new ScreenRouter(this, screens);
            PowerSaver = new PowerSaverOverlay(AutoFarm, screens.GetComponentInParent<Canvas>(), Desktop);
            QuitPrompt = new QuitPrompt(AutoFarm, screens, DesktopWindow.IsPlayer, Desktop.Hide, Application.Quit, () =>
            {
                Desktop.Show();
                PowerSaver.Unlock();
            });
            Application.wantsToQuit += QuitPrompt.OnWantsToQuit;
        }

        void BuildServices(NetConfig net)
        {
            skipValidation = _skipValidationWanted && net.Mode == NetMode.Offline;
            Services = Services.Create(net, fakeNetworkDelayMs, skipValidation);
            OfflineMocks offline = OfflineMocks.Registered;
            Services.Offline = offline;
            // Nguồn dữ liệu HUD: Offline là nguồn giả của Games.Dev (nếu bản build có); Online là server, phần chưa nối dùng
            // nguồn giả đó (bước 3 của docs/remake/client-server-plan.md).
            Services.WorldData = Services.RemoteCharacter != null ? new RemoteWorldSource(Services.RemoteCharacter, offline.World, Services.Players) { Opener = Services.Open, Welfare = Services.Welfare, World = Services.World } : offline.World;
            // Trận: Online theo server (bước 4), Offline là trận giả của Games.Dev.
            Services.BattleSource = Services.Battle != null ? new RemoteBattleSource(Services.Battle, Services.RemoteCharacter) : offline.Battle;
            // Nối server ở màn tải (SplashScreen), không phải lúc dựng dịch vụ.
            if (Services.Network != null) Services.Network.Closed += OnNetworkClosed;
        }

        void Start() => Show<SplashScreen>();

        void Update()
        {
            Services.Network?.Pump();
            Games.UI.FrameRate.Tick();
            Screens.Tick();
            GameTicker.Main.Advance();
            Music.Tick(Time.unscaledDeltaTime);
            // Sau màn bản đồ: khung mở khoá, màn bản đồ vẫn thấy màn treo máy đang hiện nên không tạm dừng tự động.
            PowerSaver.Tick(Time.unscaledDeltaTime, GameClock.UtcNowMs, PowerSaverOverlay.InputThisFrame());
        }

        void OnDestroy()
        {
            if (QuitPrompt != null) Application.wantsToQuit -= QuitPrompt.OnWantsToQuit;
            Services?.Network?.Dispose();
        }

        /// <summary>Game tự thoát (đổi màn dọc/ngang, bản cập nhật bắt buộc…): không hỏi Ẩn / Tắt hẳn.</summary>
        public void Quit()
        {
            if (QuitPrompt != null) QuitPrompt.QuitNow();
            else Application.Quit();
        }

        public T Get<T>() where T : UiScreen, new() => Screens.Get<T>();

        public T Show<T>() where T : UiScreen, new() => Screens.Show<T>();

        /// <summary>
        /// Câu báo màn Đăng nhập hiện lần tới rồi xoá (mất kết nối, đổi chế độ…). <paramref name="box"/>: hiện bằng hộp thông
        /// báo (server đẩy ra, ví dụ tài khoản bị khoá), không phải dòng chữ dưới ô nhập.
        /// </summary>
        public string TakeNotice(out bool box)
        {
            string n = _notice;
            box = _noticeBox;
            _notice = null;
            _noticeBox = false;
            return n;
        }

        static string ContentFailedNotice => L.T("app.error.content_failed");

        /// <summary>Chờ nạp nền tối đa bao lâu mỗi lượt: bộ ảnh đã tải về máy từ splash, quá lâu là kẹt.</summary>
        static readonly TimeSpan ContentWait = TimeSpan.FromSeconds(60);

        /// <summary><see cref="GameContent.WhenBackgroundLoaded"/> có giới hạn <see cref="ContentWait"/>; quá giờ coi như lỗi.</summary>
        static async Task<bool> WaitBackgroundContent()
        {
            Task<bool> all = GameContent.WhenBackgroundLoaded();
            if (await Task.WhenAny(all, Task.Delay(ContentWait)) == all) return all.Result;
            Debug.LogError($"GameContent: nạp nền quá {ContentWait.TotalSeconds:0}s");
            CrashReports.Log($"GameContent: nạp nền quá {ContentWait.TotalSeconds:0}s");
            return false;
        }

        public async Task EnterGame()
        {
            Session session = Session;
            // Các bộ ngoài ContentSpec.BootLoad (bản đồ, hiệu ứng nhân vật) còn nạp nền: chờ xong trước khi gửi EnterGame
            // (Auth.Characters), vì server đưa nhân vật vào bản đồ và gửi gói ngay sau đó. Hộp chờ của màn trước vẫn quay.
            if (!await WaitBackgroundContent())
            {
                GameContent.RetryFailed();
                if (!await WaitBackgroundContent())
                {
                    if (Session != session) return;
                    Services.Network?.Disconnect(L.T("app.disconnect.content_error"));
                    BackToLogin(ContentFailedNotice);
                    return;
                }
            }
            // Trong lúc chờ có thể đã mất kết nối hay đăng xuất (BackToLogin xoá Session): thôi.
            if (Session != session) return;
            List<CharacterRecord> characters;
            try
            {
                characters = await Auth.Characters(session);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Vào game lỗi: {e}");
                BackToLogin(e.Message);
                return;
            }
            Character = characters.Find(c => c.serverId == Server.id);
            if (Character == null)
            {
                Show<CharacterCreateScreen>();
                return;
            }
            Show<WorldScreen>();
        }

        /// <summary>Hết phiên chơi (đăng xuất, mất kết nối): dừng tự động ngoài bản đồ (<c>sqb.reset()</c>), đóng hộp kết quả trận.</summary>
        internal static void EndSession(AutoFarmController autoFarm, long nowMs)
        {
            autoFarm?.Reset(nowMs);
            ResultDialogView.CloseShown();
        }

        /// <summary>Màn bản đồ cắm phía ngoài của <see cref="AutoFarm"/> (gói Auto, lời báo, đường đi). Trước đó tự động không gửi,
        /// không báo gì.</summary>
        internal void PlugAuto(IAutoTransport transport) => _autoLink.Target = transport;

        /// <summary>Phía ngoài của <see cref="AutoFarm"/>: chuyển tới bên màn bản đồ đã cắm; chưa cắm thì không làm gì.</summary>
        sealed class AutoLink : IAutoTransport
        {
            internal IAutoTransport Target;

            public bool Send(byte[] payload) => Target != null && Target.Send(payload);
            public void Toast(string text) => Target?.Toast(text);
            public void KeyUp(int key) => Target?.KeyUp(key);
            public bool PathWalking => Target != null && Target.PathWalking;
            public void StopPathWalk() => Target?.StopPathWalk();
        }

        public void Logout()
        {
            // Server giữ đăng nhập theo kết nối: đóng để server lưu và đưa nhân vật ra khỏi bản đồ.
            Services.Network?.Disconnect(L.T("app.disconnect.logout"));
            BackToLogin(null);
        }

        /// <summary>
        /// Về màn Đăng nhập (đăng xuất, mất kết nối, đổi chế độ). Online thì đi qua màn tải để nối lại server trước: màn
        /// Đăng nhập chỉ đăng nhập.
        /// </summary>
        void BackToLogin(string notice, bool box = false)
        {
            _notice = notice;
            _noticeBox = box;
            EndSession(AutoFarm, GameClock.UtcNowMs);
            Session = null;
            Character = null;
            Services.World?.Reset();
            Services.Daily?.Reset();
            Services.RemoteCharacter?.Reset();
            Services.Players?.Reset();
            Services.Welfare?.Reset();
            Services.MailMarket?.Reset();
            Services.Ranking?.Reset();
            Services.Shop?.Reset();
            Services.Open?.Reset();
            Services.Friends?.Reset();
            Services.Social?.Reset();
            Services.LuckyFlip?.Reset();
            Services.Auto?.Reset();
            Services.Smith?.Reset();
            Services.Craft?.Reset();
            if (Services.Network != null) Show<SplashScreen>();
            else Show<LoginScreen>();
        }

        void OnNetworkClosed(string reason)
        {
            if (Session == null) return; // chưa đăng nhập: lần đăng nhập sau tự nối lại
            UiWait.Hide(); // hộp chờ của nút NPC: game gốc cũng tắt khi mất kết nối (com.f.sqa.a())
            CrashReports.Log($"Mất kết nối máy chủ: {reason}");
            // Server đóng kèm câu báo (Kicked/Error: khoá tài khoản kèm thời hạn và lý do, vào game ở nơi khác): hộp thông báo với nguyên
            // câu của server; đứt mạng thì dòng "Mất kết nối máy chủ: …" như trước.
            if (Services.Network != null && Services.Network.ByServer) BackToLogin(reason, true);
            else BackToLogin(L.F("app.error.connection_lost", ("reason", reason)));
        }

        /// <summary>
        /// Đổi chế độ lúc chạy (nút ở màn Đăng nhập, chỉ Editor và bản dev): lưu lựa chọn, dựng lại dịch vụ, về màn Đăng
        /// nhập.
        /// </summary>
        public void SwitchNet(NetMode mode, string uri)
        {
            if (!NetConfig.CanOverride) return;
            NetConfig.SaveOverride(mode, uri);
            if (Services.Network != null)
            {
                Services.Network.Closed -= OnNetworkClosed;
                Services.Network.Dispose();
            }
            BuildServices(NetConfig.Load());
            BackToLogin(null);
        }
    }
}
