using System;
using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>
    /// Ảnh bản đồ theo số: mọi ảnh trong GameAssets/maps (tileset 1–17, nền 10000…). Dữ liệu bản đồ không ở đây mà đến
    /// từ gói Map của server. File này do <c>npm run export:maps</c> sinh (Resources/MapArt.asset); đừng sửa tay.
    /// </summary>
    public sealed class MapArt : ScriptableObject
    {
        [Serializable]
        public sealed class Picture
        {
            public int id;
            public Texture2D texture;
        }

        public List<Picture> pictures = new List<Picture>();

        public static MapArt Load() => Resources.Load<MapArt>("MapArt");

        /// <summary>Ảnh GameAssets/maps/&lt;id&gt;.png, hoặc null.</summary>
        public Texture2D Texture(int id) => pictures.Find(p => p.id == id)?.texture;
    }
}
