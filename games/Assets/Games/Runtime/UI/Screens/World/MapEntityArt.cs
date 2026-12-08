using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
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
        [Tooltip("sqh.s = pointer_arrow: mũi tên nhiệm vụ com.mh.sqmk, dải dọc 11 khung 56 × 56, vẽ 28 × 28")]
        public Texture2D questArrow;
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
            public int element = -1;
            public int mapSprite = -1;
            public int iq;
            /// <summary>Mã loại quái của server (gói Mobs) khi <see cref="fromServer"/>; 0 có thể là mã thật (Gà Điên M1 là quái 0).</summary>
            [NonSerialized] public int id;
            /// <summary>Loại này dựng từ gói Mobs nên <see cref="id"/> là mã của server; Offline (MapEntities.json không có mã) là false.</summary>
            [NonSerialized] public bool fromServer;
        }

        [Serializable]
        public sealed class MapMobs
        {
            public int id;
            public string code = "";
            public Mob[] mobs = new Mob[0];
            public Mob[] bosses = new Mob[0];
            public Mob[] spawns = new Mob[0];
            public int[] vortices = new int[0];
        }

        [Serializable]
        sealed class Data
        {
            public Npc[] npcs = new Npc[0];
            public MapMobs[] maps = new MapMobs[0];
        }

        Dictionary<int, Sheet> _byId;
        readonly Dictionary<int, FxSheet> _parsed = new Dictionary<int, FxSheet>();
        Data _loadedData;

        public Sheet Find(int id)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<int, Sheet>();
                foreach (Sheet s in sheets) _byId[s.id] = s;
            }
            return _byId.TryGetValue(id, out Sheet sheet) ? sheet : null;
        }

        public Texture2D Picture(int id) => Find(id)?.image;

        readonly Dictionary<Texture2D, Sprite> _patches = new Dictionary<Texture2D, Sprite>();

        public Sprite NinePatch(Texture2D texture, int inset)
        {
            if (texture == null) return null;
            if (_patches.TryGetValue(texture, out Sprite s)) return s;
            s = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), MapEntityViewSpec.NinePatchPixelsPerUnit, 0,
                SpriteMeshType.FullRect, new Vector4(inset, inset, inset, inset));
            _patches[texture] = s;
            return s;
        }

        public FxSheet Fx(int id)
        {
            if (_parsed.TryGetValue(id, out FxSheet fx)) return fx;
            Sheet s = Find(id);
            if (s != null && s.fx != null)
            {
                try { fx = FxSheet.Read(s.fx.bytes); }
                catch (FormatException e) { Debug.LogWarning($"Tấm {id}: .fx hỏng: {e.Message}"); fx = null; }
            }
            _parsed[id] = fx;
            return fx;
        }

        Data Parsed => _loadedData ??= data != null ? JsonUtility.FromJson<Data>(data.text) ?? new Data() : new Data();

        public Npc FindNpc(uint id) => Array.Find(Parsed.npcs, n => n.id == id);

        public MapMobs FindMap(int id) => Array.Find(Parsed.maps, m => m.id == id);

        static MapEntityArt _loaded;

        public static MapEntityArt Load() => _loaded != null ? _loaded : _loaded = GameContent.Load<MapEntityArt>(MapEntityViewSpec.ArtResource);
    }
}
