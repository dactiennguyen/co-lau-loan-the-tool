using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;
using static Games.UI.Screens.AuthArtwork;

namespace Games.UI.Screens
{
    public sealed partial class LoginScreen
    {
        void BuildArtwork(RectTransform root, LoginArt art)
        {
            fps = Chrome(root, App, art);
            var panel = Panel(root, art, "LoginPanel", "ĐĂNG NHẬP", UiSpec.Login.ArtworkPanelSize, UiSpec.Login.ArtworkPanelOffset);
            username = ArtInput(panel, "Username", "Tên tài khoản", false, AccountRules.UsernameMax, UiSpec.Login.Username, art);
            password = ArtInput(panel, "Password", "Mật khẩu", true, AccountRules.PasswordMax, UiSpec.Login.Password, art);
            // CheckBox "Ghi nhớ đăng nhập" (bảng chuỗi com.mh.sqht số 23, sqht.create 0xe3bcf8). [Đo code]
            remember = ArtToggle(panel, "Remember", "Ghi nhớ đăng nhập", GameApp.Prefs.Remember, art);
            UiKit.Place((RectTransform)remember.transform, ArtworkRect(UiSpec.Login.Remember));
            message = ArtText("Message", panel, "", art.body, 15, ErrorColor, TextAnchor.MiddleCenter);
            UiKit.Place(message.rectTransform, ArtworkRect(new UnityEngine.Rect(31, 190, 393, 44)));
            submitButton = ArtButton(panel, "Login", "ĐĂNG NHẬP", art.orange, art, Submit);
            UiKit.Place((RectTransform)submitButton.transform, ArtworkRect(UiSpec.Login.LoginButton));
            var register = ArtButton(panel, "ToRegister", "ĐĂNG KÝ", art.green, art, () => App.Show<RegisterScreen>());
            UiKit.Place((RectTransform)register.transform, ArtworkRect(UiSpec.Login.RegisterButton));
            agree = Agreement(panel, art, new UnityEngine.Rect(33, 285, 393, 42));

            // "Xóa dữ liệu": Label lb-white-16 = chelthm16 (đậm) trắng, không viền (sqht.create 0xe46860). [Đo code]
            var clearText = ArtText("Clear", root, "Xóa dữ liệu", art.heading, AuthArtwork.Size16, Color.white, TextAnchor.LowerRight);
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
    }
}
