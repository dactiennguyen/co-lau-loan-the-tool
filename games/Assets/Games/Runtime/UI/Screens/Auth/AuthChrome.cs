using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.AuthArtSpec.Fallback;

namespace Games.UI.Screens
{
    static class AuthChrome
    {
        /// <param name="cleared">gọi sau khi nút "Xóa dữ liệu" đã xoá PlayerPrefs: màn đang hiện bỏ những gì nó còn giữ từ dữ liệu đó (màn
        /// Đăng nhập: tài khoản đã điền, chế độ đăng nhập bằng mã ghi nhớ).</param>
        public static Text Build(RectTransform root, GameApp app, System.Action cleared = null)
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
                Text t = UiKit.Label("Logo", root, app.title, TextStyle.Heading(Spec.LogoFont, c, TextAnchor.MiddleCenter));
                UiKit.Corner(t.rectTransform, new Vector2(0.5f, 1), new Vector2(Spec.LogoWidth, UiSpec.Chrome.LogoSize.y), new Vector2(0, UiSpec.Chrome.LogoTop));
            }

            Text version = UiKit.Label("Version", root, L.F("auth.chrome.version", ("version", AppSpec.Version)), TextStyle.Heading(UiSpec.Chrome.VersionFont, c, TextAnchor.UpperRight));
            UiKit.Corner(version.rectTransform, new Vector2(1, 1), Spec.VersionSize, UiSpec.Chrome.VersionMargin);

            Button quit = UiKit.Button("Quit", root, L.T("auth.chrome.quit"), () => AskQuit(root), false, UiSpec.Chrome.QuitSize.y);
            ((Image)quit.targetGraphic).color = UiColor.Of(Spec.QuitRed);
            quit.GetComponentInChildren<Text>().color = Color.white;
            UiKit.Corner((RectTransform)quit.transform, new Vector2(1, 1), UiSpec.Chrome.QuitSize, UiSpec.Chrome.QuitMargin);

            Image age = UiKit.Image("Age", root, UiColor.Of(Palette.Black, Spec.AgeBackgroundAlpha));
            UiKit.Corner(age.rectTransform, new Vector2(0, 1), UiSpec.Chrome.AgeSize, UiSpec.Chrome.AgeMargin);
            Text ageText = UiKit.Label("Text", age.transform, L.T("auth.chrome.age_warning"), TextStyle.Body(Spec.AgeFont, c));
            UiKit.Stretch(ageText.rectTransform).offsetMin = Spec.AgeTextInset;
            ageText.rectTransform.offsetMax = -Spec.AgeTextInset;

            Text fps = UiKit.Label("Fps", root, "", TextStyle.Heading(UiSpec.Chrome.BottomFont, c, TextAnchor.LowerLeft));
            UiKit.Corner(fps.rectTransform, new Vector2(0, 0), Spec.FpsSize, new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
            FpsPingLabel.Attach(fps, () => app.Services?.Network?.Ping ?? -1);

            ClearButton(root, app, cleared);
            return fps;
        }

        internal static void ClearButton(RectTransform root, GameApp app, System.Action cleared = null)
        {
            Button clear = UiKit.Link("Clear", root, L.T("auth.clear.button"), () => AskClear(root, () => ConfirmClear(root, app, cleared)), UiSpec.Chrome.BottomFont);
            clear.GetComponent<Text>().color = Color.white;
            clear.GetComponent<Text>().alignment = TextAnchor.LowerRight;
            UiKit.Corner((RectTransform)clear.transform, new Vector2(1, 0), Spec.ClearSize, new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
        }

        // docs/app/hud-windows.md#màn-đăng-nhập-thoát-game-và-xóa-dữ-liệu
        internal static void AskQuit(Transform root) =>
            UiKit.Ask(root, L.T("auth.chrome.quit_ask"), Quit, null, L.T("common.button.quit"), L.T("common.button.cancel"));

        // docs/app/hud-windows.md#màn-đăng-nhập-thoát-game-và-xóa-dữ-liệu
        internal static void AskClear(Transform root, System.Action clear) => UiKit.Ask(root, L.T("auth.clear.ask"), clear);

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static void ConfirmClear(RectTransform root, GameApp app, System.Action cleared)
        {
            // Mã ghi nhớ của máy này ở server (khi đang nối) cũng xoá: dữ liệu trên máy sắp mất, mã đó không ai dùng nữa.
            if (app != null && app.Services != null) app.Services.RemoteAuth?.ForgetDevice(AppPrefs.LastUser);
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            cleared?.Invoke();
            UiKit.Notice(root.GetComponentInParent<Canvas>().transform, L.T("auth.clear.done"));
        }

        public static RectTransform Panel(RectTransform root, string title, Vector2 size, Vector2 offset, UnityEngine.Rect titleRect)
        {
            Image panel = UiKit.Image("Panel", root, UiKit.Theme.panel, UiKit.Theme.panelSprite != null ? UiKit.Theme.panelSprite : UiKit.Rounded);
            UiKit.Center(panel.rectTransform, size, offset);
            Image tab = UiKit.Image("TitleTab", panel.transform, UiKit.Theme.buttonSprite != null ? Color.white : UiColor.Of(Spec.TitleTabBlue),
                UiKit.Theme.buttonSprite != null ? UiKit.Theme.buttonSprite : UiKit.Rounded);
            UiKit.Place(tab.rectTransform, titleRect);
            Text t = UiKit.Label("Title", tab.transform, title, TextStyle.Heading(LoginScreenSpec.TitleFont, Color.white, TextAnchor.MiddleCenter));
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
            Toggle toggle = UiKit.Toggle("Agree", panel, "", on, out Text label);
            var rt = (RectTransform)toggle.transform;
            UiKit.Place(rt, new UnityEngine.Rect(box.x, box.y, text.xMax - box.x, text.height));
            rt.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            UiKit.Size(toggle.targetGraphic.gameObject, height: box.height, width: box.width);
            label.supportRichText = true;
            label.fontSize = LoginScreenSpec.TextFont;
            label.color = UiKit.Theme.text;
            string link = "#" + ColorUtility.ToHtmlStringRGB(UiKit.Theme.primary);
            label.text = L.F("auth.agreement.rich", ("link", link));
            return toggle;
        }

        public static readonly Color Orange = UiColor.Of(Spec.ButtonOrange);
        public static readonly Color Green = UiColor.Of(Spec.ButtonGreen);
        public static readonly Color Blue = UiColor.Of(Spec.ButtonBlue);
    }
}
