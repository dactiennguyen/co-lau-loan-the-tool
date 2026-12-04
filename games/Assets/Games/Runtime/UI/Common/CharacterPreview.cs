using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public sealed class CharacterPreview
    {
        readonly Image _body, _head, _hairBack, _hairTop, _eyeL, _eyeR, _mouth;

        internal static Sprite Circle => UiKit.Circle;

        public CharacterPreview(RectTransform stage)
        {
            _body = Part("Body", stage, UiKit.Rounded, CharacterPreviewSpec.Parts.BodySize, CharacterPreviewSpec.Parts.BodyPos);
            _hairBack = Part("HairBack", stage, Circle, CharacterPreviewSpec.Parts.HairBackSize, CharacterPreviewSpec.Parts.HairBackPos);
            _head = Part("Head", stage, Circle, CharacterPreviewSpec.Parts.HeadSize, CharacterPreviewSpec.Parts.HeadPos);
            _hairTop = Part("HairTop", stage, UiKit.Rounded, CharacterPreviewSpec.Parts.HairTopSize, CharacterPreviewSpec.Parts.HairTopPos);
            _eyeL = Part("EyeL", stage, Circle, CharacterPreviewSpec.Parts.EyeSize, CharacterPreviewSpec.Parts.EyeLPos);
            _eyeR = Part("EyeR", stage, Circle, CharacterPreviewSpec.Parts.EyeSize, CharacterPreviewSpec.Parts.EyeRPos);
            _mouth = Part("Mouth", stage, UiKit.Rounded, CharacterPreviewSpec.Parts.MouthSize, CharacterPreviewSpec.Parts.MouthPos);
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
            _head.color = skin;
            Color cloth = a.gender == CharacterPreviewSpec.Colors.FemaleGender ? CharacterPreviewSpec.Colors.ClothFemale : CharacterPreviewSpec.Colors.ClothMale;
            _body.color = Color.Lerp(skin, cloth, CharacterPreviewSpec.Colors.ClothMix);
            _hairBack.color = _hairTop.color = hair;
            Color eye = CharacterPreviewSpec.Colors.Eye;
            _eyeL.color = _eyeR.color = eye;
            _mouth.color = CharacterPreviewSpec.Colors.Mouth;

            float[] spread = CharacterPreviewSpec.Face.Spread;
            Vector2[] eyeSize = CharacterPreviewSpec.Face.EyeSize;
            float[] mouthW = CharacterPreviewSpec.Face.MouthWidth;
            int f = Mathf.Clamp(a.face, 0, spread.Length - 1);
            _eyeL.rectTransform.anchoredPosition = new Vector2(-spread[f], CharacterPreviewSpec.Face.EyeY);
            _eyeR.rectTransform.anchoredPosition = new Vector2(spread[f], CharacterPreviewSpec.Face.EyeY);
            _eyeL.rectTransform.sizeDelta = _eyeR.rectTransform.sizeDelta = eyeSize[f];
            _mouth.rectTransform.sizeDelta = new Vector2(mouthW[f], CharacterPreviewSpec.Face.MouthHeight);

            Vector2[] backSize = CharacterPreviewSpec.Hair.BackSize;
            Vector2[] backPos = CharacterPreviewSpec.Hair.BackPos;
            Vector2[] topSize = CharacterPreviewSpec.Hair.TopSize;
            Vector2[] topPos = CharacterPreviewSpec.Hair.TopPos;
            int h = Mathf.Clamp(a.hair, 0, backSize.Length - 1);
            _hairBack.rectTransform.sizeDelta = backSize[h];
            _hairBack.rectTransform.anchoredPosition = backPos[h];
            _hairBack.enabled = backSize[h] != Vector2.zero;
            _hairTop.rectTransform.sizeDelta = topSize[h];
            _hairTop.rectTransform.anchoredPosition = topPos[h];
        }
    }
}
