using System;

namespace Games.Core.Net
{
    /// <summary>
    /// Đếm FPS như libGDX của game gốc (Gdx.graphics.getFramesPerSecond, AndroidGraphics): đếm số khung hình; mỗi khi đã qua
    /// hơn 1 giây từ lần chốt trước thì FPS = số khung đã đếm, đếm lại từ 0. Số nguyên, đổi khoảng mỗi giây, không làm mượt;
    /// trước lần chốt đầu tiên là 0.
    /// </summary>
    public sealed class FrameCounter
    {
        double _start;
        bool _started;
        int _frames;

        public int Fps { get; private set; }

        /// <summary>Gọi một lần mỗi khung hình, <paramref name="nowSeconds"/> là đồng hồ thật (giây).</summary>
        public void Tick(double nowSeconds)
        {
            if (!_started)
            {
                _started = true;
                _start = nowSeconds;
            }
            if (nowSeconds - _start > 1)
            {
                Fps = _frames;
                _frames = 0;
                _start = nowSeconds;
            }
            _frames++;
        }
    }

    /// <summary>Dòng "FPS | Ping" góc dưới trái (com.mh.x.sqn.a, nhãn com.g.t.sqdo) dùng ở màn Đăng nhập và trên bản đồ.</summary>
    public static class FpsPingText
    {
        public const int MaxPing = 9999;
        /// <summary>Nhãn đổi chữ mỗi chừng này giây (sqdo.act); lần đầu đổi ngay.</summary>
        public const float RefreshSeconds = 0.5f;
        /// <summary>Chữ lúc mới dựng nhãn (sqn.a(0, -1)).</summary>
        public static readonly string Initial = Format(0, -1);

        /// <summary><c>"FPS: n | Ping: Nms"</c>; Ping âm (chưa nối, chưa đo được) thì <c>"--"</c>; Ping tối đa 9999.</summary>
        public static string Format(int fps, int ping) =>
            "FPS: " + Math.Max(0, fps) + " | Ping: " + (ping < 0 ? "--" : Math.Min(ping, MaxPing) + "ms");

        /// <summary>Như trên, thêm giờ <paramref name="clock"/> ở cuối (bản làm lại thêm, game gốc không có).</summary>
        public static string Format(int fps, int ping, string clock) => Format(fps, ping) + " | " + clock;
    }
}
