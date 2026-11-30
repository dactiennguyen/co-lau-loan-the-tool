using System;
using System.Collections.Generic;
using Games.Core.Art;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hình và dữ liệu để vẽ NPC, cổng và quái trên bản đồ (docs/app/map-entities.md): mọi tấm của GameAssets/npcs và
    /// GameAssets/mobs (ảnh + <c>.fx</c> số + 9), vòng xoáy cổng 9206, dấu hỏi nhiệm vụ, ảnh chọn NPC, phông tên, và
    /// <c>MapEntities.json</c> (NPC → tấm, ảnh chân dung, lời chào; quái và boss của từng bản đồ).
    /// Sinh bằng <c>npm run export:entities</c> (src/cli/export-map-entities.ts), không sửa tay.
    /// </summary>
    public sealed class MapEntityArt : ScriptableObject
    {
        [Serializable]
        public sealed class Sheet
        {
            public int id;
            public Texture2D image;
            public TextAsset fx;
        }

        [Tooltip("Resources/MapEntities.json")]
        public TextAsset data;
        [Tooltip("chelthm (đậm): phông tên chelthmsd14 / chelthmsd12")]
        public Font nameFont;
        [Tooltip("sqh.r = quest (25 × 25)")]
        public Texture2D quest;
        [Tooltip("sqh.p = i-npc-action-normal (36 × 36)")]
        public Texture2D bubble;
        [Tooltip("gate.png: biển cổng (sqfu), 192 × 96, vẽ nửa cỡ")]
        public Texture2D signpost;
        [Tooltip("sqh.H = elementsicon 60 × 15: lửa, sét, nước, sao")]
        public Texture2D elements;
        [Tooltip("com.d.sqk.az = ui/dim_plate.png (12 × 12, lề 4): hộp nhãn quái")]
        public Texture2D labelPlate;
        [Tooltip("com.d.sqk.aC = ui/npc_talk_box.png (24 × 24, lề 8): hộp thoại NPC")]
        public Texture2D talkBox;
        [Tooltip("com.d.sqk.ab / ac = ui/btn_blue.png (124 × 40) / btn_blue_pressed.png (105 × 40), lề 14: nút hộp thoại")]
        public Texture2D button, buttonPressed;
        public List<Sheet> sheets = new List<Sheet>();

        /// <summary>NPC như s2c/11 gửi (tấm <c>p</c>, chân dung <c>q</c>) và lời chào s2c/57 đã bắt (hay "Xin chào" + OK).</summary>
        [Serializable]
        public sealed class Npc
        {
            public int id;
            public string name = "";
            public int sheet, portrait;
            public string text = "";
            public string[] options = new string[0];
            public bool measured;
        }

        [Serializable]
        public sealed class Mob
        {
            public string name = "";
            public int level, sprite, kind, count, col, row;
            /// <summary>Byte hệ của s2c/43 (0 Hỏa, 2 Lôi, 4 Thủy), −1 chưa biết.</summary>
            public int element = -1;
            /// <summary>Tấm bản đồ <c>sqkh.i</c> = <c>sqkh.a(e)</c> = 100000 + 10·e (e của s2c/43 0.0.7, 0x1069828; Frida); tấm đi bộ là số này + 8. −1 chưa biết.</summary>
            public int mapSprite = -1;
        }

        [Serializable]
        public sealed class MapMobs
        {
            public int id;
            public string code = "";
            public Mob[] mobs = new Mob[0];
            public Mob[] bosses = new Mob[0];
            /// <summary>Quái một khu, đúng thứ tự và ô (cột, hàng) server gửi trong s2c/43 0.0.7; rỗng khi chưa bắt.</summary>
            public Mob[] spawns = new Mob[0];
        }

        [Serializable]
        sealed class Data
        {
            public Npc[] npcs = new Npc[0];
            public MapMobs[] maps = new MapMobs[0];
        }

        Dictionary<int, Sheet> byId;
        readonly Dictionary<int, FxSheet> parsed = new Dictionary<int, FxSheet>();
        Data loadedData;

        public Sheet Find(int id)
        {
            if (byId == null)
            {
                byId = new Dictionary<int, Sheet>();
                foreach (Sheet s in sheets) byId[s.id] = s;
            }
            return byId.TryGetValue(id, out Sheet sheet) ? sheet : null;
        }

        public Texture2D Picture(int id) => Find(id)?.image;

        readonly Dictionary<Texture2D, Sprite> patches = new Dictionary<Texture2D, Sprite>();

        /// <summary>
        /// Ảnh NinePatch của libGDX (<c>new NinePatch(TextureRegion, l, r, t, b)</c>, qua <c>com.d.sqr</c>) thành Sprite cắt 9 mảnh
        /// với lề <paramref name="inset"/> điểm ảnh; đặt <c>Image.type = Sliced</c> và <c>pixelsPerUnitMultiplier = 1/unit</c> để lề là
        /// <paramref name="inset"/> đơn vị stage như game (ảnh x1 vẽ 1 điểm ảnh = 1 đơn vị). Null khi thiếu ảnh.
        /// </summary>
        public Sprite NinePatch(Texture2D texture, int inset)
        {
            if (texture == null) return null;
            if (patches.TryGetValue(texture, out Sprite s)) return s;
            s = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(inset, inset, inset, inset));
            patches[texture] = s;
            return s;
        }

        /// <summary>Tấm <c>.fx</c> đã đọc của ảnh <paramref name="id"/>; null khi không có hay hỏng.</summary>
        public FxSheet Fx(int id)
        {
            if (parsed.TryGetValue(id, out FxSheet fx)) return fx;
            Sheet s = Find(id);
            if (s != null && s.fx != null)
            {
                try { fx = FxSheet.Read(s.fx.bytes); }
                catch (FormatException e) { Debug.LogWarning($"Tấm {id}: .fx hỏng: {e.Message}"); fx = null; }
            }
            parsed[id] = fx;
            return fx;
        }

        Data Parsed => loadedData ??= data != null ? JsonUtility.FromJson<Data>(data.text) ?? new Data() : new Data();

        public Npc FindNpc(uint id) => Array.Find(Parsed.npcs, n => n.id == id);

        public MapMobs FindMap(int id) => Array.Find(Parsed.maps, m => m.id == id);

        static MapEntityArt loaded;

        public static MapEntityArt Load() => loaded != null ? loaded : loaded = Resources.Load<MapEntityArt>("MapEntityArt");
    }
}
