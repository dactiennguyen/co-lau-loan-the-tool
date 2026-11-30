using System;
using System.Collections.Generic;
using Games.Core.Art;
using UnityEngine;

namespace Games.UI
{
    /// <summary>
    /// Hình và dữ liệu vẽ thêm quanh nhân vật trên bản đồ: phông tên, 8 biểu tượng thẻ <c>sq_tag_0..7</c> (s2c/1267) và hiệu ứng
    /// vũ khí <c>wfx_&lt;meta&gt;</c> (JSON đã giải mã + ảnh quầng, độ gần, lửa, sét, băng trong GameAssets/vfx/world).
    /// Sinh bằng <c>node --experimental-strip-types src/cli/export-character-fx.ts</c>, không sửa tay.
    /// </summary>
    public sealed class CharacterFxArt : ScriptableObject
    {
        [Serializable]
        public sealed class Weapon
        {
            /// <summary>Mã <c>.meta</c> của tấm vũ khí (tấm + 99), như <c>sqci.O</c>.</summary>
            public int id;
            /// <summary>JSON của <c>wfx_&lt;id&gt;.dat</c> đã giải mã (file trong GameAssets vẫn mã hoá AES như trên máy).</summary>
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

        Dictionary<int, Weapon> byId;
        readonly Dictionary<int, WfxSheet> parsed = new Dictionary<int, WfxSheet>();

        public Weapon Find(int metaId)
        {
            if (byId == null)
            {
                byId = new Dictionary<int, Weapon>();
                foreach (Weapon w in weapons) byId[w.id] = w;
            }
            return byId.TryGetValue(metaId, out Weapon weapon) ? weapon : null;
        }

        /// <summary>Định nghĩa đã đọc của vũ khí; null khi không có file (game: <c>sqg.a(O, v, H)</c> trả false, không vẽ).</summary>
        public WfxSheet Sheet(int metaId)
        {
            if (parsed.TryGetValue(metaId, out WfxSheet s)) return s;
            Weapon w = Find(metaId);
            try { s = w != null && !string.IsNullOrEmpty(w.json) ? WfxSheet.Parse(w.json) : null; }
            catch (Exception e) { Debug.LogWarning($"wfx_{metaId}: {e.Message}"); s = null; }
            parsed[metaId] = s;
            return s;
        }

        public Sprite Tag(int icon) => tags != null && icon >= 0 && icon < tags.Length ? tags[icon] : null;

        static CharacterFxArt loaded;

        public static CharacterFxArt Load() => loaded != null ? loaded : loaded = Resources.Load<CharacterFxArt>("CharacterFxArt");
    }
}
