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

        static readonly Vector2 Top = new Vector2(0.5f, 1), Bottom = new Vector2(0.5f, 0);

        /// <summary>
        /// Có ảnh nền (LoginArt.splash): ảnh phủ kín màn (cắt mép, không méo), tên game là chữ riêng sát mép trên, thanh tải
        /// và chữ trạng thái sát mép dưới. Không có: logo hoặc tên game, thanh tải và chữ ở giữa màn như cũ.
        /// </summary>
        protected override void Build(RectTransform root)
        {
            LoginArt art = LoginArt.Load();
            Sprite splash = art != null ? art.splash : null;

            if (splash != null)
            {
                Image background = UiKit.Image("Background", root, Color.white, splash);
                background.raycastTarget = false;
                AspectRatioFitter fit = background.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = splash.rect.width / splash.rect.height;

                Text title = AuthArtwork.ArtText("Title", root, App.title.ToUpperInvariant(), art.heading, Spec.ArtTitleFont,
                    Color.white, TextAnchor.MiddleCenter, true);
                UiKit.Corner(title.rectTransform, Top, Spec.TitleSize, Spec.ArtTitleMargin);
            }
            else if (Theme.logo != null)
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
            if (splash != null) UiKit.Corner(bar.rectTransform, Bottom, Spec.BarSize, Spec.ArtBarMargin);
            else UiKit.Center(bar.rectTransform, Spec.BarSize, Spec.BarOffset);
            _fill = UiKit.Image("Fill", bar.transform, Theme.primary, UiKit.Rounded);
            _fill.rectTransform.anchorMin = Vector2.zero;
            _fill.rectTransform.anchorMax = new Vector2(0, 1);
            _fill.rectTransform.offsetMin = _fill.rectTransform.offsetMax = Vector2.zero;

            if (splash != null)
            {
                _status = AuthArtwork.ArtText("Status", root, "Đang tải…", art.body, Spec.StatusFont, Color.white, TextAnchor.MiddleCenter, true);
                UiKit.Corner(_status.rectTransform, Bottom, Spec.StatusSize, Spec.ArtStatusMargin);
            }
            else
            {
                _status = UiKit.Label("Status", root, "Đang tải…", Spec.StatusFont, Theme.muted, TextAnchor.MiddleCenter);
                UiKit.Center(_status.rectTransform, Spec.StatusSize, Spec.StatusOffset);
            }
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
