using Games.Core.Auth;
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
            fps = Chrome(root, App, art);
            var panel = Panel(root, art, "LoginPanel", "ĐĂNG NHẬP", LoginScreenSpec.ArtworkPanelSize, LoginScreenSpec.ArtworkPanelOffset);
            username = ArtInput(panel, "Username", "Tên tài khoản", false, AccountSpec.UsernameMax, LoginScreenSpec.Username, art);
            password = ArtInput(panel, "Password", "Mật khẩu", true, AccountSpec.PasswordMax, LoginScreenSpec.Password, art);
            remember = ArtToggle(panel, "Remember", "Ghi nhớ đăng nhập", GameApp.Prefs.Remember, art);
            UiKit.Place((RectTransform)remember.transform, ArtworkRect(LoginScreenSpec.Remember));
            var forgot = ArtText("Forgot", panel, "Quên mật khẩu?", art.heading, Size14, Ink, TextAnchor.MiddleRight);
            UiKit.Place(forgot.rectTransform, ArtworkRect(LoginScreenSpec.Forgot));
            BuildServerRow(panel, art);
            message = ArtText("Message", panel, "", art.body, LoginScreenSpec.ArtworkMessageFont, ErrorColor, TextAnchor.MiddleCenter);
            UiKit.Place(message.rectTransform, ArtworkRect(LoginScreenSpec.Message));
            submitButton = ArtButton(panel, "Login", "ĐĂNG NHẬP", art.orange, art, Submit);
            UiKit.Place((RectTransform)submitButton.transform, ArtworkRect(LoginScreenSpec.LoginButton));
            var register = ArtButton(panel, "ToRegister", "ĐĂNG KÝ", art.green, art, () => App.Show<RegisterScreen>());
            UiKit.Place((RectTransform)register.transform, ArtworkRect(LoginScreenSpec.RegisterButton));
            agree = Agreement(panel, art, LoginScreenSpec.ArtworkAgreement);

            var clearText = ArtText("Clear", root, "Xóa dữ liệu", art.heading, Size16, Color.white, TextAnchor.LowerRight);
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
            UiKit.Corner(clearText.rectTransform, new Vector2(1, 0), LoginScreenSpec.ClearSize, new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
        }

        Text serverText;

        void BuildServerRow(RectTransform panel, LoginArt art)
        {
            var field = UiKit.Image("Server", panel, Color.white, art.input);
            field.type = Image.Type.Sliced;
            field.pixelsPerUnitMultiplier = AuthArtSpec.FieldSlice;
            UiKit.Place(field.rectTransform, ArtworkRect(LoginScreenSpec.Server));
            serverText = ArtText("Text", field.transform, "", art.heading, Size14, Ink, TextAnchor.MiddleLeft);
            UiKit.Stretch(serverText.rectTransform);
            serverText.rectTransform.offsetMin = new Vector2(LoginScreenSpec.ServerTextInset, 0);
            var pick = ArtButton(panel, "ServerPick", "CHỌN", art.blue != null ? art.blue : art.green, art, NextServer, Size14);
            UiKit.Place((RectTransform)pick.transform, ArtworkRect(LoginScreenSpec.ServerPick));
            ShowServer();
        }

        ServerInfo CurrentServer() =>
            App.Servers.Find(s => s.id == GameApp.Prefs.LastServer && s.load > 0) ?? App.Servers.Find(s => s.load > 0);

        void ShowServer()
        {
            if (serverText == null) return;
            ServerInfo s = CurrentServer();
            serverText.text = "Máy chủ: " + (s != null ? s.name : "");
        }

        void NextServer()
        {
            var open = App.Servers.FindAll(s => s.load > 0);
            if (open.Count == 0) return;
            int i = open.IndexOf(CurrentServer());
            GameApp.Prefs.LastServer = open[(i + 1) % open.Count].id;
            ShowServer();
        }
    }
}
