using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Games.Controls;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Players;
using Games.Core.Skills;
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
    /// Chơi thật ở Play mode với server (PLAY_SERVER_URI): đăng ký, đăng nhập, tạo nhân vật bằng giao diện, vào bản đồ, đi
    /// trái phải bằng cần ảo, lại gần quái rồi chém, đánh bằng Tự đánh, về bản đồ. Ảnh từng bước vào PLAY_OUT.
    /// Chạy: Unity -batchmode -projectPath MIRROR -executeMethod Games.EditorTools.PlayJourney.Batch
    /// </summary>
    [InitializeOnLoad]
    public static class PlayJourney
    {
        const string Pending = "PlayJourney.Pending", Deadline = "PlayJourney.Deadline";
        static bool _running;
        static double _readyAt;
        static readonly StringBuilder Report = new StringBuilder();
        static string _out;
        static int _shot;
        static double _nextNote;

        static PlayJourney()
        {
            EditorApplication.update += Tick;
            _readyAt = EditorApplication.timeSinceStartup + 3;
        }

        public static void Batch()
        {
            SessionState.SetBool(Pending, true);
            SessionState.SetFloat(Deadline, (float)(EditorApplication.timeSinceStartup + 900));
            ProjectTools.EnsureMainScene();
            EditorSceneManager.OpenScene(ProjectTools.MainScene);
            EditorApplication.isPlaying = true;
        }

        static void Tick()
        {
            if (SessionState.GetBool(Pending, false) && EditorApplication.timeSinceStartup > SessionState.GetFloat(Deadline, float.MaxValue))
            {
                Debug.LogError("PlayJourney: hết giờ");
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

        static void Log(string s)
        {
            string line = $"[{DateTime.Now:HH:mm:ss}] {s}";
            Report.AppendLine(line);
            Debug.Log("PlayJourney " + line);
        }

        static async Task Shot(GameApp app, string name)
        {
            string file = Path.Combine(_out, $"{++_shot:00}-{name}.png");
            await UiMock.Capture(app, 2307, 1080, file);
            Log("ảnh " + file);
        }

        static async Task Until(Func<bool> done, double seconds, string what)
        {
            double end = EditorApplication.timeSinceStartup + seconds;
            while (!done())
            {
                if (EditorApplication.timeSinceStartup > end) throw new TimeoutException("Quá " + seconds + " s chờ " + what);
                await Task.Delay(100);
            }
        }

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

        static void Click(Transform root, string name) => ExecuteEvents.Execute(Get<Button>(root, name).gameObject,
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);

        static readonly MethodInfo SetStickM = typeof(GameInput).GetMethod("SetStick", BindingFlags.Static | BindingFlags.NonPublic);
        static readonly MethodInfo ButtonDownM = typeof(GameInput).GetMethod("ButtonDown", BindingFlags.Static | BindingFlags.NonPublic);
        static readonly MethodInfo ButtonUpM = typeof(GameInput).GetMethod("ButtonUp", BindingFlags.Static | BindingFlags.NonPublic);
        static void Stick(float x) => SetStickM.Invoke(null, new object[] { new Vector2(x, 0) });

        static async void Run(GameApp app)
        {
            _out = Environment.GetEnvironmentVariable("PLAY_OUT") ?? Path.GetFullPath("play-out");
            Directory.CreateDirectory(_out);
            string uri = Environment.GetEnvironmentVariable("PLAY_SERVER_URI") ?? "tcp://127.0.0.1:17999";
            bool remember = AppPrefs.Remember;
            string lastUser = AppPrefs.LastUser;
            int code = 0, corrections = 0;
            try
            {
                // Dịch vụ Online trỏ vào server thử, không ghi PlayerPrefs (dùng chung với Editor đang mở games/).
                typeof(GameApp).GetMethod("BuildServices", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(app, new object[] { new NetConfig { mode = nameof(NetMode.Online), serverUri = uri } });
                app.Show<SplashScreen>();
                await Until(() => Shown<LoginScreen>(app), 60, "màn Đăng nhập sau khi nối server");
                Log($"Đã nối {uri}");
                await Task.Delay(500);
                await Shot(app, "dang-nhap");

                string user = "p" + Guid.NewGuid().ToString("N").Substring(0, 10);
                string pass = Guid.NewGuid().ToString("N").Substring(0, 12);
                Click(app.Get<LoginScreen>().Root, "ToRegister");
                await Until(() => Shown<RegisterScreen>(app), 10, "màn Đăng ký");
                Transform reg = app.Get<RegisterScreen>().Root;
                Get<InputField>(reg, "Username").text = user;
                Get<InputField>(reg, "FullName").text = "Nguyễn Văn An";
                Get<InputField>(reg, "Password").text = pass;
                Get<InputField>(reg, "Confirm").text = pass;
                Get<InputField>(reg, "Email").text = user + "@gmail.com";
                Dropdown year = Get<Dropdown>(reg, "BirthYear");
                int y2000 = year.options.FindIndex(o => o.text == "2000");
                year.value = y2000 >= 0 ? y2000 : Math.Min(20, year.options.Count - 1);
                Get<Toggle>(reg, "Agree").isOn = true;
                await Task.Delay(300);
                await Shot(app, "dang-ky");
                Click(reg, "Register");
                await Until(() => Shown<LoginScreen>(app), 20, "về màn Đăng nhập sau khi đăng ký");
                await Task.Delay(400);
                await Shot(app, "dang-ky-xong");
                Log("Đăng ký " + user);

                Transform login = app.Get<LoginScreen>().Root;
                Get<InputField>(login, "Password").text = pass;
                Get<Toggle>(login, "Remember").isOn = false;
                Click(login, "Login");
                await Until(() => Shown<CharacterCreateScreen>(app), 30, "màn Tạo nhân vật");
                await Task.Delay(800);
                await Shot(app, "tao-nhan-vat");

                Transform create = app.Get<CharacterCreateScreen>().Root;
                string name = "Thử " + user.Substring(1, 5).ToUpperInvariant();
                Get<InputField>(create, "Name").text = name;
                Click(create, "Enter");
                await Until(() => Shown<WorldScreen>(app) && app.Get<WorldScreen>().View?.Body != null, 30, "vào bản đồ");
                WorldScreen world = app.Get<WorldScreen>();
                app.Services.World.PositionCorrected += (x, y) =>
                {
                    corrections++;
                    Log($"SERVER KÉO VỀ ({x}, {y})");
                };
                Log($"Tạo {name}, vào bản đồ {world.View.Map.id}, gói Map ({world.View.Map.x}, {world.View.Map.y}) góc trên-trái");
                await Task.Delay(2500);
                PlatformBody b = world.View.Body;
                Log($"Sau 2,5 s: chân ({b.X}, {b.Y}) client = ({b.X / 1.5f:0}, {b.Y / 1.5f:0}) server, {b.State}");
                if (b.Y > 1008 + 1) Log("LỖI: nhân vật rơi xuống dưới sàn chỗ xuất hiện (672 server)");
                await Shot(app, "vao-ban-do");
                Button close = app.GetComponentsInChildren<Button>().FirstOrDefault(x => x.gameObject.activeInHierarchy &&
                    x.GetComponentsInChildren<Text>().Any(t => t.text == "Đóng"));
                if (close != null)
                {
                    ExecuteEvents.Execute(close.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
                    Log("Bấm Đóng hộp thông báo");
                    await Task.Delay(500);
                }

                // Đi phải rồi đi trái bằng cần ảo (qua mép bục), như người chơi giữ cần.
                foreach ((float dir, int ms, string shot) in new[] { (1f, 5000, "di-phai"), (-1f, 3000, "di-trai"), (1f, 9000, "di-phai-xa") })
                {
                    Stick(dir);
                    await Task.Delay(ms);
                    Stick(0);
                    await Task.Delay(900);
                    Log($"{shot}: chân ({b.X / 1.5f:0}, {b.Y / 1.5f:0}) server, {b.State}, server kéo về {corrections} lần");
                    await Shot(app, shot);
                }

                await Grind(app, world);
                Log($"Server kéo về {corrections} lần cả lượt");
                if (corrections > 0) code = 1;
            }
            catch (Exception ex)
            {
                code = 1;
                Log("LỖI: " + ex.Message);
                Debug.LogException(ex);
                try { await Shot(app, "loi"); } catch { }
            }
            finally
            {
                Stick(0);
                AppPrefs.Remember = remember;
                AppPrefs.LastUser = lastUser;
                File.WriteAllText(Path.Combine(_out, "play.txt"), Report.ToString());
                Debug.Log("PlayJourney\n" + Report);
                _running = false;
                if (Application.isBatchMode) EditorApplication.Exit(code);
            }
        }

        static readonly BindingFlags Priv = BindingFlags.Instance | BindingFlags.NonPublic;
        static void Tap(GameObject g) => ExecuteEvents.ExecuteHierarchy(g, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);

        static Transform Active(Transform root, string name, bool button = false) => root == null ? null : root.GetComponentsInChildren<Transform>(false)
            .FirstOrDefault(c => c.name == name && (!button || c.GetComponent<Button>() != null));

        // Hộp thông báo / hộp thưởng sau trận có nút "Đóng": bấm như người chơi.
        static async Task<bool> CloseNotice(GameApp app)
        {
            Button close = app.GetComponentsInChildren<Button>().FirstOrDefault(x => x.gameObject.activeInHierarchy && x.interactable &&
                x.GetComponentsInChildren<Text>().Any(t => t.text == "Đóng"));
            if (close == null) return false;
            Tap(close.gameObject);
            Log("Bấm Đóng hộp thông báo");
            await Task.Delay(600);
            return true;
        }

        static string Status(GameApp app, WorldScreen world)
        {
            HudState s = world.Hud.State;
            return $"cấp {app.Character?.level}, EXP {s.Character.ExpPercent:0.0}%, HP {s.Character.Hp}/{s.Character.MaxHp}, Xu {s.Money.Xu}, Xu khóa {s.Money.XuLock}, tiềm năng {s.Character.Potential}, điểm kỹ năng {s.Character.SkillPoints}, " +
                $"chỉ số [{string.Join(",", s.Character.Attributes)}]";
        }

        static string GroundText(GameApp app)
        {
            RemotePlayers p = app.Services.Players;
            if (p == null) return "không có dịch vụ đồ trên đất";
            return p.Ground.Count == 0 ? "trên đất 0 món" : $"trên đất {p.Ground.Count} món: " + string.Join(", ", p.Ground.Values.Select(g => $"{g.Name} x{g.Quantity}"));
        }

        // Đánh nhiều trận như người chơi: trước mỗi trận cộng điểm tiềm năng / nâng kỹ năng bằng bảng Bản thân, sau trận ghi cấp, EXP, đồ rơi.
        static async Task Grind(GameApp app, WorldScreen world)
        {
            int startLevel = app.Character?.level ?? 0;
            Log($"Bắt đầu đánh: {Status(app, world)}");
            double end = EditorApplication.timeSinceStartup + 14 * 60;
            for (int fight = 1; fight <= 20 && EditorApplication.timeSinceStartup < end; fight++)
            {
                while (await CloseNotice(app) || await Guide(app, world)) { }
                await SpendPoints(app, world);
                int lv = app.Character?.level ?? 0;
                int groundBefore = app.Services.Players?.Ground.Count ?? 0;
                await Fight(app, world, fight == 1 || fight % 4 == 0);
                await Task.Delay(800);
                int nowLv = app.Character?.level ?? 0;
                Log($"Sau trận {fight}: {Status(app, world)}; {GroundText(app)} (trước trận {groundBefore})");
                if (nowLv > lv) { Log($"LÊN CẤP {lv} → {nowLv}"); await Shot(app, $"len-cap-{nowLv}"); }
                if (nowLv >= startLevel + 4 && _skillUps > 0 && fight >= 8) break;
            }
            while (await CloseNotice(app) || await Guide(app, world)) { }
            await SpendPoints(app, world);
            Log($"Kết thúc: {Status(app, world)}; đã cộng tiềm năng {_potUps} lần, nâng kỹ năng {_skillUps} lần");
        }

        static int _potUps, _skillUps;

        // Mở Bản thân bằng khung nhân vật, thẻ Chỉ số: "+" của chỉ số chính rồi "Cộng +1" tới hết điểm; thẻ Kỹ năng: chọn từng ô, "Nâng cấp"
        // nếu bấm được. Mỗi bước kiểm tra số server trả về.
        static async Task SpendPoints(GameApp app, WorldScreen world)
        {
            WorldHud hud = world.Hud;
            HudState s = hud.State;
            if (s.Character.Potential <= 0 && s.Character.SkillPoints <= 0) return;
            Stick(0);
            var windows = (HudWindows)typeof(WorldHud).GetField("_windows", Priv).GetValue(hud);
            var info = (HudInfo)typeof(WorldHud).GetField("_info", Priv).GetValue(hud);
            if (windows.Current != "Self")
            {
                Transform tap = Active(info.Root, "Tap");
                if (tap == null) { Log("Không thấy nút khung nhân vật"); return; }
                Tap(tap.gameObject);
                await Task.Delay(800);
                if (windows.Current != "Self") { Log($"Bấm khung nhân vật không mở Bản thân (đang mở {windows.Current ?? "không"})"); return; }
            }
            if (s.Character.Potential > 0)
            {
                Transform tab = Active(windows.CurrentRoot, "Chỉ số", true);
                if (tab != null) { Tap(tab.gameObject); await Task.Delay(600); }
                int main = AttributeRules.Main(app.Character != null ? app.Character.element : AttributeSpec.None);
                string stat = main >= 0 ? AttributeSpec.Names[main] : AttributeSpec.Names[0];
                Transform plus = Active(windows.CurrentRoot, stat + " Plus");
                if (plus == null) Log($"Không thấy nút + của {stat}");
                else
                {
                    int before = s.Character.Potential, statBefore = s.Character.Attributes[AttributeSpec.Names.IndexOf(stat)];
                    Tap(plus.gameObject);
                    await Task.Delay(600);
                    await Shot(app, "cong-diem");
                    for (int i = 0; i < 40 && s.Character.Potential > 0; i++)
                    {
                        Transform one = windows.CurrentRoot.Find("AddPoint/Frame/" + AttributeSpec.AddOne);
                        if (one == null) { Log("Không thấy nút Cộng +1"); break; }
                        int p = s.Character.Potential;
                        Tap(one.gameObject);
                        double until = EditorApplication.timeSinceStartup + 3;
                        while (s.Character.Potential == p && EditorApplication.timeSinceStartup < until) await Task.Delay(100);
                        if (s.Character.Potential == p) { Log("Bấm Cộng +1 mà server không trừ điểm"); break; }
                    }
                    _potUps++;
                    Log($"Cộng tiềm năng vào {stat}: điểm {before} → {s.Character.Potential}, {stat} {statBefore} → {s.Character.Attributes[AttributeSpec.Names.IndexOf(stat)]}");
                    Transform close = windows.CurrentRoot != null ? windows.CurrentRoot.Find("AddPoint/Frame/Close") : null;
                    if (close != null) { Tap(close.gameObject); await Task.Delay(500); }
                }
            }
            if (s.Character.SkillPoints > 0 && windows.Current == "Self")
            {
                Transform tab = Active(windows.CurrentRoot, "Kỹ năng", true);
                if (tab != null) { Tap(tab.gameObject); await Task.Delay(700); }
                var icons = windows.CurrentRoot.GetComponentsInChildren<Transform>(false).Where(c => c.name.StartsWith("Icon ")).Select(c => c.name).Distinct().ToList();
                bool done = false;
                foreach (string iconName in icons)
                {
                    if (s.Character.SkillPoints <= 0 || windows.Current != "Self") break;
                    Transform icon = Active(windows.CurrentRoot, iconName);
                    if (icon == null) continue;
                    Tap(icon.gameObject);
                    await Task.Delay(400);
                    Transform up = Active(windows.CurrentRoot, SkillTreeSpec.Detail.Upgrade, true);
                    if (up == null || !up.GetComponent<Button>().interactable) continue;
                    int p = s.Character.SkillPoints;
                    Tap(up.gameObject);
                    double until = EditorApplication.timeSinceStartup + 3;
                    while (s.Character.SkillPoints == p && EditorApplication.timeSinceStartup < until) await Task.Delay(100);
                    Log($"Nâng kỹ năng ô {iconName}: điểm kỹ năng {p} → {s.Character.SkillPoints}");
                    if (s.Character.SkillPoints != p) { _skillUps++; if (!done) await Shot(app, "nang-ky-nang"); done = true; }
                }
                if (!done) Log($"Có {s.Character.SkillPoints} điểm kỹ năng nhưng không ô nào bấm Nâng cấp được ({icons.Count} ô)");
            }
            Transform x = windows.CurrentRoot != null ? windows.CurrentRoot.GetComponentsInChildren<Button>(false)
                .FirstOrDefault(c => c.interactable && c.name.IndexOf("close", StringComparison.OrdinalIgnoreCase) >= 0)?.transform : null;
            if (x != null) Tap(x.gameObject); else if (windows.Current != null) windows.Close();
            await Task.Delay(600);
        }

        static float _lastX;
        static int _stuck;

        // Hướng dẫn tân thủ đang hiện: bấm Tiếp tục, hay chạm vào chỗ sáng (nút trên cùng chứa tâm đích), như người chơi. Trả true khi
        // đã bấm.
        static async Task<bool> Guide(GameApp app, WorldScreen world)
        {
            WorldHud hud = world.Hud;
            HudGuideOverlay g = hud.GuideOverlay;
            if (g == null || !g.Visible)
            {
                // Bảng HUD còn mở (Cẩm nang, Bản thân… sau bước hướng dẫn): bấm nút đóng của bảng như người chơi.
                var windows = (HudWindows)typeof(WorldHud).GetField("_windows", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hud);
                string open = windows.Current;
                if (open == null) return false;
                Stick(0);
                Button x = windows.CurrentRoot.GetComponentsInChildren<Button>(false)
                    .FirstOrDefault(c => c.interactable && c.name.IndexOf("close", StringComparison.OrdinalIgnoreCase) >= 0);
                if (x != null) ExecuteEvents.Execute(x.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
                else windows.Close();
                Log($"Đóng bảng {open} (còn mở: {windows.Current ?? "không"}) bằng {(x != null ? x.name : "Close()")}");
                await Task.Delay(800);
                return true;
            }
            Stick(0);
            var overlay = (RectTransform)typeof(HudGuideOverlay).GetField("_root", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(g);
            GameObject hit;
            if (g.Mode == 1) hit = Deep(overlay, "Continue").gameObject;
            else
            {
                var root = (RectTransform)overlay.parent;
                Rect t = g.Target, r = root.rect;
                Vector3 w = root.TransformPoint(new Vector3(r.xMin + t.center.x * HudStageSpec.Scale, r.yMax - t.center.y * HudStageSpec.Scale));
                hit = null;
                foreach (Transform c in world.Root.GetComponentsInChildren<Transform>(false))
                {
                    if (c.IsChildOf(overlay) || !(c is RectTransform rt) || c.GetComponent<IPointerClickHandler>() == null && c.GetComponent<IPointerDownHandler>() == null) continue;
                    if (c.GetComponent<Selectable>() is Selectable sel && !sel.interactable) continue;
                    if (rt.rect.Contains(rt.InverseTransformPoint(w))) hit = c.gameObject;
                }
                if (hit == null)
                {
                    Log($"Hướng dẫn {hud.GuideStep}: không thấy nút ở đích {t}");
                    await Task.Delay(500);
                    return true;
                }
            }
            Log($"Hướng dẫn {hud.GuideStep} ({g.Caption.Replace('\n', ' ')}): bấm {hit.name}");
            var press = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            if (ExecuteEvents.ExecuteHierarchy(hit, press, ExecuteEvents.pointerClickHandler) == null)
                ExecuteEvents.ExecuteHierarchy(hit, press, ExecuteEvents.pointerDownHandler);
            await Task.Delay(800);
            if (++_guideTaps % 3 == 0) await Shot(app, "huong-dan-" + _guideTaps);
            return true;
        }

        static int _guideTaps;

        // Lại gần con quái cùng tầng gần nhất bằng cần ảo, chém, bật Tự đánh, chờ về bản đồ.
        static async Task Fight(GameApp app, WorldScreen world, bool shots = true)
        {
            double end = EditorApplication.timeSinceStartup + 90;
            while (!Shown<BattleScreen>(app))
            {
                if (EditorApplication.timeSinceStartup > end) throw new TimeoutException("Không vào được trận trong 90 s");
                PlatformBody b = world.View.Body;
                var mobs = world.View.Entities.Mobs.Where(m => m.Node.gameObject.activeSelf).Select(m => m.Walker).ToList();
                float left = b.X - PhysicsSpec.Width / 2, top = b.Y - PhysicsSpec.Height;
                MobWalker near = mobs.Where(m => Math.Abs(m.Y + m.Height - b.Y) < 40).OrderBy(m => Math.Abs(m.X + m.Width / 2f - b.X)).FirstOrDefault();
                if (await CloseNotice(app)) continue;
                if (near == null)
                {
                    Log("Không có quái cùng tầng; đi phải tìm");
                    Stick(1);
                    await Task.Delay(1500);
                    continue;
                }
                float dx = near.X + near.Width / 2f - b.X;
                if (await Guide(app, world)) continue;
                if (EditorApplication.timeSinceStartup > _nextNote)
                {
                    _nextNote = EditorApplication.timeSinceStartup + 5;
                    Log($"Tìm quái: chân ({b.X:0},{b.Y:0}) {b.State}; quái cùng tầng gần nhất ({near.X},{near.Y}) dx {dx:0}; {mobs.Count} quái");
                }
                if (Math.Abs(dx) > 45)
                {
                    Stick(Math.Sign(dx));
                    await Task.Delay(120);
                    // Giữ cần mà không nhích (vướng bậc đất cao): nhảy, như người chơi.
                    if (Math.Abs(b.X - _lastX) < 1 && b.State != MoveState.Jump && b.State != MoveState.Fall)
                    {
                        if (++_stuck >= 5)
                        {
                            _stuck = 0;
                            Log($"Kẹt ở ({b.X / 1.5f:0}, {b.Y / 1.5f:0}) server: nhảy");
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
                Log($"Chém: chân ({b.X:0},{b.Y:0}) {b.State} phải={b.FacingRight}, quái hộp ({near.X},{near.Y},{near.Width}x{near.Height}), dx {dx:0}");
                ButtonDownM.Invoke(null, new object[] { GameAction.Attack });
                await Task.Delay(80);
                ButtonUpM.Invoke(null, new object[] { GameAction.Attack });
                await Task.Delay(1200);
                Log($"  sau chém: {b.State}, Fighting {world.View.Fighting}, màn trận {Shown<BattleScreen>(app)}");
            }
            Stick(0);
            Log("Vào trận");
            await Task.Delay(2500);
            if (shots) await Shot(app, "tran-dau");
            BattleScreen battle = app.Get<BattleScreen>();
            object controller = typeof(BattleScreen).GetProperty("Controller", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(battle);
            controller.GetType().GetMethod("SetAuto").Invoke(controller, new object[] { true });
            Log("Bật Tự đánh");
            await Task.Delay(8000);
            if (shots) await Shot(app, "tran-dau-tu-danh");
            await Until(() => Shown<WorldScreen>(app), 300, "hết trận, về bản đồ");
            await Task.Delay(1500);
            if (shots) await Shot(app, "het-tran");
            await Task.Delay(1500);
            PlatformBody hero = world.View.Body;
            Log($"Về bản đồ: chân ({hero.X / 1.5f:0}, {hero.Y / 1.5f:0}) server, {hero.State}; cấp {app.Character?.level}");
            if (shots) await Shot(app, "ve-ban-do");
        }
    }
}
