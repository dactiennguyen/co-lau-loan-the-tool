using System;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/hud-windows.md#hud-bản-đồ-sửa-bước-4
    static class HudLogic
    {
        public static float ChatButtonX(float stageWidth) =>
            Mathf.Max((stageWidth - HudChatSpec.ButtonPanelWidth) / 2 - HudChatSpec.ButtonRect.width - HudChatSpec.ButtonGap, HudChatSpec.ButtonMinX);

        public static float Ease(float q)
        {
            float k = 1 - Mathf.Clamp01(q);
            return 1 - k * k;
        }

        public static string Ellipsize(string text, Func<string, float> width, float max, string ellipsis)
        {
            if (string.IsNullOrEmpty(text) || width(text) <= max) return text ?? "";
            float room = max - width(ellipsis);
            int n = 0;
            while (n < text.Length && width(text.Substring(0, n + 1)) <= room) n++;
            return text.Substring(0, n) + ellipsis;
        }

        public static bool InfoTapHits(float x, float y)
        {
            Rect area = HudInfoSpec.TapArea;
            if (x < area.xMin || x >= area.xMax || y < area.yMin || y >= area.yMax) return false;
            return x < HudInfoSpec.TapNotch || y < HudInfoSpec.TapNotch;
        }

        /// <summary>Chạm khung mục tiêu mở menu người chơi (docs/app/player-menu-ui.md#chạm-để-mở-menu): cả khung 248 × 100 trừ góc
        /// dưới phải. <paramref name="x"/>, <paramref name="y"/> theo toạ độ của <see cref="HudInfoSpec.TapArea"/>.</summary>
        public static bool SelectedTapHits(float x, float y)
        {
            Rect area = HudInfoSpec.TapArea;
            if (x < area.xMin || x >= area.xMax || y < area.yMin || y >= area.yMax) return false;
            return !(y - area.yMin >= HudInfoSpec.Selected.TapNotchTop && x - area.xMin > HudInfoSpec.Selected.TapNotchLeft);
        }

        // docs/app/hud-windows.md#nút-nạp-ẩn
        public static bool TopUpShown(HudState s) => s.TopUp.Enabled && s.TopUp.Button;

        /// <summary>Ô bên phải nút Thư có nút Nạp hoặc nút Nạp Kim: Thư đứng chỗ gốc, ô trống thì Thư lấy luôn ô đó.</summary>
        public static bool TopUpSlotTaken(HudState s) => TopUpShown(s) || s.DonateButton;

        public static float MailX(bool slotTaken) => slotTaken ? HudClusterSpec.Round.MailX : HudClusterSpec.Round.MailXNoTopup;

        /// <summary>Nút Nạp Kim đứng ô của nút Nạp; nút Nạp đang hiện thì sang bên trái nút Thư (docs/app/hud-windows.md#nút-nạp-kim).</summary>
        public static float DonateX(bool topupShown) =>
            topupShown ? HudClusterSpec.Round.MailX - HudClusterSpec.Round.Step : HudClusterSpec.Round.TopupX;

        public static Rect MailDot(bool slotTaken) =>
            new Rect(MailX(slotTaken) + HudClusterSpec.Round.DotDx, HudClusterSpec.Round.Y + HudClusterSpec.Round.DotDy, HudClusterSpec.BadgeSize, HudClusterSpec.BadgeSize);

        // docs/app/hud-windows.md#mũi-tên-ô-khu
        public static bool ZoneArrow(bool specialScene, int[] noZoneMaps, int mapId) =>
            !specialScene && (noZoneMaps == null || Array.IndexOf(noZoneMaps, mapId) < 0);

        public static int SelectedX(int stageWidth) =>
            Math.Max(Math.Min((stageWidth - HudInfoSpec.Selected.Half) / 2, stageWidth - HudInfoSpec.Selected.RightGap), HudInfoSpec.Selected.MinX);

        // docs/remake/portrait-mode.md#khung-chân-dung-thứ-hai-khi-dọc
        public static int SelectedX(int stageWidth, bool portrait) =>
            portrait ? stageWidth - HudInfoSpec.Selected.PortraitRightGap : SelectedX(stageWidth);

        public static float SelectedY(bool portrait) => portrait ? HudInfoSpec.Selected.PortraitY : HudInfoSpec.Selected.Y;

        // docs/app/hud-windows.md#ngôi-sao-x2-exp
        public static string EffectTime(long ms)
        {
            long s = ms / HudEffectSpec.MsPerSecond;
            if (s <= HudEffectSpec.SecondsPerMinute) return N(s) + HudEffectSpec.Seconds;
            long m = s / HudEffectSpec.SecondsPerMinute;
            if (m <= HudEffectSpec.MinutesPerHour) return N(m) + HudEffectSpec.Minutes;
            long h = m / HudEffectSpec.MinutesPerHour;
            if (h <= HudEffectSpec.HoursPerDay) return N(h) + HudEffectSpec.Hours;
            return N(h / HudEffectSpec.HoursPerDay) + HudEffectSpec.Days;
            static string N(long v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Giờ còn lại viết đủ chữ, cho hộp mở từ ngôi sao ("6 ngày 23 giờ").</summary>
        public static string EffectLeft(long ms)
        {
            long m = ms / HudEffectSpec.MsPerSecond / HudEffectSpec.SecondsPerMinute, h = m / HudEffectSpec.MinutesPerHour, d = h / HudEffectSpec.HoursPerDay;
            m %= HudEffectSpec.MinutesPerHour;
            h %= HudEffectSpec.HoursPerDay;
            if (d > 0) return h > 0 ? L.F("hud.effect.time.days_hours", ("days", d), ("hours", h)) : L.F("hud.effect.time.days", ("days", d));
            if (h > 0) return m > 0 ? L.F("hud.effect.time.hours_minutes", ("hours", h), ("minutes", m)) : L.F("hud.effect.time.hours", ("hours", h));
            return m > 0 ? L.F("hud.effect.time.minutes", ("minutes", m)) : L.T("hud.effect.time.under_minute");
        }

        // docs/app/hud-windows.md#ngôi-sao-x2-exp
        public static string EffectArt(int kind) => kind switch
        {
            HudEffectSpec.X2ExpKind => HudEffectSpec.X2ExpArt,
            HudEffectSpec.ExpLockKind => HudEffectSpec.ExpLockArt,
            _ => null,
        };
    }

    // docs/app/hud-windows.md#ngôi-sao-x2-exp
    sealed class HudEffectTimer
    {
        readonly long _msLeft, _startMs;
        int _counter;

        public HudEffectTimer(long msLeft, long nowMs)
        {
            _msLeft = msLeft;
            _startMs = nowMs;
            Text = HudLogic.EffectTime(msLeft);
        }

        public string Text { get; private set; }

        public bool Step(long nowMs)
        {
            if (++_counter < HudEffectSpec.TextAt) return false;
            _counter = HudEffectSpec.TextReset;
            Text = HudLogic.EffectTime(_msLeft - (nowMs - _startMs));
            return true;
        }
    }

    // docs/app/hud-windows.md#hud-bản-đồ-sửa-bước-4
    sealed class HudHpLag
    {
        int _hold;

        public int Live { get; private set; }
        public int Lag { get; private set; }
        public int Shown => Lag > Live ? Lag : 0;

        public void Set(int width)
        {
            if (width < Live)
            {
                Lag = Math.Max(Lag, Live);
                _hold = HudInfoSpec.LagHold;
            }
            Live = width;
            if (Lag <= Live) Lag = 0;
        }

        public void Reset(int width)
        {
            Live = width;
            Lag = 0;
            _hold = 0;
        }

        public void Step()
        {
            if (_hold > 0)
            {
                _hold--;
                return;
            }
            if (Lag <= 0) return;
            Lag -= HudInfoSpec.LagStep;
            if (Lag <= Live) Lag = 0;
        }
    }

    sealed class HudTicks : MonoBehaviour
    {
        public Action step;
        long _last = long.MinValue;

        void Update()
        {
            long now = GameTicker.LogicTick;
            if (_last == long.MinValue || now < _last) _last = now;
            int n = (int)Math.Min(now - _last, HudStageSpec.MaxCatchUpTicks);
            _last = now;
            for (int i = 0; i < n; i++) step?.Invoke();
        }
    }

    sealed class HudLiveX : MonoBehaviour
    {
        public Func<float, float> x;

        void LateUpdate()
        {
            if (x == null) return;
            var rt = (RectTransform)transform;
            float v = x(StageSize.Current().w) * HudStageSpec.Scale;
            if (!Mathf.Approximately(rt.anchoredPosition.x, v)) rt.anchoredPosition = new Vector2(v, rt.anchoredPosition.y);
        }
    }

    sealed class HudStickArea : MonoBehaviour
    {
        void LateUpdate()
        {
            if (StageMode.Portrait) return; // vùng dọc cố định theo sqag.a(w, h, true): HudControls đặt một lần
            var rt = (RectTransform)transform;
            (int sw, int sh) = StageSize.Current();
            float w = HudControlsSpec.Stick.AreaWidth(sw) * HudStageSpec.Scale, h = HudControlsSpec.Stick.AreaHeight(sh) * HudStageSpec.Scale;
            if (!Mathf.Approximately(rt.sizeDelta.x, w) || !Mathf.Approximately(rt.sizeDelta.y, h)) rt.sizeDelta = new Vector2(w, h);
            if (!Mathf.Approximately(rt.anchoredPosition.y, h)) rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, h);
        }
    }
}
