using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    public sealed class CharacterFxArt : ScriptableObject
    {
        [Serializable]
        public sealed class Weapon
        {
            public int id;
            [TextArea] public string json;
            public Texture2D glow, near, fire, lightning, frost;

            public Texture2D Page(string element) => element switch
            {
                "fire" => fire,
                "lightning" => lightning,
                "frost" => frost,
                _ => null,
            };
        }

        [Tooltip("chelthm (đậm): phông tên \"chelthmsd14\" và chữ thẻ")]
        public Font nameFont;
        [Tooltip("sq_tag_0 … sq_tag_7 (com.mh.q.sqh.bB)")]
        public Sprite[] tags = new Sprite[0];
        public List<Weapon> weapons = new List<Weapon>();
        [Tooltip("Games/UI Weapon Glow")]
        public Shader glowShader;
        [Tooltip("Games/UI Weapon Fx")]
        public Shader fxShader;
        [Tooltip("slotfx_glint (com.mh.q.sqh.aj): ngôi sao của sao +16")]
        public Sprite glint;
        [Tooltip("Games/UI Weapon Star")]
        public Shader starShader;
        [Tooltip("Games/UI Silhouette: viền vàng Uy danh ôm theo hình cờ")]
        public Shader silhouetteShader;

        Material _silhouette;

        /// <summary>Vật liệu tô đặc theo alpha (dùng chung mọi nhãn); null khi asset chưa gắn shader.</summary>
        public Material Silhouette => _silhouette != null ? _silhouette
            : silhouetteShader != null ? _silhouette = new Material(silhouetteShader) { name = "Silhouette" } : null;

        Dictionary<int, Weapon> _byId;
        readonly Dictionary<int, WfxSheet> _parsed = new Dictionary<int, WfxSheet>();

        public Weapon Find(int metaId)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<int, Weapon>();
                foreach (Weapon w in weapons) _byId[w.id] = w;
            }
            return _byId.TryGetValue(metaId, out Weapon weapon) ? weapon : null;
        }

        public WfxSheet Sheet(int metaId)
        {
            if (_parsed.TryGetValue(metaId, out WfxSheet s)) return s;
            Weapon w = Find(metaId);
            try { s = w != null && !string.IsNullOrEmpty(w.json) ? WfxSheet.Parse(w.json) : null; }
            catch (Exception e) { Debug.LogWarning($"wfx_{metaId}: {e.Message}"); s = null; }
            _parsed[metaId] = s;
            return s;
        }

        public Sprite Tag(int icon) => tags != null && icon >= 0 && icon < tags.Length ? tags[icon] : null;

        static CharacterFxArt _loaded;

        public static CharacterFxArt Load() => _loaded != null ? _loaded : _loaded = GameContent.Load<CharacterFxArt>(CharacterRigSpec.FxArtResource);
    }
}
