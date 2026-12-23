#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR && !CLLT_MOCK
#define CRASHLYTICS
#endif
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.Profiling;
#if CRASHLYTICS
using Firebase;
using Firebase.Crashlytics;
using Firebase.Extensions;
#endif

namespace Games
{
    /// <summary>
    /// Báo crash về Firebase Crashlytics (games/README.md mục "Báo crash"). Chỉ bản thường trên Android/iOS gửi; Editor,
    /// bản Dev (<c>CLLT_MOCK</c>) và bản PC không gửi, các hàm ở đây thành rỗng.
    /// Crash native và lỗi C# không bắt (exception) Crashlytics tự gửi; ở đây chỉ gắn ngữ cảnh (nhân vật, server, đời dữ
    /// liệu tải sau) và ghi thêm dòng log, lỗi tự báo. Gọi trước khi Firebase sẵn sàng thì giữ lại, sẵn sàng mới gửi.
    /// </summary>
    public static class CrashReports
    {
        static readonly Dictionary<string, string> Keys = new Dictionary<string, string>();
        static readonly List<string> Lines = new List<string>();
        static string _user;
        static bool _ready;
        static string _step;
        static int _lowMemory;
        static float _stepAt;
        static bool _foreground = true;
        static long _peak;

        /// <summary>Lưu lại bước + bộ nhớ mỗi chừng này giây khi ở tiền cảnh, để bước cuối có số đo sát lúc app bị tắt.</summary>
        const float SampleSeconds = 5f;

        /// <summary>Bật Crashlytics: gọi một lần lúc mở game (<see cref="GameApp"/>).</summary>
        public static void Init(NetConfig net)
        {
#if CRASHLYTICS
            string abrupt = PlayerPrefs.GetString(AppSpec.Prefs.LastStep, "");
#endif
            Application.lowMemory += OnLowMemory;
            Application.quitting += OnQuit;
#if CRASHLYTICS
            if (UnityEngine.Object.FindObjectOfType<Sampler>() == null)
            {
                var sampler = new GameObject("CrashReports") { hideFlags = HideFlags.HideInHierarchy };
                UnityEngine.Object.DontDestroyOnLoad(sampler);
                sampler.AddComponent<Sampler>();
            }
#endif
            Step("app start");
            SetKey("build", Build);
            SetKey("flavor", net.flavor);
            SetKey("server", net.Mode == NetMode.Online ? net.Uri.ToString() : "offline");
            SetKey("content", Games.UI.Specs.ContentSpec.Generation);
#if CRASHLYTICS
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.Result != DependencyStatus.Available)
                {
                    Debug.LogWarning($"CrashReports: Firebase không dùng được ({(task.IsFaulted ? task.Exception?.GetBaseException().Message : task.Result.ToString())})");
                    return;
                }
                _ready = true;
                foreach (KeyValuePair<string, string> k in Keys) Crashlytics.SetCustomKey(k.Key, k.Value);
                if (_user != null) Crashlytics.SetUserId(_user);
                foreach (string line in Lines) Crashlytics.Log(line);
                Lines.Clear();
                if (abrupt.Length > 0)
                {
                    // Khoá "build"/"step" của lỗi này là của lần chạy này; lần chạy bị tắt ghi trong lời lỗi (build x).
                    Crashlytics.SetCustomKey("abrupt_previous", abrupt);
                    Crashlytics.LogException(new AbruptExitException(abrupt));
                }
                Debug.Log("CrashReports: Crashlytics sẵn sàng");
                TestFromIntent();
            });
#endif
        }

        /// <summary>
        /// Bước đang làm ở tiền cảnh (bấm Đăng nhập, nạp bộ ảnh, dựng bản đồ…): thành dòng log và khoá <c>step</c> của báo cáo
        /// kế tiếp, và lưu xuống máy. App bị tắt khi đang ở tiền cảnh (văng native, iOS giết vì thiếu bộ nhớ hay treo, loại
        /// Crashlytics không bắt được) thì lần mở sau gửi một lỗi non-fatal <see cref="AbruptExitException"/> kèm bước cuối.
        /// </summary>
        public static void Step(string step)
        {
            if (step != _step) _stepAt = Time.realtimeSinceStartup;
            _step = step;
            string line = StepLine();
            Log("Step: " + line);
            SetKey("step", step);
            SaveStep(line);
        }

        /// <summary>Chỉ lưu khi ở tiền cảnh: bị tắt lúc ở nền (iOS dọn app nền) không phải văng.</summary>
        static void SaveStep(string line)
        {
            if (!_foreground) return;
#if CRASHLYTICS
            PlayerPrefs.SetString(AppSpec.Prefs.LastStep, line);
            PlayerPrefs.Save();
#endif
        }

        /// <summary>
        /// Mỗi <see cref="SampleSeconds"/> giây ở tiền cảnh: ghi đè bước đã lưu bằng số đo mới (không thêm dòng log). App bị
        /// iOS giết vì thiếu bộ nhớ thì bước cuối mang bộ nhớ lúc gần nhất; luồng chính treo (iOS giết vì treo) thì giây
        /// "alive" dừng ở lúc bắt đầu treo.
        /// </summary>
        static void Sample()
        {
            if (!_foreground || _step == null) return;
            string line = StepLine();
            SetKey("memory", line.Substring(line.IndexOf('|') + 2));
            SaveStep(line);
        }

        sealed class Sampler : MonoBehaviour
        {
            float _next;

            void Update()
            {
                if (Time.realtimeSinceStartup < _next) return;
                _next = Time.realtimeSinceStartup + SampleSeconds;
                Sample();
            }
        }

        /// <summary>App vào nền (người chơi ẩn app, tắt màn hình): bị tắt sau đó không phải văng, xoá bước đã lưu.</summary>
        public static void Background()
        {
            Log("Step: app to background");
            _foreground = false;
#if CRASHLYTICS
            PlayerPrefs.DeleteKey(AppSpec.Prefs.LastStep);
            PlayerPrefs.Save();
#endif
        }

        /// <summary>Thoát game bình thường (nút Thoát, đổi dọc/ngang, bắt cập nhật): iOS không gọi OnApplicationPause trước
        /// Application.Quit, nên xoá bước đã lưu ở đây, không thì lần mở sau báo nhầm là văng.</summary>
        static void OnQuit()
        {
            Log("Step: app quit");
            _foreground = false;
#if CRASHLYTICS
            PlayerPrefs.DeleteKey(AppSpec.Prefs.LastStep);
            PlayerPrefs.Save();
#endif
        }

        /// <summary>App quay lại tiền cảnh: lưu lại bước đang làm dở.</summary>
        public static void Foreground()
        {
            Log("Step: app back to foreground");
            _foreground = true;
            if (_step != null) Step(_step);
        }

        /// <summary>
        /// Một dòng bước: <c>bước | build 1.0.0 (8), alive 42 s, step 3 s | app 1530 MB (peak 1610), free 210 MB, Unity 177 MB /
        /// device 3758 MB, low-memory warnings 2</c>. "app" là bộ nhớ thật của cả tiến trình (iOS: phys_footprint, con số iOS
        /// xét để giết app; Android: VmRSS), "free" là phần còn lại trước khi iOS giết (iOS 13+); "Unity" (Profiler) không
        /// đếm ảnh GPU nên thấp hơn nhiều. Số nào không đo được thì bỏ.
        /// </summary>
        static string StepLine()
        {
            float now = Time.realtimeSinceStartup;
            long unity = Profiler.GetTotalReservedMemoryLong() / Mb;
            long app = AppMemory();
            if (app > _peak) _peak = app;
            long free = FreeMemory();
            string appText = app > 0 ? $"app {app / Mb} MB (peak {_peak / Mb}), " : "";
            string freeText = free >= 0 ? $"free {free / Mb} MB, " : "";
            string low = _lowMemory > 0 ? $", low-memory warnings {_lowMemory}" : "";
            return $"{_step} | build {Build}, alive {now:0} s, step {now - _stepAt:0} s | {appText}{freeText}Unity {unity} MB / device {SystemInfo.systemMemorySize} MB{low}";
        }

        const long Mb = 1024 * 1024;

        static string _build;

        /// <summary>Bản đang chạy: Android versionName (0.1.108), iOS "1.0.0 (8)" với số build CFBundleVersion.</summary>
        static string Build
        {
            get
            {
                if (_build != null) return _build;
#if UNITY_IOS && !UNITY_EDITOR
                string number = "";
                try { number = GamesCrash_BuildNumber(); } catch (Exception) { }
                _build = number.Length > 0 ? $"{Application.version} ({number})" : Application.version;
#else
                _build = Application.version;
#endif
                return _build;
            }
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern string GamesCrash_BuildNumber();
        [DllImport("__Internal")] static extern long GamesCrash_Footprint();
        [DllImport("__Internal")] static extern long GamesCrash_Available();

        static long AppMemory() { try { return GamesCrash_Footprint(); } catch (Exception) { return -1; } }
        static long FreeMemory() { try { return GamesCrash_Available(); } catch (Exception) { return -1; } }
#elif UNITY_ANDROID && !UNITY_EDITOR
        static long AppMemory()
        {
            try
            {
                foreach (string line in File.ReadLines("/proc/self/status"))
                {
                    if (!line.StartsWith("VmRSS:", StringComparison.Ordinal)) continue;
                    string[] parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    return parts.Length >= 2 && long.TryParse(parts[1], out long kb) ? kb * 1024 : -1;
                }
            }
            catch (Exception) { }
            return -1;
        }

        static long FreeMemory() => -1;
#else
        static long AppMemory() => -1;
        static long FreeMemory() => -1;
#endif

        static void OnLowMemory()
        {
            _lowMemory++;
            SetKey("low_memory", _lowMemory.ToString());
            if (_step != null) Step(_step);
        }

        /// <summary>Lần chạy trước bị tắt khi đang ở tiền cảnh; lời là bước cuối đã lưu (<see cref="Step"/>).</summary>
        sealed class AbruptExitException : Exception
        {
            public AbruptExitException(string lastStep) : base("Previous run ended abruptly (foreground) at step: " + lastStep) { }
        }

        /// <summary>Ngữ cảnh đi kèm mọi báo cáo sau đó (giá trị mới thay giá trị cũ).</summary>
        public static void SetKey(string key, string value)
        {
            value ??= "";
            Keys[key] = value;
#if CRASHLYTICS
            if (_ready) Crashlytics.SetCustomKey(key, value);
#endif
        }

        /// <summary>Nhân vật đang chơi (tên nhân vật, <c>null</c> khi về màn đăng nhập).</summary>
        public static void SetCharacter(Games.Core.Common.CharacterRecord character)
        {
            _user = character?.name ?? "";
            SetKey("level", character != null ? character.level.ToString() : "");
#if CRASHLYTICS
            if (_ready) Crashlytics.SetUserId(_user);
#endif
        }

        /// <summary>Dòng log đi kèm báo cáo crash kế tiếp (không tự gửi).</summary>
        public static void Log(string message)
        {
#if CRASHLYTICS
            if (_ready) Crashlytics.Log(message);
            else if (Lines.Count < 64) Lines.Add(message);
#endif
        }

        /// <summary>Báo một lỗi đã bắt được (non-fatal), ví dụ gói dữ liệu hỏng.</summary>
        public static void Report(Exception e)
        {
#if CRASHLYTICS
            if (_ready) Crashlytics.LogException(e);
            else Log(e.ToString());
#endif
        }

#if CRASHLYTICS && UNITY_ANDROID
        /// <summary>
        /// Thử đường gửi mà không làm game crash: mở bằng
        /// <c>adb shell am start -n &lt;gói&gt;/com.unity3d.player.UnityPlayerActivity --es crashlytics_test 1</c> thì gửi
        /// một lỗi non-fatal "Crashlytics test" (Firebase console › Crashlytics thấy sau vài phút).
        /// </summary>
        static void TestFromIntent()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaObject intent = activity?.Call<AndroidJavaObject>("getIntent");
                if (intent?.Call<string>("getStringExtra", "crashlytics_test") == null) return;
                Crashlytics.LogException(new Exception("Crashlytics test (adb --es crashlytics_test)"));
                Debug.Log("CrashReports: đã gửi lỗi thử");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"CrashReports: không đọc được intent ({e.Message})");
            }
        }
#elif CRASHLYTICS
        static void TestFromIntent() { }
#endif
    }
}
