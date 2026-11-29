using System;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    public sealed partial class LoginScreen
    {
        static readonly Color Ink = new Color32(0x15, 0x23, 0x65, 255);

        void BuildArtwork(RectTransform root, LoginArt art)
        {
            var background = UiKit.Image("LoginBackground", root, Color.white, art.background);
            UiKit.Stretch(background.rectTransform);
            background.raycastTarget = false;

            var age = UiKit.Image("Age", root, Color.white, art.age);
            UiKit.Corner(age.rectTransform, new Vector2(0, 1), UiSpec.Chrome.AgeSize, UiSpec.Chrome.AgeMargin);
            age.raycastTarget = false;

            // Logo gốc đã được bỏ khỏi kho theo yêu cầu; dùng tên dự án hiện tại.
            var title = ArtText("GameTitle", root, App.title, art.heading, 30, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Corner(title.rectTransform, new Vector2(0.5f, 1), new Vector2(400, 70), new Vector2(0, 24));
            var version = ArtText("Version", root, $"Phiên bản: {GameApp.Version}", art.body, UiSpec.Chrome.VersionFont,
                Color.white, TextAnchor.UpperRight);
            UiKit.Corner(version.rectTransform, new Vector2(1, 1), new Vector2(300, 28), UiSpec.Chrome.VersionMargin);
            var quit = ArtButton(root, "Quit", "Thoát game", art.red, art, () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
            UiKit.Corner((RectTransform)quit.transform, new Vector2(1, 1), UiSpec.Chrome.QuitSize, UiSpec.Chrome.QuitMargin);

            // Ảnh đã chứa cả thẻ tiêu đề: không chồng thêm một nút xanh lên ảnh.
            var panelImage = UiKit.Image("LoginPanel", root, Color.white, art.panel);
            var panel = UiKit.Center(panelImage.rectTransform, UiSpec.Login.ArtworkPanelSize, UiSpec.Login.ArtworkPanelOffset);
            var heading = ArtText("Title", panel, "ĐĂNG NHẬP", art.heading, UiSpec.Login.TitleFont,
                Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Place(heading.rectTransform, UiSpec.Login.ArtworkTitle);

            username = ArtInput(panel, "Username", "Tên tài khoản", false, AccountRules.UsernameMax, UiSpec.Login.Username, art);
            password = ArtInput(panel, "Password", "Mật khẩu", true, AccountRules.PasswordMax, UiSpec.Login.Password, art);
            remember = ArtToggle(panel, "Remember", "Ghi nhớ tài khoản", GameApp.Prefs.Remember, art);
            UiKit.Place((RectTransform)remember.transform, ArtworkRect(UiSpec.Login.Remember));
            message = ArtText("Message", panel, "", art.body, 15, new Color32(165, 28, 28, 255), TextAnchor.MiddleCenter);
            UiKit.Place(message.rectTransform, ArtworkRect(new UnityEngine.Rect(31, 190, 393, 44)));
            submitButton = ArtButton(panel, "Login", "ĐĂNG NHẬP", art.orange, art, Submit);
            UiKit.Place((RectTransform)submitButton.transform, ArtworkRect(UiSpec.Login.LoginButton));
            var register = ArtButton(panel, "ToRegister", "ĐĂNG KÝ", art.green, art, () => App.Show<RegisterScreen>());
            UiKit.Place((RectTransform)register.transform, ArtworkRect(UiSpec.Login.RegisterButton));
            agree = ArtToggle(panel, "Agree", "Tôi đã đọc và đồng ý với <color=#0000FF>Điều khoản</color>\nvà <color=#0000FF>Chính sách bảo mật</color>.", true, art);
            UiKit.Place((RectTransform)agree.transform, ArtworkRect(new UnityEngine.Rect(33, 285, 393, 42)));
            UiKit.Place(agree.targetGraphic.rectTransform, new UnityEngine.Rect(0, 4, 25, 25));
            var agreement = agree.transform.Find("Label").GetComponent<Text>();
            agreement.alignment = TextAnchor.UpperLeft;

            fps = ArtText("Fps", root, "", art.heading, UiSpec.Chrome.BottomFont, Color.white, TextAnchor.LowerLeft, true);
            UiKit.Corner(fps.rectTransform, new Vector2(0, 0), new Vector2(300, 28), new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
            var clearText = ArtText("Clear", root, "Xóa dữ liệu", art.body, UiSpec.Chrome.BottomFont, Color.white, TextAnchor.LowerRight);
            clearText.raycastTarget = true;
            var clear = clearText.gameObject.AddComponent<Button>();
            clear.targetGraphic = clearText;
            clear.onClick.AddListener(() =>
            {
                GameApp.Prefs.LastUser = "";
                GameApp.Prefs.Remember = false;
                username.text = password.text = "";
                remember.isOn = false;
                Say(message, "Đã xóa tài khoản ghi nhớ trên máy.", true);
            });
            UiKit.Corner(clearText.rectTransform, new Vector2(1, 0), new Vector2(200, 28), new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
        }

        static UnityEngine.Rect ArtworkRect(UnityEngine.Rect rect)
        {
            rect.y += UiSpec.Login.ArtworkTop;
            return rect;
        }

        static Text ArtText(string name, Transform parent, string text, Font font, int size, Color color,
            TextAnchor alignment, bool outline = false)
        {
            var t = UiKit.Label(name, parent, text, size, color, alignment);
            t.font = font;
            if (outline)
            {
                var stroke = t.gameObject.AddComponent<Outline>();
                stroke.effectColor = new Color(0.02f, 0.03f, 0.07f, 1);
                stroke.effectDistance = new Vector2(1, -1);
                stroke.useGraphicAlpha = true;
            }
            return t;
        }

        static Button ArtButton(Transform parent, string name, string label, Sprite sprite, LoginArt art, Action onClick)
        {
            var image = UiKit.Image(name, parent, Color.white, sprite);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1);
            colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.65f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            var t = ArtText("Label", image.transform, label, art.heading, UiSpec.Login.ButtonFont, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(t.rectTransform);
            return button;
        }

        static InputField ArtInput(Transform parent, string name, string placeholder, bool password, int maxLength,
            UnityEngine.Rect rect, LoginArt art)
        {
            var image = UiKit.Image(name, parent, Color.white, art.input);
            UiKit.Place(image.rectTransform, ArtworkRect(rect));
            var text = ArtText("Text", image.transform, "", art.field, UiSpec.Login.InputFont, Ink, TextAnchor.MiddleLeft);
            var hint = ArtText("Placeholder", image.transform, placeholder, art.field, UiSpec.Login.InputFont,
                new Color32(87, 110, 149, 255), TextAnchor.MiddleLeft);
            foreach (var label in new[] { text, hint })
            {
                UiKit.Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(12, 4);
                label.rectTransform.offsetMax = new Vector2(-12, -4);
                label.supportRichText = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Truncate;
            }
            var input = image.gameObject.AddComponent<InputField>();
            input.targetGraphic = image;
            input.textComponent = text;
            input.placeholder = hint;
            input.characterLimit = maxLength;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            input.customCaretColor = true;
            input.caretColor = Ink;
            input.selectionColor = new Color(0.3f, 0.5f, 0.9f, 0.3f);
            input.transition = Selectable.Transition.ColorTint;
            var colors = input.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(0.94f, 0.98f, 1, 1);
            colors.pressedColor = colors.selectedColor;
            input.colors = colors;
            return input;
        }

        static Toggle ArtToggle(Transform parent, string name, string label, bool on, LoginArt art)
        {
            var row = UiKit.Node(name, parent);
            var box = UiKit.Image("Box", row, Color.white, art.checkOff);
            UiKit.Place(box.rectTransform, new UnityEngine.Rect(0, 0, 25, 25));
            var check = UiKit.Image("Check", box.transform, Color.white, art.checkOn);
            UiKit.Stretch(check.rectTransform);
            check.raycastTarget = false;
            var text = ArtText("Label", row, label, art.body, UiSpec.Login.TextFont, Color.black, TextAnchor.MiddleLeft);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(29, 0);
            text.raycastTarget = true;
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.isOn = on;
            return toggle;
        }
    }
}
