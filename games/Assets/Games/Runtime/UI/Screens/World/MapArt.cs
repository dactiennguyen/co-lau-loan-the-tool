using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class MapArt : ScriptableObject
    {
        [Serializable]
        public sealed class Picture
        {
            public int id;
            public Texture2D texture;
        }

        public List<Picture> pictures = new List<Picture>();

        public static MapArt Load() => GameContent.Load<MapArt>(MapViewSpec.ArtResource);

        public Texture2D Texture(int id) => pictures.Find(p => p.id == id)?.texture;
    }
}
