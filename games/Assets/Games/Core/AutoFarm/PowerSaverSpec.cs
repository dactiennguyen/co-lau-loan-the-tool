using System.Collections.Generic;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-power-saver.md
    /// <summary>Số đo của màn treo máy (bản làm lại tự thiết kế, game gốc không có).</summary>
    public static class PowerSaverSpec
    {
        /// <summary>Các mức "Màn treo máy sau" trong Cài đặt, giây; 0 là tắt.</summary>
        public static readonly IReadOnlyList<int> DelayChoices = new[] { 0, 60, 180, 300 };

        /// <summary>Mặc định 1 phút.</summary>
        public const int DefaultDelayIndex = 1;

        /// <summary>Mặc định giữ màn hình sáng khi đang tự động.</summary>
        public const bool DefaultKeepScreenOn = true;

        /// <summary>Khung hình mỗi giây khi màn treo máy đang hiện (bình thường 60).</summary>
        public const int FrameRate = 15;

        /// <summary>Khung hình mỗi giây khi game ở cửa sổ nổi Android: đủ mượt cho khung nhỏ, đỡ tốn pin.</summary>
        public const int PinnedFrameRate = 30;

        /// <summary>Vuốt ngang dài ít nhất chừng này phần bề ngang màn hình thì mở khoá.</summary>
        public const float UnlockSwipeFraction = 0.25f;

        /// <summary>Khối chữ dời chỗ mỗi chừng này giây để màn OLED không bị lưu ảnh.</summary>
        public const float DriftSeconds = 30;

        /// <summary>Đọc lại cài đặt mỗi chừng này giây (đổi trong Cài đặt có hiệu lực ngay).</summary>
        public const float PrefsPollSeconds = 0.5f;

        /// <summary>Số giây của mức <paramref name="index"/>; ngoài bảng thì mặc định.</summary>
        public static int DelaySeconds(int index) =>
            DelayChoices[index >= 0 && index < DelayChoices.Count ? index : DefaultDelayIndex];
    }
}
