using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>
    /// Chạy lần lượt các khung hình trên một <see cref="Image"/>, lặp lại (như ảnh động của game, ví dụ mũi tên
    /// pointer_arrow của bộ chọn đổi khung mỗi 0,08 giây). Dựng bằng <see cref="UiKit.Frames"/>.
    /// </summary>
    public sealed class UiFrames : MonoBehaviour
    {
        public Sprite[] frames = new Sprite[0];
        public float seconds = 0.08f;
        Image image;
        float started;

        void Awake() => image = GetComponent<Image>();
        void OnEnable() => started = Time.unscaledTime;

        void Update()
        {
            if (image == null || frames.Length == 0) return;
            int i = (int)((Time.unscaledTime - started) / Mathf.Max(0.01f, seconds)) % frames.Length;
            if (image.sprite != frames[i]) image.sprite = frames[i];
        }
    }

    public static partial class UiKit
    {
        /// <summary>
        /// Cắt một dải ảnh (các khung xếp dọc từ trên xuống, như pointer_arrow 56 × 616 = 11 khung 56 × 56) thành từng
        /// sprite. Khung vuông theo bề rộng khi <paramref name="frameHeight"/> là 0.
        /// </summary>
        public static Sprite[] Strip(Sprite sheet, int frameHeight = 0)
        {
            Texture2D tex = sheet.texture;
            Rect r = sheet.rect;
            int h = frameHeight > 0 ? frameHeight : (int)r.width;
            int n = Mathf.Max(1, (int)(r.height / h));
            var frames = new Sprite[n];
            for (int i = 0; i < n; i++)
            {
                // Khung đầu ở trên cùng; toạ độ Unity tính từ dưới lên.
                var rect = new Rect(r.x, r.y + r.height - (i + 1) * h, r.width, h);
                frames[i] = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), sheet.pixelsPerUnit);
                frames[i].name = sheet.name + "#" + i;
            }
            return frames;
        }

        /// <summary>Image chạy các khung của dải <paramref name="sheet"/> (xem <see cref="Strip"/>).</summary>
        public static Image Frames(string name, Transform parent, Sprite sheet, float seconds, int frameHeight = 0)
        {
            Sprite[] frames = Strip(sheet, frameHeight);
            Image image = Image(name, parent, Color.white, frames[0]);
            var anim = image.gameObject.AddComponent<UiFrames>();
            anim.frames = frames;
            anim.seconds = seconds;
            return image;
        }
    }
}
