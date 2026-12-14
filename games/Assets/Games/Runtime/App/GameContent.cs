using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace Games
{
    /// <summary>
    /// Đọc các bộ ảnh tải sau (<see cref="ContentSpec"/>). Trong bản build, màn splash tải hết rồi nạp sẵn
    /// <see cref="ContentSpec.BootLoad"/> (<see cref="ContentUpdater"/>); các bộ còn lại nạp nền (<see cref="LoadInBackground"/>),
    /// vào bản đồ thì chờ chúng (<see cref="WhenBackgroundLoaded"/>). Trong Editor (Play, test EditMode, UiMock) đọc thẳng file
    /// trong <see cref="ContentSpec.Folder"/>, không qua Addressables.
    /// </summary>
    public static class GameContent
    {
        static readonly Dictionary<string, Object> Loaded = new Dictionary<string, Object>();

        /// <summary>
        /// Bộ ảnh đang nạp nền: handle (giữ suốt phiên chơi nếu xong, Release nếu lỗi) và việc chờ, xong khi
        /// <see cref="Settle"/> chạy, kể cả lúc lỗi. Không ai chờ thẳng handle, vì handle lỗi bị Release ngay trong
        /// <see cref="Settle"/>.
        /// </summary>
        static readonly Dictionary<string, (AsyncOperationHandle<Object> handle, TaskCompletionSource<bool> done)> Pending =
            new Dictionary<string, (AsyncOperationHandle<Object>, TaskCompletionSource<bool>)>();

        /// <summary>
        /// Dữ liệu đã tải và nạp xong phần màn splash cần (<see cref="ContentUpdater"/>); trong Editor luôn có. Trước lúc đó
        /// <see cref="Load{T}"/> trả null (không tải ngầm), nên màn tải chỉ dùng ảnh trong bản cài.
        /// </summary>
        public static bool Ready => _ready;

        static bool _ready = Application.isEditor;

        internal static void MarkReady() => _ready = true;

        /// <summary>Bộ ảnh nạp nền bị lỗi, chưa nạp lại (<see cref="RetryFailed"/>).</summary>
        static readonly HashSet<string> Failed = new HashSet<string>();

        public static T Load<T>(string address) where T : Object
        {
            if (Loaded.TryGetValue(address, out Object o) && o != null) return o as T;
            T found = Find<T>(address);
            if (found != null) Loaded[address] = found;
            return found;
        }

        internal static void Put(string address, Object asset)
        {
            if (asset != null) Loaded[address] = asset;
        }

        /// <summary>
        /// Nạp nền các bộ ảnh chưa có (sau màn splash). Xong bộ nào thì <see cref="Load{T}"/> lấy từ bộ nhớ; lỗi thì ghi log
        /// và báo Crashlytics, <see cref="Load{T}"/> thử nạp lại bộ đó lúc cần.
        /// </summary>
        internal static void LoadInBackground(IEnumerable<string> addresses)
        {
            foreach (string address in addresses)
            {
                if (Loaded.ContainsKey(address) || Pending.ContainsKey(address)) continue;
                Failed.Remove(address);
                AsyncOperationHandle<Object> h = Addressables.LoadAssetAsync<Object>(address);
                Pending[address] = (h, new TaskCompletionSource<bool>());
                h.Completed += done => Settle(address, done);
            }
        }

        static void Settle(string address, AsyncOperationHandle<Object> h)
        {
            if (!Pending.TryGetValue(address, out var mine) || !mine.handle.Equals(h)) return;
            Pending.Remove(address);
            bool ok = h.Status == AsyncOperationStatus.Succeeded && h.Result != null;
            CrashReports.Step($"background load {address} {(ok ? "ok" : "failed")}, {Pending.Count} left");
            if (ok)
                Put(address, h.Result);
            else
            {
                var error = new System.IO.InvalidDataException($"GameContent: nạp nền {address} lỗi ({h.OperationException?.Message})");
                Debug.LogError(error.Message);
                Failed.Add(address);
                CrashReports.Report(error);
                Addressables.Release(h);
            }
            mine.done.TrySetResult(ok);
        }

        /// <summary>
        /// Xong khi mọi bộ ảnh nạp nền đã xong (hay lỗi): <c>GameApp.EnterGame</c> chờ cái này trước khi vào bản đồ, để màn
        /// bản đồ không đứng hình chờ nạp. Không có gì đang nạp thì xong ngay. Trả false nếu còn bộ lỗi.
        /// </summary>
        public static async Task<bool> WhenBackgroundLoaded()
        {
            while (Pending.Count > 0) await Pending.Values.First().done.Task;
            return Failed.Count == 0;
        }

        /// <summary>Nạp nền lại các bộ đã lỗi.</summary>
        public static void RetryFailed() => LoadInBackground(Failed.ToList());

        static string _prepared;
#if !UNITY_EDITOR
        static AsyncOperationHandle<Object> _preparedHandle;
#endif

        /// <summary>
        /// Nạp nền một bộ ảnh chỉ dùng ở chỗ đang đứng (<see cref="ContentSpec.OnDemand"/>, nền trận theo bản đồ) và bỏ bộ nạp lần
        /// trước khỏi bộ nhớ: mỗi lúc chỉ giữ một bộ. Không nằm trong <see cref="Pending"/>, nên lỗi ở đây không chặn vào bản đồ.
        /// </summary>
        /// <param name="address">null: chỉ bỏ bộ cũ.</param>
        public static void Prepare(string address)
        {
            if (!Ready || _prepared == address) return;
#if !UNITY_EDITOR
            if (_preparedHandle.IsValid()) Addressables.Release(_preparedHandle);
            _preparedHandle = address == null ? default : Addressables.LoadAssetAsync<Object>(address);
#endif
            _prepared = address;
        }

        /// <summary>Bộ ảnh của <see cref="Prepare"/>, đang nạp dở thì đợi xong; null khi lỗi (lần gọi sau thử nạp lại).</summary>
        public static T Prepared<T>(string address) where T : Object
        {
            if (address == null || !Ready) return null;
            Prepare(address);
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(ContentSpec.Folder + "/" + address + ".asset");
#else
            Object asset = _preparedHandle.IsValid() ? _preparedHandle.WaitForCompletion() : null;
            if (asset is T found) return found;
            CrashReports.Step("prepare " + address + " failed");
            Debug.LogWarning($"GameContent: chưa nạp được {address}");
            if (_preparedHandle.IsValid()) Addressables.Release(_preparedHandle);
            _preparedHandle = default;
            _prepared = null;
            return null;
#endif
        }

        static T Find<T>(string address) where T : Object
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(ContentSpec.Folder + "/" + address + ".asset");
#else
            if (!Ready) return null;
            // Đang nạp nền: đợi xong luôn (đứng hình chốc lát) thay vì trả null. WaitForCompletion thường gọi Settle ngay bên
            // trong (xong thì Put, lỗi thì Release handle): chỉ đọc handle khi nó còn hợp lệ.
            if (Pending.TryGetValue(address, out var pending))
            {
                pending.handle.WaitForCompletion();
                if (Loaded.TryGetValue(address, out Object waited) && waited is T ready) return ready;
                if (pending.handle.IsValid() && pending.handle.Status == AsyncOperationStatus.Succeeded && pending.handle.Result is T result)
                {
                    Put(address, result);
                    return result;
                }
            }
            // Bộ chưa có trong ContentSpec.Addresses, hay nạp nền lỗi: thử nạp lại.
            AsyncOperationHandle<T> h = Addressables.LoadAssetAsync<T>(address);
            T asset = h.WaitForCompletion();
            if (h.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"GameContent: chưa có {address} ({h.OperationException?.Message})");
                Addressables.Release(h);
                return null;
            }
            return asset;
#endif
        }
    }
}
