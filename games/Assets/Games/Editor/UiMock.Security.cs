using System.Threading.Tasks;
using Games.Core.Common;
using Games.Core.Security;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        sealed class SecurityMock : ISecurityHandler
        {
            public SecurityInfo Answer;
            public Task<SecurityInfo> Do(SecurityOp op, params string[] texts) => Task.FromResult(Answer);
        }

        /// <summary>Bảo mật (docs/app/hud-windows.md#bảo-mật): security-menu (mục trong menu), security (chưa xác minh), -verified, -off (máy chủ chưa bật xác
        /// minh), -wrong (gõ sai mật khẩu), -saved, -code (hộp nhập mã). Trả null: cửa sổ đã mở ở đây.</summary>
        static string MockSecurity(WorldHud hud, string part)
        {
            HudState s = hud.State;
            s.Security = new SecurityState { Email = "ng•••@gmail.com", Verified = part == "security-verified", VerifyOpen = part != "security-off" };
            var mock = new SecurityMock();
            hud.SecurityHandler = mock;
            AfterShot.Add(() =>
            {
                hud.CloseSecurity();
                hud.SecurityHandler = null;
                s.Security = null;
            });
            if (part == "security-menu")
            {
                hud.Open("menu");
                ScrollRect scroll = hud.Windows.CurrentRoot.GetComponentInChildren<ScrollRect>();
                scroll.verticalNormalizedPosition = 0;
                return null;
            }
            hud.Open("security");
            Transform window = hud.Windows.CurrentRoot;
            if (part == "security-wrong" || part == "security-saved")
            {
                bool saved = part == "security-saved";
                foreach (string field in new[] { "current", "new", "confirm" }) FindDeep(window, field).GetComponent<InputField>().text = "matkhau1";
                mock.Answer = new SecurityInfo { Op = SecurityOp.Password, Ok = saved, Text = saved ? "Đã đổi mật khẩu" : "Mật khẩu hiện tại không đúng" };
                ClickDeep(window, L.T("security.password.save"));
            }
            if (part == "security-code")
            {
                mock.Answer = new SecurityInfo
                    { Op = SecurityOp.SendCode, Ok = true, Wait = 60, Text = "Đã gửi mã tới ng•••@gmail.com.\nKhông thấy thư thì xem cả mục Thư rác." };
                ClickDeep(window, L.T("security.gmail.verify"));
                ClickDeep(hud.Windows.SecurityView.VerifyDialog.transform, "Send");
            }
            return null;
        }
    }
}
