using System;
using Games.Core.Net;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>FPS của cả game, đếm như libGDX (<see cref="FrameCounter"/>); đồng hồ đóng băng (ảnh mock) thì là FPS đích.</summary>
    public static class FrameRate
    {
        static readonly FrameCounter Counter = new FrameCounter();
        static int _lastFrame = -1;

        public static int Fps => GameClock.Frozen ? Mathf.RoundToInt(1f / AppSpec.Freeze.FrameSeconds) : Counter.Fps;

        /// <summary>Gọi mỗi khung hình (GameApp.Update, nhãn FPS); gọi nhiều lần trong một khung chỉ tính một.</summary>
        public static void Tick()
        {
            int frame = Time.frameCount;
            if (frame == _lastFrame) return;
            _lastFrame = frame;
            Counter.Tick(Time.realtimeSinceStartupAsDouble);
        }
    }

    /// <summary>
    /// Nhãn "FPS: n | Ping: Nms" góc dưới trái (com.g.t.sqdo): chữ đầu "FPS: 0 | Ping: --", đổi ngay khung đầu rồi mỗi 0,5 s,
    /// chỉ gán chữ khi khác chữ cũ (captures/evidence-ping-0212/README.md).
    /// </summary>
    public sealed class FpsPingLabel : MonoBehaviour
    {
        Text _text;
        Func<int> _ping;
        float _countdown;

        /// <param name="ping">Số Ping (mili giây), -1 khi chưa nối hay chưa đo được.</param>
        public static FpsPingLabel Attach(Text text, Func<int> ping)
        {
            var label = text.gameObject.AddComponent<FpsPingLabel>();
            label._text = text;
            label._ping = ping;
            text.text = FpsPingText.Initial;
            return label;
        }

        void Update()
        {
            FrameRate.Tick();
            _countdown -= GameClock.FpsDeltaTime;
            if (_countdown > 0) return;
            _countdown = FpsPingText.RefreshSeconds;
            Refresh();
        }

        /// <summary>Đổi chữ ngay theo FPS và Ping hiện tại.</summary>
        public void Refresh()
        {
            string s = FpsPingText.Format(FrameRate.Fps, _ping?.Invoke() ?? -1);
            if (_text.text != s) _text.text = s;
        }
    }
}
