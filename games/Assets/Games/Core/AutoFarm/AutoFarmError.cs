namespace Games.Core.AutoFarm
{
    /// <summary>
    /// Kết quả bấm "Bắt đầu" / "Tiếp tục" của Tự động (<see cref="AutoFarmController.StartPressed"/>). Chữ ở
    /// <see cref="AutoFarmErrorText.Of"/> (khoá i18n dự định <c>auto.error.&lt;tên&gt;</c>).
    /// </summary>
    public enum AutoFarmError
    {
        /// <summary>Qua hết: người gọi lưu cài đặt và gọi <see cref="AutoFarmController.Begin"/>.</summary>
        None,
        /// <summary>Đã xử lý (chạy tiếp sau tạm dừng, hay đang chạy): không báo gì.</summary>
        Handled,
        PickMob,
        /// <summary>Chưa đạt cấp mở: "Đạt cấp {level} để dùng tự động."</summary>
        LevelTooLow,
        OutOfTime,
    }

    /// <summary>Chữ của <see cref="AutoFarmError"/>: chỗ duy nhất đổi lỗi thành câu (giai đoạn F thay bằng khoá i18n).</summary>
    public static class AutoFarmErrorText
    {
        /// <summary>
        /// Câu báo người chơi; <see cref="AutoFarmError.None"/> là null, <see cref="AutoFarmError.Handled"/> là "".
        /// <paramref name="level"/>: cấp mở (<see cref="AutoClock.Level"/>) cho <see cref="AutoFarmError.LevelTooLow"/>.
        /// </summary>
        public static string? Of(AutoFarmError error, int level = 0) => error switch
        {
            AutoFarmError.None => null,
            AutoFarmError.PickMob => AutoFarmSpec.Text.PickMob,
            AutoFarmError.LevelTooLow => AutoFarmSpec.Text.Level(level),
            AutoFarmError.OutOfTime => AutoFarmSpec.Text.OutOfTime,
            _ => "",
        };
    }
}
