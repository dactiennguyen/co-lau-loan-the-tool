using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    public sealed class CharacterSheets : ScriptableObject
    {
        [Serializable]
        public sealed class Sheet
        {
            public int id;
            public Sprite image;
            public TextAsset meta;
            public Texture2D mask;
        }

        public List<Sheet> sheets = new List<Sheet>();
        [Tooltip("Games/UI Recolor")]
        public Shader recolor;

        Dictionary<int, Sheet> _byId;

        public Sheet Find(int id)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<int, Sheet>();
                foreach (Sheet s in sheets) _byId[s.id] = s;
            }
            return _byId.TryGetValue(id, out Sheet sheet) ? sheet : null;
        }

        static CharacterSheets _loaded;

        public static CharacterSheets Load() => _loaded != null ? _loaded : _loaded = GameContent.Load<CharacterSheets>(CharacterRigSpec.SheetsResource);
    }
}
