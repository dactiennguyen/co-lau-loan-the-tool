using System;
using System.IO;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Games
{
    /// <summary>
    /// Lưu ảnh PNG cho người chơi: Android và iOS vào thư viện ảnh (<c>Plugins/Android/PhotoSaver.java</c>, <c>Plugins/iOS/GamesPhoto.mm</c>),
    /// máy tính vào thư mục Pictures. <c>done</c> chạy trên luồng chính; false khi lỗi hay người chơi không cho quyền.
    /// </summary>
    public static class PhotoSaver
    {
        /// <summary>Album trong thư viện ảnh Android; thư mục con của Pictures trên máy tính.</summary>
        const string Folder = "AnhHungLoanThe";

        public static void Save(byte[] png, string name, Action<bool> done)
        {
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                Android(png, name, done);
#elif UNITY_IOS && !UNITY_EDITOR
                _done = done;
                games_photo_save(png, png.Length, Finished);
#else
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), Folder);
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, name), png);
                done(true);
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"PhotoSaver: {e.Message}");
                done(false);
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Từ Android 10 (API 29) ghi qua MediaStore, không cần quyền.</summary>
        const int NoPermissionSdk = 29;

        static void Android(byte[] png, string name, Action<bool> done)
        {
            int sdk;
            using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
            const string permission = UnityEngine.Android.Permission.ExternalStorageWrite;
            if (sdk >= NoPermissionSdk || UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission))
            {
                done(AndroidWrite(png, name));
                return;
            }
            var ask = new UnityEngine.Android.PermissionCallbacks();
            // Trả lời của hộp xin quyền có thể tới từ luồng của Android: đưa về luồng chính rồi mới ghi và báo.
            System.Threading.SynchronizationContext main = System.Threading.SynchronizationContext.Current;
            ask.PermissionGranted += _ => main.Post(__ => done(AndroidWrite(png, name)), null);
            ask.PermissionDenied += _ => main.Post(__ => done(false), null);
            ask.PermissionDeniedAndDontAskAgain += _ => main.Post(__ => done(false), null);
            UnityEngine.Android.Permission.RequestUserPermission(permission, ask);
        }

        static bool AndroidWrite(byte[] png, string name)
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var saver = new AndroidJavaClass("com.tnsq.game.PhotoSaver");
                var bytes = new sbyte[png.Length]; // byte của Java có dấu
                Buffer.BlockCopy(png, 0, bytes, 0, png.Length);
                return saver.CallStatic<bool>("save", activity, bytes, name, Folder);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"PhotoSaver: {e.Message}");
                return false;
            }
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        delegate void Done(int ok);

        static Action<bool> _done;

        [DllImport("__Internal")]
        static extern void games_photo_save(byte[] png, int length, Done done);

        [AOT.MonoPInvokeCallback(typeof(Done))]
        static void Finished(int ok)
        {
            Action<bool> done = _done;
            _done = null;
            done?.Invoke(ok != 0);
        }
#endif
    }
}
