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
        public static Sprite[] Strip(Sprite sheet, int frameHeight = 0)
        {
            Texture2D tex = sheet.texture;
            Rect r = sheet.rect;
            int h = frameHeight > 0 ? frameHeight : (int)r.width;
            int n = Mathf.Max(1, (int)(r.height / h));
            var frames = new Sprite[n];
            for (int i = 0; i < n; i++)
            {
                var rect = new Rect(r.x, r.y + r.height - (i + 1) * h, r.width, h);
                frames[i] = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), sheet.pixelsPerUnit);
                frames[i].name = sheet.name + "#" + i;
            }
            return frames;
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
