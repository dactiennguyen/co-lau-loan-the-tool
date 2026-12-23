using System;
using Games.Core.Map;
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
    /// chỉ gán chữ khi khác chữ cũ (captures/evidence-ping-0212/README.md). Bản làm lại thêm giờ Việt Nam ở cuối
    /// (docs/app/battle-screen.md#dòng-fps).
    /// </summary>
    public sealed class FpsPingLabel : MonoBehaviour
    {
        Text _text;
        Func<int> _ping;
        float _countdown;

        /// <summary>
        /// Dòng FPS của bản đồ và màn trận, chữ 14 đậm trắng viền. Game gốc chỉ có một nhãn <c>sqdo</c> là con thẳng của stage nên hiện cả
        /// trong trận (docs/app/battle-video.md, đo (11,6; 477)); chỗ đặt theo <see cref="Place"/>.
        /// </summary>
        /// <param name="ping">Số Ping (mili giây), -1 khi chưa nối hay chưa đo được.</param>
        /// <param name="top">xem <see cref="Place"/>.</param>
        public static Text Corner(Transform parent, Func<int> ping, bool top = false)
        {
            Text text = UiKit.Txt(parent, "Fps", "",
                TextStyle.Heading(WorldHudSpec.FpsSize, Color.white, TextAnchor.LowerLeft).Outlined(HudFontSpec.Outline), WorldHudSpec.Fps, Edge.BL);
            Place(text, top);
            Attach(text, ping);
            return text;
        }

        /// <summary>
        /// <c>com.g.t.sqdo.a()</c> 0x3824c14: góc dưới trái (<see cref="WorldHudSpec.Fps"/>), hay khi <paramref name="top"/> (màn dọc mà HUD
        /// bản đồ ẩn: trong trận, lúc hộp đối đầu) góc trên trái (<see cref="PortraitTop(float)"/>).
        /// </summary>
        public static void Place(Text text, bool top)
        {
            if (top)
            {
                text.alignment = TextAnchor.UpperLeft;
                UiKit.Put(text.rectTransform, Edge.TL, WorldHudSpec.FpsPortraitLeft, PortraitTop(), WorldHudSpec.Fps.width, WorldHudSpec.Fps.height);
            }
            else
            {
                text.alignment = TextAnchor.LowerLeft;
                UiKit.Put(text.rectTransform, Edge.BL, WorldHudSpec.Fps);
            }
        }

        /// <summary>Đỉnh dòng FPS màn dọc theo phần chừa trên <paramref name="inset"/> (đơn vị sân khấu).</summary>
        public static float PortraitTop(float inset) => inset >= WorldHudSpec.FpsNotchInset ? WorldHudSpec.FpsNotchTop : WorldHudSpec.FpsPortraitTop;

        /// <summary>Đỉnh dòng FPS màn dọc của máy này.</summary>
        public static float PortraitTop() => PortraitTop(StageSize.TopInset(0, WorldHudSpec.FpsPortraitRight));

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

        /// <summary>Đổi chữ ngay theo FPS, Ping và giờ hiện tại.</summary>
        public void Refresh()
        {
            string s = FpsPingText.Format(FrameRate.Fps, _ping?.Invoke() ?? -1, DayNight.HourMinute(GameClock.UtcNowMs));
            if (_text.text != s) _text.text = s;
        }
    }
}
