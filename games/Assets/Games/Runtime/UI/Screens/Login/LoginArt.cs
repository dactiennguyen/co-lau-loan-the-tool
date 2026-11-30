using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class LoginArt : ScriptableObject
    {
        public Sprite background, panel, input, orange, green, red, checkOff, checkOn, age;
        public Sprite blue;
        public Font body, heading, field;

        public static LoginArt Load() => Resources.Load<LoginArt>(LoginScreenSpec.ArtResource);
    }
}
