using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.World;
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
            { "splash", "login", "register", "server", "create", "create-female", "create-colors", "lobby", "enter", "world", "world-female" };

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
                    var scripted = new HashSet<string> { "SplashScreen", "LoginScreen", "RegisterScreen", "ServerSelectScreen", "CharacterCreateScreen", "LobbyScreen", "WorldScreen" };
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
                MockWorld.Enabled = true; // MOCK DATA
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
            MockWorld.Enabled = name.StartsWith("mock-"); // MOCK DATA: dữ liệu giả chỉ cho kịch bản mock-*, các kịch bản so ảnh giữ số của mình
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
                case "enter":
                {
                    // Như bấm Đăng nhập với tài khoản đã có nhân vật: EnterGame vào thẳng bản đồ, chưa có server thì
                    // dùng gói Map dựng sẵn (Resources/OfflineMap.bytes).
                    await SignIn(app, auth);
                    var c = new CharacterRecord { name = "testchar", level = 15, serverId = app.Servers[0].id, element = 1 };
                    if (!(await auth.Characters(app.Session)).Exists(x => x.serverId == c.serverId))
                        await auth.CreateCharacter(app.Session, c);
                    await app.EnterGame(app.Servers[0]);
                    if (!(app.Get<WorldScreen>().Root.gameObject.activeSelf)) throw new InvalidOperationException("EnterGame không vào bản đồ");
                    return true;
                }
                case "world":
                    return await WorldAt(app, auth, "M1");
                case "world-female":
                    // Chỗ đứng như ảnh chụp M1 trong game (s0s.png): chân trên mặt đất (hàng 21), cách mép trái ~360 đơn vị client.
                    return await WorldAt(app, auth, "M1+x=240+y=672+gender=1");
                // NPC: NPC, cổng, quái trên bản đồ và hộp thoại NPC — xem NpcScreens / NpcAt ở cuối lớp
                case var npcName when npcName.StartsWith("npc"):
                    return await NpcAt(app, auth, npcName);
                // ATTACK: tư thế chém ở một tick — xem AttackScreens / AttackAt ở cuối lớp
                case var attackName when attackName.StartsWith("attack") || attackName.StartsWith("jump:"):
                    return await AttackAt(app, auth, attackName);
                // ===== HUD bản đồ (WorldHud): các kịch bản hud* — xem HudScreens / HudAt ở cuối lớp =====
                case var mockName when mockName.StartsWith("mock-"): // MOCK DATA: MockScreens / MockAt
                    return await MockAt(app, auth, mockName);
                case var hudName when HudScreens.Contains(hudName) || HudScreensB.Contains(hudName): // HUD group B: HudScreensB
                    return await HudAt(app, auth, hudName);
                default:
                {
                    if (name.StartsWith("world:")) return await WorldAt(app, auth, name.Substring(6));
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

        /// <summary>Tên các bản đồ gốc có lưới trong game-server/data/maps (gói s2c/11 đã bắt).</summary>
        static readonly Dictionary<string, string> MapNames = new Dictionary<string, string>
        {
            { "M1", "Làng Thanh Khê" }, { "M4", "Hồng Giang" }, { "M7", "Nguyệt Đàm" }, { "M8", "Bạch Nham" },
            { "M11", "Tiên Cốc" }, { "M12", "Tam Khê" }, { "M15", "Cổng Luyện Ngục" }, { "M18", "Luyện Ngục 1" },
            { "M19", "Luyện Ngục 2" }, { "M20", "Luyện Ngục 3" }, { "M21", "Luyện Ngục 4" }, { "M24", "Hang Bạch Hổ" },
            { "M25", "Rìa Hồng Giang" },
        };

        /// <summary>NPC và cổng của M1 trong gói s2c/11 gốc, đổi sang chỗ chân (x + w/2, y + h) như gói Map của server.</summary>
        static readonly (int type, uint id, string name, int x, int y)[] M1Places =
        {
            (MapPlace.Npc, 102, "Hương Lão Trần Bá", 352, 608), (MapPlace.Npc, 111, "Vệ Binh Lê Dũng", 1183, 704),
            (MapPlace.Npc, 129, "Thành Chủ Nguyễn Khang", 1488, 448), (MapPlace.Npc, 103, "Bà Tư Hạnh", 716, 640),
            (MapPlace.Npc, 106, "Lái Buôn", 592, 448), (MapPlace.Npc, 161, "Pháp sư", 728, 544),
            (MapPlace.Npc, 104, "Ngọc Nga", 931, 576), (MapPlace.Portal, 1010, "Cổ Phong", 50, 368),
            (MapPlace.Portal, 1013, "Lạc Cốc", 4976, 368), (MapPlace.Portal, 1015, "Vân Sơn", 4976, 688),
        };

        /// <summary>Thư mục lưới bản đồ của server: biến CLLT_MAPS_DIR (mock.sh đặt), không thì ../game-server/data/maps.</summary>
        public static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : Path.GetFullPath("../game-server/data/maps");

        /// <summary>
        /// <c>world:M8+cx=6132+cy=84+x=4704+y=272+gender=1</c>: dựng gói Map như server (lưới từ game-server/data/maps/M8.bin),
        /// đưa vào <see cref="WorldScreen.Enter"/>; camera có góc trên-trái ở (cx, cy) đơn vị client, chân nhân vật ở (x, y)
        /// đơn vị server (mặc định (200, 0) rồi rơi xuống). Tên ảnh theo cùng luật: world_M8_cx-6132_cy-84.png.
        /// </summary>
        static async Task<bool> WorldAt(GameApp app, LocalAuthService auth, string spec)
        {
            string[] parts = spec.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;
            var values = new Dictionary<string, float>();
            foreach (string part in parts.Skip(1))
            {
                string[] kv = part.Split('=');
                if (kv.Length != 2 || !float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v))
                    throw new ArgumentException("world: cần khoá=số, gặp " + part);
                values[kv[0]] = v;
            }
            string file = Path.Combine(MapsDir(), parts[0] + ".bin");
            if (!File.Exists(file)) throw new FileNotFoundException("Không có lưới bản đồ (npm run export:maps)", file);
            MapLayout layout = MapLayout.ReadFile(File.ReadAllBytes(file));
            var map = new MapData
            {
                id = int.TryParse(parts[0].Substring(1), out int mapId) ? mapId : 1, // NPC: mã số bản đồ để chọn quái của MapEntities.json
                name = MapNames.TryGetValue(parts[0], out string n) ? n : parts[0],
                width = layout.cols * MapData.ServerTile,
                height = layout.rows * MapData.ServerTile,
                x = values.TryGetValue("x", out float x) ? (int)x : 200,
                y = values.TryGetValue("y", out float y) ? (int)y : 0,
                layout = layout,
            };
            if (parts[0] == "M1")
                foreach (var p in M1Places) map.places.Add(new MapPlace { type = p.type, id = p.id, name = p.name, x = p.x, y = p.y });

            await SignIn(app, auth);
            app.Server = app.Servers[0];
            app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
            if (values.TryGetValue("gender", out float g)) app.Character.appearance.gender = (int)g;
            if (values.TryGetValue("face", out float fc)) app.Character.appearance.face = (int)fc;
            if (values.TryGetValue("hat", out float hat)) app.Character.hat = (int)hat;
            if (values.TryGetValue("cloth", out float cloth)) app.Character.clothing = (int)cloth;
            if (values.TryGetValue("weapon", out float weapon)) app.Character.weapon = (int)weapon;
            app.Character.hideHat = values.TryGetValue("hidehat", out float hh) && hh != 0;
            // Màu tóc, màu da, kiểu tóc (chỉ số trên bộ lựa chọn), cấp +N và hệ của vũ khí, sứ quân trên đầu (cờ sq_tag_N).
            if (values.TryGetValue("hair", out float hr)) app.Character.appearance.hair = (int)hr;
            if (values.TryGetValue("haircolor", out float hc)) app.Character.appearance.hairTint = (int)hc;
            if (values.TryGetValue("skin", out float sk)) app.Character.appearance.skin = (int)sk;
            if (values.TryGetValue("plus", out float plus)) app.Character.weaponLevel = (int)plus;
            if (values.TryGetValue("wel", out float wel)) app.Character.weaponElement = (int)wel;
            if (values.TryGetValue("tag", out float tag)) app.Character.clan = new ClanTag { id = 1, name = "Chiến", icon = (int)tag };
            WorldScreen screen = app.Get<WorldScreen>();
            screen.Enter(MapPacket.Write(map));
            screen.LookAt(values.ContainsKey("cx") && values.ContainsKey("cy") ? new Vector2(values["cx"], values["cy"]) : (Vector2?)null);
            app.Show<WorldScreen>();
            return true;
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

        // ===== HUD bản đồ (WorldHud) — kịch bản riêng, không nằm trong danh sách mặc định Screens =====

        /// <summary>
        /// Kịch bản HUD, so với ảnh captures/ui1-2026-11-29: hud (00-map), hud-dpad (12), hud-collapsed (26), hud-chat (28),
        /// hud-menu (07), hud-self / hud-self-stats / hud-self-skills (01–03), hud-mail (05), hud-settings (09), hud-worldmap (14),
        /// hud-zone (16), hud-events (18), hud-welfare (20), hud-baodien (22), hud-bachho (24), hud-todo. Dữ liệu giả như
        /// nhân vật trong ảnh (cấp 121, nữ, hệ Lôi, M24 Hang Bạch Hổ). Không ghi cài đặt (PlayerPrefs) của HUD.
        /// </summary>
        public static readonly string[] HudScreens =
        {
            "hud", "hud-dpad", "hud-collapsed", "hud-chat", "hud-menu", "hud-self", "hud-self-stats", "hud-self-skills", "hud-mail",
            "hud-settings", "hud-worldmap", "hud-zone", "hud-events", "hud-welfare", "hud-baodien", "hud-bachho", "hud-todo",
            // HUD group A (HudWindowsA.cs; dữ liệu giả trong HudStateA.cs)
            "hud-nap", "hud-auto", "hud-auto-bottom", "hud-titles", "hud-quests", "hud-quests-side", "hud-friends", "hud-clan",
            "hud-clan-member", "hud-clan-activity", "hud-clan-members", "hud-clan-log",
        };

        static async Task<bool> HudAt(GameApp app, LocalAuthService auth, string name)
        {
            await WorldAt(app, auth, "M24+gender=1");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            CharacterRecord c = app.Character;
            c.name = "NhanVat";
            c.level = 121;
            c.element = 2;
            HudState s = hud.State;
            s.hp = 1003; s.maxHp = 1003; s.expPercent = 56.5f; s.zone = 0; s.mailDot = true; s.welfareDot = true;
            s.questTitle = "Chúa Tể Nguyệt Đàm"; s.questGoal = "Tiêu diệt Mầm Yêu (0/10)";
            s.id = 100005016; s.xu = 5943; s.xuLock = 9392274; s.luong = 0; s.stamina = 9842; s.maxStamina = 10000;
            s.potential = 0; s.attributes = new[] { 10, 20, 490, 130 }; s.bagOpen = 42; s.ping = 28; s.skillPoints = 0;
            s.stats.Clear();
            foreach (var kv in new[] { ("Cường Lực", "10"), ("Thân Pháp", "615"), ("Tấn Công", "655"), ("Chính Xác", "1845"), ("Sinh Lực", "1003"),
                ("Nội Lực", "61"), ("Thể Lực", "130"), ("P.Thủ", "444"), ("Né Tránh", "922"), ("Chí Mạng", "43%") })
                s.stats.Add(new KeyValuePair<string, string>(kv.Item1, kv.Item2));
            s.zonePopulation = new[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            s.mails.Clear();
            s.mails.Add(new HudState.Mail { title = "Quà tham gia Bạch Hổ", time = "1 giờ trước", claimed = true });
            s.mails.Add(new HudState.Mail { title = "Tranh hùng 12 châu", time = "1 giờ trước", gift = true });
            s.mails.Add(new HudState.Mail { title = "Thưởng Tiểu phi", time = "Hôm qua", claimed = true, read = true });
            s.luckyFlips = 1; s.checkinDay = 29; s.checkedIn = true;
            s.bossStatus = "Boss đã bị tiêu diệt"; s.bossSession = "Phiên 29/11/2026 21:00"; s.bossKiller = "Kết liễu: NguoiChoiG (Bậc 3)  199.821";
            s.bossTier = 2; s.bossTierInfo[2] = "Cấp 101 - 150   Ngưỡng 30.000   26 người";
            s.bossTiers[2].Clear();
            foreach (var r in new[] { ("NguoiChoiA", 145, 1572602L), ("NguoiChoiB", 124, 1021406L), ("NguoiChoiC", 120, 847303L), ("NguoiChoiD", 131, 715932L),
                ("NguoiChoiE", 133, 680202L), ("NguoiChoiF", 114, 570695L) })
                s.bossTiers[2].Add(new HudState.BossRow { name = r.Item1, level = r.Item2, damage = r.Item3 });
            s.bossMine = "Bạn: Bậc 3, hạng 18"; s.bossMineValue = "178.747";
            HudFakeB(s); // HUD group B
            hud.CloseAll();
            hud.SetQuickRowOpen(name != "hud-collapsed", true);
            typeof(WorldHud).GetMethod("SetControlMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(hud, new object[] { name == "hud-dpad" });
            hud.Refresh();
            // HUD group A: các cửa sổ nhóm A so với ảnh captures/ui2-2026-11-30 (p10–p18) nên dùng lại dữ liệu giả của HudStateA (giống ảnh)
            // thay cho dữ liệu MockWorld đổ khi vào bản đồ.
            if (name == "hud-titles" || name == "hud-quests" || name == "hud-quests-side")
            {
                var a = new HudState();
                s.titles = a.titles; s.titleWorn = a.titleWorn;
                s.questId = a.questId; s.questName = a.questName; s.questDescription = a.questDescription;
                s.questSteps = a.questSteps; s.questStep = a.questStep; s.questProgress = a.questProgress;
            }
            string part = name == "hud" || name == "hud-dpad" || name == "hud-collapsed" ? null : name.Substring(4);
            if (part != null && !hud.Open(part)) throw new ArgumentException("WorldHud.Open không biết " + part);
            if (name == "hud-chat")
            {
                // Ba dòng như ảnh 28 (kênh Sứ quân màu 8fe07a).
                Color clan = new Color32(0x8f, 0xe0, 0x7a, 255);
                hud.AddChat("Sứ quân", "NguoiChoiB", "đi qua bạch hổ đi rồi thành chiến đi nào", clan);
                hud.AddChat("Sứ quân", "NguoiChoiB", "bach nham", clan);
                hud.AddChat("Sứ quân", "", "Sứ quân đứng hạng 2 Bạch Hổ hôm nay: Thanh thế +200, mỗi thành viên đã đánh nhận +3 quân công", clan);
            }
            return true;
        }

        // HUD group B ------------------------------------------------------------------------------------------------------
        // Thế Giới, Cộng đồng, Bảo Các, BXH, Cẩm nang, các tab Phúc lợi (HudWindowsB/HudGuide/HudWelfareB). Chưa có ảnh chụp
        // các cửa sổ này (máy không chạy game 30/11): số giả theo hình gói, tên người chơi giả.

        /// <summary>Kịch bản nhóm B: hud-&lt;tên WorldHud.Open&gt;.</summary>
        public static readonly string[] HudScreensB =
        {
            "hud-world", "hud-chat-near", "hud-community", "hud-market", "hud-market-sell", "hud-market-selling", "hud-ranking",
            "hud-ranking-1", "hud-ranking-2", "hud-guide", "hud-guide-1", "hud-guide-4", "hud-welfare-online", "hud-welfare-thanks",
            "hud-welfare-groupbuy", "hud-welfare-giftcode", "hud-welfare-firstcharge", "hud-world-empty", "hud-welfare-calendar",
            "hud-welfare-online-end",
        };

        static void HudFakeB(HudState s)
        {
            HudState.Reward R(int id, int icon, string name, int qty, bool locked = true) =>
                new HudState.Reward { itemId = id, icon = icon, name = name, quantity = qty, locked = locked };
            HudState.Milestone M(long id, int need, int state, params HudState.Reward[] rw)
            {
                var m = new HudState.Milestone { id = id, need = need, state = state };
                m.rewards.AddRange(rw);
                return m;
            }
            // BXH tab 0 (RK1: 100 dòng theo cấp, có "Đạt lúc"), tab 1 Sứ quân, tab 2 12 châu (không có mốc).
            s.rankLists.Clear();
            var top = new HudState.RankList { myRank = 27, myValue = 121, myReachedAt = 1795440780000 };
            for (int i = 0; i < 30; i++)
                top.rows.Add(new HudState.RankRow { rank = i + 1, id = 1000 + i, name = "NguoiChoi" + (char)('A' + i % 26) + (i >= 26 ? "2" : ""),
                    value = 150 - i / 3, reachedAt = 1795440780000 - 3600000L * i });
            s.rankLists.Add(top);
            var clans = new HudState.RankList();
            foreach (var c in new[] { ("SuQuanA", 11), ("SuQuanB", 9), ("SuQuanC", 8), ("SuQuanD", 5) })
                clans.rows.Add(new HudState.RankRow { rank = clans.rows.Count + 1, name = c.Item1, value = c.Item2 });
            s.rankLists.Add(clans);
            var chau = new HudState.RankList();
            foreach (string n in new[] { "Hồng Giang", "Vân Sơn", "Thanh Khê", "Lạc Cốc", "Luyện Ngục", "Bạch Nham" })
                chau.rows.Add(new HudState.RankRow { rank = chau.rows.Count + 1, name = n + ": chưa có chủ" });
            s.rankLists.Add(chau);
            s.rankTab = 0;
            // Trò chuyện.
            s.chatLines.Clear();
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatWorld, name = "NguoiChoiA", text = "ai đi Bạch Hổ không" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatSystem, text = "Bạch Hổ sẽ xuất hiện lúc 21:00" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatNear, name = "NguoiChoiB", text = "chào cả nhà" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatClan, name = "NguoiChoiC", text = "tối nay tranh châu nhé" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatWorld, name = "NguoiChoiD", text = "bán đá cấp 9 giá tốt, ai cần nhắn riêng" });
            s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatPrivate, name = "NguoiChoiE", text = "cảm ơn nhé" });
            // Chợ trời (s2c/116, s2c/1192; mục và số món như CT1).
            s.marketCategories.Clear();
            foreach (var c in new[] { ("Vũ Khí", 169), ("Nón Nam", 102), ("Nón Nữ", 9), ("Giáp Nam", 50), ("Giáp Nữ", 9), ("Nhẫn", 77),
                ("Vật Phẩm Khác", 139), ("Đá Quý", 16), ("Vật Dụng", 23) })
                s.marketCategories.Add(new HudState.MarketCategory { id = s.marketCategories.Count, name = c.Item1, count = c.Item2 });
            // Số liệu xếp theo các ảnh máy 30/11 (captures/ui2-2026-11-30/p04, p08-*) để so bố cục; tên món là tên vật phẩm, không phải người.
            s.marketCategory = 0; s.marketPage = 1; s.marketPages = 3;
            s.marketItems.Clear();
            foreach (var it in new[] { (419, 175, "Đá cấp 9", 200000, "23h:51m:25s"), (417, 173, "Đá cấp 7", 20000, "23h:51m:5s"),
                (416, 172, "Đá cấp 6", 300000, "23h:13m:58s"), (415, 171, "Đá cấp 5", 15000, "20h:57m:14s"),
                (36, 36, "Bùa bảo vệ trung cấp", 55000, "18h:41m:17s"), (7, 7, "Tăng Kinh Nghiệm", 10000, "17h:46m:36s") })
                s.marketItems.Add(new HudState.MarketItem { itemId = it.Item1, icon = it.Item2, name = it.Item3, seller = "NguoiChoiA", price = it.Item4, timeLeft = it.Item5 });
            s.marketSelling.Clear();
            // Phúc lợi: mốc LEVEL_UP, ONLINE_DAILY như PL1 (18-players-checkin.md), trạng thái như ảnh p08-wel-online.
            s.onlineMinutes = 1;
            s.levelUpMilestones.Clear();
            s.levelUpMilestones.Add(M(303, 10, 2, R(41, 190, "Xu khóa", 25000)));
            s.levelUpMilestones.Add(M(304, 21, 2, R(7, 7, "Tăng Kinh Nghiệm", 1)));
            s.levelUpMilestones.Add(M(305, 30, 2, R(0, 0, "Hoàn Linh Dược", 10), R(1, 1, "Kim Đan Dược", 10)));
            s.levelUpMilestones.Add(M(306, 40, 2, R(7, 7, "Tăng Kinh Nghiệm", 1)));
            s.levelUpMilestones.Add(M(307, 51, 2, R(617, 243, "Chuyển hoá trang bị trung cấp", 1)));
            s.levelUpMilestones.Add(M(308, 75, 2, R(419, 175, "Đá cấp 9", 3)));
            s.levelUpMilestones.Add(M(309, 101, 2, R(36, 36, "Bùa bảo vệ trung cấp", 1)));
            s.onlineMilestones.Clear();
            s.onlineMilestones.Add(M(47, 30, 0, R(41, 190, "Xu khóa", 5000, false)));
            s.onlineMilestones.Add(M(48, 60, 0, R(415, 171, "Đá cấp 5", 1)));
            s.onlineMilestones.Add(M(49, 120, 0, R(41, 190, "Xu khóa", 10000, false)));
            s.onlineMilestones.Add(M(50, 180, 0, R(416, 172, "Đá cấp 6", 1)));
            // Tri ân: mốc và quà Xu khóa như ảnh p08-wel-trian.
            s.rechargeTotal = 0; s.spendTotal = 0;
            s.rechargeMilestones.Clear();
            s.spendMilestones.Clear();
            int[] needs = { 40, 120, 400, 2000, 4000, 10000, 20000 }, xu = { 3000, 10000, 35000, 180000, 400000, 750000, 1500000 };
            string[] notes = { "", "", "+10% EXP\n+5% Xu khóa", "+20% EXP\n+10% Xu khóa", "+30% EXP\n+15% Xu khóa", "+35% EXP\n+17% Xu khóa", "+40% EXP\n+20% Xu khóa" };
            for (int i = 0; i < needs.Length; i++)
            {
                HudState.Milestone m = M(100 + i, needs[i], 0, R(41, 190, "Xu khóa", xu[i]));
                m.note = notes[i];
                s.rechargeMilestones.Add(m);
                s.spendMilestones.Add(M(200 + i, needs[i], 0, R(41, 190, "Xu khóa", xu[i] / 2)));
            }
            // Mua chung như ảnh p08-wel-muachung: 526/700 người mua, gói "Tân thủ" chưa mở khoá.
            s.groupBuyers = 526; s.groupBuyUntil = "04-12-2026";
            s.groupPacks.Clear();
            foreach (string name in new[] { "Tân thủ", "Cường hoá" })
            {
                var pack = new HudState.GroupPack { name = name, price = 50 };
                pack.rewards.Add(R(39, 188, "Vé may mắn", 10));
                pack.rewards.Add(R(41, 190, "Xu khóa", 500000));
                pack.milestones.Add(M(10, 20, 0, R(7, 7, "Tăng Kinh Nghiệm", 1)));
                pack.milestones.Add(M(11, 50, 0, R(41, 190, "Xu khóa", 50000)));
                pack.milestones.Add(M(12, 100, 0, R(417, 173, "Đá cấp 7", 2)));
                pack.milestones.Add(M(13, 200, 0, R(41, 190, "Xu khóa", 150000)));
                pack.milestones.Add(M(14, 500, 0, R(416, 172, "Đá cấp 6", 2)));
                pack.milestones.Add(M(15, 700, 0, R(419, 175, "Đá cấp 9", 1)));
                s.groupPacks.Add(pack);
            }
            s.giftCodes.Clear();
            s.giftCodes.Add(new HudState.GiftCode { code = "MAQUAMAU1", note = "Giftcode mẫu", used = true });
            // Điểm danh như ảnh p07: ngày 30 chưa điểm danh; 10 quà ngày của CHECKIN_MONTHLY (18-players-checkin.md), đều khoá.
            s.checkinDay = 30; s.checkedIn = false; s.checkinRewardIndex = -1;
            s.checkinYear = 2026; s.checkinMonth = 11; s.checkinDaysInMonth = 30; s.checkinMask = 0;
            for (int d = 21; d <= 29; d++) s.checkinMask |= 1 << (d - 1); // như Frida b6-welfare: 9 ngày 21…29
            s.checkinRewards.Clear();
            foreach (var r in new[] { (41, 190, "Xu khóa", 1500), (41, 190, "Xu khóa", 3000), (0, 0, "Hoàn Linh Dược", 5), (1, 1, "Kim Đan Dược", 5),
                (2, 2, "Búa Sửa Chữa", 5), (415, 171, "Đá cấp 5", 2), (416, 172, "Đá cấp 6", 1), (417, 173, "Đá cấp 7", 1), (39, 188, "Vé may mắn", 1),
                (7, 7, "Tăng Kinh Nghiệm", 1) })
                s.checkinRewards.Add(R(r.Item1, r.Item2, r.Item3, r.Item4));
            // Nạp đầu như ảnh p08-wel-napdau: 3 mốc 20K, 50K, 100K.
            s.firstChargeMilestones.Clear();
            s.firstChargeMilestones.Add(M(1, 20000, 0, R(41, 190, "Xu khóa", 50000), R(415, 171, "Đá cấp 5", 2)));
            s.firstChargeMilestones.Add(M(2, 50000, 0, R(41, 190, "Xu khóa", 150000), R(417, 173, "Đá cấp 7", 3)));
            s.firstChargeMilestones.Add(M(3, 100000, 0, R(41, 190, "Xu khóa", 250000), R(417, 173, "Đá cấp 7", 3), R(7, 7, "Tăng Kinh Nghiệm", 1)));
        }

        // ===== MOCK DATA ================================================================================================
        // Dữ liệu giả của client chạy không có server (Runtime/App/MockWorld.cs, Hud/HudMock.cs): đồ thật của game, thư có quà,
        // chợ trời… Nhân vật nữ hệ Hỏa (testchar của WorldAt) trên M1, MockWorld đổ dữ liệu khi WorldScreen mở bản đồ.

        /// <summary>
        /// Kịch bản dữ liệu giả: mock-world (nhân vật mặc bộ Anh Hùng trên M1), mock-world-male, mock-self (Bản thân: ô trang bị
        /// và túi), mock-item (chi tiết một vũ khí trong túi), mock-item-worn (chi tiết vũ khí đang mặc), mock-item-phone (cùng món
        /// với ảnh máy 02-worn-weapon, để compare.py), mock-item-potion (như ảnh 03-potion),
        /// mock-equip (mặc Nón Đại Tướng, Áo Âu Cơ, Thanh Lam Đao từ túi rồi về bản đồ), mock-mail (thư có quà, đã chọn),
        /// mock-self-stats, mock-quests, mock-titles, mock-market, mock-welfare, mock-ranking.
        /// </summary>
        public static readonly string[] MockScreens =
        {
            "mock-world", "mock-world-male", "mock-self", "mock-item", "mock-item-worn", "mock-item-phone", "mock-item-potion", "mock-equip", "mock-mail",
            "mock-self-stats", "mock-quests", "mock-titles", "mock-market", "mock-welfare", "mock-ranking", "mock-notice", "mock-toast",
        };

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
            Click(t.GetComponent<Button>() ?? throw new InvalidOperationException($"{name} không bấm được"));
        }

        static async Task<bool> MockAt(GameApp app, LocalAuthService auth, string name)
        {
            if (!MockScreens.Contains(name)) return false;
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            hud.State.mockFilled = false; // đổ lại từ đầu: kịch bản trước có thể đã mặc, vứt đồ
            hud.CloseAll();
            foreach (UiModal m in UnityEngine.Object.FindObjectsOfType<UiModal>()) UnityEngine.Object.Destroy(m.gameObject); // hộp Thông báo của kịch bản trước
            foreach (UiToast t in UnityEngine.Object.FindObjectsOfType<UiToast>()) UnityEngine.Object.Destroy(t.gameObject);
            await Task.Delay(100); // Destroy chạy cuối khung hình: đợi cửa sổ cũ mất hẳn rồi mới tìm theo tên
            await WorldAt(app, auth, name == "mock-world-male" ? "M1+x=520+y=600+gender=0" : "M1+x=520+y=600+gender=1");
            hud.SetQuickRowOpen(true, true);
            hud.Refresh();
            Transform root = screen.Root;
            switch (name)
            {
                case "mock-world":
                case "mock-world-male":
                    break;
                case "mock-self":
                    hud.Open("self");
                    break;
                case "mock-item":
                    hud.Open("self");
                    ClickDeep(root, "Item 14");
                    break;
                case "mock-item-worn":
                    hud.Open("self");
                    ClickDeep(root, "Worn 4");
                    break;
                case "mock-item-phone":
                    // Cùng món với ảnh máy captures/item1-2026-11-30/02-worn-weapon.png: Kiếm Anh Hùng +6, Hiếm, hệ Lôi, 34/60.
                    hud.State.equipped[4] = new Games.Core.Items.ItemStack { itemId = 286, element = 2, plus = 6, quality = 1, durability = 34, locked = true }
                        .Stat(5, 62).Stat(2, 41).Stat(3, 39);
                    app.Character.level = 121;
                    hud.Open("self");
                    ClickDeep(root, "Worn 4");
                    break;
                case "mock-notice":
                    // Hộp "Thông báo" như com.g.e.sqg (UiKit.Notice).
                    UiKit.Notice(root, "Thông báo", "Bạn đã nhận được 30.000 Xu khóa từ thư.");
                    break;
                case "mock-toast":
                    // Toast như com.g.o.sqt (UiKit.Toast).
                    UiKit.Toast(root, "Đã trang bị Thanh Lam Đao");
                    break;
                case "mock-item-potion":
                    hud.Open("self");
                    ClickDeep(root, "Item 0");
                    break;
                case "mock-equip":
                    foreach (int slot in new[] { 12, 13, 14 })
                    {
                        hud.Open("self");
                        await Task.Delay(100);
                        ClickDeep(root, "Item " + slot);
                        ClickDeep(FindDeep(root, "ItemInfo"), "Trang bị");
                        await Task.Delay(100);
                    }
                    hud.CloseAll();
                    break;
                case "mock-mail":
                    hud.Open("mail");
                    ClickDeep(root, hud.State.mails[0].title);
                    break;
                default:
                    if (!hud.Open(name.Substring(5))) throw new ArgumentException("WorldHud.Open không biết " + name.Substring(5));
                    break;
            }
            return true;
        }

        // ===== NPC: NPC, cổng và quái trên bản đồ (MapEntities.cs, docs/app/map-entities.md) =====

        /// <summary>
        /// npc-m1: M1 với camera (0, 604) như captures/a1-2026-10-31/screens/s0s.png (Hương Lão Trần Bá, quái đi lại);
        /// npc-mobs: M1 ở bãi quái phía đông (camera 1900, 520); npc-talk:102 (hay mã NPC khác của M1): chạm NPC rồi chụp hộp
        /// thoại, so với captures/g1-2026-11-01/c2.png (102) và captures/ct1-2026-11-01/d3.png (104); npc-world:M24+cx=..+cy=..:
        /// bản đồ bất kỳ như world: (chỉ M1 có NPC trong mock). Không nằm trong danh sách mặc định Screens.
        /// </summary>
        public static readonly string[] NpcScreens = { "npc-m1", "npc-mobs", "npc-phone", "npc-talk:102", "npc-talk:104" };

        static async Task<bool> NpcAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name == "npc-m1") return await WorldAt(app, auth, "M1+cx=0+cy=604+x=240+y=672+gender=1");
            if (name == "npc-mobs") return await WorldAt(app, auth, "M1+cx=1900+cy=520+x=2400+y=600+gender=1");
            // NPC: như ảnh điện thoại 30/11 (captures/mob1-2026-11-30/m1-signpost-cam0-230.png): biển Cổ Phong, Gà Điên ở ô (5, 10).
            if (name == "npc-phone") return await WorldAt(app, auth, "M1+cx=0+cy=230+x=110+y=320+gender=1");
            if (name.StartsWith("npc-world:")) return await WorldAt(app, auth, name.Substring(10));
            if (!name.StartsWith("npc-talk:") || !uint.TryParse(name.Substring(9), out uint id)) return false;
            var place = M1Places.FirstOrDefault(p => p.type == MapPlace.Npc && p.id == id);
            if (place.id == 0) throw new ArgumentException("M1 không có NPC " + id);
            // Camera để NPC ở khoảng giữa trái màn như ảnh chụp; nhân vật đứng cạnh NPC.
            int cx = Math.Max(0, (int)(place.x * MapData.ClientPerServer) - 480), cy = 604;
            await WorldAt(app, auth, $"M1+cx={cx}+cy={cy}+x={place.x + 40}+y={place.y}+gender=1");
            await Task.Delay(100);
            WorldScreen screen = app.Get<WorldScreen>();
            Transform npc = FindDeep(screen.Root, "Npc " + id) ?? throw new InvalidOperationException("Không thấy Npc " + id);
            Click(Find<Button>(npc, "Hit"));
            if (FindDeep(screen.Root, "NpcDialog") is not Transform dialog || !dialog.gameObject.activeSelf)
                throw new InvalidOperationException("Chạm NPC không mở hộp thoại");
            return true;
        }

        // ATTACK =====================================================================================================
        /// <summary>
        /// attack:N[:world-spec]: bấm chém (MapView.Attack.cs) rồi dừng sau N tick (0…8) để chụp tư thế (động tác 2, bảng
        /// sqci.b[0]); mặc định đứng như npc-m1 (M1, camera (0, 604)). attack-seq: N = 0…8 liền nhau. So từng khung với video
        /// điện thoại (captures/atk1-2026-11-30). Không nằm trong danh sách mặc định Screens.
        /// </summary>
        public static readonly string[] AttackScreens =
            { "attack:0", "attack:2", "attack:4", "attack:6", "attack:8", "attack-target" };

        const string AttackWorld = "M1+cx=0+cy=604+x=240+y=672+gender=1";

        static async Task<bool> AttackAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name.StartsWith("attack-target"))
            {
                // attack-target[:world-spec]: bấm nút đổi mục tiêu một lần, chụp dấu iconfocus trên nhãn quái (bãi Gà Điên như npc-phone).
                string spec = name.Length > "attack-target:".Length ? name.Substring("attack-target:".Length) : "M1+cx=0+cy=230+x=110+y=320+gender=1";
                await WorldAt(app, auth, spec);
                await Task.Delay(100);
                if (app.Get<WorldScreen>().MockSwitchTarget() < 0) throw new InvalidOperationException("Không có quái trong khung để chọn");
                await Task.Delay(100);
                return true;
            }
            string[] parts = name.Split(new[] { ':' }, 3);
            if (parts.Length < 2 || !int.TryParse(parts[1], out int ticks) || ticks < 0) return false;
            if (parts[0] == "jump")
            {
                // jump:N[:world-spec]: bấm nhảy, chạy N tick, chụp tư thế nhảy/rơi (xem chân có hiện không).
                await WorldAt(app, auth, parts.Length == 3 ? parts[2] : AttackWorld);
                await Task.Delay(100);
                app.Get<WorldScreen>().PoseJump(ticks);
                await Task.Delay(50);
                return true;
            }
            await WorldAt(app, auth, parts.Length == 3 ? parts[2] : AttackWorld);
            await Task.Delay(100);
            if (!app.Get<WorldScreen>().PoseAttack(ticks)) throw new InvalidOperationException("Không chém được (nhân vật không đứng trên đất?)");
            return true;
        }
        // ATTACK (hết) =================================================================================================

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
