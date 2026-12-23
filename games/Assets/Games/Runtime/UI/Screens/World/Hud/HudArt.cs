using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class HudArt : ScriptableObject, IUiArt, IUiFonts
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
        [Tooltip("msdf/chelthm.fnt: số đo glyph của chelthmbd14 để đo rộng chữ như GlyphLayout (thanh Tự động)")]
        public TextAsset headingMetrics;

        Games.Core.Art.BmFontWidth _headingWidth;

        /// <summary>Rộng chữ của phông đậm theo <c>chelthm.fnt</c> của game; null khi chưa gắn tệp.</summary>
        public Games.Core.Art.BmFontWidth HeadingWidth =>
            _headingWidth != null ? _headingWidth : headingMetrics != null ? _headingWidth = Games.Core.Art.BmFontWidth.Parse(headingMetrics.text) : null;

        Dictionary<string, Sprite> _byKey;
        readonly Dictionary<string, Sprite> _sliced = new Dictionary<string, Sprite>();

        static HudArt _loaded;

        public static HudArt Load() => _loaded != null ? _loaded : _loaded = GameContent.Load<HudArt>(HudArtSpec.Resource);

        static HudArt _boot;

        /// <summary>Bộ ảnh khởi động trong bản cài (<see cref="ContentSpec.BootArt"/>): màn tải, hộp thoại trước khi tải xong.</summary>
        public static HudArt Boot() => _boot != null ? _boot : _boot = Resources.Load<HudArt>(ContentSpec.BootArt);

        /// <summary>Bộ ảnh HUD đang dùng (<see cref="UiArt.Hud"/>): đã tải thì bộ tải về, chưa thì <see cref="Boot"/>.</summary>
        public static HudArt Current => UiArt.Hud as HudArt;

        Font IUiFonts.Heading => heading;
        Font IUiFonts.Body => body;
        Font IUiFonts.Title => title;
        float IUiArt.Density(string key) => Density(key);

        Vector2 IUiArt.Size(string key)
        {
            Sprite s = Get(key);
            return s != null ? s.rect.size / Density(key) : Vector2.zero;
        }

        public Sprite Get(string key)
        {
            if (_byKey == null)
            {
                _byKey = new Dictionary<string, Sprite>();
                foreach (Entry e in sprites)
                    if (e != null && e.sprite != null) _byKey[e.key] = e.sprite;
            }
            return key != null && _byKey.TryGetValue(key, out Sprite s) ? s : null;
        }

        public static float Density(string key) => key != null && key.StartsWith(HudArtSpec.X1Prefix) ? HudArtSpec.X1Density : HudArtSpec.CdnDensity;

        public Sprite Sliced(string key, float left, float right, float top, float bottom)
        {
            string id = $"{key}|{left}|{right}|{top}|{bottom}";
            if (_sliced.TryGetValue(id, out Sprite s)) return s;
            Sprite src = Get(key);
            if (src == null) return null;
            float d = Density(key);
            s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect,
                new Vector4(left * d, bottom * d, right * d, top * d));
            s.name = src.name + HudArtSpec.SlicedSuffix;
            _sliced[id] = s;
            return s;
        }

        /// <summary>Một vùng (x, y từ trên xuống, theo pixel của tệp ảnh) như TextureRegion của game.</summary>
        public Sprite Region(string key, Rect pixels)
        {
            string id = $"{key}@{pixels}";
            if (_sliced.TryGetValue(id, out Sprite s)) return s;
            Sprite src = Get(key);
            if (src == null) return null;
            Rect r = src.rect;
            s = Sprite.Create(src.texture, new Rect(r.x + pixels.x, r.y + r.height - pixels.y - pixels.height, pixels.width, pixels.height),
                new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            _sliced[id] = s;
            return s;
        }

        public Sprite Cell(string key, int count, int index)
        {
            string id = $"{key}#{count}#{index}";
            if (_sliced.TryGetValue(id, out Sprite s)) return s;
            Sprite src = Get(key);
            if (src == null || count <= 0) return null;
            Rect r = src.rect;
            float w = r.width / count;
            s = Sprite.Create(src.texture, new Rect(r.x + w * index, r.y, w, r.height), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            s.name = src.name + "#" + index;
            _sliced[id] = s;
            return s;
        }
    }
}
