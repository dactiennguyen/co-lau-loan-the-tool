using Games.Core.Auth;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.AuthArtSpec.Fallback;

namespace Games.UI.Screens
{
    static class AuthChrome
    {
        public static Text Build(RectTransform root, GameApp app)
        {
            Color c = UiColor.Of(Palette.White);
            if (UiKit.Theme.logo != null)
            {
                Image logo = UiKit.Image("Logo", root, Color.white, UiKit.Theme.logo);
                logo.preserveAspect = true;
                UiKit.Corner(logo.rectTransform, new Vector2(0.5f, 1), UiSpec.Chrome.LogoSize, new Vector2(0, UiSpec.Chrome.LogoTop));
            }
            else
            {
                Text t = UiKit.Label("Logo", root, app.title, Spec.LogoFont, c, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Corner(t.rectTransform, new Vector2(0.5f, 1), new Vector2(Spec.LogoWidth, UiSpec.Chrome.LogoSize.y), new Vector2(0, UiSpec.Chrome.LogoTop));
            }

            Text version = UiKit.Label("Version", root, $"Phiên bản: {AppSpec.Version}", UiSpec.Chrome.VersionFont, c, TextAnchor.UpperRight, FontStyle.Bold);
            UiKit.Corner(version.rectTransform, new Vector2(1, 1), Spec.VersionSize, UiSpec.Chrome.VersionMargin);

            Button quit = UiKit.Button("Quit", root, "Thoát game", Quit, false, UiSpec.Chrome.QuitSize.y);
            ((Image)quit.targetGraphic).color = UiColor.Of(Spec.QuitRed);
            quit.GetComponentInChildren<Text>().color = Color.white;
            UiKit.Corner((RectTransform)quit.transform, new Vector2(1, 1), UiSpec.Chrome.QuitSize, UiSpec.Chrome.QuitMargin);

            Image age = UiKit.Image("Age", root, UiColor.Of(Palette.Black, Spec.AgeBackgroundAlpha));
            UiKit.Corner(age.rectTransform, new Vector2(0, 1), UiSpec.Chrome.AgeSize, UiSpec.Chrome.AgeMargin);
            Text ageText = UiKit.Label("Text", age.transform, "18+  Chơi quá 180 phút một ngày sẽ ảnh hưởng xấu đến sức khoẻ.", Spec.AgeFont, c);
            UiKit.Stretch(ageText.rectTransform).offsetMin = Spec.AgeTextInset;
            ageText.rectTransform.offsetMax = -Spec.AgeTextInset;

            Text fps = UiKit.Label("Fps", root, "", UiSpec.Chrome.BottomFont, c, TextAnchor.LowerLeft, FontStyle.Bold);
            UiKit.Corner(fps.rectTransform, new Vector2(0, 0), Spec.FpsSize, new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
            FpsPingLabel.Attach(fps, () => app.Services?.Network?.Ping ?? -1);

            ClearButton(root);
            return fps;
        }

        internal static void ClearButton(RectTransform root)
        {
            Button clear = UiKit.Link("Clear", root, "Xóa dữ liệu", () => ConfirmClear(root), UiSpec.Chrome.BottomFont);
            clear.GetComponent<Text>().color = Color.white;
            clear.GetComponent<Text>().alignment = TextAnchor.LowerRight;
            UiKit.Corner((RectTransform)clear.transform, new Vector2(1, 0), Spec.ClearSize, new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static void ConfirmClear(RectTransform root)
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            UiKit.Notice(root.GetComponentInParent<Canvas>().transform, "Thông báo", "Đã xóa dữ liệu ghi nhớ trên máy (tài khoản và mật khẩu đã ghi nhớ).");
        }

        public static RectTransform Panel(RectTransform root, string title, Vector2 size, Vector2 offset, UnityEngine.Rect titleRect)
        {
            Image panel = UiKit.Image("Panel", root, UiKit.Theme.panel, UiKit.Theme.panelSprite != null ? UiKit.Theme.panelSprite : UiKit.Rounded);
            UiKit.Center(panel.rectTransform, size, offset);
            Image tab = UiKit.Image("TitleTab", panel.transform, UiKit.Theme.buttonSprite != null ? Color.white : UiColor.Of(Spec.TitleTabBlue),
                UiKit.Theme.buttonSprite != null ? UiKit.Theme.buttonSprite : UiKit.Rounded);
            UiKit.Place(tab.rectTransform, titleRect);
            Text t = UiKit.Label("Title", tab.transform, title, LoginScreenSpec.TitleFont, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch(t.rectTransform);
            return panel.rectTransform;
        }

        public static InputField Input(RectTransform panel, string name, string placeholder, bool password, int max, UnityEngine.Rect r)
        {
            InputField f = UiKit.Input(name, panel, placeholder, password, max);
            UiKit.Place((RectTransform)f.transform, r);
            f.textComponent.fontSize = LoginScreenSpec.InputFont;
            ((Text)f.placeholder).fontSize = LoginScreenSpec.InputFont;
            return f;
        }

        public static Button Button(RectTransform panel, string name, string label, System.Action click, Color color, UnityEngine.Rect r)
        {
            Button b = UiKit.Button(name, panel, label, click, true, r.height);
            if (UiKit.Theme.buttonSprite == null) ((Image)b.targetGraphic).color = color;
            Text t = b.GetComponentInChildren<Text>();
            t.color = Color.white;
            t.fontSize = LoginScreenSpec.ButtonFont;
            UiKit.Place((RectTransform)b.transform, r);
            return b;
        }

        public static Toggle Agree(RectTransform panel, UnityEngine.Rect box, UnityEngine.Rect text, bool on)
        {
            Toggle toggle = UiKit.Toggle("Agree", panel, "", on);
            var rt = (RectTransform)toggle.transform;
            UiKit.Place(rt, new UnityEngine.Rect(box.x, box.y, text.xMax - box.x, text.height));
            rt.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            UiKit.Size(toggle.targetGraphic.gameObject, height: box.height, width: box.width);
            Text label = rt.Find("Label").GetComponent<Text>();
            label.supportRichText = true;
            label.fontSize = LoginScreenSpec.TextFont;
            label.color = UiKit.Theme.text;
            string link = "#" + ColorUtility.ToHtmlStringRGB(UiKit.Theme.primary);
            label.text = $"Tôi đã đọc và đồng ý với <color={link}><b>Điều khoản</b></color>\nvà <color={link}><b>Chính sách bảo mật</b></color>.";
            return toggle;
        }

        public static readonly Color Orange = UiColor.Of(Spec.ButtonOrange);
        public static readonly Color Green = UiColor.Of(Spec.ButtonGreen);
        public static readonly Color Blue = UiColor.Of(Spec.ButtonBlue);
    }
}
