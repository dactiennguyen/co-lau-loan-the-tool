using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class CharacterCreateArt : ScriptableObject
    {
        public Sprite background, clothing, button;
        public Font buttonFont;
        public TextAsset clothingFrames;
        public Sprite[] hair, faces;
        public TextAsset[] hairFrames, faceFrames;
    }
}
