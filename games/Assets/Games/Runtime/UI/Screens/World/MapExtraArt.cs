using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/map-entities.md#đồ-rơi-trên-bản-đồ
    public sealed class MapExtraArt : ScriptableObject
    {
        [Serializable]
        public sealed class Clip
        {
            public string key;
            public AudioClip[] clips = new AudioClip[0];
        }

        public Texture2D chest;
        public Texture2D[] bubbles = new Texture2D[0];
        public Texture2D[] tails = new Texture2D[0];
        public List<Clip> sounds = new List<Clip>();

        readonly Dictionary<Texture2D, Sprite> _patches = new Dictionary<Texture2D, Sprite>();

        public Sprite NinePatch(Texture2D texture, int border)
        {
            if (texture == null) return null;
            if (_patches.TryGetValue(texture, out Sprite s)) return s;
            float b = border * MapExtraViewSpec.BubbleTexelsPerUnit;
            s = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), MapEntityViewSpec.NinePatchPixelsPerUnit, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            _patches[texture] = s;
            return s;
        }

        public AudioClip Sound(string key)
        {
            foreach (Clip c in sounds)
                if (c != null && c.key == key && c.clips.Length > 0) return c.clips[0];
            return null;
        }

        static MapExtraArt _loaded;
        public static MapExtraArt Load() => _loaded != null ? _loaded : _loaded = Resources.Load<MapExtraArt>(MapExtraViewSpec.ArtResource);
    }

    static class MapSounds
    {
        public static void Play(string key)
        {
            float level = HudPrefs.EffectsLevel;
            if (Application.isBatchMode || level <= 0) return;
            AudioClip clip = MapExtraArt.Load() is MapExtraArt art ? art.Sound(key) : null;
            if (clip == null) return;
            Camera cam = Camera.main;
            AudioSource src = cam == null ? null : cam.TryGetComponent(out AudioSource found) ? found : cam.gameObject.AddComponent<AudioSource>();
            if (src != null) src.PlayOneShot(clip, level);
        }
    }
}
