using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    static class Bu
    {
        public static BattleArt Art => BattleArt.Load();
        public const float S = HudStageSpec.Scale;

        public static RectTransform Node(Transform parent, string name, float x = 0, float y = 0, float w = 0, float h = 0)
        {
            RectTransform rt = UiKit.Node(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h) * S;
            rt.anchoredPosition = new Vector2(x, -y) * S;
            return rt;
        }

        public static (int w, int h) StageSize()
        {
            int h = (int)HudStageSpec.Height;
            int w = Screen.height > 0 ? Mathf.RoundToInt(h * Screen.width / (float)Screen.height) : (int)HudStageSpec.Width;
            return (w, h);
        }

        public static float SafeInset() =>
            Screen.height > 0 ? Mathf.Max(Screen.safeArea.xMin, Screen.width - Screen.safeArea.xMax) * HudStageSpec.Height / Screen.height : 0;

        public static void At(RectTransform rt, float x, float y) => rt.anchoredPosition = new Vector2(x, -y) * S;

        public static void Box(RectTransform rt, float x, float y, float w, float h)
        {
            rt.sizeDelta = new Vector2(w, h) * S;
            rt.anchoredPosition = new Vector2(x, -y) * S;
        }

        public static void Center(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h) * S;
            rt.anchoredPosition = new Vector2(cx, -cy) * S;
        }

        public static Image Img(Transform parent, string name, string key, float x, float y, float w = -1, float h = -1)
        {
            Sprite s = Art != null ? Art.Get(key) : null;
            Image img = UiKit.Image(name, parent, s != null ? Color.white : HudColorSpec.MissingSprite, s);
            img.raycastTarget = false;
            Vector2 size = Art != null ? Art.Size(key) : Vector2.zero;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            Box(rt, x, y, w >= 0 ? w : size.x, h >= 0 ? h : size.y);
            return img;
        }

        public static Image Sprite(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            Image img = UiKit.Image(name, parent, sprite != null ? Color.white : HudColorSpec.MissingSprite, sprite);
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            Box(rt, x, y, w, h);
            return img;
        }

        public static Image Nine(Transform parent, string name, string key, float border, float x, float y, float w, float h)
        {
            Image img = Img(parent, name, key, x, y, w, h);
            if (Art == null || Art.Get(key) == null) return img;
            string id = key + "|" + border;
            Sprite src = Art.Get(key);
            float d = Art.Density(key);
            img.sprite = Sliced(src, border * d, id);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = d / S;
            return img;
        }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> SlicedCache = new System.Collections.Generic.Dictionary<string, Sprite>();

        static Sprite Sliced(Sprite src, float border, string id)
        {
            if (SlicedCache.TryGetValue(id, out Sprite s) && s != null) return s;
            s = UnityEngine.Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            SlicedCache[id] = s;
            return s;
        }

        public static Text Txt(Transform parent, string name, string text, float size, Color color, TextAnchor align, float x, float y, float w, float h,
            Font font = null, float outline = 0)
        {
            Text t = Hu.Txt(parent, name, text, size, color, true, align, x, y, w, h, Edge.TL, outline, Color.black);
            if (font != null) t.font = font;
            t.raycastTarget = false;
            return t;
        }

        public static Font Title => Hu.Art != null ? Hu.Art.title : null;
        public static Font Heading => Hu.Art != null ? Hu.Art.heading : null;
        public static Font Body => Hu.Art != null ? Hu.Art.body : null;

        static readonly SoundMixer Mixer = new SoundMixer();
        static readonly AudioSource[] Voices = new AudioSource[SoundSpec.Voices];

        // docs/app/battle-fighters.md#âm-thanh
        public static void Play(string key)
        {
            System.Collections.Generic.List<AudioClip> clips = Art != null ? Art.Sounds(key) : null;
            if (clips == null || clips.Count == 0 || Application.isBatchMode) return;
            long now = (long)(Time.realtimeSinceStartupAsDouble * 1000);
            AudioClip Clip(int i) => clips[Mathf.Min(i, clips.Count - 1)];
            if (!Mixer.Play(key, clips.Count, now, i => SoundMixer.LengthMs(Clip(i).samples, Clip(i).channels), () => Random.value, out SoundShot shot)) return;
            AudioSource src = Voice(shot.Voice);
            if (src == null) return;
            src.clip = Clip(shot.Variant);
            src.volume = shot.Volume;
            src.pitch = shot.Pitch;
            src.panStereo = SoundSpec.Pan;
            src.Play();
        }

        static AudioSource Voice(int i)
        {
            if (Voices[i] != null) return Voices[i];
            Camera cam = Camera.main;
            if (cam == null) return null;
            AudioSource src = cam.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            return Voices[i] = src;
        }
    }
}
