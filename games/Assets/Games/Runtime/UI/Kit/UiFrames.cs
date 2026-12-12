using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public sealed class UiFrames : MonoBehaviour
    {
        public Sprite[] frames = new Sprite[0];
        public float seconds = UiKitSpec.Frames.Seconds;
        Image _image;
        float _started;

        void Awake() => _image = GetComponent<Image>();
        void OnEnable() => _started = GameClock.UnscaledTime;

        void Update()
        {
            if (_image == null || frames.Length == 0) return;
            int i = (int)((GameClock.UnscaledTime - _started) / Mathf.Max(UiKitSpec.Frames.MinSeconds, seconds)) % frames.Length;
            if (_image.sprite != frames[i]) _image.sprite = frames[i];
        }
    }

    public static partial class UiKit
    {
        /// <summary>Khung đã cắt theo (ảnh dải, cao mỗi khung): mỗi lần vẽ lại cửa sổ dùng lại, không tạo Sprite mới (không rò bộ nhớ).</summary>
        static readonly Dictionary<(Sprite sheet, int frameHeight), Sprite[]> _strips = new Dictionary<(Sprite, int), Sprite[]>();

        /// <summary>
        /// Cắt ảnh dải dọc thành các khung cao <paramref name="frameHeight"/> (0: vuông theo bề ngang). Mảng trả về dùng chung giữa các lần
        /// gọi cùng ảnh, cùng cao khung: người gọi chỉ đọc, không sửa, không huỷ các Sprite trong đó.
        /// </summary>
        public static Sprite[] Strip(Sprite sheet, int frameHeight = 0)
        {
            Texture2D tex = sheet.texture;
            Rect r = sheet.rect;
            int h = frameHeight > 0 ? frameHeight : (int)r.width;
            var key = (sheet, h);
            if (_strips.TryGetValue(key, out Sprite[] cached) && Alive(cached, tex)) return cached;
            int n = Mathf.Max(1, (int)(r.height / h));
            var frames = new Sprite[n];
            for (int i = 0; i < n; i++)
            {
                var rect = new Rect(r.x, r.y + r.height - (i + 1) * h, r.width, h);
                frames[i] = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), sheet.pixelsPerUnit);
                frames[i].name = sheet.name + "#" + i;
            }
            _strips[key] = frames;
            return frames;
        }

        /// <summary>Khung đã cắt còn dùng được: chưa bị huỷ (dọn tài nguyên) và còn trên đúng texture của ảnh dải.</summary>
        static bool Alive(Sprite[] frames, Texture2D tex)
        {
            foreach (Sprite f in frames)
                if (f == null || f.texture != tex) return false;
            return true;
        }

        public static Image Frames(string name, Transform parent, Sprite sheet, float seconds, int frameHeight = 0)
        {
            Sprite[] frames = Strip(sheet, frameHeight);
            Image image = Image(name, parent, Color.white, frames[0]);
            UiFrames anim = image.gameObject.AddComponent<UiFrames>();
            anim.frames = frames;
            anim.seconds = seconds;
            return image;
        }
    }
}
