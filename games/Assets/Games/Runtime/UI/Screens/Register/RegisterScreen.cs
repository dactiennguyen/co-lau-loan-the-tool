using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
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
