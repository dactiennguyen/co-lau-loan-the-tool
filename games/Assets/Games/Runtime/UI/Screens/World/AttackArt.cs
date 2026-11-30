using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class AttackArt : ScriptableObject
    {
        public Sprite focus;

        static AttackArt loaded;
        public static AttackArt Load() => loaded != null ? loaded : loaded = Resources.Load<AttackArt>(AttackViewSpec.ArtResource);
    }
}
