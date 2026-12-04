using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Games.Controls;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Match3;
using Games.Core.Net;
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
    /// (normal,auto,timed).
    /// </summary>
    [InitializeOnLoad]
    public static partial class BattleProbe
    {
        const string Pending = "BattleProbe.Pending", Deadline = "BattleProbe.Deadline";
        const BindingFlags Priv = BindingFlags.Instance | BindingFlags.NonPublic;
        static bool _running;
        static double _readyAt;
        static string _out;
        static int _shot;
        static StreamWriter _log;
        static readonly DateTime T0 = DateTime.Now;
        static string _uri;
        static Admin _admin;

        static BattleProbe()
        {
            EditorApplication.update += Tick;
            _readyAt = EditorApplication.timeSinceStartup + 3;
        }

        public static void Batch()
        {
            SessionState.SetBool(Pending, true);
            SessionState.SetFloat(Deadline, (float)(EditorApplication.timeSinceStartup + 60 * 60));
            ProjectTools.EnsureMainScene();
            EditorSceneManager.OpenScene(ProjectTools.MainScene);
            EditorApplication.isPlaying = true;
        }

        static void Tick()
        {
            if (SessionState.GetBool(Pending, false) && EditorApplication.timeSinceStartup > SessionState.GetFloat(Deadline, float.MaxValue))
            {
                Debug.LogError("BattleProbe: hết giờ");
                EditorApplication.Exit(2);
            }
            if (_running || EditorApplication.isCompiling || !SessionState.GetBool(Pending, false) || !EditorApplication.isPlaying ||
                EditorApplication.timeSinceStartup < _readyAt) return;
            GameApp app = UnityEngine.Object.FindObjectOfType<GameApp>();
            if (app == null || app.Services == null) return;
            SessionState.SetBool(Pending, false);
            _running = true;
            Run(app);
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

        static readonly string[] CloseTexts = { "Đóng", "OK", "Đồng ý" };

        static async Task<bool> CloseNotice(GameApp app)
        {
            Button close = app.GetComponentsInChildren<Button>().FirstOrDefault(x => x.gameObject.activeInHierarchy && x.interactable &&
                x.GetComponentsInChildren<Text>().Any(t => CloseTexts.Contains(t.text)));
            if (close == null) return false;
            string text = string.Join(" | ", close.transform.root.GetComponentsInChildren<Text>().Where(t => t.gameObject.activeInHierarchy && t.text.Length > 8)
                .Select(t => t.text.Replace('\n', ' ')).Take(3));
            Tap(close.gameObject);
            Log($"Bấm {close.GetComponentInChildren<Text>().text} (hộp: {text})");
            await Task.Delay(500);
            return true;
        }

        // ---------- run ----------

        static async void Run(GameApp app)
        {
            _out = Environment.GetEnvironmentVariable("PROBE_OUT") ?? Path.GetFullPath("battle-probe-out");
            Directory.CreateDirectory(_out);
            _log = new StreamWriter(Path.Combine(_out, "events.log"), true, new UTF8Encoding(false)) { AutoFlush = true };
            _uri = Environment.GetEnvironmentVariable("PROBE_SERVER_URI") ?? "tcp://127.0.0.1:27877";
            string scenarios = Environment.GetEnvironmentVariable("PROBE_SCENARIOS");
            if (string.IsNullOrEmpty(scenarios)) scenarios = "normal,auto,timed";
            var want = new HashSet<string>(scenarios.Split(',').Select(s => s.Trim()));
            bool remember = AppPrefs.Remember;
            string lastUser = AppPrefs.LastUser;
            int code = 0;
            try
            {
                if (!_uri.Contains("127.0.0.1") && !_uri.Contains("localhost")) throw new InvalidOperationException("BattleProbe chỉ chạy với server trên máy: " + _uri);
                Log($"BattleProbe bắt đầu: server {_uri}, kịch bản {scenarios}, Unity {Application.unityVersion}, batch {Application.isBatchMode}");
                _admin = await Admin.Login(Environment.GetEnvironmentVariable("PROBE_ADMIN_URI") ?? "http://127.0.0.1:27880",
                    Environment.GetEnvironmentVariable("PROBE_ADMIN_USER") ?? "ci-tester", Environment.GetEnvironmentVariable("PROBE_ADMIN_PASSWORD") ?? "");

                // Nhân vật A: trận thường + Tự chơi ở M1 (Sơn Tặc cấp 9). Nhân vật B: Luyện Ngục 1 (M18) với nhẫn 375.
                Probe a = null, b = null;
                if (want.Contains("normal") || want.Contains("auto"))
                    a = await NewCharacter("A", level: 12, map: 1, x: 2700, y: 704, items: new[] { (1, 10) });
                if (want.Contains("timed"))
                    b = await NewCharacter("B", level: 21, map: 18, x: 230, y: 736, items: new[] { (375, 1), (1, 5) });

                // Dịch vụ Online trỏ vào server trên máy, không ghi PlayerPrefs (dùng chung với Editor đang mở games/).
                typeof(GameApp).GetMethod("BuildServices", Priv).Invoke(app, new object[] { new NetConfig { mode = nameof(NetMode.Online), serverUri = _uri } });
                app.Show<SplashScreen>();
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
                AppPrefs.Remember = remember;
                AppPrefs.LastUser = lastUser;
                File.WriteAllLines(Path.Combine(_out, "verdicts.txt"), Verdicts);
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
                    name = "Thử " + label + p.User.Substring(2, 4).ToUpperInvariant(), serverId = "s1",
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
            string patch = $"{{\"level\":{level},\"map\":{map},\"x\":{x},\"y\":{y},\"quest\":{{\"id\":6,\"step\":2,\"progress\":0}}}}";
            string r = null;
            for (int i = 0; i < 20; i++)
            {
                r = await _admin.Call("PATCH", $"players/{p.Id}", patch);
                if (!r.Contains("\"status\":409")) break;
                await Task.Delay(1000);
            }
            Log($"Nhân vật {label}: {p.User} id {p.Id}; PATCH {patch} → {Short(r)}");
            foreach ((int item, int qty) in items)
                Log($"  thêm {item} x{qty} → {Short(await _admin.Call("POST", $"players/{p.Id}/items", $"{{\"item\":{item},\"qty\":{qty}}}"))}");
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
            return $"cấp {app.Character?.level}, EXP {s.ExpPercent:0.0}%, HP {s.Hp}/{s.MaxHp}, Xu {s.Xu}, Xu khóa {s.XuLock}";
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

            // Access token sống 15 phút (game-server/docs/rules/admin.md#bảo-mật): hết hạn thì đăng nhập lại.
            async Task SignIn()
            {
                Admin a = this;
                string user = _user, pass = _pass, uri = _uri;
                string json = "{\"username\":\"" + user + "\",\"password\":\"" + pass.Replace("\"", "\\\"") + "\"}";
                HttpResponseMessage r = await a._http.PostAsync(a._base + "auth/login", new StringContent(json, Encoding.UTF8, "application/json"));
                string body = await r.Content.ReadAsStringAsync();
                Match m = Regex.Match(body, "\"accessToken\"\\s*:\\s*\"([^\"]+)\"");
                if (!m.Success) throw new InvalidOperationException("admin login lỗi " + (int)r.StatusCode);
                a._http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", m.Groups[1].Value);
                Log("Admin đã đăng nhập " + uri);
            }

            public async Task<string> Call(string method, string path, string json)
            {
                string body = await Send(method, path, json);
                if (!body.Contains("\"status\":401")) return body;
                await SignIn();
                return await Send(method, path, json);
            }

            async Task<string> Send(string method, string path, string json)
            {
                var req = new HttpRequestMessage(new HttpMethod(method), _base + path);
                if (json != null) req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage r = await _http.SendAsync(req);
                return await r.Content.ReadAsStringAsync();
            }

            /// <summary>(cấp, exp, hp, xu, xuKhoa) của nhân vật theo database.</summary>
            public async Task<(long level, long exp, long hp, long xu, long xuKhoa, string raw)> Char(long id)
            {
                string s = await Call("GET", $"players/{id}", null);
                long F(string k)
                {
                    Match m = Regex.Match(s, "\"character\"\\s*:\\s*\\{[^}]*?\"" + k + "\"\\s*:\\s*(\\d+)");
                    return m.Success ? long.Parse(m.Groups[1].Value) : -1;
                }
                return (F("level"), F("exp"), F("hp"), F("xu"), F("xuKhoa"), s);
            }
        }
    }
}
