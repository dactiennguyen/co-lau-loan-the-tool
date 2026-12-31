using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.EditorTools
{
    [InitializeOnLoad]
    public static partial class UiMock
    {
        const string Pending = "UiMock.Pending", StartedPlay = "UiMock.StartedPlay", Deadline = "UiMock.Deadline";
        const double BatchTimeout = 600;
        const double FrozenSeconds = 100;
        static readonly List<Action> AfterShot = new List<Action>();
        static bool _running;
        static double _readyAt;

        public static readonly string[] Screens =
            { "splash", "login", "wait", "reconnect", "login-busy", "busy", "busy-spark", "register", "register-captcha", "register-captcha-error", "create", "create-female", "create-colors", "create-filled", "lobby", "enter", "world", "world-female",
              "login-notice", "login-notice-2", "login-admin-notice", "login-package-allow", "login-package-block", "login-quit", "login-clear", "login-verify", "login-verify-remind",
              "login-captcha", "login-captcha-error", "login-captcha-long", "login-captcha-relogin", "login-captcha-gone", "login-plain", "login-plain-captcha",
              "login-plain-captcha-gone" };

        static UiMock()
        {
            EditorApplication.update += Tick;
            _readyAt = EditorApplication.timeSinceStartup + 3;
            // Màn tải và Đăng nhập dựng trước khi Run chạy: theo cỡ mock ngay từ đầu, không theo hướng lưu trong PlayerPrefs.
            if (SessionState.GetBool(Pending, false)) (Games.UI.StageSize.ScreenOverride, Games.UI.StageSize.SafeAreaOverride) = (Size(), SafeArea(Size()));
        }

        [MenuItem("Games/Mock UI/Chụp các màn")]
        public static void Menu() => Begin();

        public static void Batch() => Begin();

        static void Begin()
        {
            SessionState.SetBool(Pending, true);
            SessionState.SetFloat(Deadline, (float)(EditorApplication.timeSinceStartup + BatchTimeout));
            _readyAt = EditorApplication.timeSinceStartup + 4;
            if (EditorApplication.isPlaying) return;
            ProjectTools.EnsureMainScene();
            if (!Application.isBatchMode && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                SessionState.SetBool(Pending, false);
                return;
            }
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ProjectTools.MainScene);
            SessionState.SetBool(StartedPlay, true);
            EditorApplication.isPlaying = true;
        }

        static void Tick()
        {
            if (Application.isBatchMode && SessionState.GetBool(Pending, false) &&
                EditorApplication.timeSinceStartup > SessionState.GetFloat(Deadline, float.MaxValue))
            {
                Debug.LogError("UiMock: hết giờ, không chạy xong");
                EditorApplication.Exit(2);
            }
            if (_running || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!SessionState.GetBool(Pending, false) || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < _readyAt) return;
            GameApp app = UnityEngine.Object.FindObjectOfType<GameApp>();
            if (app == null) return;
            SessionState.SetBool(Pending, false);
            _running = true;
            Run(app);
        }

        static string OutputDir => Environment.GetEnvironmentVariable("CLLT_MOCK_OUT") is string o && o.Length > 0
            ? o : Path.GetFullPath(Path.Combine(Application.dataPath, "../../captures/ui-mock"));

        static Vector2Int Size()
        {
            string s = Environment.GetEnvironmentVariable("CLLT_MOCK_SIZE");
            if (!string.IsNullOrEmpty(s))
            {
                string[] p = s.ToLowerInvariant().Split('x');
                if (p.Length == 2 && int.TryParse(p[0], out int w) && int.TryParse(p[1], out int h)) return new Vector2Int(w, h);
            }
            return new Vector2Int(2307, 1080);
        }

        /// <summary>
        /// <c>CLLT_MOCK_SAFE=trên,dưới</c> (điểm ảnh): giả vùng an toàn của máy có tai thỏ / Dynamic Island, ví dụ iPhone 16 Pro
        /// 1206x2622 với 186,102. Không đặt thì cả màn.
        /// </summary>
        static Rect? SafeArea(Vector2Int size)
        {
            string s = Environment.GetEnvironmentVariable("CLLT_MOCK_SAFE");
            if (string.IsNullOrEmpty(s)) return null;
            string[] p = s.Split(',');
            if (p.Length != 2 || !int.TryParse(p[0], out int top) || !int.TryParse(p[1], out int bottom)) return null;
            return new Rect(0, bottom, size.x, size.y - top - bottom);
        }

        public static Type[] ScreenTypes() => TypeCache.GetTypesDerivedFrom<UiScreen>()
            .Where(t => !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null).OrderBy(t => t.Name).ToArray();

        static string[] Wanted()
        {
            string s = Environment.GetEnvironmentVariable("CLLT_MOCK_SCREENS");
            if (string.IsNullOrWhiteSpace(s)) return Screens;
            var list = new List<string>();
            foreach (string x in s.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                if (x == "all")
                {
                    list.AddRange(Screens);
                    var scripted = new HashSet<string> { "SplashScreen", "LoginScreen", "RegisterScreen", "CharacterCreateScreen", "LobbyScreen", "WorldScreen" };
                    list.AddRange(ScreenTypes().Select(t => t.Name).Where(n => !scripted.Contains(n)));
                }
                else if (x == "wfx-all") list.AddRange(WfxScreens());
                else if (x == "skill-all") list.AddRange(SkillScreens());
                else list.Add(x);
            }
            return list.Distinct().ToArray();
        }

        static async void Run(GameApp app)
        {
            string output = OutputDir;
            Directory.CreateDirectory(output);
            Vector2Int size = Size();
            Games.UI.StageSize.ScreenOverride = size;
            Games.UI.StageSize.SafeAreaOverride = SafeArea(size);
            var report = new StringBuilder();
            int failures = 0;
            IAuthService previousAuth = app.Services.Auth;
            Session previousSession = app.Session;
            CharacterRecord previousCharacter = app.Character;
            bool rememberBefore = AppPrefs.Remember;
            string userBefore = AppPrefs.LastUser;
            string passwordBefore = AppPrefs.LastPassword;
            string tokenBefore = AppPrefs.LoginToken;
            try
            {
                app.HideNetModeSwitch = true; // dòng chọn chế độ không có trong game gốc
                var local = new LocalAuthService(new MemoryAccountStore(), 0) { Relaxed = true };
                app.Services.Auth = local;
                if (Environment.GetEnvironmentVariable("CLLT_MOCK_SCREENS") == "list")
                {
                    report.AppendLine("Scenarios: " + string.Join(", ", Screens));
                    report.AppendLine("Screen classes: " + string.Join(", ", ScreenTypes().Select(t => t.Name)));
                }
                else foreach (string name in Wanted())
                {
                    try
                    {
                        GameClock.Freeze(FrozenSeconds);
                        if (!await Stage(app, local, name)) throw new ArgumentException("Không có màn " + name + ". Có: " + string.Join(", ", Screens));
                        await Task.Delay(400);
                        string file = Path.Combine(output, name.Replace(':', '_').Replace('+', '_').Replace('=', '-') + ".png");
                        await Capture(app, size.x, size.y, file);
                        report.AppendLine($"OK {name} {file}");
                    }
                    catch (Exception ex)
                    {
                        failures++;
                        report.AppendLine($"FAIL {name}: {ex.Message}");
                        Debug.LogException(ex);
                    }
                    finally
                    {
                        foreach (Action restore in AfterShot) restore();
                        AfterShot.Clear();
                    }
                }
            }
            finally
            {
                GameClock.Unfreeze();
                app.HideNetModeSwitch = false;
                Games.UI.StageSize.ScreenOverride = null;
                Games.UI.StageSize.SafeAreaOverride = null;
                app.Services.Auth = previousAuth;
                app.Session = previousSession;
                app.Character = previousCharacter;
                MockWorld.Enabled = true;
                AppPrefs.Remember = rememberBefore;
                AppPrefs.LastUser = userBefore;
                AppPrefs.LastPassword = passwordBefore;
                AppPrefs.LoginToken = tokenBefore;
                try { app.Show<LoginScreen>(); } catch (Exception ex) { Debug.LogException(ex); }
                report.AppendLine(failures == 0 ? "ALL SCREENS CAPTURED" : $"{failures} SCREEN(S) FAILED");
                File.WriteAllText(Path.Combine(output, "mock.txt"), report.ToString());
                Debug.Log("UiMock\n" + report);
                _running = false;
                if (Application.isBatchMode) EditorApplication.Exit(failures == 0 ? 0 : 1);
                else if (SessionState.GetBool(StartedPlay, false)) EditorApplication.isPlaying = false;
                SessionState.SetBool(StartedPlay, false);
            }
        }

        static async Task<bool> Stage(GameApp app, LocalAuthService auth, string name)
        {
            MockWorld.Enabled = name.StartsWith("mock-");
            MockWorld.HeroPet = 0;
            foreach (UiModal m in UnityEngine.Object.FindObjectsOfType<UiModal>()) UnityEngine.Object.Destroy(m.gameObject);
            UiWait.Hide();
            UiTimedWait.Hide();
            switch (name)
            {
                case "splash":
                    app.Show<SplashScreen>();
                    return true;
                case "login":
                    app.Session = null;
                    app.Show<LoginScreen>();
                    return true;
                case "login-plain":
                    PlainLogin(app);
                    return true;
                case var captchaName when captchaName.StartsWith("login-captcha") || captchaName.StartsWith("login-plain-captcha"):
                    LoginCaptchaAt(app, captchaName);
                    return true;
                case "login-notice":
                case "login-notice-2":
                {
                    // docs/app/hud-windows.md#hộp-thông-báo-comgesqg: chữ của captures/guild-2026-12-05/s9.png và s1.png
                    app.Session = null;
                    LoginScreen login = app.Show<LoginScreen>();
                    UiKit.Notice(login.Root, name == "login-notice" ? "Tài khoản hiện đang đăng nhập ở một nơi khác"
                        : "Cờ Lau Loạn Thế\nChính thức Open Beta vào 12h ngày 20/11");
                    return true;
                }
                case "login-package-allow":
                case "login-package-block":
                {
                    // App nguy hiểm (game-server/docs/rules/package-guard.md): danh sách tới trước khi màn mở, máy giả có app nhân bản (và app
                    // hack ở bản chặn); hộp cảnh báo hiện trước Thông báo của trang quản trị.
                    app.Session = null;
                    bool block = name == "login-package-block";
                    var installed = new HashSet<string> { "com.lbe.parallel.intl" };
                    if (block) installed.Add("com.cih.game_cih");
                    var packages = new Games.Core.Auth.PackageGuard(null, installed.Contains);
                    packages.Receive(new[]
                    {
                        new Games.Core.Auth.PackageGroup("Máy của bạn có cài phần mềm sửa bộ nhớ game.\nHãy gỡ ra rồi mở lại game.", false, new[] { "com.cih.game_cih" }),
                        new Games.Core.Auth.PackageGroup("Không nên chạy game trong app nhân bản: dễ mất kết nối và lỗi lưu dữ liệu.", true, new[] { "com.lbe.parallel.intl" }),
                    });
                    var board = new Games.Core.Auth.LoginNoticeBoard();
                    board.Receive(new Games.Core.Auth.LoginNoticeText("OPEN TEST", "Server mở cửa lúc 8h."));
                    app.Services.Packages = packages;
                    app.Services.LoginNotice = board;
                    app.Show<LoginScreen>();
                    app.Services.Packages = null;
                    app.Services.LoginNotice = null;
                    return true;
                }
                case "login-admin-notice":
                {
                    // Thông báo trang quản trị đặt (game-server/docs/rules/login-notice.md): gói LoginNotice tới trước khi màn mở.
                    app.Session = null;
                    var board = new Games.Core.Auth.LoginNoticeBoard();
                    board.Receive(new Games.Core.Auth.LoginNoticeText("OPEN TEST", "Server Thập Nhị Sứ Quân mở cửa lúc 8h ngày 27/12.\nHẹn gặp các bạn trong game!"));
                    app.Services.LoginNotice = board;
                    app.Show<LoginScreen>();
                    app.Services.LoginNotice = null;
                    return true;
                }
                case "login-verify":
                case "login-verify-remind":
                {
                    // Hộp xác minh Gmail (EmailVerifyDialog): bắt buộc, chưa gửi mã; chỉ nhắc, vừa gửi mã (nút Gửi đếm ngược).
                    app.Session = null;
                    LoginScreen login = app.Show<LoginScreen>();
                    bool sent = name == "login-verify-remind";
                    var answer = new EmailVerifyAnswer { Step = EmailVerifyAnswer.Send, Ok = true, Wait = 60,
                        Text = "Đã gửi mã tới ng•••@gmail.com.\nKhông thấy thư thì xem cả mục Thư rác." };
                    EmailVerifyDialog box = EmailVerifyDialog.Open(login.Root, new EmailVerifyAsk { Required = !sent, Email = "ng•••@gmail.com" },
                        () => Task.FromResult(answer), _ => Task.FromResult(answer));
                    if (sent) ClickDeep(box.transform, "Send");
                    if (sent) FindDeep(box.transform, "Code").GetComponent<InputField>().text = "402";
                    return true;
                }
                case "login-quit":
                case "login-clear":
                {
                    // docs/app/hud-windows.md#màn-đăng-nhập-thoát-game-và-xóa-dữ-liệu
                    app.Session = null;
                    LoginScreen login = app.Show<LoginScreen>();
                    ClickDeep(login.Root, name == "login-quit" ? "Quit" : "Clear");
                    return true;
                }
                case "wait":
                {
                    app.Session = null;
                    LoginScreen login = app.Show<LoginScreen>();
                    UiWait.Show(login.Root, Games.UI.Specs.SplashSpec.Connecting);
                    return true;
                }
                case "reconnect":
                {
                    // games/README.md#kết-nối-lại: hộp chờ có nút "Hủy" ngay từ lần thử đầu (GameApp.ShowReconnectBox).
                    if (!await Stage(app, auth, "world")) return false;
                    UiWait.Own(app.Screens.Current.Root, Games.Core.Text.L.T("app.reconnect.waiting")).AddButton(Games.Core.Text.L.T("app.reconnect.cancel"), () => { });
                    return true;
                }
                case "login-busy":
                {
                    // Bấm Đăng nhập lúc đã nối server: hộp chờ "Đang đăng nhập..." (LoginScreen.SetBusy).
                    app.Session = null;
                    LoginScreen login = app.Show<LoginScreen>();
                    UiWait.Show(login.Root, Games.Core.Text.L.T("login.busy"));
                    return true;
                }
                case "busy":
                case "busy-spark":
                {
                    // Hộp chờ Sửa chữa, Rèn, Chế tạo (UiKit.Loading, com.g.e.sqav): khung như "wait", ô là búa đập đe com.g.t.sqz;
                    // busy-spark chạy tới nhịp 12 (búa bước 2, đốm lửa vị trí 1).
                    app.Session = null;
                    LoginScreen login = app.Show<LoginScreen>();
                    UiLoading busy = UiKit.Loading(login.Root, "Đang ghép nhẫn luyện ngục...");
                    if (name == "busy-spark") busy.Box.StepSmith(12);
                    return true;
                }
                case "register":
                case "register-captcha":
                case "register-captcha-error":
                {
                    app.Session = null;
                    // Server bật captcha: ảnh giả (CLLT_MOCK_CAPTCHA = đường dẫn PNG thật của server, không có thì ảnh vẽ tạm).
                    ICaptchaField captchaBefore = app.Services.RegisterCaptcha;
                    app.Services.RegisterCaptcha = name == "register" ? null : new MockCaptcha(MockCaptchaPng());
                    AfterShot.Add(() => app.Services.RegisterCaptcha = captchaBefore);
                    LoginScreen login = app.Show<LoginScreen>();
                    Click(Find<Button>(login.Root, "LoginPanel/ToRegister"));
                    if (name == "register-captcha-error")
                    {
                        RegisterScreen register = app.Get<RegisterScreen>();
                        FindDeep(register.Root, "Code").GetComponent<InputField>().text = "U29Q";
                        register.Tell("Mã xác nhận không đúng.");
                    }
                    return true;
                }
                case "create":
                case "create-female":
                case "create-colors":
                case "create-filled":
                {
                    await SignIn(app, auth);
                    app.Character = null;
                    CharacterCreateScreen screen = app.Show<CharacterCreateScreen>();
                    if (name == "create-female") screen.Pick(CharacterOptionSet.Gender, 1);
                    if (name == "create-colors")
                    {
                        screen.Pick(CharacterOptionSet.HairColor, 2);
                        screen.Pick(CharacterOptionSet.Skin, 1);
                        screen.Pick(CharacterOptionSet.Hair, 1);
                    }
                    if (name == "create-filled")
                    {
                        // Đã gõ tên, chọn nữ hệ Thủy; màu tóc thứ 12 nằm ngoài khung nên dãy màu tự cuộn tới.
                        screen.NameInput.text = "TieuLong99";
                        screen.Pick(CharacterOptionSet.Gender, 1);
                        screen.Pick(CharacterOptionSet.Element, 2);
                        screen.Pick(CharacterOptionSet.Face, 3);
                        screen.Pick(CharacterOptionSet.HairColor, 11);
                        screen.Pick(CharacterOptionSet.Skin, 3);
                    }
                    return true;
                }
                case "lobby":
                    await SignIn(app, auth);
                    app.Character = new CharacterRecord { name = "testchar", level = 1, serverId = app.Server.id, element = 1 };
                    app.Show<LobbyScreen>();
                    return true;
                case "enter":
                {
                    await SignIn(app, auth);
                    var c = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
                    if (!(await auth.Characters(app.Session)).Exists(x => x.serverId == c.serverId))
                        await auth.CreateCharacter(app.Session, c);
                    await app.EnterGame();
                    if (!(app.Get<WorldScreen>().Root.gameObject.activeSelf)) throw new InvalidOperationException("EnterGame không vào bản đồ");
                    return true;
                }
                case "world":
                    return await WorldAt(app, auth, "M1");
                case "world-female":
                    return await WorldAt(app, auth, "M1+x=240+y=672+gender=1");
                case var npcName when npcName.StartsWith("npc"):
                    return await NpcAt(app, auth, npcName);
                case var skillName when skillName.StartsWith("skill"):
                    return await SkillAt(app, auth, skillName);
                case var autoName when AutoScreens.Contains(autoName):
                    return await AutoAt(app, auth, autoName);
                case var battleName when battleName.StartsWith("battle"):
                    return await BattleAt(app, auth, battleName);
                case var attackName when attackName.StartsWith("attack") || attackName.StartsWith("jump:") || attackName.StartsWith("move:"):
                    return await AttackAt(app, auth, attackName);
                case var wfxName when wfxName.StartsWith("wfx"):
                    return await WfxAt(app, auth, wfxName);
                case var gemName when IsGemScreen(gemName):
                    return await GemAt(app, auth, gemName);
                case var smithName when IsSmithScreen(smithName):
                    return await SmithAt(app, auth, smithName);
                case var craftName when IsCraftScreen(craftName):
                    return await CraftAt(app, auth, craftName);
                case var mockName when mockName.StartsWith("mock-"):
                    return await MockAt(app, auth, mockName);
                case var skillTab when SkillTabScreens.Contains(skillTab):
                    return await SkillTabAt(app, auth, skillTab);
                case var boardName when boardName.StartsWith("b03-"):
                    return await BattleBoardAt(app, auth, boardName);
                case var hudStateName when HudStatesScreens.Contains(hudStateName):
                    return await HudStatesAt(app, auth, hudStateName);
                case var newbieName when NewbieScreens.Contains(newbieName):
                    return await NewbieAt(app, auth, newbieName);
                case var hudName when HudScreens.Contains(hudName) || HudExtraScreens.Contains(hudName) || hudName.StartsWith("hud-titles-all=") || hudName.StartsWith("hud-trials-move-"):
                    return await HudAt(app, auth, hudName);
                case var openName when OpenScreens.Contains(openName):
                    return await OpenAt(app, auth, openName);
                case var spawnName when spawnName.StartsWith("fix07:"):
                    return await MapSpawnAt(app, auth, spawnName);
                case var resultName when resultName.StartsWith("fix08b:"):
                    return await ResultBoxAt(app, auth, resultName);
                case var shopName when ShopScreens.Contains(shopName):
                    return await ShopAt(app, auth, shopName);
                case var socialName when SocialScreens.Contains(socialName):
                    return await SocialAt(app, auth, socialName);
                case var noticeName when NoticeScreens.Contains(noticeName):
                    return await NoticeAt(app, auth, noticeName);
                case var arenaName when ArenaScreens.Contains(arenaName):
                    return await ArenaAt(app, auth, arenaName);
                case var clanWarName when ClanWarScreens.Contains(clanWarName):
                    return await ClanWarAt(app, auth, clanWarName);
                default:
                {
                    if (name.StartsWith("world:")) return await WorldAt(app, auth, name.Substring(6));
                    if (name.StartsWith("create:")) return await CreateWith(app, auth, name.Substring(7));
                    Type type = ScreenTypes().FirstOrDefault(t => t.Name == name);
                    if (type == null) return false;
                    await SignIn(app, auth);
                    app.Character ??= new CharacterRecord { name = "testchar", level = 1, serverId = app.Server.id, element = 1 };
                    typeof(GameApp).GetMethod(nameof(GameApp.Show)).MakeGenericMethod(type).Invoke(app, null);
                    return true;
                }
            }
        }

        static async Task SignIn(GameApp app, LocalAuthService auth)
        {
            if (app.Session != null) return;
            app.Session = (await auth.Login("mock_user", "")).Session;
        }

        static T Find<T>(Transform root, string path) where T : Component
        {
            Transform t = root.Find(path);
            if (t == null) throw new InvalidOperationException($"Không thấy {root.name}/{path}");
            return t.TryGetComponent(out T c) ? c : throw new InvalidOperationException($"{root.name}/{path} không có {typeof(T).Name}");
        }

        static void Click(Button button) => ExecuteEvents.Execute(button.gameObject,
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
                if (FindDeep(child, name) is Transform t) return t;
            return null;
        }

        static void ClickDeep(Transform root, string name)
        {
            Transform t = FindDeep(root, name) ?? throw new InvalidOperationException($"Không thấy {name} dưới {root.name}");
            Click(t.TryGetComponent(out Button b) ? b : throw new InvalidOperationException($"{name} không bấm được"));
        }
    }
}
