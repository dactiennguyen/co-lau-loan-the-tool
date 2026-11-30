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

        Dictionary<int, Sheet> byId;

        public Sheet Find(int id)
        {
            if (byId == null)
            {
                byId = new Dictionary<int, Sheet>();
                foreach (Sheet s in sheets) byId[s.id] = s;
            }
            return byId.TryGetValue(id, out Sheet sheet) ? sheet : null;
        }

        static CharacterSheets loaded;

        public static CharacterSheets Load() => loaded != null ? loaded : loaded = Resources.Load<CharacterSheets>(CharacterRigSpec.SheetsResource);
    }
}
