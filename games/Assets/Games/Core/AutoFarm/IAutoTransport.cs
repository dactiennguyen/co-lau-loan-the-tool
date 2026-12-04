namespace Games.Core.AutoFarm
{
    /// <summary>
    /// Những gì <see cref="AutoFarmController"/> cần từ bên ngoài: gửi gói Auto, báo lời, nhả phím đang giữ, đi đường tìm nhiệm vụ.
    /// Màn bản đồ cài đặt (Online: RemoteAuto; Offline: nguồn giả của Games.Dev); test dùng bản giả.
    /// </summary>
    public interface IAutoTransport
    {
        /// <summary>Gửi một gói Auto đã dựng; false khi không gửi được (chưa nối).</summary>
        bool Send(byte[] payload);

        /// <summary>Báo một lời cho người chơi.</summary>
        void Toast(string text);

        /// <summary>Nhả phím <paramref name="key"/> mà tự động đang giữ.</summary>
        void KeyUp(int key);

        /// <summary>Đang tự tìm đường (nút "?" của khung nhiệm vụ).</summary>
        bool PathWalking { get; }

        /// <summary>Dừng tự tìm đường.</summary>
        void StopPathWalk();
    }

    /// <summary>Chưa nối gì: không gửi được, không báo, không có phím hay đường đi (HUD dựng riêng trong test, mock).</summary>
    public sealed class NoAutoTransport : IAutoTransport
    {
        public bool Send(byte[] payload) => false;
        public void Toast(string text) { }
        public void KeyUp(int key) { }
        public bool PathWalking => false;
        public void StopPathWalk() { }
    }
}
