using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Games.Controls;
using Games.Core.Auth;
using Games.Core.Battle.Net;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.EditorTools
{
    /// <summary>
    /// Đánh trận thật ở Play mode với game-server chạy trên máy (không bao giờ dev/production) để kiểm máy trạng thái trận
    /// (<see cref="BattleFlow"/>): trận thường theo lượt, trận tính giờ (Luyện Ngục), Tự chơi. Nước đi qua đúng lối chạm của người chơi
    /// (ô bàn cờ <c>BoardView.Down</c>, nút Túi/Tự chơi của thanh nút, cửa sổ Tự động). Ghi từng sự kiện kèm giờ vào
    /// <c>PROBE_OUT/events.log</c>, ảnh vào <c>PROBE_OUT</c>. Chạy bằng <c>.claude/skills/mock-ui/scripts/battle-probe.sh</c>.
    /// Biến môi trường: PROBE_SERVER_URI, PROBE_ADMIN_URI, PROBE_ADMIN_USER, PROBE_ADMIN_PASSWORD, PROBE_OUT, PROBE_SCENARIOS
    /// (normal,auto,timed; trials: Thập Nhị Ải), PROBE_TIMEOUT_MIN (giới hạn cả lượt chạy, mặc định 40).
    /// Chỉ chạy trong mirror có tên sản phẩm kết thúc bằng <see cref="ProductSuffix"/>: PlayerPrefs và persistentDataPath của
    /// Editor đi theo công ty + tên sản phẩm, nên mirror có kho riêng, không đụng Ghi nhớ đăng nhập hay chế độ mạng của Editor
    /// đang mở games/.
    /// </summary>
    [InitializeOnLoad]
    public static partial class BattleProbe
    {
        const string Pending = "BattleProbe.Pending", Deadline = "BattleProbe.Deadline";
        const BindingFlags Priv = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>Hậu tố battle-probe.sh thêm vào productName của mirror (ProjectSettings.asset) để có PlayerPrefs riêng.</summary>
        internal const string ProductSuffix = " probe";

        const int DefaultTimeoutMinutes = 40;
        const string DefaultServerUri = "tcp://127.0.0.1:27877", DefaultAdminUri = "http://127.0.0.1:27880";
        static bool _running;
        static double _readyAt;
        static string _out;
        static int _shot;
        static StreamWriter _log;
        static readonly DateTime T0 = DateTime.Now;
        static string _uri;
        static Admin _admin;

        /// <summary>Trận đang nghe (gỡ ở FinishBattle, hay khi kịch bản lỗi giữa trận).</summary>
        static Watch _watch;

        static BattleProbe()
        {
            EditorApplication.update += Tick;
            _readyAt = EditorApplication.timeSinceStartup + 3;
        }

        public static void Batch()
        {
            // Kiểm trước Play mode: vào Play là GameApp dựng dịch vụ theo NetConfig.Load() và màn tải nối server ngay.
            string refused = Refusal();
            if (refused != null)
            {
                Debug.LogError("BattleProbe từ chối: " + refused);
                EditorApplication.Exit(2);
                return;
            }
            SessionState.SetBool(Pending, true);
            SessionState.SetFloat(Deadline, (float)(EditorApplication.timeSinceStartup + TimeoutMinutes() * 60));
            // Mốc cho battle-probe.sh: đồng hồ giết Unity của script tính từ đây, không tính lúc Unity khởi động và import.
            string outDir = Env("PROBE_OUT", null);
            if (outDir != null)
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "started"), DateTime.Now.ToString("O", CultureInfo.InvariantCulture));
            }
            ProjectTools.EnsureMainScene();
            EditorSceneManager.OpenScene(ProjectTools.MainScene);
            EditorApplication.isPlaying = true;
        }

        static void Tick()
        {
            // Hạn của cả lượt chạy (đặt ở Batch), không chỉ lúc chờ vào Play: kịch bản kẹt thì vẫn thoát.
            float deadline = SessionState.GetFloat(Deadline, 0);
            if (deadline > 0 && EditorApplication.timeSinceStartup > deadline)
            {
                SessionState.EraseFloat(Deadline);
                TimedOut();
                return;
            }
            if (_running || EditorApplication.isCompiling || !SessionState.GetBool(Pending, false) || !EditorApplication.isPlaying ||
                EditorApplication.timeSinceStartup < _readyAt) return;
            GameApp app = UnityEngine.Object.FindObjectOfType<GameApp>();
            if (app == null || app.Services == null) return;
            SessionState.SetBool(Pending, false);
            _running = true;
            Run(app);
        }

        static void TimedOut()
        {
            Verdict($"probe: hết giờ cả lượt chạy ({TimeoutMinutes()} phút) FAIL");
            Log("BattleProbe: hết giờ");
            Debug.LogError("BattleProbe: hết giờ");
            // Batch đã kiểm tên sản phẩm: đây là PlayerPrefs riêng của mirror (SwitchNet ghi server trên máy vào đó).
            NetConfig.ClearOverride();
            WriteVerdicts();
            _log?.Dispose();
            _log = null;
            EditorApplication.Exit(2);
        }

        // ---------- chặn chạy sai chỗ ----------

        static string Env(string name, string fallback)
        {
            string v = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(v) ? fallback : v;
        }

        static int TimeoutMinutes() =>
            int.TryParse(Env("PROBE_TIMEOUT_MIN", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out int m) && m > 0 ? m : DefaultTimeoutMinutes;

        static string ServerUriText => Env("PROBE_SERVER_URI", DefaultServerUri);
        static string AdminUriText => Env("PROBE_ADMIN_URI", DefaultAdminUri);

        /// <summary>Đúng 127.0.0.1 hay localhost (không so chuỗi con: <c>127.0.0.1.example.com</c> là máy khác).</summary>
        internal static bool IsLocalHost(string host) =>
            host == "127.0.0.1" || string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase);

        internal static bool LocalServer(string text, out string why)
        {
            why = null;
            if (!ServerUri.TryParse(text, out ServerUri uri, out string error)) why = $"PROBE_SERVER_URI \"{text}\" sai: {error}";
            else if (!IsLocalHost(uri.Host)) why = $"PROBE_SERVER_URI \"{text}\" không phải server trên máy (host {uri.Host})";
            return why == null;
        }

        internal static bool LocalAdmin(string text, out string why)
        {
            why = null;
            if (!Uri.TryCreate(text, UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttp) why = $"PROBE_ADMIN_URI \"{text}\" không phải http://host:port";
            else if (!IsLocalHost(uri.Host)) why = $"PROBE_ADMIN_URI \"{text}\" không phải admin trên máy (host {uri.Host})";
            return why == null;
        }

        /// <summary>
        /// Lý do không được chạy (null là chạy được): mirror chưa có PlayerPrefs riêng, GameApp sẽ khởi động Online tới server ngoài
        /// máy (lựa chọn đã lưu hay Resources/NetConfig.json), URI của probe không phải máy này, hay thành viên private mà probe đọc
        /// đã đổi tên.
        /// </summary>
        static string Refusal()
        {
            string product = PlayerSettings.productName;
            if (!product.EndsWith(ProductSuffix, StringComparison.Ordinal))
                return $"productName \"{product}\" không kết thúc bằng \"{ProductSuffix}\": PlayerPrefs sẽ dùng chung với Editor đang mở games/ " +
                       "(chạy qua .claude/skills/mock-ui/scripts/battle-probe.sh)";
            NetConfig boot = NetConfig.Load();
            if (boot.Mode == NetMode.Online && !IsLocalHost(boot.Uri.Host))
                return $"GameApp sẽ khởi động {boot} (PlayerPrefs cllt.net.* hay Resources/NetConfig.json): không nối server ngoài máy";
            if (!LocalServer(ServerUriText, out string why) || !LocalAdmin(AdminUriText, out why)) return why;
            string missing = MissingMembers();
            return missing == null ? null : "không thấy thành viên private (code đã đổi, sửa BattleProbe): " + missing;
        }

        static string MissingMembers()
        {
            var missing = new List<string>();
            void Method(MethodInfo m, string name)
            {
                if (m == null) missing.Add(name);
            }
            void Field(FieldInfo f, Type type, string name)
            {
                if (f == null || f.FieldType != type) missing.Add($"{name} ({type.Name})");
            }
            Method(SetStickM, "GameInput.SetStick");
            Method(ButtonDownM, "GameInput.ButtonDown");
            Method(ButtonUpM, "GameInput.ButtonUp");
            Field(ButtonsMain, typeof(Image[]), "ButtonBar._main");
            Field(HudWindowsF, typeof(HudWindows), "WorldHud._windows");
            Field(Watch.HintOn, typeof(bool), "BoardView._hintOn");
            return missing.Count == 0 ? null : string.Join(", ", missing);
        }

        // ---------- log ----------

        internal static void Log(string s)
        {
            string line = $"[{DateTime.Now:HH:mm:ss.fff}] {s}";
            _log?.WriteLine(line);
            Debug.Log("BattleProbe " + line);
        }

        static async Task Shot(GameApp app, string name)
        {
            string file = Path.Combine(_out, $"{++_shot:00}-{name}.png");
            try
            {
                await UiMock.Capture(app, 2307, 1080, file);
                Log("ẢNH " + Path.GetFileName(file));
            }
            catch (Exception e) { Log($"ảnh {name} lỗi: {e.Message}"); }
        }

        static async Task Until(Func<bool> done, double seconds, string what)
        {
            double end = EditorApplication.timeSinceStartup + seconds;
            while (!done())
            {
                if (EditorApplication.timeSinceStartup > end) throw new TimeoutException("Quá " + seconds + " s chờ " + what);
                await Task.Delay(20);
            }
        }

        static async Task<bool> Within(Func<bool> done, double seconds)
        {
            double end = EditorApplication.timeSinceStartup + seconds;
            while (!done())
            {
                if (EditorApplication.timeSinceStartup > end) return false;
                await Task.Delay(20);
            }
            return true;
        }

        // ---------- UI helpers (như PlayJourney) ----------

        static bool Shown<T>(GameApp app) where T : UiScreen, new() => app.Get<T>().Root.gameObject.activeInHierarchy;

        static Transform Deep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
                if (Deep(c, name) is Transform t) return t;
            return null;
        }

        static T Get<T>(Transform root, string name) where T : Component
        {
            Transform t = Deep(root, name) ?? throw new InvalidOperationException($"Không thấy {name} dưới {root.name}");
            return t.GetComponentInChildren<T>(true) ?? throw new InvalidOperationException($"{name} không có {typeof(T).Name}");
        }

        static PointerEventData Press() => new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };

        static void Tap(GameObject g) => ExecuteEvents.ExecuteHierarchy(g, Press(), ExecuteEvents.pointerClickHandler);

        static void Down(GameObject g) => ExecuteEvents.ExecuteHierarchy(g, Press(), ExecuteEvents.pointerDownHandler);

        static readonly MethodInfo SetStickM = typeof(GameInput).GetMethod("SetStick", BindingFlags.Static | BindingFlags.NonPublic);
        static readonly MethodInfo ButtonDownM = typeof(GameInput).GetMethod("ButtonDown", BindingFlags.Static | BindingFlags.NonPublic);
        static readonly MethodInfo ButtonUpM = typeof(GameInput).GetMethod("ButtonUp", BindingFlags.Static | BindingFlags.NonPublic);
        static void Stick(float x) => SetStickM.Invoke(null, new object[] { new Vector2(x, 0) });

        /// <summary>Chữ nút đóng các hộp báo (theo bảng chữ đang dùng).</summary>
        static string[] CloseTexts() => new[] { L.T("common.button.close"), L.T("common.button.ok"), L.T("common.button.agree") };

        static async Task<bool> CloseNotice(GameApp app)
        {
            string[] texts = CloseTexts();
            Button close = app.GetComponentsInChildren<Button>().FirstOrDefault(x => x.gameObject.activeInHierarchy && x.interactable &&
                x.GetComponentsInChildren<Text>().Any(t => texts.Contains(t.text)));
            if (close == null) return false;
            string text = string.Join(" | ", close.transform.root.GetComponentsInChildren<Text>().Where(t => t.gameObject.activeInHierarchy && t.text.Length > 8)
                .Select(t => t.text.Replace('\n', ' ')).Take(3));
            Tap(close.gameObject);
            Log($"Bấm {close.GetComponentInChildren<Text>().text} (hộp: {text})");
            await Task.Delay(500);
            return true;
        }

        // ---------- run ----------

        static void ResetRun()
        {
            Verdicts.Clear();
            _shot = 0;
            _lastBlows = 0;
            _lastX = 0;
            _stuck = 0;
            _nextNote = 0;
            _watch = null;
            _admin = null;
        }

        static void WriteVerdicts()
        {
            string dir = _out ?? Env("PROBE_OUT", Path.GetFullPath("battle-probe-out"));
            Directory.CreateDirectory(dir);
            File.WriteAllLines(Path.Combine(dir, "verdicts.txt"), Verdicts);
        }

        static async void Run(GameApp app)
        {
            ResetRun();
            _out = Env("PROBE_OUT", Path.GetFullPath("battle-probe-out"));
            Directory.CreateDirectory(_out);
            _log = new StreamWriter(Path.Combine(_out, "events.log"), true, new UTF8Encoding(false)) { AutoFlush = true };
            _uri = ServerUriText;
            string scenarios = Env("PROBE_SCENARIOS", "normal,auto,timed");
            var want = new HashSet<string>(scenarios.Split(',').Select(s => s.Trim()));
            int code = 0;
            bool switched = false;
            try
            {
                string refused = Refusal();
                if (refused != null) throw new InvalidOperationException("BattleProbe từ chối: " + refused);
                Log($"BattleProbe bắt đầu: server {_uri}, kịch bản {scenarios}, sản phẩm \"{Application.productName}\", Unity {Application.unityVersion}, " +
                    $"batch {Application.isBatchMode}, khởi động {NetConfig.Load()}");
                _admin = await Admin.Login(AdminUriText, Env("PROBE_ADMIN_USER", "ci-tester"), Env("PROBE_ADMIN_PASSWORD", ""));

                // Nhân vật A: trận thường + Tự chơi ở M1 (Sơn Tặc cấp 9). Nhân vật B: Luyện Ngục 1 (M18) với nhẫn 375.
                Probe a = null, b = null, c = want.Contains("trials") ? await NewClimber() : null;
                if (want.Contains("normal") || want.Contains("auto"))
                    a = await NewCharacter("A", level: 12, map: 1, x: 2700, y: 704, items: new[] { (1, 10) });
                if (want.Contains("timed"))
                    b = await NewCharacter("B", level: 21, map: 18, x: 230, y: 736, items: new[] { (375, 1), (1, 5) });

                // Đổi sang server trên máy bằng đúng lối nút đổi chế độ: phiên cũ được gỡ và đóng, rồi về màn tải để nối. Lựa chọn
                // ghi vào PlayerPrefs riêng của mirror (ProductSuffix) và xoá ở cuối.
                switched = true;
                app.SwitchNet(NetMode.Online, _uri);
                await Until(() => Shown<LoginScreen>(app), 120, "màn Đăng nhập");
                Log("Đã tới màn Đăng nhập");

                if (a != null)
                {
                    WorldScreen world = await LoginAs(app, a);
                    if (want.Contains("normal")) await Scenario(app, "normal", () => Normal(app, world, a));
                    if (want.Contains("auto")) await Scenario(app, "auto", () => AutoRun(app, world, a));
                    if (b != null)
                    {
                        Log("Đẩy A ra (admin kick) để đăng nhập B");
                        Log("admin kick: " + await _admin.Call("POST", $"players/{a.Id}/kick", "{}"));
                        await Until(() => Shown<LoginScreen>(app), 60, "về màn Đăng nhập sau khi bị đẩy ra");
                        await Task.Delay(800);
                        while (await CloseNotice(app)) { }
                    }
                }
                if (b != null)
                {
                    WorldScreen world = await LoginAs(app, b);
                    await Scenario(app, "timed", () => Timed(app, world, b));
                }
                if (c != null)
                {
                    if (a != null || b != null) throw new InvalidOperationException("kịch bản trials chạy riêng");
                    WorldScreen world = await LoginAs(app, c);
                    await Scenario(app, "trials", () => TrialRun(app, world));
                }
                foreach (string line in Verdicts) Log("KẾT LUẬN " + line);
            }
            catch (Exception ex)
            {
                code = 1;
                Log("LỖI: " + ex);
                try { await Shot(app, "loi"); } catch { }
            }
            finally
            {
                Stick(0);
                _watch?.Detach();
                _watch = null;
                if (switched) NetConfig.ClearOverride();
                WriteVerdicts();
                Log("BattleProbe xong, mã " + code);
                _log?.Dispose();
                _log = null;
                _running = false;
                if (Application.isBatchMode) EditorApplication.Exit(code);
            }
        }

        static async Task Scenario(GameApp app, string name, Func<Task> run)
        {
            Log($"===== KỊCH BẢN {name} =====");
            try { await run(); }
            catch (Exception ex)
            {
                Log($"LỖI kịch bản {name}: {ex}");
                Verdict($"{name}: kịch bản dừng giữa chừng ({ex.Message})");
                await Shot(app, name + "-loi");
                // Thôi nghe trận dở: không thì Poll và các handler còn chạy, ghi lẫn vào events.log của kịch bản sau.
                _watch?.Detach();
                _watch = null;
                // Còn trong trận thì đầu hàng để kịch bản sau chạy được.
                BattleScreen bs = app.Get<BattleScreen>();
                if (bs.Root.gameObject.activeInHierarchy && bs.Controller != null) bs.Controller.Surrender();
                await Within(() => Shown<WorldScreen>(app), 20);
            }
        }

        internal static readonly List<string> Verdicts = new List<string>();

        internal static void Verdict(string s)
        {
            Verdicts.Add(s);
            Log("CHECK " + s);
        }

        // ---------- tài khoản ----------

        internal sealed class Probe
        {
            public string Label, User, Pass;
            public long Id;
        }

        static async Task<T> Pumped<T>(NetClient net, Task<T> t, double seconds = 20)
        {
            double end = EditorApplication.timeSinceStartup + seconds;
            while (!t.IsCompleted)
            {
                if (EditorApplication.timeSinceStartup > end) throw new TimeoutException("server không trả lời");
                net.Pump();
                await Task.Delay(10);
            }
            return await t;
        }

        /// <summary>Đăng ký, tạo nhân vật bằng một kết nối riêng (như NetKit của test), rời game, rồi admin sửa lúc offline.</summary>
        static async Task<Probe> NewCharacter(string label, int level, int map, int x, int y, (int item, int qty)[] items)
        {
            var p = new Probe { Label = label, User = "bp" + Guid.NewGuid().ToString("N").Substring(0, 10), Pass = "pw-" + Guid.NewGuid().ToString("N").Substring(0, 10) };
            using (var net = new NetClient(ServerUri.Parse(_uri)))
            {
                var auth = new RemoteAuthService(net, "s1");
                if (!await Pumped(net, net.EnsureConnectedAsync())) throw new InvalidOperationException("Không nối được " + _uri + ": " + net.LastError);
                AuthResult reg = await Pumped(net, auth.Register(new RegisterForm
                {
                    Username = p.User, Password = p.Pass, Confirm = p.Pass, FullName = "Nguyễn Văn An", BirthDate = new DateTime(2000, 1, 31), Email = p.User + "@gmail.com",
                }));
                if (!reg.Ok) throw new InvalidOperationException("Đăng ký lỗi: " + reg.Error);
                await Pumped(net, auth.Characters(reg.Session));
                var c = new CharacterRecord
                {
                    name = "Thu" + label + p.User.Substring(2, 4).ToUpperInvariant(), serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                string err = await Pumped(net, auth.CreateCharacter(reg.Session, c));
                if (err != null) throw new InvalidOperationException("Tạo nhân vật lỗi: " + err);
                await Pumped(net, auth.Characters(reg.Session));
                net.Disconnect();
            }
            string list = await _admin.Call("GET", "players?q=" + p.User, null);
            Match m = Regex.Match(list, "\"items\"\\s*:\\s*\\[\\s*\\{[^}]*?\"id\"\\s*:\\s*(\\d+)");
            if (!m.Success) throw new InvalidOperationException("admin không thấy nhân vật: " + list);
            p.Id = long.Parse(m.Groups[1].Value);
            string patch = Json.Object(("level", level), ("map", map), ("x", x), ("y", y),
                ("quest", new Json.Raw(Json.Object(("id", 6), ("step", 2), ("progress", 0)))));
            Admin.Reply r = default;
            for (int i = 0; i < 20; i++)
            {
                // 409: nhân vật vừa rời game, server chưa lưu xong.
                r = await _admin.Request("PATCH", $"players/{p.Id}", patch);
                if (r.Status != (int)System.Net.HttpStatusCode.Conflict) break;
                await Task.Delay(1000);
            }
            if (!r.Ok) throw new InvalidOperationException($"admin PATCH {p.Id} lỗi {r.Status}: {Short(r.Body)}");
            Log($"Nhân vật {label}: {p.User} id {p.Id}; PATCH {patch} → {Short(r.Body)}");
            foreach ((int item, int qty) in items)
            {
                Admin.Reply add = await _admin.Request("POST", $"players/{p.Id}/items", Json.Object(("item", item), ("qty", qty)));
                if (!add.Ok) throw new InvalidOperationException($"admin thêm {item} x{qty} lỗi {add.Status}: {Short(add.Body)}");
                Log($"  thêm {item} x{qty} → {Short(add.Body)}");
            }
            Log($"  admin xem: {Short(await _admin.Call("GET", $"players/{p.Id}", null), 900)}");
            return p;
        }

        internal static string Short(string s, int n = 400) => s == null ? "null" : s.Length <= n ? s : s.Substring(0, n) + "…";

        static async Task<WorldScreen> LoginAs(GameApp app, Probe p)
        {
            Transform login = app.Get<LoginScreen>().Root;
            Get<InputField>(login, "Username").text = p.User;
            Get<InputField>(login, "Password").text = p.Pass;
            Get<Toggle>(login, "Remember").isOn = false;
            ExecuteEvents.Execute(Get<Button>(login, "Login").gameObject, Press(), ExecuteEvents.pointerClickHandler);
            await Until(() => Shown<WorldScreen>(app) && app.Get<WorldScreen>().View?.Body != null, 90, "vào bản đồ");
            WorldScreen world = app.Get<WorldScreen>();
            Log($"Đăng nhập {p.Label} ({p.User}): bản đồ {world.View.Map.id}, {Status(app, world)}");
            await Task.Delay(2500);
            for (int i = 0; i < 6 && await CloseNotice(app); i++) { }
            await Shot(app, p.Label + "-vao-ban-do");
            return world;
        }

        static string Status(GameApp app, WorldScreen world)
        {
            HudState s = world.Hud.State;
            return $"cấp {app.Character?.level}, EXP {s.Character.ExpPercent:0.0}%, HP {s.Character.Hp}/{s.Character.MaxHp}, Xu {s.Money.Xu}";
        }

        // ---------- đi tới quái và chém (như PlayJourney.Fight) ----------

        static float _lastX;
        static int _stuck;
        static double _nextNote;

        static async Task WalkAndChallenge(GameApp app, WorldScreen world, Func<MapEntityArt.Mob, bool> pick = null)
        {
            double end = EditorApplication.timeSinceStartup + 120;
            while (!Shown<BattleScreen>(app))
            {
                if (EditorApplication.timeSinceStartup > end) throw new TimeoutException("Không vào được trận trong 120 s");
                if (await CloseNotice(app)) continue;
                PlatformBody b = world.View.Body;
                var mobs = world.View.Entities.Mobs.Where(m => m.Node.gameObject.activeSelf && (pick == null || m.Kind != null && pick(m.Kind))).ToList();
                var near = mobs.Where(m => Math.Abs(m.Walker.Y + m.Walker.Height - b.Y) < 40).OrderBy(m => Math.Abs(m.Walker.X + m.Walker.Width / 2f - b.X)).FirstOrDefault();
                if (near == null)
                {
                    Log("Không có quái cùng tầng; đi phải tìm");
                    Stick(1);
                    await Task.Delay(1500);
                    continue;
                }
                MobWalker w = near.Walker;
                float dx = w.X + w.Width / 2f - b.X;
                if (EditorApplication.timeSinceStartup > _nextNote)
                {
                    _nextNote = EditorApplication.timeSinceStartup + 5;
                    Log($"Tìm quái: chân ({b.X:0},{b.Y:0}) {b.State}; gần nhất {near.Kind?.name} cấp {near.Kind?.level} dx {dx:0}; {mobs.Count} quái");
                }
                if (Math.Abs(dx) > 45)
                {
                    Stick(Math.Sign(dx));
                    await Task.Delay(120);
                    if (Math.Abs(b.X - _lastX) < 1 && b.State != MoveState.Jump && b.State != MoveState.Fall)
                    {
                        if (++_stuck >= 5)
                        {
                            _stuck = 0;
                            ButtonDownM.Invoke(null, new object[] { GameAction.Jump });
                            await Task.Delay(150);
                            ButtonUpM.Invoke(null, new object[] { GameAction.Jump });
                        }
                    }
                    else _stuck = 0;
                    _lastX = b.X;
                    continue;
                }
                Stick(0);
                await Task.Delay(200);
                Log($"Chém {near.Kind?.name} cấp {near.Kind?.level}");
                ButtonDownM.Invoke(null, new object[] { GameAction.Attack });
                await Task.Delay(80);
                ButtonUpM.Invoke(null, new object[] { GameAction.Attack });
                await Within(() => Shown<BattleScreen>(app), 1.5);
            }
            Stick(0);
        }

        // ---------- admin ----------

        internal sealed class Admin
        {
            HttpClient _http;
            string _base, _uri, _user, _pass;

            public static async Task<Admin> Login(string uri, string user, string pass)
            {
                var a = new Admin { _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) }, _base = uri.TrimEnd('/') + "/api/v1/admin/", _uri = uri, _user = user, _pass = pass };
                await a.SignIn();
                return a;
            }

            public readonly struct Reply
            {
                public readonly int Status;
                public readonly string Body;

                public Reply(int status, string body)
                {
                    Status = status;
                    Body = body;
                }

                public bool Ok => Status >= 200 && Status < 300;
            }

            // Access token sống 15 phút (game-server/docs/rules/admin.md#bảo-mật): hết hạn (HTTP 401) thì đăng nhập lại.
            async Task SignIn()
            {
                string json = Json.Object(("username", _user), ("password", _pass));
                HttpResponseMessage r = await _http.PostAsync(_base + "auth/login", new StringContent(json, Encoding.UTF8, "application/json"));
                string body = await r.Content.ReadAsStringAsync();
                Match m = Regex.Match(body, "\"accessToken\"\\s*:\\s*\"([^\"]+)\"");
                if (!r.IsSuccessStatusCode || !m.Success) throw new InvalidOperationException("admin login lỗi " + (int)r.StatusCode);
                _http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", m.Groups[1].Value);
                Log("Admin đã đăng nhập " + _uri);
            }

            public async Task<Reply> Request(string method, string path, string json)
            {
                Reply r = await Send(method, path, json);
                if (r.Status != (int)System.Net.HttpStatusCode.Unauthorized) return r;
                await SignIn();
                return await Send(method, path, json);
            }

            public async Task<string> Call(string method, string path, string json) => (await Request(method, path, json)).Body;

            async Task<Reply> Send(string method, string path, string json)
            {
                var req = new HttpRequestMessage(new HttpMethod(method), _base + path);
                if (json != null) req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage r = await _http.SendAsync(req);
                return new Reply((int)r.StatusCode, await r.Content.ReadAsStringAsync());
            }

            /// <summary>(cấp, exp, hp, xu) của nhân vật theo database.</summary>
            public async Task<(long level, long exp, long hp, long xu, string raw)> Char(long id)
            {
                string s = await Call("GET", $"players/{id}", null);
                long F(string k)
                {
                    Match m = Regex.Match(s, "\"character\"\\s*:\\s*\\{[^}]*?\"" + k + "\"\\s*:\\s*(\\d+)");
                    return m.Success ? long.Parse(m.Groups[1].Value) : -1;
                }
                return (F("level"), F("exp"), F("hp"), F("xu"), s);
            }
        }

        /// <summary>Dựng thân JSON cho admin API: chuỗi thoát đúng chuẩn (mật khẩu, tên có dấu ngoặc), số theo InvariantCulture.</summary>
        internal static class Json
        {
            /// <summary>Đoạn JSON đã dựng sẵn (đối tượng con), chèn nguyên.</summary>
            internal readonly struct Raw
            {
                public readonly string Text;
                public Raw(string text) => Text = text;
            }

            public static string Object(params (string key, object value)[] fields)
            {
                var sb = new StringBuilder("{");
                for (int i = 0; i < fields.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    Quote(sb, fields[i].key);
                    sb.Append(':');
                    Value(sb, fields[i].value);
                }
                return sb.Append('}').ToString();
            }

            static void Value(StringBuilder sb, object v)
            {
                switch (v)
                {
                    case null: sb.Append("null"); break;
                    case Raw raw: sb.Append(raw.Text); break;
                    case string s: Quote(sb, s); break;
                    case bool b: sb.Append(b ? "true" : "false"); break;
                    case IFormattable n: sb.Append(n.ToString(null, CultureInfo.InvariantCulture)); break;
                    default: throw new ArgumentException("Json: kiểu chưa hỗ trợ " + v.GetType().Name);
                }
            }

            static void Quote(StringBuilder sb, string s)
            {
                sb.Append('"');
                foreach (char c in s)
                {
                    switch (c)
                    {
                        case '"': sb.Append("\\\""); break;
                        case '\\': sb.Append("\\\\"); break;
                        case '\n': sb.Append("\\n"); break;
                        case '\r': sb.Append("\\r"); break;
                        case '\t': sb.Append("\\t"); break;
                        default:
                            if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                            else sb.Append(c);
                            break;
                    }
                }
                sb.Append('"');
            }
        }
    }
}
