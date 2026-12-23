using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class BattleArt : ScriptableObject, IUiArt, IFxArt
    {
        [Serializable]
        public sealed class Entry
        {
            public string key;
            public Sprite sprite;
            public float density = 1;
        }

        [Serializable]
        public sealed class Sheet
        {
            public int id;
            public Texture2D image;
            public TextAsset fx;
        }

        [Serializable]
        public sealed class Clip
        {
            public string key;
            public AudioClip clip;
        }

        public List<Entry> sprites = new List<Entry>();
        public List<Sheet> sheets = new List<Sheet>();
        public List<Clip> clips = new List<Clip>();

        Dictionary<string, Entry> _byKey;
        Dictionary<int, Sheet> _sheets;
        readonly Dictionary<int, FxSheet> _parsed = new Dictionary<int, FxSheet>();
        readonly Dictionary<string, Sprite> _cells = new Dictionary<string, Sprite>();

        static BattleArt _loaded;

        public static BattleArt Load() => _loaded != null ? _loaded : _loaded = GameContent.Load<BattleArt>(BattleViewSpec.ArtResource);

        public Entry Find(string key)
        {
            if (_byKey == null)
            {
                _byKey = new Dictionary<string, Entry>();
                foreach (Entry e in sprites)
                    if (e != null && e.sprite != null) _byKey[e.key] = e;
            }
            return key != null && _byKey.TryGetValue(key, out Entry x) ? x : null;
        }

        public Sprite Get(string key) => Find(key)?.sprite;

        public float Density(string key) => Find(key)?.density ?? 1;

        public Vector2 Size(string key)
        {
            Entry e = Find(key);
            return e == null ? Vector2.zero : e.sprite.rect.size / e.density;
        }

        /// <summary>Ảnh chín ô (mép theo đơn vị sân khấu, nhân mật độ của ảnh), giữ trong bộ nhớ tạm theo khoá và mép.</summary>
        public Sprite Sliced(string key, float left, float right, float top, float bottom)
        {
            string id = $"{key}|{left}|{right}|{top}|{bottom}";
            if (_cells.TryGetValue(id, out Sprite s) && s != null) return s;
            Sprite src = Get(key);
            if (src == null) return null;
            float d = Density(key);
            s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect,
                new Vector4(left * d, bottom * d, right * d, top * d));
            _cells[id] = s;
            return s;
        }

        public Sprite Cell(string key, int columns, int rows, int column, int row)
        {
            string id = $"{key}#{columns}x{rows}#{column},{row}";
            if (_cells.TryGetValue(id, out Sprite s)) return s;
            Sprite src = Get(key);
            if (src == null || columns <= 0 || rows <= 0) return null;
            Rect r = src.rect;
            float w = r.width / columns, h = r.height / rows;
            s = Sprite.Create(src.texture, new Rect(r.x + w * column, r.y + r.height - h * (row + 1), w, h), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            s.name = id;
            _cells[id] = s;
            return s;
        }

        public Sprite Region(string key, Rect pixels)
        {
            string id = $"{key}@{pixels}";
            if (_cells.TryGetValue(id, out Sprite s)) return s;
            Sprite src = Get(key);
            if (src == null) return null;
            float d = Density(key);
            Rect r = src.rect;
            s = Sprite.Create(src.texture, new Rect(r.x + pixels.x * d, r.y + r.height - (pixels.y + pixels.height) * d, pixels.width * d, pixels.height * d),
                new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            s.name = id;
            _cells[id] = s;
            return s;
        }

        public Sheet FindSheet(int id)
        {
            if (_sheets == null)
            {
                _sheets = new Dictionary<int, Sheet>();
                foreach (Sheet s in sheets) _sheets[s.id] = s;
            }
            return _sheets.TryGetValue(id, out Sheet sheet) ? sheet : null;
        }

        public Texture2D Picture(int id) => FindSheet(id)?.image;

        public FxSheet Fx(int id)
        {
            if (_parsed.TryGetValue(id, out FxSheet fx)) return fx;
            Sheet s = FindSheet(id);
            if (s != null && s.fx != null)
            {
                try { fx = FxSheet.Read(s.fx.bytes); }
                catch (FormatException e) { Debug.LogWarning($"Tấm {id}: .fx hỏng: {e.Message}"); fx = null; }
            }
            _parsed[id] = fx;
            return fx;
        }

        public AudioClip Sound(string key)
        {
            foreach (Clip c in clips)
                if (c != null && c.key == key) return c.clip;
            return null;
        }

        public List<AudioClip> Sounds(string key)
        {
            var list = new List<AudioClip>();
            foreach (Clip c in clips)
                if (c != null && c.key == key && c.clip != null) list.Add(c.clip);
            return list;
        }
    }
}
