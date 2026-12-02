using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class AttackArt : ScriptableObject
    {
        public Sprite focus;

        static AttackArt _loaded;
        public static AttackArt Load() => _loaded != null ? _loaded : _loaded = GameContent.Load<AttackArt>(AttackViewSpec.ArtResource);
    }
}
