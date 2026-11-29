using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>Màn khởi động: tên game và thanh tải, rồi sang đăng nhập.</summary>
    public sealed class SplashScreen : UiScreen
    {
        const float Duration = 1.4f;
        Image fill;
        Text status;
        float started;

        protected override void Build(RectTransform root)
        {
            if (Theme.logo != null)
            {
                Image logo = UiKit.Image("Logo", root, Color.white, Theme.logo);
                logo.preserveAspect = true;
                UiKit.Center(logo.rectTransform, UiSpec.Native.Logo, new Vector2(0, 60));
            }
            else
            {
                Text t = UiKit.Label("Title", root, App.title.ToUpperInvariant(), 52, Theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Center(t.rectTransform, new Vector2(900, 100), new Vector2(0, 60));
            }

            Image bar = UiKit.Image("Bar", root, Theme.field, UiKit.Rounded);
            UiKit.Center(bar.rectTransform, new Vector2(360, 12), new Vector2(0, -90));
            fill = UiKit.Image("Fill", bar.transform, Theme.primary, UiKit.Rounded);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            status = UiKit.Label("Status", root, "Đang tải…", 17, Theme.muted, TextAnchor.MiddleCenter);
            UiKit.Center(status.rectTransform, new Vector2(500, 26), new Vector2(0, -118));
        }

        public override void OnShow() => started = Time.time;

        protected override void Update()
        {
            float p = Mathf.Clamp01((Time.time - started) / Duration);
            fill.rectTransform.anchorMax = new Vector2(p, 1);
            status.text = p < 0.5f ? "Đang tải dữ liệu…" : p < 1 ? "Đang kết nối…" : "Xong";
            if (p >= 1) App.Show<LoginScreen>();
        }
    }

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

            Button clear = UiKit.Link("Clear", root, "Xóa dữ liệu", () => ConfirmClear(root), UiSpec.Chrome.BottomFont);
            clear.GetComponent<Text>().color = c;
            clear.GetComponent<Text>().alignment = TextAnchor.LowerRight;
            UiKit.Corner((RectTransform)clear.transform, new Vector2(1, 0), new Vector2(200, 26), new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
            return fps;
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

    public sealed class LoginScreen : UiScreen
    {
        InputField username, password;
        Toggle remember, agree;
        Button submitButton;
        Text message, fps;
        bool busy;

        protected override void Build(RectTransform root)
        {
            fps = AuthChrome.Build(root, App);
            RectTransform panel = AuthChrome.Panel(root, "ĐĂNG NHẬP", UiSpec.Login.PanelSize, UiSpec.Login.PanelOffset, UiSpec.Login.Title);
            username = AuthChrome.Input(panel, "Username", "Tên tài khoản", false, AccountRules.UsernameMax, UiSpec.Login.Username);
            password = AuthChrome.Input(panel, "Password", "Mật khẩu", true, AccountRules.PasswordMax, UiSpec.Login.Password);
            remember = UiKit.Toggle("Remember", panel, "Ghi nhớ tài khoản", GameApp.Prefs.Remember);
            UiKit.Place((RectTransform)remember.transform, UiSpec.Login.Remember);
            message = Message(panel);
            UiKit.Place(message.rectTransform, new UnityEngine.Rect(31, 190, 393, 44));
            submitButton = AuthChrome.Button(panel, "Login", "ĐĂNG NHẬP", Submit, AuthChrome.Orange, UiSpec.Login.LoginButton);
            AuthChrome.Button(panel, "ToRegister", "ĐĂNG KÝ", () => App.Show<RegisterScreen>(), AuthChrome.Green, UiSpec.Login.RegisterButton);
            agree = AuthChrome.Agree(panel, UiSpec.Login.AgreeBox, UiSpec.Login.AgreeText, true);
            Keyboard(Submit, username, password);
        }

        public override void OnShow()
        {
            Say(message, "");
            password.text = "";
            if (GameApp.Prefs.Remember && string.IsNullOrEmpty(username.text)) username.text = GameApp.Prefs.LastUser;
            Focus(string.IsNullOrEmpty(username.text) ? username : password);
        }

        protected override void Update()
        {
            fps.text = $"FPS: {Mathf.RoundToInt(1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f))}";
        }

        async void Submit()
        {
            if (busy) return;
            if (!agree.isOn)
            {
                Say(message, "Hãy đồng ý với Điều khoản và Chính sách bảo mật");
                return;
            }
            busy = true;
            SetBusy(true);
            Say(message, "");
            AuthResult r = await App.Auth.Login(username.text, password.text);
            busy = false;
            SetBusy(false);
            if (!r.Ok)
            {
                Say(message, r.Error);
                Focus(password);
                return;
            }
            GameApp.Prefs.Remember = remember.isOn;
            GameApp.Prefs.LastUser = remember.isOn ? r.Session.Username : "";
            App.Session = r.Session;
            App.Show<ServerSelectScreen>();
        }

        void SetBusy(bool on)
        {
            submitButton.interactable = !on;
            submitButton.GetComponentInChildren<Text>().text = on ? "ĐANG VÀO…" : "ĐĂNG NHẬP";
            username.interactable = password.interactable = !on;
        }
    }

    public sealed class RegisterScreen : UiScreen
    {
        InputField username, password, confirm;
        Toggle agree;
        Button submitButton;
        Text message, fps;
        bool busy;

        protected override void Build(RectTransform root)
        {
            fps = AuthChrome.Build(root, App);
            RectTransform panel = AuthChrome.Panel(root, "ĐĂNG KÝ", UiSpec.Register.PanelSize, UiSpec.Register.PanelOffset, UiSpec.Register.Title);
            username = AuthChrome.Input(panel, "Username", "Tên tài khoản", false, AccountRules.UsernameMax, UiSpec.Register.Username);
            Text hint = UiKit.Label("Hint", panel,
                $"{AccountRules.UsernameMin}–{AccountRules.UsernameMax} ký tự: chữ không dấu, số, dấu gạch dưới", 14, Theme.muted);
            UiKit.Place(hint.rectTransform, UiSpec.Register.Hint);
            password = AuthChrome.Input(panel, "Password", $"Mật khẩu (ít nhất {AccountRules.PasswordMin} ký tự)", true, AccountRules.PasswordMax, UiSpec.Register.Password);
            confirm = AuthChrome.Input(panel, "Confirm", "Nhập lại mật khẩu", true, AccountRules.PasswordMax, UiSpec.Register.Confirm);
            message = Message(panel);
            UiKit.Place(message.rectTransform, UiSpec.Register.Message);
            submitButton = AuthChrome.Button(panel, "Register", "ĐĂNG KÝ", Submit, AuthChrome.Green, UiSpec.Register.RegisterButton);
            AuthChrome.Button(panel, "Back", "QUAY LẠI", () => App.Show<LoginScreen>(), AuthChrome.Blue, UiSpec.Register.BackButton);
            agree = AuthChrome.Agree(panel, UiSpec.Register.AgreeBox, UiSpec.Register.AgreeText, true);
            Keyboard(Submit, username, password, confirm);
            username.onValueChanged.AddListener(_ => Validate());
            confirm.onValueChanged.AddListener(_ => Validate());
        }

        public override void OnShow()
        {
            username.text = password.text = confirm.text = "";
            Say(message, "");
            Focus(username);
        }

        protected override void Update()
        {
            fps.text = $"FPS: {Mathf.RoundToInt(1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f))}";
        }

        /// <summary>Báo lỗi ngay khi gõ cho tên tài khoản và mật khẩu nhập lại.</summary>
        void Validate()
        {
            string e = null;
            if (username.text.Length > 0) e = AccountRules.CheckUsername(username.text);
            if (e == null && confirm.text.Length > 0 && confirm.text != password.text) e = "Mật khẩu nhập lại không khớp";
            Say(message, e);
        }

        async void Submit()
        {
            if (busy) return;
            if (!agree.isOn)
            {
                Say(message, "Hãy đồng ý với Điều khoản và Chính sách bảo mật");
                return;
            }
            busy = true;
            submitButton.interactable = false;
            submitButton.GetComponentInChildren<Text>().text = "ĐANG TẠO…";
            AuthResult r = await App.Auth.Register(username.text, password.text, confirm.text);
            busy = false;
            submitButton.interactable = true;
            submitButton.GetComponentInChildren<Text>().text = "ĐĂNG KÝ";
            if (!r.Ok)
            {
                Say(message, r.Error);
                return;
            }
            App.Session = r.Session;
            GameApp.Prefs.LastUser = r.Session.Username;
            App.Show<ServerSelectScreen>();
        }
    }
}
