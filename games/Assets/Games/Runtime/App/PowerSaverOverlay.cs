using System;
using Games.Core.AutoFarm;
using Games.Core.Map;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Spec = Games.UI.Specs.PowerSaverViewSpec;

namespace Games
{
    // docs/app/auto-power-saver.md
    /// <summary>
    /// Màn treo máy của cả app: theo <see cref="PowerSaver"/> giữ màn hình sáng khi tự động chạy, và sau một lúc không chạm thì phủ
    /// một canvas đen lên mọi màn, tắt vẽ canvas chính, hạ khung hình xuống <see cref="PowerSaverSpec.FrameRate"/>. Trận và vòng tự
    /// động vẫn chạy bên dưới (chỉ thôi vẽ). Lớp phủ nuốt mọi lần chạm; vuốt ngang (hay bấm phím trên máy tính) để mở khoá.
    /// </summary>
    public sealed class PowerSaverOverlay
    {
        readonly AutoFarmController _auto;
        readonly Canvas _main;
        readonly DesktopWindow _desktop;
        readonly Action<string> _notify;
        readonly PowerSaver _saver = new PowerSaver();
        Canvas _canvas;
        RectTransform _block;
        Text _clock, _status, _count;
        bool _keepScreenOn = PowerSaverSpec.DefaultKeepScreenOn;
        int _delaySeconds = PowerSaverSpec.DelaySeconds(PowerSaverSpec.DefaultDelayIndex);
        float _poll, _drift;
        int _driftIndex;
        bool _shown, _awake;
        bool _unlockWanted;
        bool _pinned, _ranPinned;
        int _frameRate = AppSpec.TargetFrameRate;

        /// <param name="main">canvas chính của app: tắt vẽ khi màn treo máy hiện.</param>
        /// <param name="desktop">bản máy tính: không cho máy ngủ / App Nap khi đang treo (null: không làm gì).</param>
        /// <param name="notify">hiện một lời trên màn đang mở: nhắc lại lý do tự động dừng lúc game ở cửa sổ nổi.</param>
        public PowerSaverOverlay(AutoFarmController auto, Canvas main, DesktopWindow desktop = null, Action<string> notify = null)
        {
            _auto = auto;
            _main = main;
            _desktop = desktop;
            _notify = notify;
        }

        /// <summary>Màn treo máy đang hiện.</summary>
        public bool Showing => _saver.Showing;

        /// <summary>Màn bản đồ bỏ qua chạm, phím của khung này (không tạm dừng tự động): <see cref="PowerSaver.SwallowsInput"/>.</summary>
        public bool SwallowsInput => _saver.SwallowsInput;

        /// <summary>Đang giữ màn hình sáng.</summary>
        public bool KeepAwake { get; private set; }

        /// <summary>Gọi cuối mỗi khung hình (sau các màn): khung này màn bản đồ đã đọc <see cref="Showing"/> trước khi mở khoá.</summary>
        /// <param name="touched">khung này có chạm, bấm chuột hay phím (<see cref="InputThisFrame"/>).</param>
        /// <param name="pinned">game đang ở cửa sổ nổi Android (<see cref="AndroidPip.Pinned"/>): không phủ màn đen, tắt tiếng, vẽ
        /// <see cref="PowerSaverSpec.PinnedFrameRate"/> khung mỗi giây.</param>
        /// <param name="assisting">máy đang đánh hộ trận này (<see cref="BattleScreen.MachineFights"/>): giữ màn hình sáng theo cùng ô Cài đặt,
        /// không phủ màn đen.</param>
        /// <param name="returning">đứt mạng lúc tự động đang chạy, game đang nối lại để chạy tiếp (<see cref="GameApp.AutoReturning"/>): như đang
        /// chạy. Để máy tắt màn lúc này thì game dừng, không nối lại được nữa.</param>
        public void Tick(float dt, long nowMs, bool touched, bool pinned = false, bool assisting = false, bool returning = false)
        {
            _poll -= dt;
            if (_poll <= 0)
            {
                _poll = PowerSaverSpec.PrefsPollSeconds;
                _keepScreenOn = HudPrefs.KeepScreenOnInAuto;
                _delaySeconds = PowerSaverSpec.DelaySeconds(HudPrefs.PowerSaverDelay);
            }
            if (_unlockWanted)
            {
                _unlockWanted = false;
                _saver.Wake(nowMs);
            }
            else if (_saver.Showing && touched && KeyPressed()) _saver.Wake(nowMs, byKey: true);
            bool running = returning || _auto != null && _auto.Active && !_auto.Paused;
            _saver.Tick(running, touched, _keepScreenOn, _delaySeconds, nowMs, pinned);
            KeepAwake = _saver.KeepAwake || assisting && _keepScreenOn;
            ApplyAwake(KeepAwake);
            _desktop?.SetBusy(running || assisting, KeepAwake);
            ApplyShown(_saver.Showing);
            ApplyPinned(pinned);
            ApplyFrameRate();
            if (_shown) Refresh(dt, nowMs, returning);
        }

        /// <summary>Mở khoá ở khung tới (vuốt đủ dài trên lớp phủ).</summary>
        public void Unlock() => _unlockWanted = true;

        /// <summary>Khung này người chơi có chạm, bấm chuột hay phím không.</summary>
        public static bool InputThisFrame() => Application.isPlaying && (Input.touchCount > 0 || Input.anyKey);

        static bool KeyPressed() => Application.isPlaying && Input.anyKeyDown && Input.touchCount == 0 && !Input.GetMouseButtonDown(0)
            && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2);

        void ApplyAwake(bool awake)
        {
            if (awake == _awake) return;
            _awake = awake;
            Screen.sleepTimeout = awake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        void ApplyShown(bool shown)
        {
            if (shown == _shown) return;
            _shown = shown;
            if (shown && _canvas == null) Build();
            if (_canvas != null) _canvas.gameObject.SetActive(shown);
            if (_main != null) _main.enabled = !shown;
            _drift = 0;
            _driftIndex = 0;
            Place();
        }

        void ApplyPinned(bool pinned)
        {
            if (pinned && _auto != null && _auto.Active) _ranPinned = true;
            if (pinned == _pinned) return;
            _pinned = pinned;
            // Người chơi đang dùng app khác: tiếng game không chồng lên.
            AudioListener.volume = pinned ? 0 : 1;
            if (pinned) return;
            // Lời báo dừng đã hiện trong khung nhỏ rồi tắt: phóng to lại thì nhắc lại.
            if (_ranPinned && !_auto.Active && !string.IsNullOrEmpty(_auto.StopReason)) _notify?.Invoke(StoppedText());
            _ranPinned = false;
        }

        void ApplyFrameRate()
        {
            int rate = _shown ? PowerSaverSpec.FrameRate : _pinned ? PowerSaverSpec.PinnedFrameRate : AppSpec.TargetFrameRate;
            if (rate == _frameRate) return;
            _frameRate = rate;
            Application.targetFrameRate = rate;
        }

        string StoppedText() => string.IsNullOrEmpty(_auto.StopReason) ? L.T("auto.saver.stopped")
            : L.F("auto.saver.stopped_reason", ("reason", _auto.StopReason));

        void Build()
        {
            _canvas = UiKit.Canvas("Power Saver", Spec.SortingOrder);
            Image bg = UiKit.Image("Background", _canvas.transform, Color.black);
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            bg.gameObject.AddComponent<PowerSaverSwipe>().Unlocked = Unlock;
            _block = UiKit.Stretch(UiKit.Node("Block", _canvas.transform));
            _clock = Line("Clock", "", Spec.ClockY, TextStyle.Heading(Spec.ClockSize, UiColor.Of(Spec.ClockInk), TextAnchor.MiddleCenter));
            Line("Title", L.T("auto.saver.title"), Spec.TitleY, TextStyle.Heading(Spec.TitleSize, UiColor.Of(Spec.TitleInk), TextAnchor.MiddleCenter));
            _status = Line("Status", "", Spec.StatusY, TextStyle.Body(Spec.StatusSize, UiColor.Of(Spec.StatusInk), TextAnchor.MiddleCenter));
            _count = Line("Count", "", Spec.CountY, TextStyle.Body(Spec.CountSize, UiColor.Of(Spec.CountInk), TextAnchor.MiddleCenter));
            Line("Hint", L.T("auto.saver.hint"), Spec.HintY, TextStyle.Body(Spec.HintSize, UiColor.Of(Spec.HintInk), TextAnchor.MiddleCenter));
        }

        Text Line(string name, string text, float y, TextStyle style)
        {
            Text t = UiKit.Txt(_block, name, text, style, HudStageSpec.Width / 2 - Spec.BlockW / 2, y - Spec.LineH / 2, Spec.BlockW, Spec.LineH, Edge.C);
            t.raycastTarget = false;
            return t;
        }

        void Refresh(float dt, long nowMs, bool returning)
        {
            _drift += dt;
            if (_drift >= PowerSaverSpec.DriftSeconds)
            {
                _drift = 0;
                _driftIndex = (_driftIndex + 1) % Spec.Drift.Count;
                Place();
            }
            SetText(_clock, DayNight.HourMinute(nowMs));
            if (_auto == null) return;
            if (returning && !_auto.Active) SetStatus(L.T("app.reconnect.waiting"), Spec.WaitingInk);
            else if (_auto.Active) SetStatus(TintTimeLeft(_auto.BarText(false, nowMs).left, nowMs), Spec.StatusInk);
            else SetStatus(StoppedText(), Spec.StoppedInk);
            SetText(_count, L.F("auto.saver.fights", ("fights", Tint(_auto.Fights.ToString(), Spec.FightsInk)),
                ("losses", Tint(_auto.Losses.ToString(), _auto.Losses > 0 ? Spec.LossesInk : Spec.CountInk))));
        }

        /// <summary>Tô màu giờ còn lại ở cuối dòng của thanh tự động (không giới hạn giờ thì dòng không có giờ).</summary>
        string TintTimeLeft(string bar, long nowMs)
        {
            string left = AutoClock.Format(_auto.Clock.Left(nowMs));
            return bar.EndsWith(left, StringComparison.Ordinal) ? bar.Substring(0, bar.Length - left.Length) + Tint(left, Spec.TimeLeftInk) : bar;
        }

        void SetStatus(string text, uint ink)
        {
            SetText(_status, text);
            _status.color = UiColor.Of(ink);
        }

        static void SetText(Text label, string text)
        {
            if (label.text != text) label.text = text;
        }

        static string Tint(string text, uint ink) => $"<color=#{ink:x6}>{text}</color>";

        void Place()
        {
            if (_block == null) return;
            _block.anchoredPosition = Spec.Drift[_driftIndex] * HudStageSpec.Scale;
        }
    }

    /// <summary>Vuốt ngang trên lớp phủ của màn treo máy: đủ <see cref="PowerSaverSpec.UnlockSwipeFraction"/> bề ngang màn thì mở khoá.</summary>
    public sealed class PowerSaverSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action Unlocked;
        Vector2 _start;

        public void OnBeginDrag(PointerEventData e) => _start = e.position;

        public void OnDrag(PointerEventData e)
        {
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (Mathf.Abs(e.position.x - _start.x) >= Screen.width * PowerSaverSpec.UnlockSwipeFraction) Unlocked?.Invoke();
        }
    }
}
