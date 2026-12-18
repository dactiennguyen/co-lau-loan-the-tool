using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    /// <summary>Đồ vẽ hiệu ứng vũ khí +17…+20. Nằm trong bản cài (Resources): nhỏ, và không phải đổi đời dữ liệu tải sau.</summary>
    public sealed class WeaponBlazeArt : ScriptableObject
    {
        [Tooltip("Games/UI Weapon Blaze")]
        public Shader blazeShader;
        [Tooltip("Games/UI Weapon Rim")]
        public Shader rimShader;
        [Tooltip("Vầng chém theo hệ: lửa, sét, băng")]
        public Texture2D[] crescents = new Texture2D[0];
        [Tooltip("flames.json (design/gear-art/plus20/bake.py)")]
        public TextAsset flames;
        [Tooltip("Mảnh sét quanh người +19/+20: bolts.png (design/gear-art/plus20/bolts.py)")]
        public Texture2D bolts;

        Dictionary<int, BlazeWeapon> _weapons;
        BodyOutlines _outlines;

        /// <summary>Viền người cho sét +19/+20, chung cho mọi nhân vật.</summary>
        public BodyOutlines Outlines => _outlines ??= new BodyOutlines();

        /// <summary>Chân lửa của tấm vũ khí; null khi vũ khí không có hiệu ứng trên +16.</summary>
        public BlazeWeapon Find(int metaId)
        {
            if (_weapons == null)
            {
                try { _weapons = flames != null ? BlazeWeapon.Parse(flames.text) : new Dictionary<int, BlazeWeapon>(); }
                catch (Exception e)
                {
                    Debug.LogWarning($"flames.json: {e.Message}");
                    _weapons = new Dictionary<int, BlazeWeapon>();
                }
            }
            return _weapons.TryGetValue(metaId, out BlazeWeapon w) ? w : null;
        }

        static WeaponBlazeArt _loaded;

        public static WeaponBlazeArt Load() => _loaded != null ? _loaded : _loaded = Resources.Load<WeaponBlazeArt>(WeaponBlazeViewSpec.ArtResource);
    }
}
