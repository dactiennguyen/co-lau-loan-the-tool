namespace Games.Core.AutoFarm
{
    /// <summary>Việc cần làm khi người chơi đòi thoát game.</summary>
    public enum QuitDecision
    {
        /// <summary>Cho thoát.</summary>
        Quit,

        /// <summary>Chặn thoát, hiện hộp hỏi Ẩn / Tắt hẳn.</summary>
        Ask,

        /// <summary>Chặn thoát, hộp hỏi đang hiện rồi.</summary>
        Wait,
    }

    // docs/app/auto-power-saver.md#máy-tính-bấm-x-khi-đang-tự-động
    /// <summary>
    /// Luật hỏi trước khi thoát trên máy tính (Windows, macOS): tự động đang bật thì bấm X / Alt+F4 / Cmd+Q không thoát ngay mà hỏi
    /// "Ẩn" (chạy nền, tự động đánh tiếp) hay "Tắt hẳn". Game tự thoát (đổi màn dọc/ngang, màn cập nhật) hay đã chọn Tắt hẳn thì
    /// <see cref="Allow"/> trước, không hỏi nữa.
    /// </summary>
    public sealed class QuitGuard
    {
        bool _allowed;

        /// <summary>Hộp hỏi đang hiện.</summary>
        public bool Asking { get; private set; }

        /// <param name="desktop">đang chạy bản Windows hay macOS (điện thoại không có nút X).</param>
        /// <param name="autoOn">tự động đang bật (kể cả đang tạm dừng).</param>
        public QuitDecision OnQuitRequest(bool desktop, bool autoOn)
        {
            if (_allowed || !desktop || !autoOn) return QuitDecision.Quit;
            if (Asking) return QuitDecision.Wait;
            Asking = true;
            return QuitDecision.Ask;
        }

        /// <summary>Cho lần thoát tới đi qua (chọn Tắt hẳn, hay game tự thoát).</summary>
        public void Allow()
        {
            _allowed = true;
            Asking = false;
        }

        /// <summary>Hộp hỏi đã đóng mà không thoát (chọn Ẩn, hay hộp bị gỡ): lần bấm X sau lại hỏi.</summary>
        public void Closed() => Asking = false;
    }
}
