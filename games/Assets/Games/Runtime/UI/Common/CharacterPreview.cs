using System.Collections.Generic;
using Games.Core.Auth;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public sealed class CharacterPreview
    {
        readonly Image body, head, hairBack, hairTop, eyeL, eyeR, mouth;

        internal static Sprite Circle => UiKit.Circle;

        public CharacterPreview(RectTransform stage)
        {
            body = Part("Body", stage, UiKit.Rounded, CharacterPreviewSpec.Parts.BodySize, CharacterPreviewSpec.Parts.BodyPos);
            hairBack = Part("HairBack", stage, Circle, CharacterPreviewSpec.Parts.HairBackSize, CharacterPreviewSpec.Parts.HairBackPos);
            head = Part("Head", stage, Circle, CharacterPreviewSpec.Parts.HeadSize, CharacterPreviewSpec.Parts.HeadPos);
            hairTop = Part("HairTop", stage, UiKit.Rounded, CharacterPreviewSpec.Parts.HairTopSize, CharacterPreviewSpec.Parts.HairTopPos);
            eyeL = Part("EyeL", stage, Circle, CharacterPreviewSpec.Parts.EyeSize, CharacterPreviewSpec.Parts.EyeLPos);
            eyeR = Part("EyeR", stage, Circle, CharacterPreviewSpec.Parts.EyeSize, CharacterPreviewSpec.Parts.EyeRPos);
            mouth = Part("Mouth", stage, UiKit.Rounded, CharacterPreviewSpec.Parts.MouthSize, CharacterPreviewSpec.Parts.MouthPos);
        }

        static Image Part(string name, RectTransform parent, Sprite sprite, Vector2 size, Vector2 pos)
        {
            Image img = UiKit.Image(name, parent, Color.white, sprite);
            UiKit.Center(img.rectTransform, size, pos);
            return img;
        }

        public void Show(Appearance a, CharacterOptionSet options)
        {
            Color skin = UiKit.FromArgb(options.Get(CharacterOptionSet.Skin, a.skin).MainColor);
            Color hair = UiKit.FromArgb(options.Get(CharacterOptionSet.HairColor, a.hairTint).MainColor);
            head.color = skin;
            Color cloth = a.gender == CharacterPreviewSpec.Colors.FemaleGender ? CharacterPreviewSpec.Colors.ClothFemale : CharacterPreviewSpec.Colors.ClothMale;
            body.color = Color.Lerp(skin, cloth, CharacterPreviewSpec.Colors.ClothMix);
            hairBack.color = hairTop.color = hair;
            var eye = CharacterPreviewSpec.Colors.Eye;
            eyeL.color = eyeR.color = eye;
            mouth.color = CharacterPreviewSpec.Colors.Mouth;

            float[] spread = CharacterPreviewSpec.Face.Spread;
            Vector2[] eyeSize = CharacterPreviewSpec.Face.EyeSize;
            float[] mouthW = CharacterPreviewSpec.Face.MouthWidth;
            int f = Mathf.Clamp(a.face, 0, spread.Length - 1);
            eyeL.rectTransform.anchoredPosition = new Vector2(-spread[f], CharacterPreviewSpec.Face.EyeY);
            eyeR.rectTransform.anchoredPosition = new Vector2(spread[f], CharacterPreviewSpec.Face.EyeY);
            eyeL.rectTransform.sizeDelta = eyeR.rectTransform.sizeDelta = eyeSize[f];
            mouth.rectTransform.sizeDelta = new Vector2(mouthW[f], CharacterPreviewSpec.Face.MouthHeight);

            Vector2[] backSize = CharacterPreviewSpec.Hair.BackSize;
            Vector2[] backPos = CharacterPreviewSpec.Hair.BackPos;
            Vector2[] topSize = CharacterPreviewSpec.Hair.TopSize;
            Vector2[] topPos = CharacterPreviewSpec.Hair.TopPos;
            int h = Mathf.Clamp(a.hair, 0, backSize.Length - 1);
            hairBack.rectTransform.sizeDelta = backSize[h];
            hairBack.rectTransform.anchoredPosition = backPos[h];
            hairBack.enabled = backSize[h] != Vector2.zero;
            hairTop.rectTransform.sizeDelta = topSize[h];
            hairTop.rectTransform.anchoredPosition = topPos[h];
        }
    }
}
