using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>Nhân vật xem trước bằng khối màu (hình tạm, không dùng hình của game nào).</summary>
    public sealed class CharacterPreview
    {
        static Sprite circle;
        readonly Image body, head, hairBack, hairTop, eyeL, eyeR, mouth;

        static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(n / 2f - d) * 255));
                }
                tex.SetPixels32(px);
                tex.Apply();
                circle = Sprite.Create(tex, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                return circle;
            }
        }

        public CharacterPreview(RectTransform stage)
        {
            body = Part("Body", stage, UiKit.Rounded, new Vector2(150, 190), new Vector2(0, -110));
            hairBack = Part("HairBack", stage, Circle, new Vector2(190, 190), new Vector2(0, 70));
            head = Part("Head", stage, Circle, new Vector2(160, 160), new Vector2(0, 60));
            hairTop = Part("HairTop", stage, UiKit.Rounded, new Vector2(170, 60), new Vector2(0, 120));
            eyeL = Part("EyeL", stage, Circle, new Vector2(18, 22), new Vector2(-30, 60));
            eyeR = Part("EyeR", stage, Circle, new Vector2(18, 22), new Vector2(30, 60));
            mouth = Part("Mouth", stage, UiKit.Rounded, new Vector2(34, 8), new Vector2(0, 20));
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
            // Áo theo giới tính (khối màu tạm): nam xanh, nữ hồng.
            Color cloth = a.gender == 1 ? new Color(0.62f, 0.3f, 0.45f) : new Color(0.25f, 0.3f, 0.45f);
            body.color = Color.Lerp(skin, cloth, 0.75f);
            hairBack.color = hairTop.color = hair;
            var eye = new Color(0.12f, 0.1f, 0.1f);
            eyeL.color = eyeR.color = eye;
            mouth.color = new Color(0.55f, 0.25f, 0.25f);

            // Khuôn mặt: khoảng cách và cỡ mắt, cỡ miệng.
            float[] spread = { 30, 26, 34, 28 };
            Vector2[] eyeSize = { new Vector2(18, 22), new Vector2(22, 14), new Vector2(16, 26), new Vector2(20, 20) };
            float[] mouthW = { 34, 24, 40, 18 };
            int f = Mathf.Clamp(a.face, 0, spread.Length - 1);
            eyeL.rectTransform.anchoredPosition = new Vector2(-spread[f], 60);
            eyeR.rectTransform.anchoredPosition = new Vector2(spread[f], 60);
            eyeL.rectTransform.sizeDelta = eyeR.rectTransform.sizeDelta = eyeSize[f];
            mouth.rectTransform.sizeDelta = new Vector2(mouthW[f], 8);

            // Kiểu tóc: phần tóc sau (dài/ngắn) và mái trên.
            Vector2[] backSize = { new Vector2(190, 190), new Vector2(176, 176), new Vector2(200, 260), new Vector2(210, 150), new Vector2(0, 0) };
            Vector2[] backPos = { new Vector2(0, 70), new Vector2(0, 66), new Vector2(0, 30), new Vector2(0, 90), Vector2.zero };
            Vector2[] topSize = { new Vector2(170, 60), new Vector2(150, 40), new Vector2(176, 70), new Vector2(120, 90), new Vector2(160, 30) };
            Vector2[] topPos = { new Vector2(0, 120), new Vector2(0, 128), new Vector2(0, 118), new Vector2(0, 140), new Vector2(0, 134) };
            int h = Mathf.Clamp(a.hair, 0, backSize.Length - 1);
            hairBack.rectTransform.sizeDelta = backSize[h];
            hairBack.rectTransform.anchoredPosition = backPos[h];
            hairBack.enabled = backSize[h] != Vector2.zero;
            hairTop.rectTransform.sizeDelta = topSize[h];
            hairTop.rectTransform.anchoredPosition = topPos[h];
        }
    }
}
