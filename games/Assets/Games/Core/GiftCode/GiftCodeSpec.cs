using Games.Core.Common;
using Games.Core.Text;

namespace Games.Core.GiftCode
{
    /// <summary>Ô nhập mã quà tặng, <c>com.g.g.sqn</c> 1.1.2 (docs/app/hud-windows.md#giftcode-nhập-mã).</summary>
    public static class GiftCodeSpec
    {
        /// <summary>Độ dài tối đa của ô (<c>setMaxLength(32)</c>; server cũng từ chối mã dài hơn 32).</summary>
        public const int MaxLength = 32;

        /// <summary>Giây khoá nút sau khi có kết quả (<c>sqn.a(Z, String)</c> ghi <c>n = 2.0</c>, <c>act</c> trừ dần).</summary>
        public const float ResultCooldown = 2f;

        /// <summary>Lời khi bấm Xác nhận với ô trống (chuỗi của <c>sqn.f</c>).</summary>
        public static string Empty => L.T("giftcode.error.empty");

        /// <summary>Bản làm lại: chế độ Offline không có server để nhập mã.</summary>
        public static string NotConnected => L.T("giftcode.error.not_connected");

        /// <summary>Màu lời kết quả: được <c>sqb.t</c>, không <c>sqb.r</c> (<c>sqn.draw</c>).</summary>
        public const uint OkInk = Palette.DarkGreen, ErrorInk = Palette.Red;
    }
}
