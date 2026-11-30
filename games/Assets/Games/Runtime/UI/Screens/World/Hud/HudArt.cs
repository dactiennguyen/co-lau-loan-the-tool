using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class HudArt : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string key;
            public Sprite sprite;
        }

        public List<Entry> sprites = new List<Entry>();
        [Tooltip("chelthm: chữ đậm (nhãn icon, tiêu đề, số HP)")]
        public Font heading;
        [Tooltip("chelthm_regular: chữ thường (tên, tên map, nội dung)")]
        public Font body;
        [Tooltip("azuki: tên vùng trên Bản đồ thế giới")]
        public Font title;

        Dictionary<string, Sprite> byKey;
        readonly Dictionary<string, Sprite> sliced = new Dictionary<string, Sprite>();

        static HudArt loaded;

        public static HudArt Load() => loaded != null ? loaded : loaded = Resources.Load<HudArt>(HudArtSpec.Resource);

        public Sprite Get(string key)
        {
            if (byKey == null)
            {
                byKey = new Dictionary<string, Sprite>();
                foreach (Entry e in sprites)
                    if (e != null && e.sprite != null) byKey[e.key] = e.sprite;
            }
            return key != null && byKey.TryGetValue(key, out Sprite s) ? s : null;
        }

        public static float Density(string key) => key != null && key.StartsWith(HudArtSpec.X1Prefix) ? HudArtSpec.X1Density : HudArtSpec.CdnDensity;

        public Sprite Sliced(string key, float left, float right, float top, float bottom)
        {
            string id = $"{key}|{left}|{right}|{top}|{bottom}";
            if (sliced.TryGetValue(id, out Sprite s)) return s;
            Sprite src = Get(key);
            if (src == null) return null;
            float d = Density(key);
            s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect,
                new Vector4(left * d, bottom * d, right * d, top * d));
            s.name = src.name + HudArtSpec.SlicedSuffix;
            sliced[id] = s;
            return s;
        }

        public Sprite Cell(string key, int count, int index)
        {
            string id = $"{key}#{count}#{index}";
            if (sliced.TryGetValue(id, out Sprite s)) return s;
            Sprite src = Get(key);
            if (src == null || count <= 0) return null;
            Rect r = src.rect;
            float w = r.width / count;
            s = Sprite.Create(src.texture, new Rect(r.x + w * index, r.y, w, r.height), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            s.name = src.name + "#" + index;
            sliced[id] = s;
            return s;
        }
    }
}
