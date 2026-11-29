using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>Các phần quanh khung đăng nhập/đăng ký: logo, phiên bản, nút thoát, độ tuổi, FPS, xóa dữ liệu.</summary>
    static class AuthChrome
    {
        public static Text Build(RectTransform root, GameApp app)
        {
            var c = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
            if (UiKit.Theme.logo != null)
            {
                Image logo = UiKit.Image("Logo", root, Color.white, UiKit.Theme.logo);
                logo.preserveAspect = true;
                UiKit.Corner(logo.rectTransform, new Vector2(0.5f, 1), UiSpec.Chrome.LogoSize, new Vector2(0, UiSpec.Chrome.LogoTop));
            }
            else
            {
                Text t = UiKit.Label("Logo", root, app.title, 30, c, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Corner(t.rectTransform, new Vector2(0.5f, 1), new Vector2(500, UiSpec.Chrome.LogoSize.y), new Vector2(0, UiSpec.Chrome.LogoTop));
            }

            Text version = UiKit.Label("Version", root, $"Phiên bản: {GameApp.Version}", UiSpec.Chrome.VersionFont, c, TextAnchor.UpperRight, FontStyle.Bold);
            UiKit.Corner(version.rectTransform, new Vector2(1, 1), new Vector2(300, 26), UiSpec.Chrome.VersionMargin);

            Button quit = UiKit.Button("Quit", root, "Thoát game", Quit, false, UiSpec.Chrome.QuitSize.y);
            ((Image)quit.targetGraphic).color = new Color32(0xC8, 0x2A, 0x2A, 0xFF);
            quit.GetComponentInChildren<Text>().color = Color.white;
            UiKit.Corner((RectTransform)quit.transform, new Vector2(1, 1), UiSpec.Chrome.QuitSize, UiSpec.Chrome.QuitMargin);

            Image age = UiKit.Image("Age", root, new Color(0, 0, 0, 0.85f));
            UiKit.Corner(age.rectTransform, new Vector2(0, 1), UiSpec.Chrome.AgeSize, UiSpec.Chrome.AgeMargin);
            Text ageText = UiKit.Label("Text", age.transform, "18+  Chơi quá 180 phút một ngày sẽ ảnh hưởng xấu đến sức khoẻ.", 15, c);
            UiKit.Stretch(ageText.rectTransform).offsetMin = new Vector2(10, 4);
            ageText.rectTransform.offsetMax = new Vector2(-10, -4);

            Text fps = UiKit.Label("Fps", root, "", UiSpec.Chrome.BottomFont, c, TextAnchor.LowerLeft, FontStyle.Bold);
            UiKit.Corner(fps.rectTransform, new Vector2(0, 0), new Vector2(300, 26), new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));

            ClearButton(root);
            return fps;
        }

        internal static void ClearButton(RectTransform root)
        {
            Button clear = UiKit.Link("Clear", root, "Xóa dữ liệu", () => ConfirmClear(root), UiSpec.Chrome.BottomFont);
            clear.GetComponent<Text>().color = Color.white;
            clear.GetComponent<Text>().alignment = TextAnchor.LowerRight;
            UiKit.Corner((RectTransform)clear.transform, new Vector2(1, 0), new Vector2(200, 26), new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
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
            UiKit.Notice(root.GetComponentInParent<Canvas>().transform, "Thông báo", "Đã xóa dữ liệu ghi nhớ trên máy (tên tài khoản, máy chủ đã chọn).");
        }

        /// <summary>Khung có thẻ tiêu đề vắt trên mép trên.</summary>
        public static RectTransform Panel(RectTransform root, string title, Vector2 size, Vector2 offset, UnityEngine.Rect titleRect)
        {
            Image panel = UiKit.Image("Panel", root, UiKit.Theme.panel, UiKit.Theme.panelSprite != null ? UiKit.Theme.panelSprite : UiKit.Rounded);
            UiKit.Center(panel.rectTransform, size, offset);
            Image tab = UiKit.Image("TitleTab", panel.transform, UiKit.Theme.buttonSprite != null ? Color.white : (Color)new Color32(0x1D, 0x4E, 0xA8, 0xFF),
                UiKit.Theme.buttonSprite != null ? UiKit.Theme.buttonSprite : UiKit.Rounded);
            UiKit.Place(tab.rectTransform, titleRect);
            Text t = UiKit.Label("Title", tab.transform, title, UiSpec.Login.TitleFont, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch(t.rectTransform);
            return panel.rectTransform;
        }

        public static InputField Input(RectTransform panel, string name, string placeholder, bool password, int max, UnityEngine.Rect r)
        {
            InputField f = UiKit.Input(name, panel, placeholder, password, max);
            UiKit.Place((RectTransform)f.transform, r);
            f.textComponent.fontSize = UiSpec.Login.InputFont;
            ((Text)f.placeholder).fontSize = UiSpec.Login.InputFont;
            return f;
        }

        public static Button Button(RectTransform panel, string name, string label, System.Action click, Color color, UnityEngine.Rect r)
        {
            Button b = UiKit.Button(name, panel, label, click, true, r.height);
            if (UiKit.Theme.buttonSprite == null) ((Image)b.targetGraphic).color = color;
            Text t = b.GetComponentInChildren<Text>();
            t.color = Color.white;
            t.fontSize = UiSpec.Login.ButtonFont;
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
            label.fontSize = UiSpec.Login.TextFont;
            label.color = UiKit.Theme.text;
            string link = "#" + ColorUtility.ToHtmlStringRGB(UiKit.Theme.primary);
            label.text = $"Tôi đã đọc và đồng ý với <color={link}><b>Điều khoản</b></color>\nvà <color={link}><b>Chính sách bảo mật</b></color>.";
            return toggle;
        }

        public static readonly Color Orange = new Color32(0xE0, 0x5A, 0x1C, 0xFF);
        public static readonly Color Green = new Color32(0x4C, 0xA8, 0x2A, 0xFF);
        public static readonly Color Blue = new Color32(0x2A, 0x6C, 0xD8, 0xFF);
    }
}
