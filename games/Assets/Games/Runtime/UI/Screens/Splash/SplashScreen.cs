using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>Màn khởi động: tên game và thanh tải, rồi sang đăng nhập.</summary>
    public sealed class SplashScreen : UiScreen
    {
        const float Duration = 1.4f;
        Image fill;
        Text status;
        float started;

        protected override void Build(RectTransform root)
        {
            if (Theme.logo != null)
            {
                Image logo = UiKit.Image("Logo", root, Color.white, Theme.logo);
                logo.preserveAspect = true;
                UiKit.Center(logo.rectTransform, UiSpec.Native.Logo, new Vector2(0, 60));
            }
            else
            {
                Text t = UiKit.Label("Title", root, App.title.ToUpperInvariant(), 52, Theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Center(t.rectTransform, new Vector2(900, 100), new Vector2(0, 60));
            }

            Image bar = UiKit.Image("Bar", root, Theme.field, UiKit.Rounded);
            UiKit.Center(bar.rectTransform, new Vector2(360, 12), new Vector2(0, -90));
            fill = UiKit.Image("Fill", bar.transform, Theme.primary, UiKit.Rounded);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            status = UiKit.Label("Status", root, "Đang tải…", 17, Theme.muted, TextAnchor.MiddleCenter);
            UiKit.Center(status.rectTransform, new Vector2(500, 26), new Vector2(0, -118));
        }

        public override void OnShow() => started = Time.time;

        protected override void Update()
        {
            float p = Mathf.Clamp01((Time.time - started) / Duration);
            fill.rectTransform.anchorMax = new Vector2(p, 1);
            status.text = p < 0.5f ? "Đang tải dữ liệu…" : p < 1 ? "Đang kết nối…" : "Xong";
            if (p >= 1) App.Show<LoginScreen>();
        }
    }
}
