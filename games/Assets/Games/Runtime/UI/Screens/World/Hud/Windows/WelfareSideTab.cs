using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using static Games.UI.Screens.HudChrome;
using CheckinWindowSpec = Games.UI.Specs.HudCheckinSpec.Window;
using Spec = Games.UI.Specs.HudCheckinSpec.Window.Side;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;

namespace Games.UI.Screens
{
    // docs/app/hud-windows.md#cột-tab-phúc-lợi: cột tab bên phải khi ngang, chấm đỏ nhấp nháy của mọi tab.
    sealed partial class WelfareWindow
    {
        static Image SideTab(RectTransform w, int i, string name, int slot, bool on, Action click)
        {
            Image tab = UiKit.Nine(w, name, on ? Spec.Active : Spec.Normal, HudCommonSpec.RowCardSlice, Spec.X, Spec.Y + Spec.Step * slot, Spec.W, Spec.H);
            tab.transform.SetAsFirstSibling(); // dưới khung cửa sổ
            UiKit.Img(tab.transform, "Icon", CheckinWindowSpec.TabIcons[i], Spec.Icon);
            UiKit.Txt(tab.transform, "Label", name, TextStyle.Heading(Spec.LabelSize, GiftInk, TextAnchor.MiddleLeft), Spec.Label);
            UiKit.Click(tab, click);
            return tab;
        }

        static void PaintSideTab(Image tab, bool on) => tab.sprite = UiKit.Sliced(on ? Spec.Active : Spec.Normal, HudCommonSpec.RowCardSlice);

        /// <summary>Độ đậm của chấm đỏ lúc <paramref name="time"/> (giây): các chấm cùng giờ nên nháy cùng nhịp.</summary>
        public static float DotAlpha(float time)
        {
            float wave = (1 + Mathf.Cos(time / WelfareSpec.DotBlink.Period * 2 * Mathf.PI)) / 2;
            return Mathf.Lerp(WelfareSpec.DotBlink.MinAlpha, 1, wave);
        }

        /// <summary>Chấm đỏ nhấp nháy; chấm chỉ hiện khi tab còn quà chưa nhận.</summary>
        sealed class BlinkingDot : MonoBehaviour
        {
            Image _dot;

            void Awake() => _dot = GetComponent<Image>();

            void Update() => _dot.color = new Color(1, 1, 1, DotAlpha(GameClock.UnscaledTime));
        }
    }
}
