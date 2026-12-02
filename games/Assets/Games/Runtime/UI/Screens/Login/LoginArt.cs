using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class LoginArt : ScriptableObject
    {
        public Sprite background, panel, input, orange, green, red, checkOff, checkOn, age;
        public Sprite blue;
        /// <summary>Nền màn tải (ui/x1/splash.jpg).</summary>
        public Sprite splash;
        public Font body, heading, field;

        public static LoginArt Load() => Resources.Load<LoginArt>(LoginScreenSpec.ArtResource);
    }
}
