using System;
using System.Threading.Tasks;
using Games.Core.Security;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>Lệnh của cửa sổ Bảo mật.</summary>
    public interface ISecurityHandler
    {
        /// <param name="texts">chuỗi đi kèm, theo <see cref="SecurityOp"/>.</param>
        /// <returns>Câu trả lời; không tới được server thì <see cref="SecurityInfo.Op"/> là None và có câu báo.</returns>
        Task<SecurityInfo> Do(SecurityOp op, params string[] texts);
    }

    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: gửi lệnh Bảo mật; null: Offline.</summary>
        public ISecurityHandler SecurityHandler;

        /// <summary>Mở trang Tài khoản trên web (đổi Gmail).</summary>
        internal Action OpenAccountPage = () => Application.OpenURL(NetConfig.BuiltIn().WebBase + NetConfig.AccountPath);

        /// <summary><see cref="HudState.Security"/> vừa đổi. Mất kết nối (null) thì cửa sổ giữ nguyên: người chơi hay sang app Gmail lấy mã rồi quay
        /// lại, lúc đó game tự nối lại.</summary>
        public void SecurityUpdated() => _windows.SecurityView.Updated();

        /// <summary>Rời màn bản đồ: đóng cả hộp nhập mã (nằm ngoài cửa sổ).</summary>
        public void CloseSecurity() => _windows.SecurityView.CloseVerify();
    }
}
