using Games.Core.Auth;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.SplashSpec;

namespace Games.UI.Screens
{
    public sealed class SplashScreen : UiScreen
    {
        Image _fill;
        Text _status;
        float _started;

        protected override void Build(RectTransform root)
        {
            if (Theme.logo != null)
            {
                Image logo = UiKit.Image("Logo", root, Color.white, Theme.logo);
                logo.preserveAspect = true;
                UiKit.Center(logo.rectTransform, UiSpec.Native.Logo, Spec.LogoOffset);
            }
            else
            {
                Text t = UiKit.Label("Title", root, App.title.ToUpperInvariant(), Spec.TitleFont, Theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Center(t.rectTransform, Spec.TitleSize, Spec.LogoOffset);
            }

            Image bar = UiKit.Image("Bar", root, Theme.field, UiKit.Rounded);
            UiKit.Center(bar.rectTransform, Spec.BarSize, Spec.BarOffset);
            _fill = UiKit.Image("Fill", bar.transform, Theme.primary, UiKit.Rounded);
            _fill.rectTransform.anchorMin = Vector2.zero;
            _fill.rectTransform.anchorMax = new Vector2(0, 1);
            _fill.rectTransform.offsetMin = _fill.rectTransform.offsetMax = Vector2.zero;

            _status = UiKit.Label("Status", root, "Đang tải…", Spec.StatusFont, Theme.muted, TextAnchor.MiddleCenter);
            UiKit.Center(_status.rectTransform, Spec.StatusSize, Spec.StatusOffset);
        }

        public override void OnShow() => _started = GameClock.Time;

        protected override void Update()
        {
            float p = Mathf.Clamp01((GameClock.Time - _started) / Spec.Duration);
            _fill.rectTransform.anchorMax = new Vector2(p, 1);
            _status.text = p < Spec.LoadingDataUntil ? "Đang tải dữ liệu…" : p < 1 ? "Đang kết nối…" : "Xong";
            if (p >= 1) App.Show<LoginScreen>();
        }
    }
}
