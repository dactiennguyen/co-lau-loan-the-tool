using Games.Core.Auth;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using static Games.UI.Screens.AuthArtwork;
using static Games.UI.Specs.AuthArtSpec;

namespace Games.UI.Screens
{
    public sealed partial class LoginScreen
    {
        void BuildArtwork(RectTransform root, LoginArt art)
        {
            Chrome(root, App, art);
            RectTransform panel = _panel = Panel(root, art, "LoginPanel", L.T("login.title"), LoginScreenSpec.ArtworkPanelSize, LoginScreenSpec.ArtworkPanelOffset);
            _username = ArtInput(panel, "Username", L.T("login.field.username"), false, AccountSpec.UsernameMax, LoginScreenSpec.Username, art);
            _password = ArtInput(panel, "Password", L.T("auth.field.password"), true, AccountSpec.PasswordMax, LoginScreenSpec.Password, art);
            _remember = ArtToggle(panel, "Remember", L.T("login.remember"), AppPrefs.Remember, art);
            UiKit.Place((RectTransform)_remember.transform, ArtworkRect(LoginScreenSpec.Remember));
            Text forgot = ArtText("Forgot", panel, L.T("login.forgot"), art.heading, Size14, Ink, TextAnchor.MiddleRight);
            UiKit.Place(forgot.rectTransform, ArtworkRect(LoginScreenSpec.Forgot));
            // Bấm mở trang Quên mật khẩu trên web (gửi mã tới Gmail của tài khoản); game gốc chỉ có chữ.
            UiKit.Click(forgot, () => Application.OpenURL(NetConfig.BuiltIn().WebBase + NetConfig.ForgotPath)).transition = Selectable.Transition.None;
            _message = ArtText("Message", panel, "", art.body, LoginScreenSpec.ArtworkMessageFont, ErrorColor, TextAnchor.MiddleCenter);
            UiKit.Place(_message.rectTransform, ArtworkRect(LoginScreenSpec.Message));
            _submitButton = ArtButton(panel, "Login", L.T("login.button.login"), art.orange, art, Submit);
            UiKit.Place((RectTransform)_submitButton.transform, ArtworkRect(LoginScreenSpec.LoginButton));
            Button register = ArtButton(panel, "ToRegister", L.T("login.button.register"), art.green, art, () => App.Show<RegisterScreen>());
            UiKit.Place((RectTransform)register.transform, ArtworkRect(LoginScreenSpec.RegisterButton));
            _agree = Agreement(panel, art, LoginScreenSpec.ArtworkAgreement);
            BuildArtworkCaptcha(panel, art);
            BelowCaptcha(_remember, forgot, _message, _submitButton, register, _agree);

            Text clearText = ArtText("Clear", root, L.T("auth.clear.button"), art.heading, Size16, Color.white, TextAnchor.LowerRight, true); // viền tối như Phiên bản
            clearText.raycastTarget = true;
            Button clear = clearText.gameObject.AddComponent<Button>();
            clear.targetGraphic = clearText;
            clear.onClick.AddListener(() => AuthChrome.AskClear(root, () =>
            {
                // Xoá cả mã ghi nhớ của máy này ở server (khi đang nối), rồi mới xoá trên máy.
                Remote?.ForgetDevice(AppPrefs.LastUser);
                AppPrefs.Forget();
                Forgotten();
                _remember.isOn = false;
                Say(_message, L.T("auth.clear.done_account"), true);
            }));
            UiKit.Corner(clearText.rectTransform, new Vector2(1, 0), LoginScreenSpec.ClearSize, StageMode.Portrait
                ? LoginScreenSpec.Portrait.ClearMargin * HudStageSpec.Scale
                : new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
        }

        /// <summary>Hàng mã xác nhận theo bộ ảnh đăng nhập (<see cref="LoginScreenSpec.Captcha"/>): ô nhập và khung ảnh như hai ô trên, nút
        /// đổi mã xanh dương.</summary>
        void BuildArtworkCaptcha(RectTransform panel, LoginArt art)
        {
            Rect row = ArtworkRect(LoginScreenSpec.Captcha.Row);
            RectTransform node = UiKit.Place(UiKit.Node("Captcha", panel), row);
            InputField input = ArtField(node, "Code", L.T("register.field.captcha"), InputKind.Text, 0, art);
            Image frame = UiKit.Image("Picture", node, Color.white, art.input);
            frame.pixelsPerUnitMultiplier = FieldSlice;
            Button refresh = ArtButton(node, "Refresh", L.T("register.button.captcha_refresh"), art.blue != null ? art.blue : art.green, art,
                RefreshCaptcha, LoginScreenSpec.Captcha.RefreshFont);
            _captchaRow = new CaptchaRowView(node, input, frame, refresh, CaptchaGeo(row.size), nameof(LoginScreen));
        }
    }
}
