using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;
using static Games.UI.Screens.AuthArtwork;

namespace Games.UI.Screens
{
    public sealed class RegisterScreen : UiScreen
    {
        InputField username, password, confirm;
        Toggle agree;
        Button submitButton, backButton;
        Text message, fps;
        bool busy;

        protected override void Build(RectTransform root)
        {
            var art = LoginArt.Load();
            if (art != null) BuildArtwork(root, art);
            else BuildFallback(root);
            Keyboard(Submit, username, password, confirm);
            username.onValueChanged.AddListener(_ => Validate());
            password.onValueChanged.AddListener(_ => Validate());
            confirm.onValueChanged.AddListener(_ => Validate());
        }

        void BuildArtwork(RectTransform root, LoginArt art)
        {
            fps = Chrome(root, App, art);
            AuthChrome.ClearButton(root);
            var panel = Panel(root, art, "RegisterPanel", "ĐĂNG KÝ", UiSpec.Register.ArtworkPanelSize, UiSpec.Register.ArtworkPanelOffset);
            username = ArtInput(panel, "Username", "Tên tài khoản", false, AccountRules.UsernameMax, UiSpec.Register.Username, art);
            var hint = ArtText("Hint", panel, UsernameHint, art.body, 15, new Color32(57, 69, 100, 255), TextAnchor.MiddleLeft);
            UiKit.Place(hint.rectTransform, ArtworkRect(UiSpec.Register.Hint));
            password = ArtInput(panel, "Password", PasswordHint, true, AccountRules.PasswordMax, UiSpec.Register.Password, art);
            confirm = ArtInput(panel, "Confirm", "Nhập lại mật khẩu", true, AccountRules.PasswordMax, UiSpec.Register.Confirm, art);
            message = ArtText("Message", panel, "", art.body, 16, ErrorColor, TextAnchor.MiddleCenter);
            UiKit.Place(message.rectTransform, ArtworkRect(UiSpec.Register.Message));
            submitButton = ArtButton(panel, "Register", "ĐĂNG KÝ", art.green, art, Submit);
            UiKit.Place((RectTransform)submitButton.transform, ArtworkRect(UiSpec.Register.RegisterButton));
            backButton = ArtButton(panel, "Back", "QUAY LẠI", art.orange, art, () => App.Show<LoginScreen>());
            UiKit.Place((RectTransform)backButton.transform, ArtworkRect(UiSpec.Register.BackButton));
            agree = Agreement(panel, art, new Rect(UiSpec.Register.AgreeBox.x, UiSpec.Register.AgreeText.y,
                UiSpec.Register.AgreeText.xMax - UiSpec.Register.AgreeBox.x, UiSpec.Register.AgreeText.height));
        }

        static string UsernameHint => $"{AccountRules.UsernameMin}–{AccountRules.UsernameMax} ký tự gồm chữ không dấu, số hoặc dấu gạch dưới";
        static string PasswordHint => $"Mật khẩu (ít nhất {AccountRules.PasswordMin} ký tự)";

        void BuildFallback(RectTransform root)
        {
            fps = AuthChrome.Build(root, App);
            RectTransform panel = AuthChrome.Panel(root, "ĐĂNG KÝ", UiSpec.Register.PanelSize, UiSpec.Register.PanelOffset, UiSpec.Register.Title);
            username = AuthChrome.Input(panel, "Username", "Tên tài khoản", false, AccountRules.UsernameMax, UiSpec.Register.Username);
            Text hint = UiKit.Label("Hint", panel, UsernameHint, 14, Theme.muted);
            UiKit.Place(hint.rectTransform, UiSpec.Register.Hint);
            password = AuthChrome.Input(panel, "Password", PasswordHint, true, AccountRules.PasswordMax, UiSpec.Register.Password);
            confirm = AuthChrome.Input(panel, "Confirm", "Nhập lại mật khẩu", true, AccountRules.PasswordMax, UiSpec.Register.Confirm);
            message = Message(panel);
            UiKit.Place(message.rectTransform, UiSpec.Register.Message);
            submitButton = AuthChrome.Button(panel, "Register", "ĐĂNG KÝ", Submit, AuthChrome.Green, UiSpec.Register.RegisterButton);
            backButton = AuthChrome.Button(panel, "Back", "QUAY LẠI", () => App.Show<LoginScreen>(), AuthChrome.Blue, UiSpec.Register.BackButton);
            agree = AuthChrome.Agree(panel, UiSpec.Register.AgreeBox, UiSpec.Register.AgreeText, true);
        }

        public override void OnShow()
        {
            username.text = password.text = confirm.text = "";
            message.text = "";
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
            message.text = e ?? "";
        }

        async void Submit()
        {
            if (busy) return;
            if (!agree.isOn)
            {
                message.text = "Hãy đồng ý với Điều khoản và Chính sách bảo mật";
                return;
            }
            SetBusy(true);
            message.text = "";
            AuthResult r;
            try
            {
                r = await App.Auth.Register(username.text, password.text, confirm.text);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                message.text = "Chưa thể tạo tài khoản. Vui lòng thử lại.";
                return;
            }
            finally
            {
                SetBusy(false);
            }
            if (!r.Ok)
            {
                message.text = r.Error;
                return;
            }
            App.Session = r.Session;
            GameApp.Prefs.LastUser = r.Session.Username;
            App.Show<ServerSelectScreen>();
        }

        void SetBusy(bool value)
        {
            busy = value;
            username.interactable = password.interactable = confirm.interactable = !value;
            agree.interactable = backButton.interactable = submitButton.interactable = !value;
            submitButton.GetComponentInChildren<Text>().text = value ? "ĐANG TẠO…" : "ĐĂNG KÝ";
        }
    }
}
