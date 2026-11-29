using System;
using System.Collections.Generic;
using UnityEngine;

namespace Games.UI
{
    /// <summary>
    /// Mọi tấm nhân vật có <c>.meta</c> phiên bản 3 trong GameAssets/characters (tóc, mặt, mũ, áo, vũ khí, thân), tra theo số tấm.
    /// Sinh bằng <c>npm run export:characters</c> (src/cli/export-character-sheets.ts), không sửa tay.
    /// </summary>
    public sealed class CharacterSheets : ScriptableObject
    {
        [Serializable]
        public sealed class Sheet
        {
            public int id;
            public Sprite image;
            public TextAsset meta;
            /// <summary>Mặt nạ đổi màu <c>mN.png</c>; null với tấm không đổi màu.</summary>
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

        public static CharacterSheets Load() => loaded != null ? loaded : loaded = Resources.Load<CharacterSheets>("CharacterSheets");
    }
}
