using System;
using System.Threading.Tasks;
using Games.Core.Net;
using UnityEditor;
using UnityEngine;

namespace Games.EditorTools
{
    /// <summary>
    /// Menu Games › Mạng (games/README.md mục "Kết nối server"): chọn chế độ cho lần bấm Play tiếp theo (Offline với dữ
    /// liệu giả, hay Online tới server Local / Dev / URI tuỳ ý) và kết nối thử server (Hello → Welcome, Ping → Pong).
    /// Lựa chọn lưu trong PlayerPrefs, dùng chung cho Editor; không ảnh hưởng bản build.
    /// </summary>
    public static class NetTools
    {
        const string Root = "Games/Mạng/";
        const string OfflineItem = Root + "Offline (dữ liệu giả, không cần server)";
        const string LocalItem = Root + "Online: server Local (tcp://127.0.0.1:7777)";
        const string DevItem = Root + "Online: server Dev";
        const string CustomItem = Root + "Online: URI khác…";
        const string ProbeItem = Root + "Kết nối thử server";

        [MenuItem(OfflineItem, false, 300)]
        static void UseOffline() => Set(NetMode.Offline, null);

        [MenuItem(LocalItem, false, 301)]
        static void UseLocal() => Set(NetMode.Online, ServerUri.Local);

        [MenuItem(DevItem, false, 302)]
        static void UseDev() => Set(NetMode.Online, NetConfig.DevUri);

        [MenuItem(CustomItem, false, 303)]
        static void UseCustom()
        {
            string current = NetConfig.Load().serverUri;
            string uri = EditorInputDialog.Ask("URI server", "Ví dụ tcp://127.0.0.1:7777", current);
            if (uri == null) return;
            if (!ServerUri.TryParse(uri, out ServerUri parsed, out string error))
            {
                EditorUtility.DisplayDialog("URI server", error, "OK");
                return;
            }
            Set(NetMode.Online, parsed.ToString());
        }

        [MenuItem(OfflineItem, true)]
        static bool CheckOffline() => Check(OfflineItem, NetConfig.Load().Mode == NetMode.Offline);

        [MenuItem(LocalItem, true)]
        static bool CheckLocal() => Check(LocalItem, IsOnline(ServerUri.Local));

        [MenuItem(DevItem, true)]
        static bool CheckDev() => Check(DevItem, IsOnline(NetConfig.DevUri));

        [MenuItem(ProbeItem, false, 320)]
        static async void Probe()
        {
            ServerUri uri = NetConfig.Load().Uri;
            string result = await ProbeAsync(uri);
            Debug.Log(result);
            EditorUtility.DisplayDialog("Kết nối thử server", result, "OK");
        }

        /// <summary>Hello → Welcome rồi Ping → Pong, trả một dòng kết quả (dùng cả cho batchmode).</summary>
        public static async Task<string> ProbeAsync(ServerUri uri)
        {
            using (var conn = new GameConnection())
            {
                try
                {
                    DateTime start = DateTime.UtcNow;
                    await conn.ConnectAsync(uri, TimeSpan.FromSeconds(8));
                    double hello = (DateTime.UtcNow - start).TotalMilliseconds;
                    start = DateTime.UtcNow;
                    uint nonce = conn.Ping();
                    Frame pong = await conn.WaitForAsync(Opcodes.S2C.Pong, TimeSpan.FromSeconds(5));
                    double rtt = (DateTime.UtcNow - start).TotalMilliseconds;
                    bool same = SessionMessages.Pong(pong.Payload) == nonce;
                    return $"{uri}: OK. Server \"{conn.ServerName}\", giao thức {conn.ServerVersion}; bắt tay {hello:0} ms, " +
                           $"Ping {rtt:0} ms{(same ? "" : " (Pong sai số)")}";
                }
                catch (Exception e)
                {
                    return $"{uri}: lỗi. {conn.CloseReason ?? e.Message}";
                }
            }
        }

        /// <summary>
        /// Kết nối thử từ dòng lệnh: <c>Unity -batchmode -quit -projectPath games -executeMethod
        /// Games.EditorTools.NetTools.ProbeBatch -serverUri tcp://127.0.0.1:7777</c>. Lỗi thì thoát mã 1.
        /// </summary>
        public static void ProbeBatch()
        {
            string text = CiBuild.ParseArgs(Environment.GetCommandLineArgs()).TryGetValue("serverUri", out string v) ? v : ServerUri.Local;
            ServerUri uri = ServerUri.Parse(text);
            // Chạy ngoài luồng chính: chờ đồng bộ trên luồng chính thì tiếp nối của await không bao giờ chạy.
            string result = Task.Run(() => ProbeAsync(uri)).GetAwaiter().GetResult();
            Debug.Log(result);
            EditorApplication.Exit(result.Contains(": OK.") ? 0 : 1);
        }

        [MenuItem("Games/Mạng/Qua cổng gần nhất (đang chơi Online)", false, 40)]
        static void UsePortal()
        {
            GameApp app = Application.isPlaying ? UnityEngine.Object.FindObjectOfType<GameApp>() : null;
            if (app == null || app.Services.World == null)
            {
                Debug.LogWarning("Chỉ dùng khi đang Play ở chế độ Online và đã vào bản đồ");
                return;
            }
            string name = app.Get<Games.UI.Screens.WorldScreen>().UseNearestPortal();
            Debug.Log(name != null ? $"Đã gửi UsePortal: {name}" : "Không gửi được UsePortal (chưa vào bản đồ, bản đồ không có cổng hay mất kết nối)");
        }

        [MenuItem("Games/Mạng/Qua cổng gần nhất (đang chơi Online)", true)]
        static bool CanUsePortal() => Application.isPlaying;

        // Game gốc kết bạn từ menu ô mục tiêu ("Kết bạn", c2s/1197); bản làm lại chưa có menu đó.
        [MenuItem("Games/Mạng/Kết bạn với người gần nhất (đang chơi Online)", false, 41)]
        static void AddNearestFriend()
        {
            GameApp app = Application.isPlaying ? UnityEngine.Object.FindObjectOfType<GameApp>() : null;
            if (app == null || app.Services.Friends == null)
            {
                Debug.LogWarning("Chỉ dùng khi đang Play ở chế độ Online và đã vào bản đồ");
                return;
            }
            string name = app.Get<Games.UI.Screens.WorldScreen>().AddNearestPlayerAsFriend();
            Debug.Log(name != null ? $"Đã gửi FriendAdd: {name}" : "Không gửi được FriendAdd (không có ai trong khu hay mất kết nối)");
        }

        [MenuItem("Games/Mạng/Kết bạn với người gần nhất (đang chơi Online)", true)]
        static bool CanAddNearestFriend() => Application.isPlaying;

        static void Set(NetMode mode, string uri)
        {
            NetConfig.SaveOverride(mode, uri);
            GameApp app = Application.isPlaying ? UnityEngine.Object.FindObjectOfType<GameApp>() : null;
            if (app != null)
            {
                app.SwitchNet(mode, uri);
                Debug.Log($"Đã đổi chế độ khi đang chạy: {app.Services.Net}");
                return;
            }
            Debug.Log($"Chế độ cho lần Play tiếp theo: {NetConfig.Load()}");
        }

        static bool IsOnline(string uri)
        {
            NetConfig cfg = NetConfig.Load();
            return cfg.Mode == NetMode.Online && cfg.Uri.ToString() == ServerUri.Parse(uri).ToString();
        }

        static bool Check(string item, bool on)
        {
            Menu.SetChecked(item, on);
            return true;
        }

        /// <summary>Hộp nhập một dòng (Unity không có sẵn).</summary>
        sealed class EditorInputDialog : EditorWindow
        {
            string _text;
            string _hint;
            bool _done;
            bool _ok;

            public static string Ask(string title, string hint, string value)
            {
                var w = CreateInstance<EditorInputDialog>();
                w.titleContent = new GUIContent(title);
                w._hint = hint;
                w._text = value;
                w.minSize = w.maxSize = new Vector2(420, 90);
                w.ShowModalUtility();
                return w._ok ? w._text : null;
            }

            void OnGUI()
            {
                EditorGUILayout.LabelField(_hint);
                _text = EditorGUILayout.TextField(_text);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("OK") || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return))
                {
                    _ok = true;
                    _done = true;
                }
                if (GUILayout.Button("Huỷ")) _done = true;
                GUILayout.EndHorizontal();
                if (_done) Close();
            }
        }
    }
}
