#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR && !CLLT_MOCK
#define CRASHLYTICS
#endif
using System;
using System.Collections.Generic;
using UnityEngine;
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

        /// <summary>Bật Crashlytics: gọi một lần lúc mở game (<see cref="GameApp"/>).</summary>
        public static void Init(NetConfig net)
        {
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
                Debug.Log("CrashReports: Crashlytics sẵn sàng");
                TestFromIntent();
            });
#endif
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
