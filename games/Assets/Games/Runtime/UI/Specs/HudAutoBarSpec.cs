using Games.Core.Common;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
    public static class HudAutoBarSpec
    {
        /// <summary>Đỉnh y-xuống (<c>H − 84</c> y-lên, cao 30), giữa ngang.</summary>
        public const float Top = 54, Height = 30, Half = 15;
        /// <summary>Dọc: <c>sqj.act</c> 0x27bf4f8 nhánh <c>sqo.g</c> đặt <c>setBounds(round((W − w)/2), 320 + R, w, 30)</c> (y lên, R = <c>sqag.a(H)</c>):
        /// đáy cách đáy màn 332 ở H 1068, 320 ở H 889 (giả lập 04/12, scratchpad w5emu/bar/bar_p.py).</summary>
        public const float PortraitBottom = 320;
        /// <summary><c>o = rộng(m) + 44</c>; <c>w = o + 6</c> khi không có nút, <c>o + rộng(n) + 20</c> khi có.</summary>
        public const float LeftPad = 44, NoButtonPad = 6, ButtonPad = 20;
        public const float SpinX = 12, SpinY = 5, SpinSize = 20;
        public const string Spin = "unclassified/auto_spin";
        public const int SpinFrames = 8, TicksPerFrame = 2;
        public const float PausedAlpha = 0.5f;
        /// <summary>Chữ <c>m</c> ở <c>x + 38</c>; chữ <c>n</c> ở <c>x + o + 6</c>; neo trái, giữa theo dòng.</summary>
        public const float TextX = 38, ButtonDx = 6;
        public const float FontSize = 14;
        public static readonly Color Gold = UiColor.Of(Palette.Gdx.Gold), Green = UiColor.Of(Palette.Gdx.Green);
    }
}
