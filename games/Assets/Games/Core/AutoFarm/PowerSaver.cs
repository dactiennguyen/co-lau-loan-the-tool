namespace Games.Core.AutoFarm
{
    // docs/app/auto-power-saver.md
    /// <summary>
    /// Luật màn treo máy: khi tự động đang chạy (không tạm dừng) thì giữ màn hình sáng (nếu bật trong Cài đặt), và sau
    /// <c>delaySeconds</c> giây không chạm thì hiện màn treo máy. Màn đã hiện thì chỉ <see cref="Wake"/> (vuốt mở khoá) mới tắt;
    /// tự động dừng trong lúc đó thì màn vẫn ở lại (để người chơi đọc lý do) nhưng thôi giữ màn hình sáng.
    /// </summary>
    public sealed class PowerSaver
    {
        long _lastTouchMs;
        bool _wasRunning;
        bool _keyHold;

        /// <summary>Màn treo máy đang hiện.</summary>
        public bool Showing { get; private set; }

        /// <summary>
        /// Màn bản đồ bỏ qua chạm và phím (không tạm dừng tự động): khi màn đang hiện, và sau khi mở khoá bằng phím cho tới
        /// lúc nhả hết phím (giữ phím mũi tên để mở khoá không làm tự động tạm dừng ở khung sau).
        /// </summary>
        public bool SwallowsInput => Showing || _keyHold;

        /// <summary>Cần giữ màn hình sáng (không cho máy tự tắt màn).</summary>
        public bool KeepAwake { get; private set; }

        /// <param name="running">tự động đang chạy và không tạm dừng.</param>
        /// <param name="touched">khung này người chơi chạm, bấm chuột hay phím.</param>
        /// <param name="keepScreenOn">ô "Giữ màn hình sáng khi tự động" của Cài đặt.</param>
        /// <param name="delaySeconds">"Màn treo máy sau" của Cài đặt; 0 là không bao giờ hiện.</param>
        /// <param name="pinned">
        /// Game đang thu nhỏ trong cửa sổ nổi (Android PiP): người chơi đang nhìn game ở góc màn nên màn treo máy không hiện (đang hiện
        /// thì tắt) và đếm lại thời gian không chạm từ lúc này, như vừa chạm.
        /// </param>
        public void Tick(bool running, bool touched, bool keepScreenOn, int delaySeconds, long nowMs, bool pinned = false)
        {
            if (pinned)
            {
                Showing = false;
                touched = true;
            }
            if (!touched) _keyHold = false;
            if (running && !_wasRunning) _lastTouchMs = nowMs;
            _wasRunning = running;
            if (touched && !Showing) _lastTouchMs = nowMs;
            KeepAwake = running && keepScreenOn;
            if (!Showing && running && delaySeconds > 0 && nowMs - _lastTouchMs >= delaySeconds * 1000L) Showing = true;
        }

        /// <summary>Mở khoá: tắt màn, đếm lại thời gian không chạm từ lúc này.</summary>
        /// <param name="byKey">mở khoá bằng phím: <see cref="SwallowsInput"/> giữ tới khi <c>Tick</c> thấy không còn phím nào.</param>
        public void Wake(long nowMs, bool byKey = false)
        {
            Showing = false;
            _lastTouchMs = nowMs;
            _keyHold = byKey;
        }
    }
}
