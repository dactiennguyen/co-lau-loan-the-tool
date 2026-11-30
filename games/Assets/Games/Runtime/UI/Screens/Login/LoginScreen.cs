using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    public sealed partial class LoginScreen : UiScreen
    {
        InputField username, password;
        Toggle remember, agree;
        Button submitButton;
        Text message, fps;
        bool busy;
        bool usesArtwork;

        protected override void Build(RectTransform root)
        {
            var art = LoginArt.Load();
            if (art != null)
            {
                usesArtwork = true;
                BuildArtwork(root, art);
                Keyboard(Submit, username, password);
                return;
            }
            fps = AuthChrome.Build(root, App);
            RectTransform panel = AuthChrome.Panel(root, "ĐĂNG NHẬP", UiSpec.Login.PanelSize, UiSpec.Login.PanelOffset, UiSpec.Login.Title);
            username = AuthChrome.Input(panel, "Username", "Tên tài khoản", false, AccountRules.UsernameMax, UiSpec.Login.Username);
            password = AuthChrome.Input(panel, "Password", "Mật khẩu", true, AccountRules.PasswordMax, UiSpec.Login.Password);
            remember = UiKit.Toggle("Remember", panel, "Ghi nhớ đăng nhập", GameApp.Prefs.Remember);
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
            ShowServer();
            password.text = "";
            if (GameApp.Prefs.Remember && string.IsNullOrEmpty(username.text)) username.text = GameApp.Prefs.LastUser;
            Focus(string.IsNullOrEmpty(username.text) ? username : password);
        }

        protected override void Update()
        {
            // Chuỗi của com.mh.x.sqn.a(fps, ping): "FPS: " + fps + " | Ping: " + ping + "ms"; chưa có kết nối thì "--" như HUD. [Đo code]
            fps.text = $"FPS: {Mathf.RoundToInt(1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f))} | Ping: --";
        }

        async void Submit()
        {
            if (busy) return;
            if (!agree.isOn && !App.skipValidation)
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
            await App.EnterGame();
        }

        void SetBusy(bool on)
        {
            submitButton.interactable = !on;
            submitButton.GetComponentInChildren<Text>().text = on ? "ĐANG VÀO…" : "ĐĂNG NHẬP";
            username.interactable = password.interactable = !on;
        }

        // Khung ảnh: hàng máy chủ (sqht.create) chiếm chỗ dòng báo cũ, và game báo lỗi đăng nhập bằng hộp thoại
        // ("Chưa nhập tài khoản và mật khẩu!" trong bảng chuỗi sqht), nên báo bằng toast thay vì dòng chữ trong khung.
        new void Say(Text target, string text, bool ok = false)
        {
            if (!usesArtwork) { base.Say(target, text, ok); return; }
            base.Say(target, "", ok);
            if (!string.IsNullOrEmpty(text)) Toast(text);
        }
    }
}
