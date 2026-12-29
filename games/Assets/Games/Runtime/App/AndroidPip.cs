using System;
using UnityEngine;

namespace Games
{
    // docs/app/auto-power-saver.md#android-thu-nhỏ-pip
    /// <summary>
    /// Cửa sổ nổi (Picture-in-Picture) của bản Android: khi tự động đang chạy mà người chơi bấm Home hay chuyển app, game thu nhỏ
    /// vào góc màn và vẫn chạy (Unity được chạy khi Activity ở chế độ nhiều cửa sổ; <c>onPause</c> đã dừng nó trước đó thì
    /// PipActivity gọi chạy lại, chỉ dừng hẳn ở <c>onStop</c>). Phần Android ở <c>Assets/Plugins/Android/PipActivity.java</c>; manifest sửa lúc build
    /// (<c>Games.EditorTools.AndroidPipManifest</c>). Nền tảng khác (Editor, iOS, máy tính): không làm gì.
    /// </summary>
    public sealed class AndroidPip
    {
        /// <summary>Lớp Java của Activity chính.</summary>
        public const string JavaClass = "com.tnsq.game.PipActivity";

        /// <summary>Mỗi bao lâu hỏi Java xem game có đang ở cửa sổ nổi không (giây).</summary>
        const float PollSeconds = 0.25f;

        bool _wanted, _broken;
        float _poll;

        /// <summary>Game đang ở cửa sổ nổi.</summary>
        public bool Pinned { get; private set; }

        /// <summary>Như <see cref="Pinned"/>, cho chỗ không cầm được <see cref="GameApp"/> (rung máy trong trận).</summary>
        public static bool Floating { get; private set; }

        /// <summary>Gọi mỗi khung hình.</summary>
        /// <param name="running">tự động đang chạy và không tạm dừng, hay máy đang đánh hộ: chỉ lúc đó ra ngoài mới thu nhỏ.</param>
        public void Tick(bool running, float dt)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_broken) return;
            try
            {
                if (running != _wanted)
                {
                    _wanted = running;
                    using var pip = new AndroidJavaClass(JavaClass);
                    pip.CallStatic("setWanted", running);
                }
                _poll -= dt;
                if (_poll > 0) return;
                _poll = PollSeconds;
                using (var pip = new AndroidJavaClass(JavaClass)) Pinned = Floating = pip.CallStatic<bool>("inPip");
            }
            catch (Exception e)
            {
                _broken = true;
                Pinned = Floating = false;
                Debug.LogWarning($"AndroidPip: {e.Message}");
            }
#endif
        }
    }
}
