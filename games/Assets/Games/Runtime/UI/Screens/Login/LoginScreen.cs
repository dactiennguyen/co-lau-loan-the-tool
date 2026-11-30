using Games.Core.Auth;
using Games.Core.Specs;
using Games.UI.Specs;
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
            RectTransform panel = AuthChrome.Panel(root, "ĐĂNG NHẬP", LoginScreenSpec.PanelSize, LoginScreenSpec.PanelOffset, LoginScreenSpec.Title);
            username = AuthChrome.Input(panel, "Username", "Tên tài khoản", false, AccountSpec.UsernameMax, LoginScreenSpec.Username);
            password = AuthChrome.Input(panel, "Password", "Mật khẩu", true, AccountSpec.PasswordMax, LoginScreenSpec.Password);
            remember = UiKit.Toggle("Remember", panel, "Ghi nhớ đăng nhập", GameApp.Prefs.Remember);
            UiKit.Place((RectTransform)remember.transform, LoginScreenSpec.Remember);
            message = Message(panel);
            UiKit.Place(message.rectTransform, LoginScreenSpec.Message);
            submitButton = AuthChrome.Button(panel, "Login", "ĐĂNG NHẬP", Submit, AuthChrome.Orange, LoginScreenSpec.LoginButton);
            AuthChrome.Button(panel, "ToRegister", "ĐĂNG KÝ", () => App.Show<RegisterScreen>(), AuthChrome.Green, LoginScreenSpec.RegisterButton);
            agree = AuthChrome.Agree(panel, LoginScreenSpec.AgreeBox, LoginScreenSpec.AgreeText, true);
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
            fps.text = $"FPS: {Mathf.RoundToInt(1f / Mathf.Max(Time.smoothDeltaTime, WorldHudSpec.FpsMinDelta))} | Ping: --";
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

        new void Say(Text target, string text, bool ok = false)
        {
            if (!usesArtwork) { base.Say(target, text, ok); return; }
            base.Say(target, "", ok);
            if (!string.IsNullOrEmpty(text)) Toast(text);
        }
    }
}
