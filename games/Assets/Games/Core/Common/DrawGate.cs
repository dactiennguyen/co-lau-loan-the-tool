namespace Games.Core.Common
{
    // docs/app/auto-power-saver.md#macos-cửa-sổ-bị-che
    /// <summary>
    /// Có cần vẽ khung này không, trên bản máy tính: cửa sổ bị che kín, thu nhỏ hay ẩn thì thôi vẽ, game vẫn chạy. Vẽ lúc đó thì macOS
    /// không trả khung hình, mỗi lần vẽ chờ tới 1 giây và cả game chậm theo.
    /// </summary>
    public sealed class DrawGate
    {
        /// <summary>Bấm chuột hay phím lúc hệ thống báo cửa sổ không thấy được: vẽ thêm chừng này giây, phòng khi hệ thống báo sai.</summary>
        public const float InputHoldSeconds = 3;

        /// <summary>Số khung giữa hai lần vẽ khi thôi vẽ (không có mức "không bao giờ").</summary>
        public const int SkipInterval = 100000;

        bool _seen;
        float _hold;

        public bool Draws { get; private set; } = true;

        /// <summary>Gọi mỗi khung; true khi <see cref="Draws"/> vừa đổi.</summary>
        /// <param name="visible">hệ thống báo cửa sổ đang thấy được, dù chỉ một phần. Chưa từng thấy (lúc mở game) thì cứ vẽ.</param>
        /// <param name="pressed">khung này vừa bấm chuột hay phím (không tính đang giữ: phím của Cmd+H không được nhả trong game).</param>
        public bool Tick(bool visible, bool pressed, float dt)
        {
            if (visible)
            {
                _seen = true;
                _hold = 0;
            }
            else if (pressed) _hold = InputHoldSeconds;
            else if (_hold > 0) _hold -= dt;
            bool draws = visible || !_seen || _hold > 0;
            if (draws == Draws) return false;
            Draws = draws;
            return true;
        }
    }
}
