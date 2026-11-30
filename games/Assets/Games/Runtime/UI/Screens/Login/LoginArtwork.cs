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
            // "Quên mật khẩu?": sqai.a(text, x, y, w, h, align, sqao) → style null → com.g.sqe.d(text) = Label "default"
            // (chelthm14 màu sqb.p), căn phải (sqai.a 0x7b7128 → 0x7b7554). Game gắn listener sqao; hộp quên mật khẩu chưa đọc. [Đo code]
            var forgot = ArtText("Forgot", panel, "Quên mật khẩu?", art.heading, Size14, Ink, TextAnchor.MiddleRight);
            UiKit.Place(forgot.rectTransform, ArtworkRect(UiSpec.Login.Forgot));
            BuildServerRow(panel, art);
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

        Text serverText;

        /// <summary>
        /// Hàng máy chủ: TextField "tf-14" khoá (nền khung-12 như style default, chữ chelthm14 màu sqb.p) với chữ "Máy chủ: " +
        /// tên máy chủ (sqht.n), và TextButton "CHỌN" style blue-bd-14 (nền btn-blue-2 = sqh.cy, chelthmbd14 trắng viền đen)
        /// (sqht.create 0xe3cb14…0xe3dbbc). Game mở hộp danh sách máy chủ com.g.e.sqgj; remake chỉ có ít máy chủ nên nút chuyển
        /// sang máy chủ mở kế tiếp và ghi nhớ như lần chơi trước. [Đo code; hành vi nút: remake]
        /// </summary>
        void BuildServerRow(RectTransform panel, LoginArt art)
        {
            var field = UiKit.Image("Server", panel, Color.white, art.input);
            field.type = Image.Type.Sliced;
            field.pixelsPerUnitMultiplier = 1f / .48f;
            UiKit.Place(field.rectTransform, ArtworkRect(UiSpec.Login.Server));
            serverText = ArtText("Text", field.transform, "", art.heading, Size14, Ink, TextAnchor.MiddleLeft);
            UiKit.Stretch(serverText.rectTransform);
            serverText.rectTransform.offsetMin = new Vector2(12, 0);
            var pick = ArtButton(panel, "ServerPick", "CHỌN", art.blue != null ? art.blue : art.green, art, NextServer, Size14);
            UiKit.Place((RectTransform)pick.transform, ArtworkRect(UiSpec.Login.ServerPick));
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
