namespace Games.Core.Sound
{
    /// <summary>Nhạc nền đang phát: màn đầu (tải, đăng nhập, tạo nhân vật), bản đồ, trận đấu.</summary>
    public enum MusicTrack
    {
        None,
        Title,
        Map,
        Battle,
    }

    // docs/app/sound-settings.md
    /// <summary>
    /// Âm lượng thật của nhạc nền và tiếng hiệu ứng theo bốn mục ÂM THANH trong Cài đặt (bản làm lại tự thiết kế 04/12, game
    /// gốc chưa đọc): "Bật âm thanh" tắt cả hai, "Nhạc nền" / "Hiệu ứng" tắt riêng từng thứ, "Âm lượng" nhân chung.
    /// </summary>
    public static class SoundLevels
    {
        public const int VolumeMin = 0, VolumeMax = 100, VolumeDefault = 80;

        /// <summary>Nhạc nền nhỏ hơn tiếng hiệu ứng để không lấn tiếng bàn cờ.</summary>
        public const float MusicGain = 0.6f;

        /// <summary>Thời gian nhỏ dần bài cũ rồi to dần bài mới khi đổi màn (giây).</summary>
        public const float FadeSeconds = 0.6f;
        /// <summary>Nhạc nền đọc lại mức âm lượng từ Cài đặt mỗi chừng này giây (PlayerPrefs trên Android đi qua JNI, không đọc mỗi khung hình).</summary>
        public const float LevelPollSeconds = 0.25f;

        public static int ClampVolume(int volume) => volume < VolumeMin ? VolumeMin : volume > VolumeMax ? VolumeMax : volume;

        /// <summary>Hệ số nhân vào âm lượng từng tiếng hiệu ứng (0 là không phát).</summary>
        public static float Effects(bool sound, bool effects, int volume) => sound && effects ? ClampVolume(volume) / (float)VolumeMax : 0;

        /// <summary>Âm lượng nhạc nền (0 là tạm dừng nhạc).</summary>
        public static float Music(bool sound, bool music, int volume) => sound && music ? ClampVolume(volume) / (float)VolumeMax * MusicGain : 0;
    }
}
