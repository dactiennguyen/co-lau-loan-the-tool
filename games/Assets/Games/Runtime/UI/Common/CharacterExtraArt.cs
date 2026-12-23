using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    public sealed class CharacterExtraArt : ScriptableObject
    {
        [Serializable]
        public sealed class Effect
        {
            [Tooltip("Mã .fx: cánh = graphic + 99 (130099, 130199), hào quang = 9109 + phần (9110…9112)")]
            public int id;
            public Texture2D image;
            public TextAsset fx;
        }

        [Serializable]
        public sealed class Pet
        {
            [Tooltip("Mã thú cưng 9300…9399 (pet_<id>.png + pet_<id>.pet)")]
            public int id;
            public Texture2D image;
            public TextAsset json;
        }

        public List<Effect> effects = new List<Effect>();
        public List<Pet> pets = new List<Pet>();

        readonly Dictionary<int, FxSheet> _fx = new Dictionary<int, FxSheet>();
        readonly Dictionary<int, PetSheet> _pets = new Dictionary<int, PetSheet>();

        public FxSheet Fx(int id, out Texture2D image)
        {
            image = null;
            Effect e = effects.Find(x => x.id == id);
            if (e == null) return null;
            image = e.image;
            if (_fx.TryGetValue(id, out FxSheet s)) return s;
            try { s = e.fx != null ? FxSheet.Read(e.fx.bytes) : null; }
            catch (Exception ex) { Debug.LogWarning($"{id}.fx: {ex.Message}"); s = null; }
            _fx[id] = s;
            return s;
        }

        public PetSheet PetSheet(int id, out Texture2D image)
        {
            image = null;
            Pet p = pets.Find(x => x.id == id);
            if (p == null) return null;
            image = p.image;
            if (_pets.TryGetValue(id, out PetSheet s)) return s;
            try { s = p.json != null ? Core.Art.PetSheet.Parse(p.json.text) : null; }
            catch (Exception ex) { Debug.LogWarning($"pet_{id}: {ex.Message}"); s = null; }
            _pets[id] = s;
            return s;
        }

        static CharacterExtraArt _loaded;

        public static CharacterExtraArt Load() => _loaded != null ? _loaded : _loaded = GameContent.Load<CharacterExtraArt>(CharacterRigSpec.ExtraArtResource);
    }
}
