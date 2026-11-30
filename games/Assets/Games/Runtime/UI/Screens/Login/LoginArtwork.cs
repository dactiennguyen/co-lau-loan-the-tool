using Games.Core.Specs;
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
            _fps = Chrome(root, App, art);
            RectTransform panel = Panel(root, art, "LoginPanel", "ĐĂNG NHẬP", LoginScreenSpec.ArtworkPanelSize, LoginScreenSpec.ArtworkPanelOffset);
            _username = ArtInput(panel, "Username", "Tên tài khoản", false, AccountSpec.UsernameMax, LoginScreenSpec.Username, art);
            _password = ArtInput(panel, "Password", "Mật khẩu", true, AccountSpec.PasswordMax, LoginScreenSpec.Password, art);
            _remember = ArtToggle(panel, "Remember", "Ghi nhớ đăng nhập", AppPrefs.Remember, art);
            UiKit.Place((RectTransform)_remember.transform, ArtworkRect(LoginScreenSpec.Remember));
            Text forgot = ArtText("Forgot", panel, "Quên mật khẩu?", art.heading, Size14, Ink, TextAnchor.MiddleRight);
            UiKit.Place(forgot.rectTransform, ArtworkRect(LoginScreenSpec.Forgot));
            BuildServerRow(panel, art);
            _message = ArtText("Message", panel, "", art.body, LoginScreenSpec.ArtworkMessageFont, ErrorColor, TextAnchor.MiddleCenter);
            UiKit.Place(_message.rectTransform, ArtworkRect(LoginScreenSpec.Message));
            _submitButton = ArtButton(panel, "Login", "ĐĂNG NHẬP", art.orange, art, Submit);
            UiKit.Place((RectTransform)_submitButton.transform, ArtworkRect(LoginScreenSpec.LoginButton));
            Button register = ArtButton(panel, "ToRegister", "ĐĂNG KÝ", art.green, art, () => App.Show<RegisterScreen>());
            UiKit.Place((RectTransform)register.transform, ArtworkRect(LoginScreenSpec.RegisterButton));
            _agree = Agreement(panel, art, LoginScreenSpec.ArtworkAgreement);

            Text clearText = ArtText("Clear", root, "Xóa dữ liệu", art.heading, Size16, Color.white, TextAnchor.LowerRight);
            clearText.raycastTarget = true;
            Button clear = clearText.gameObject.AddComponent<Button>();
            clear.targetGraphic = clearText;
            clear.onClick.AddListener(() =>
            {
                AppPrefs.LastUser = "";
                AppPrefs.Remember = false;
                _username.text = _password.text = "";
                _remember.isOn = false;
                Say(_message, "Đã xóa tài khoản ghi nhớ trên máy.", true);
            });
            UiKit.Corner(clearText.rectTransform, new Vector2(1, 0), LoginScreenSpec.ClearSize, new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
        }

        Text _serverText;

        void BuildServerRow(RectTransform panel, LoginArt art)
        {
            Image field = UiKit.Image("Server", panel, Color.white, art.input);
            field.type = Image.Type.Sliced;
            field.pixelsPerUnitMultiplier = AuthArtSpec.FieldSlice;
            UiKit.Place(field.rectTransform, ArtworkRect(LoginScreenSpec.Server));
            _serverText = ArtText("Text", field.transform, "", art.heading, Size14, Ink, TextAnchor.MiddleLeft);
            UiKit.Stretch(_serverText.rectTransform);
            _serverText.rectTransform.offsetMin = new Vector2(LoginScreenSpec.ServerTextInset, 0);
            Button pick = ArtButton(panel, "ServerPick", "CHỌN", art.blue != null ? art.blue : art.green, art, ShowServer, Size14);
            UiKit.Place((RectTransform)pick.transform, ArtworkRect(LoginScreenSpec.ServerPick));
            ShowServer();
        }

        void ShowServer()
        {
            if (_serverText != null) _serverText.text = "Máy chủ: " + App.Server.name;
        }
    }
}
