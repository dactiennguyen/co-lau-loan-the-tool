using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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
                // ===== HUD bản đồ (WorldHud): các kịch bản hud* — xem HudScreens / HudAt ở cuối lớp =====
                case var hudName when HudScreens.Contains(hudName):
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
                id = 1,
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
            hud.CloseAll();
            hud.SetQuickRowOpen(name != "hud-collapsed", true);
            typeof(WorldHud).GetMethod("SetControlMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(hud, new object[] { name == "hud-dpad" });
            hud.Refresh();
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
