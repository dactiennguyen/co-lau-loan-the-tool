using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace Games
{
    /// <summary>
    /// Đọc các bộ ảnh tải sau (<see cref="ContentSpec"/>). Trong bản build, màn splash tải và nạp sẵn hết
    /// (<see cref="ContentUpdater"/>), nên <see cref="Load{T}"/> chỉ lấy từ bộ nhớ. Trong Editor (Play, test EditMode, UiMock)
    /// đọc thẳng file trong <see cref="ContentSpec.Folder"/>, không qua Addressables.
    /// </summary>
    public static class GameContent
    {
        static readonly Dictionary<string, Object> Loaded = new Dictionary<string, Object>();

        /// <summary>
        /// Dữ liệu đã tải và nạp xong (<see cref="ContentUpdater"/>); trong Editor luôn có. Trước lúc đó <see cref="Load{T}"/>
        /// trả null (không tải ngầm), nên màn tải chỉ dùng ảnh trong bản cài.
        /// </summary>
        public static bool Ready { get; private set; } = Application.isEditor;

        internal static void MarkReady() => Ready = true;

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

        static T Find<T>(string address) where T : Object
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(ContentSpec.Folder + "/" + address + ".asset");
#else
            if (!Ready) return null;
            // Màn tải đã nạp sẵn mọi bộ ảnh; tới đây là bộ ảnh chưa có trong ContentSpec.Addresses.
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
