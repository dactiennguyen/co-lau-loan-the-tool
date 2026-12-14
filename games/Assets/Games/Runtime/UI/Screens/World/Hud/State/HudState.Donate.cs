using Games.Core.Donate;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        /// <summary>Hiện nút Donate bên trái nút Thư: server bật cho nền tảng này (docs/app/hud-windows.md#nút-donate).</summary>
        public bool DonateButton;

        /// <summary>Thông tin chuyển khoản của cửa sổ Donate; null khi chưa có trả lời hay donate đang đóng.</summary>
        public DonateInfo Donate;
    }
}
