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
            RectTransform panel = Panel(root, art, "LoginPanel", L.T("login.title"), LoginScreenSpec.ArtworkPanelSize, LoginScreenSpec.ArtworkPanelOffset);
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

            Text clearText = ArtText("Clear", root, L.T("auth.clear.button"), art.heading, Size16, Color.white, TextAnchor.LowerRight, true); // viền tối như Phiên bản
            clearText.raycastTarget = true;
            Button clear = clearText.gameObject.AddComponent<Button>();
            clear.targetGraphic = clearText;
            clear.onClick.AddListener(() => AuthChrome.AskClear(root, () =>
            {
                AppPrefs.Forget();
                _username.text = _password.text = "";
                _remember.isOn = false;
                Say(_message, L.T("auth.clear.done_account"), true);
            }));
            UiKit.Corner(clearText.rectTransform, new Vector2(1, 0), LoginScreenSpec.ClearSize, StageMode.Portrait
                ? LoginScreenSpec.Portrait.ClearMargin * HudStageSpec.Scale
                : new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
        }
    }
}
