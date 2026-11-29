using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.UI;
using Games.UI.Screens;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.EditorTools
{
    /// <summary>
    /// Mock các màn của bản Unity với dữ liệu giả rồi chụp từng màn ra PNG, để so với ảnh chụp game thật
    /// (skill <c>.claude/skills/mock-ui</c>). Có kịch bản riêng cho các màn cần dữ liệu (<see cref="Screens"/>); mọi lớp
    /// <see cref="UiScreen"/> khác mock được bằng tên lớp (ví dụ <c>LobbyScreen</c>), dựng bằng <c>GameApp.Show&lt;T&gt;()</c>.
    /// Chạy từ menu "Games/Mock UI/Chụp các màn", hoặc dòng lệnh (project không được mở ở Editor khác):
    /// <c>Unity -batchmode -projectPath games -executeMethod Games.EditorTools.UiMock.Batch -logFile mock.log</c>.
    /// Biến môi trường: <c>CLLT_MOCK_OUT</c> thư mục ảnh (mặc định captures/ui-mock), <c>CLLT_MOCK_SCREENS</c> danh sách
    /// màn cách nhau bởi dấu phẩy (mặc định các kịch bản <see cref="Screens"/>; <c>all</c> thêm mọi lớp màn chưa có kịch
    /// bản; <c>list</c> chỉ in danh sách), <c>CLLT_MOCK_SIZE</c> cỡ ảnh, mặc định
    /// 2307x1080 = vùng game trên điện thoại 2400 × 1080 (bỏ phần tai thỏ 93 điểm ảnh bên trái).
    /// Không đụng tài khoản thật: dùng LocalAuthService với kho tài khoản trong bộ nhớ, trả lại mọi thứ khi xong.
    /// </summary>
    [InitializeOnLoad]
    public static class UiMock
    {
        const string Pending = "UiMock.Pending", StartedPlay = "UiMock.StartedPlay", Deadline = "UiMock.Deadline";
        /// <summary>Batch chạy quá chừng này giây thì thoát với mã 2 thay vì treo (không thấy GameApp, lỗi giữa chừng).</summary>
        const double BatchTimeout = 600;
        static bool running;
        static double readyAt;

        /// <summary>Tên màn → cách dựng. Thứ tự là thứ tự chụp.</summary>
        public static readonly string[] Screens =
            { "splash", "login", "register", "server", "create", "create-female", "create-colors", "lobby" };

        static UiMock()
        {
            EditorApplication.update += Tick;
            readyAt = EditorApplication.timeSinceStartup + 3;
        }

        [MenuItem("Games/Mock UI/Chụp các màn")]
        public static void Menu() => Begin();

        /// <summary>Điểm vào cho <c>-executeMethod</c>.</summary>
        public static void Batch() => Begin();

        static void Begin()
        {
            SessionState.SetBool(Pending, true);
            SessionState.SetFloat(Deadline, (float)(EditorApplication.timeSinceStartup + BatchTimeout));
            readyAt = EditorApplication.timeSinceStartup + 4;
            if (EditorApplication.isPlaying) return;
            // Play đúng scene chính (chỉ có GameApp), không phải scene đang mở sẵn trong project.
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
            if (running || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!SessionState.GetBool(Pending, false) || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < readyAt) return;
            var app = UnityEngine.Object.FindObjectOfType<GameApp>();
            if (app == null) return;
            SessionState.SetBool(Pending, false);
            running = true;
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

        /// <summary>Mọi lớp màn (UiScreen không trừu tượng) trong bản dựng, theo tên lớp.</summary>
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
                    // Màn đã có kịch bản thì không chụp lại bằng tên lớp.
                    var scripted = new HashSet<string> { "SplashScreen", "LoginScreen", "RegisterScreen", "ServerSelectScreen", "CharacterCreateScreen", "LobbyScreen" };
                    list.AddRange(ScreenTypes().Select(t => t.Name).Where(n => !scripted.Contains(n)));
                }
                else list.Add(x);
            }
            return list.Distinct().ToArray();
        }

        static async void Run(GameApp app)
        {
            string output = OutputDir;
            Directory.CreateDirectory(output);
            Vector2Int size = Size();
            var report = new StringBuilder();
            int failures = 0;
            var auth = typeof(GameApp).GetProperty("Auth");
            object previousAuth = auth.GetValue(app);
            Session previousSession = app.Session;
            ServerInfo previousServer = app.Server;
            CharacterRecord previousCharacter = app.Character;
            bool rememberBefore = GameApp.Prefs.Remember;
            string userBefore = GameApp.Prefs.LastUser, serverBefore = GameApp.Prefs.LastServer;
            try
            {
                var local = new LocalAuthService(new MemoryAccountStore(), 0) { Relaxed = true };
                auth.SetValue(app, local);
                if (Environment.GetEnvironmentVariable("CLLT_MOCK_SCREENS") == "list")
                {
                    report.AppendLine("Scenarios: " + string.Join(", ", Screens));
                    report.AppendLine("Screen classes: " + string.Join(", ", ScreenTypes().Select(t => t.Name)));
                }
                else foreach (string name in Wanted())
                {
                    try
                    {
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
                }
            }
            finally
            {
                auth.SetValue(app, previousAuth);
                app.Session = previousSession;
                app.Server = previousServer;
                app.Character = previousCharacter;
                GameApp.Prefs.Remember = rememberBefore;
                GameApp.Prefs.LastUser = userBefore;
                GameApp.Prefs.LastServer = serverBefore;
                try { app.Show<LoginScreen>(); } catch (Exception ex) { Debug.LogException(ex); }
                report.AppendLine(failures == 0 ? "ALL SCREENS CAPTURED" : $"{failures} SCREEN(S) FAILED");
                File.WriteAllText(Path.Combine(output, "mock.txt"), report.ToString());
                Debug.Log("UiMock\n" + report);
                running = false;
                if (Application.isBatchMode) EditorApplication.Exit(failures == 0 ? 0 : 1);
                else if (SessionState.GetBool(StartedPlay, false)) EditorApplication.isPlaying = false;
                SessionState.SetBool(StartedPlay, false);
            }
        }

        /// <summary>Dựng màn <paramref name="name"/> với dữ liệu giả. Trả false nếu không biết tên màn.</summary>
        static async Task<bool> Stage(GameApp app, LocalAuthService auth, string name)
        {
            switch (name)
            {
                case "splash":
                    app.Show<SplashScreen>();
                    return true;
                case "login":
                    app.Session = null;
                    app.Show<LoginScreen>();
                    return true;
                case "register":
                {
                    app.Session = null;
                    LoginScreen login = app.Show<LoginScreen>();
                    Click(Find<Button>(login.Root, "LoginPanel/ToRegister"));
                    return true;
                }
                case "server":
                    await SignIn(app, auth);
                    app.Show<ServerSelectScreen>();
                    return true;
                case "create":
                case "create-female":
                case "create-colors":
                {
                    await SignIn(app, auth);
                    app.Server = app.Servers[0];
                    app.Character = null;
                    CharacterCreateScreen screen = app.Show<CharacterCreateScreen>();
                    Transform form = screen.Root.Find("Form");
                    // Ô tên để trống (hiện gợi ý) như ảnh chụp game. Gõ chữ vào ô đang được chọn thì Unity bôi đen cả
                    // chữ, nên không điền tên giả.
                    Find<InputField>(form, "Name").text = "";
                    if (name == "create-female") Click(Find<Button>(form, "Giới Tính/Next"));
                    if (name == "create-colors")
                    {
                        Click(Find<Button>(form, "Màu Tóc/Next"));
                        Click(Find<Button>(form, "Màu Tóc/Next"));
                        Click(Find<Button>(form, "Màu Da/Next"));
                        Click(Find<Button>(form, "Kiểu Tóc/Next"));
                    }
                    return true;
                }
                case "lobby":
                    await SignIn(app, auth);
                    app.Server = app.Servers[0];
                    app.Character = new CharacterRecord { name = "testchar", level = 1, serverId = app.Server.id, element = 1 };
                    app.Show<LobbyScreen>();
                    return true;
                default:
                {
                    if (name.StartsWith("create:")) return await CreateWith(app, auth, name.Substring(7));
                    // Tên lớp màn bất kỳ: đăng nhập giả, có máy chủ và nhân vật giả, rồi Show<T>().
                    Type type = ScreenTypes().FirstOrDefault(t => t.Name == name);
                    if (type == null) return false;
                    await SignIn(app, auth);
                    app.Server = app.Servers[0];
                    app.Character ??= new CharacterRecord { name = "testchar", level = 1, serverId = app.Server.id, element = 1 };
                    typeof(GameApp).GetMethod(nameof(GameApp.Show)).MakeGenericMethod(type).Invoke(app, null);
                    return true;
                }
            }
        }

        /// <summary>Tên hàng trên màn tạo nhân vật theo khoá dùng trong <c>create:khoá=số+...</c>.</summary>
        static readonly Dictionary<string, string> CreateRows = new Dictionary<string, string>
        {
            { "gender", "Giới Tính" }, { "element", "Hệ" }, { "face", "Khuôn Mặt" },
            { "hair", "Kiểu Tóc" }, { "haircolor", "Màu Tóc" }, { "skin", "Màu Da" },
        };

        /// <summary>
        /// <c>create:gender=1+face=2+haircolor=6</c>: màn tạo nhân vật với lựa chọn thứ N (đếm từ 0) ở từng hàng, bấm
        /// mũi tên như người chơi (giới tính bấm trước vì nó đưa tóc và mặt về đầu danh sách). Tên ảnh: ':' và '+'
        /// thành '_', '=' thành '-' (create_gender-1_haircolor-6.png).
        /// </summary>
        static async Task<bool> CreateWith(GameApp app, LocalAuthService auth, string spec)
        {
            await SignIn(app, auth);
            app.Server = app.Servers[0];
            app.Character = null;
            CharacterCreateScreen screen = app.Show<CharacterCreateScreen>();
            screen.OnShow();
            Transform form = screen.Root.Find("Form");
            var picks = new List<KeyValuePair<string, int>>();
            foreach (string part in spec.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = part.Split('=');
                if (kv.Length != 2 || !CreateRows.ContainsKey(kv[0].Trim()) || !int.TryParse(kv[1], out int n) || n < 0)
                    throw new ArgumentException($"create:{spec}: '{part}' không hợp lệ. Khoá: {string.Join(", ", CreateRows.Keys)}");
                picks.Add(new KeyValuePair<string, int>(kv[0].Trim(), n));
            }
            picks.Sort((x, y) => (y.Key == "gender").CompareTo(x.Key == "gender"));
            foreach (var p in picks)
                for (int i = 0; i < p.Value; i++) Click(Find<Button>(form, CreateRows[p.Key] + "/Next"));
            return true;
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
            return t.GetComponent<T>() ?? throw new InvalidOperationException($"{root.name}/{path} không có {typeof(T).Name}");
        }

        static void Click(Button button) => ExecuteEvents.Execute(button.gameObject,
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);

        /// <summary>
        /// Vẽ canvas vào RenderTexture cỡ <paramref name="width"/> × <paramref name="height"/>, canvas cao 600 đơn vị như
        /// CanvasScaler của game, rồi trả canvas về như cũ.
        /// </summary>
        public static async Task Capture(GameApp app, int width, int height, string file)
        {
            var canvas = app.GetComponentInChildren<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            Camera camera = Camera.main;
            RenderMode oldMode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            float oldPlane = canvas.planeDistance, oldScale = canvas.scaleFactor, oldAspect = camera.aspect;
            RenderTexture oldTarget = camera.targetTexture;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            target.Create();
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5;
                scaler.enabled = false;
                canvas.scaleFactor = height / 600f;
                await Task.Delay(150);
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture oldActive = RenderTexture.active;
                RenderTexture.active = target;
                var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(file, pixels.EncodeToPNG());
                UnityEngine.Object.Destroy(pixels);
                RenderTexture.active = oldActive;
            }
            finally
            {
                canvas.renderMode = oldMode;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldPlane;
                canvas.scaleFactor = oldScale;
                scaler.enabled = true;
                camera.targetTexture = oldTarget;
                camera.aspect = oldAspect;
                target.Release();
                UnityEngine.Object.Destroy(target);
            }
        }
    }
}
