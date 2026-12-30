using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Social;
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
        bool _small;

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

        /// <summary>Cửa sổ nổi của bản Android khi ra ngoài lúc tự động đang chạy.</summary>
        public AndroidPip Pip { get; } = new AndroidPip();

        /// <summary>Thanh tin chạy trên màn bản đồ (trong trận không hiện: chủ game chọn).</summary>
        public NoticeTickerOverlay Notices { get; private set; }

        /// <summary>Lệnh hệ thống của bản máy tính: ẩn cửa sổ, không cho máy ngủ khi treo (docs/app/auto-power-saver.md).</summary>
        public DesktopWindow Desktop { get; } = new DesktopWindow();

        /// <summary>Bấm X khi đang tự động trên máy tính: hỏi Ẩn / Tắt hẳn (docs/app/auto-power-saver.md).</summary>
        public QuitPrompt QuitPrompt { get; private set; }

        readonly AutoLink _autoLink = new AutoLink();

        /// <summary>Tự nối lại khi đứt mạng lúc đang trong game (games/README.md#kết-nối-lại); null ở chế độ Offline.</summary>
        Reconnector _reconnector;
        CancellationTokenSource _reconnectCts;
        /// <summary>Tự động đang chạy lúc mất kết nối, chờ màn bản đồ chạy lại (<see cref="TakeAutoResume"/>).</summary>
        AutoResume _autoResume;
        /// <summary>Vừa tự nối lại và vào lại game, màn bản đồ chưa biết (<see cref="TakeRejoined"/>).</summary>
        bool _rejoined;
        /// <summary>Kết nối của lần thử đang chạy đã báo đóng (khi đang thử thì <see cref="OnNetworkClosed"/> bỏ qua): lần thử vẫn có
        /// thể xong là "đã vào" nếu kết nối rớt sau khi có danh sách nhân vật, khi đó phải xử lý lại lần đóng này. Câu lý do; null
        /// khi chưa đóng. Đặt lại mỗi lần thử: kết nối của lần thử trước đã bị thay.</summary>
        string _closedWhileReconnecting;

        /// <summary>Hộp "đang kết nối lại": hộp riêng, vì các màn bên dưới tự tắt hộp chờ chung khi chúng bị ẩn hay dựng lại.</summary>
        UiWait _reconnectBox;
        /// <summary>Giờ app thật sự chạy (giây): tắt màn hình hay ẩn app thì đứng, để <see cref="ReconnectSpec.Window"/> không trôi hết lúc đó.</summary>
        double _awakeSeconds;

        /// <summary>Tự động đang chạy lúc đứt mạng và sẽ chạy lại khi vào lại được bản đồ.</summary>
        public bool AutoReturning => _autoResume != null && !_autoResume.Paused;

        /// <summary>Đang tự nối lại (hộp chờ "Mất kết nối, đang kết nối lại..." đang hiện).</summary>
        public bool Reconnecting => _reconnector != null && _reconnector.Running;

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
            Notices = new NoticeTickerOverlay(Screens, () => Services?.Players);
            PowerSaver = new PowerSaverOverlay(AutoFarm, screens.GetComponentInParent<Canvas>(), Desktop, _autoLink.Toast);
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
            Services.WorldData = Services.RemoteCharacter != null ? new RemoteWorldSource(Services.RemoteCharacter, offline.World, Services.Players) { Opener = Services.Open, Welfare = Services.Welfare, World = Services.World, Clan = Services.Clan } : offline.World;
            // Trận: Online theo server (bước 4), Offline là trận giả của Games.Dev.
            Services.BattleSource = Services.Battle != null ? RemoteSource(Services) : offline.Battle;
            // Nối server ở màn tải (SplashScreen), không phải lúc dựng dịch vụ.
            if (Services.Network != null) Services.Network.Closed += OnNetworkClosed;
            _reconnector = Services.Network != null ? new Reconnector(new AppReconnectSteps(this), RetryDelay, () => TimeSpan.FromSeconds(_awakeSeconds)) : null;
            if (_reconnector != null)
                _reconnector.AttemptStarted += attempt =>
                {
                    _closedWhileReconnecting = null;
                    ShowReconnectBox(attempt);
                };
        }

        static Task RetryDelay(TimeSpan wait, CancellationToken ct)
        {
            double extra = ReconnectSpec.RetryJitter.TotalSeconds * UnityEngine.Random.value;
            return Task.Delay(wait + TimeSpan.FromSeconds(extra), ct);
        }

        /// <summary>Trận theo server; câu chat trong trận của người đã chặn chat không hiện.</summary>
        static RemoteBattleSource RemoteSource(Services s)
        {
            RemoteSocial social = s.Social;
            return new RemoteBattleSource(s.Battle, s.RemoteCharacter) { Muted = id => social != null && social.IsBlocked(id) };
        }

        void Start() => Show<SplashScreen>();

        void Update()
        {
            // Trước mọi thứ: lỗi ở phần sau không được làm cửa sổ kẹt ở trạng thái thôi vẽ.
            Desktop.DrawWhenVisible(Time.unscaledDeltaTime);
            _awakeSeconds += Math.Min(Time.unscaledDeltaTime, 1f);
            Services.Network?.Pump();
            Services.Device?.Tick((long)(Time.realtimeSinceStartupAsDouble * 1000));
            Games.UI.FrameRate.Tick();
            Screens.Tick();
            Notices.Tick(Time.unscaledDeltaTime);
            GameTicker.Main.Advance();
            Music.Tick(Time.unscaledDeltaTime);
            // Sau màn bản đồ: khung mở khoá, màn bản đồ vẫn thấy màn treo máy đang hiện nên không tạm dừng tự động.
            bool assisting = Screens.Current is BattleScreen battle && battle.MachineFights;
            bool returning = AutoReturning;
            Pip.Tick(AutoFarm.Active && !AutoFarm.Paused || assisting || returning, Time.unscaledDeltaTime);
            // Đóng cửa sổ nổi: Android đưa Activity về toàn màn trước onStop. Chưa có focus thì vẫn coi như thu nhỏ (im tiếng, chưa báo lý
            // do dừng); phóng to hay mở lại app thì có focus.
            _small = Pip.Pinned || _small && !Application.isFocused;
            PowerSaver.Tick(Time.unscaledDeltaTime, GameClock.UtcNowMs, PowerSaverOverlay.InputThisFrame(), _small, assisting, returning);
        }

        void OnDestroy()
        {
            CancelReconnect();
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
            (EnterOutcome outcome, string error) = await TryEnterGame();
            switch (outcome)
            {
                case EnterOutcome.ContentFailed:
                    Services.Network?.Disconnect(L.T("app.disconnect.content_error"));
                    BackToLogin(ContentFailedNotice);
                    break;
                case EnterOutcome.Lost:
                    BackToLogin(error);
                    break;
            }
        }

        /// <summary>Kết quả của <see cref="TryEnterGame"/>.</summary>
        enum EnterOutcome
        {
            /// <summary>Đã vào game, màn bản đồ đang hiện.</summary>
            World,
            /// <summary>Tài khoản chưa có nhân vật: màn Tạo nhân vật đang hiện.</summary>
            NewCharacter,
            /// <summary>Gửi EnterGame lỗi (mất kết nối, server từ chối): câu lỗi kèm theo.</summary>
            Lost,
            /// <summary>Nạp nền bộ ảnh hỏng hai lần.</summary>
            ContentFailed,
            /// <summary>Phiên đổi trong lúc chờ (đăng xuất, mất kết nối): không làm gì.</summary>
            Cancelled,
        }

        /// <summary>Gửi EnterGame rồi hiện màn bản đồ hay Tạo nhân vật; lỗi thì trả về cho người gọi (đăng nhập hay tự nối lại) xử lý.</summary>
        async Task<(EnterOutcome, string)> TryEnterGame()
        {
            Session session = Session;
            CrashReports.Step("enter game: wait background content");
            // Các bộ ngoài ContentSpec.BootLoad (bản đồ, hiệu ứng nhân vật) còn nạp nền: chờ xong trước khi gửi EnterGame
            // (Auth.Characters), vì server đưa nhân vật vào bản đồ và gửi gói ngay sau đó. Hộp chờ của màn trước vẫn quay.
            if (!await WaitBackgroundContent())
            {
                GameContent.RetryFailed();
                if (!await WaitBackgroundContent())
                    return (Session != session ? EnterOutcome.Cancelled : EnterOutcome.ContentFailed, ContentFailedNotice);
            }
            // Trong lúc chờ có thể đã mất kết nối hay đăng xuất (BackToLogin xoá Session): thôi.
            if (Session != session) return (EnterOutcome.Cancelled, null);
            List<CharacterRecord> characters;
            CrashReports.Step("enter game: character list");
            try
            {
                characters = await Auth.Characters(session);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Vào game lỗi: {e}");
                return (EnterOutcome.Lost, e.Message);
            }
            // Đăng xuất (nút của hộp "đang kết nối lại") đúng lúc câu trả lời vừa về: không hiện bản đồ đè lên màn Đăng nhập.
            if (Session != session) return (EnterOutcome.Cancelled, null);
            Character = characters.Find(c => c.serverId == Server.id);
            if (Character == null)
            {
                Show<CharacterCreateScreen>();
                return (EnterOutcome.NewCharacter, null);
            }
            Show<WorldScreen>();
            return (EnterOutcome.World, null);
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
            CancelReconnect();
            // Trước khi đóng kết nối: mã ghi nhớ chỉ giữ cho phiên (máy không bật Ghi nhớ đăng nhập) thì báo server xoá.
            Services.RemoteAuth?.ForgetLogin();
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
            CancelReconnect();
            _notice = notice;
            _noticeBox = box;
            EndSession(AutoFarm, GameClock.UtcNowMs);
            Session = null;
            Character = null;
            Services.RemoteAuth?.ForgetLogin();
            ResetServices();
            if (Services.Network != null) Show<SplashScreen>();
            else Show<LoginScreen>();
        }

        /// <summary>Quên dữ liệu server của phiên (khi về màn Đăng nhập, hay trước khi tự nối lại: server gửi lại hết lúc vào game).</summary>
        void ResetServices()
        {
            _autoResume = null;
            _rejoined = false;
            Services.Battle?.Clear();
            Services.World?.Reset();
            Services.Daily?.Reset();
            Services.RemoteCharacter?.Reset();
            Services.Players?.Reset();
            Services.Welfare?.Reset();
            Services.MailMarket?.Reset();
            Services.Ranking?.Reset();
            Services.Boss?.Reset();
            Services.Donate?.Reset();
            Services.Duel?.Reset();
            Services.Spend?.Reset();
            Services.Topup?.Reset();
            Services.Referral?.Reset();
            Services.ClanWar?.Reset();
            Services.Stash?.Reset();
            Services.Trials?.Reset();
            Services.PinLock?.Reset();
            Services.Security?.Reset();
            Services.Profile?.Reset();
            Services.Snow?.Reset();
            Services.ArenaRanked?.Reset();
            Services.Shop?.Reset();
            Services.Open?.Reset();
            Services.Friends?.Reset();
            Services.Social?.Reset();
            Services.LuckyFlip?.Reset();
            Services.Auto?.Reset();
            Services.Smith?.Reset();
            Services.Craft?.Reset();
            Services.Clan?.Reset();
            Services.Device?.Reset();
        }

        void OnNetworkClosed(string reason)
        {
            if (Session == null) return; // chưa đăng nhập: lần đăng nhập sau tự nối lại
            if (Reconnecting)
            {
                // Kết nối của một lần thử: lần thử tự biết là hỏng, trừ khi nó rớt sau bước cuối (xem Reconnect).
                _closedWhileReconnecting = reason;
                return;
            }
            UiWait.Hide(); // hộp chờ của nút NPC: game gốc cũng tắt khi mất kết nối (com.f.sqa.a())
            CrashReports.Log($"Mất kết nối máy chủ: {reason}");
            var context = new ReconnectContext(Services.Network != null, Character != null,
                Services.RemoteAuth != null && Services.RemoteAuth.CanRelogin, Reconnecting);
            if (Services.Network != null && ReconnectPolicy.ShouldReconnect(Services.Network.Cause, context))
            {
                // Tự động chưa được màn bản đồ lấy lại (rớt ngay sau lần nối lại trước): giữ cho lần nối lại này.
                _ = Reconnect(reason, _autoResume);
                return;
            }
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
            CancelReconnect();
            NetConfig.SaveOverride(mode, uri);
            if (Services.Network != null)
            {
                Services.Network.Closed -= OnNetworkClosed;
                Services.Network.Dispose();
            }
            BuildServices(NetConfig.Load());
            BackToLogin(null);
        }
    

        /// <summary>
        /// Đứt mạng lúc đang trong game: giữ màn đang hiện dưới hộp chờ, nối lại → đăng nhập bằng tài khoản của phiên → vào game
        /// (games/README.md#kết-nối-lại). Server từ chối thì về màn Đăng nhập với câu của server; hết giờ thử thì về với câu mất kết
        /// nối như trước. Tự động đang chạy thì màn bản đồ chạy lại sau khi vào (<see cref="TakeAutoResume"/>).
        /// </summary>
        async Task Reconnect(string reason, AutoResume carriedResume = null)
        {
            CancelReconnect();
            var cts = _reconnectCts = new CancellationTokenSource();
            _closedWhileReconnecting = null;
            Debug.LogWarning($"Mạng: tự nối lại sau khi mất kết nối: {reason}");
            AutoResume resume = AutoFarm.Suspend(GameClock.UtcNowMs) ?? carriedResume;
            ResultDialogView.CloseShown();
            ResetServices();
            _autoResume = resume;
            if (Services.Network != null) Services.Network.InWorld = false;
            ShowReconnectBox(1);
            ReconnectResult r = await _reconnector.Run(cts.Token);
            if (cts.IsCancellationRequested || r.End == ReconnectEnd.Cancelled) return;
            if (ReferenceEquals(_reconnectCts, cts)) _reconnectCts = null;
            cts.Dispose();
            HideReconnectBox();
            CrashReports.Log($"Tự nối lại: {r.End} sau {r.Attempts} lần");
            switch (r.End)
            {
                case ReconnectEnd.Entered:
                    Debug.Log($"Mạng: đã nối lại sau {r.Attempts} lần thử");
                    _rejoined = true;
                    // Kết nối mới rớt giữa danh sách nhân vật và lúc lần thử xong: lần đóng đã bị bỏ qua lúc đang thử, không có
                    // lần báo thứ hai, màn bản đồ sẽ đứng trên socket chết. Xử lý lại như vừa mất kết nối.
                    string lateClose = _closedWhileReconnecting;
                    _closedWhileReconnecting = null;
                    if (lateClose != null && Services.Network != null && Services.Network.State != ConnectionState.Connected)
                        OnNetworkClosed(lateClose);
                    break;
                case ReconnectEnd.Refused:
                    BackToLogin(r.Message ?? L.F("app.error.connection_lost", ("reason", reason)), true);
                    break;
                default:
                    Debug.LogWarning($"Mạng: không nối lại được sau {r.Attempts} lần: {r.Message}");
                    BackToLogin(L.F("app.error.connection_lost", ("reason", reason)));
                    break;
            }
        }

        /// <summary>Hộp nằm thẳng trên canvas nên còn nguyên khi lần thử đổi sang màn bản đồ. Nút "Hủy" có từ lần thử <see cref="ReconnectSpec.CancelFromAttempt"/>.</summary>
        void ShowReconnectBox(int attempt)
        {
            UiScreen now = Screens?.Current;
            if (now == null) return;
            if (_reconnectBox == null) _reconnectBox = UiWait.Own(now.Root, L.T("app.reconnect.waiting"));
            _reconnectBox.transform.SetAsLastSibling();
            if (attempt >= ReconnectSpec.CancelFromAttempt) _reconnectBox.AddButton(L.T("app.reconnect.cancel"), Logout);
        }

        void HideReconnectBox()
        {
            if (_reconnectBox != null) Destroy(_reconnectBox.gameObject);
            _reconnectBox = null;
        }

        void CancelReconnect()
        {
            CancellationTokenSource cts = _reconnectCts;
            _reconnectCts = null;
            _closedWhileReconnecting = null;
            if (cts == null) return;
            cts.Cancel();
            HideReconnectBox();
        }

        /// <summary>Màn bản đồ hỏi có vừa vào lại game sau khi tự nối lại không (một lần).</summary>
        internal bool TakeRejoined()
        {
            bool r = _rejoined;
            _rejoined = false;
            return r;
        }

        /// <summary>Màn bản đồ lấy tự động cần chạy lại sau khi tự nối lại (một lần); null khi không có.</summary>
        internal AutoResume TakeAutoResume()
        {
            AutoResume r = _autoResume;
            _autoResume = null;
            return r;
        }

        // Android, iOS dừng game khi tắt màn hình hay ẩn app; quay lại thì thử ngay xem kết nối còn sống không, không chờ lượt giữ
        // kết nối 30 s (games/README.md#kết-nối-lại).
        void OnApplicationPause(bool paused)
        {
            if (paused) CrashReports.Background();
            else CrashReports.Foreground();
            if (!paused) Services?.Network?.CheckAlive();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) return;
            Services?.Network?.CheckAlive();
            // Người chơi có thể vừa gỡ (hay cài) app trong danh sách App nguy hiểm: quét lại, hộp cảnh báo ở màn Đăng nhập theo kết quả mới.
            // Server chỉ xét lúc đăng nhập và vào game, nên trong map, trong trận thì không quét (tới 1000 lần hỏi máy mỗi lần quay lại).
            if (Screens.Current is not (WorldScreen or BattleScreen)) Services?.Packages?.Rescan();
        }

        /// <summary>Ba bước của một lần tự nối lại trên app này (<see cref="IReconnectSteps"/>).</summary>
        sealed class AppReconnectSteps : IReconnectSteps
        {
            readonly GameApp _app;

            public AppReconnectSteps(GameApp app) => _app = app;

            NetSession Net => _app.Services.Network;

            ReconnectStepResult Failed(string message) =>
                ReconnectStepResult.Failed(Net != null && Net.State == ConnectionState.Connected, Net != null ? Net.Cause : CloseCause.Transport, message,
                    Net != null && Net.Kicked);

            public async Task<ReconnectStepResult> Connect()
            {
                if (Net == null) return ReconnectStepResult.Refused(null);
                return await Net.ConnectAsync() ? ReconnectStepResult.Ok : Failed(Net.LastError);
            }

            public async Task<ReconnectStepResult> Login()
            {
                RemoteAuthService auth = _app.Services.RemoteAuth;
                if (auth == null || !auth.CanRelogin) return ReconnectStepResult.Refused(null);
                Session before = _app.Session;
                AuthResult r = await auth.Relogin();
                // Đăng xuất hay đăng nhập tay trong lúc chờ (lần nối lại này đã bị bỏ): không ghi đè phiên mới bằng phiên cũ.
                if (!ReferenceEquals(_app.Session, before)) return ReconnectStepResult.Refused(null);
                // Vé đăng nhập hết dùng được, server đòi mã (ô mã đã có ảnh), hay mã ghi nhớ máy đã bị thu hồi: về màn Đăng nhập, nói rõ
                // vì sao phải đăng nhập lại.
                if (!r.Ok) return Failed(r.Captcha || r.PasswordNeeded ? L.F("login.captcha.relogin", ("reason", r.Error)) : r.Error);
                _app.Session = r.Session;
                return ReconnectStepResult.Ok;
            }

            public async Task<ReconnectStepResult> Enter()
            {
                (EnterOutcome outcome, string error) = await _app.TryEnterGame();
                switch (outcome)
                {
                    case EnterOutcome.World:
                    case EnterOutcome.NewCharacter:
                        return ReconnectStepResult.Ok;
                    case EnterOutcome.ContentFailed:
                        Net?.Disconnect(L.T("app.disconnect.content_error"));
                        return ReconnectStepResult.Final(error); // ảnh trên máy hỏng: đã chờ hai lượt, thử nữa chỉ bắt chờ thêm vài phút
                    default:
                        return Failed(error);
                }
            }
        }
    }
}
