using Games.Core.Text;
using UnityEngine;

namespace Games
{
    /// <summary>
    /// Nạp bảng chữ <c>Resources/i18n/vi.json</c> vào <see cref="L"/> trước khi cảnh đầu nạp (trước <see cref="GameApp"/> và mọi màn).
    /// <c>vi</c> là bảng gốc và bảng dự phòng; ngôn ngữ khác (sau này, chọn trong Cài đặt) đặt bằng <c>L.Use(bảng, vi)</c>.
    /// Editor ngoài Play Mode (UiMock, test EditMode) không chạy hàm này: <see cref="L"/> tự đọc <see cref="L.DevFile"/> trên đĩa.
    /// </summary>
    public static class TextLoader
    {
        /// <summary>Đường dẫn trong Resources (không đuôi).</summary>
        public const string ViResource = "i18n/vi";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            TextAsset vi = Resources.Load<TextAsset>(ViResource);
            if (vi == null)
            {
                Debug.LogError("Thiếu bảng chữ Resources/" + ViResource + ".json");
                return;
            }
            L.Use(TextTable.Parse(vi.text));
            Resources.UnloadAsset(vi);
        }
    }
}
