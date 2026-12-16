using Games.Core.Common;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
    public static class HudAutoBarSpec
    {
        /// <summary>Đỉnh y-xuống (<c>H − 84</c> y-lên, cao 30), giữa ngang.</summary>
        public const float Top = 54, Height = 30;
        /// <summary>Dọc: <c>sqj.act</c> 0x27bf4f8 nhánh <c>sqo.g</c> đặt <c>setBounds(round((W − w)/2), 320 + R, w, 30)</c> (y lên, R = <c>sqag.a(H)</c>):
        /// đáy cách đáy màn 332 ở H 1068, 320 ở H 889 (giả lập 04/12, scratchpad w5emu/bar/bar_p.py).</summary>
        public const float PortraitBottom = 320;
        /// <summary>Trận màn dọc: khác game gốc (chủ game 16/12), thanh lên đỉnh màn, đỉnh thanh dưới đỉnh dòng FPS
        /// (<see cref="FpsPingLabel.PortraitTop()"/>) chừng này, để khỏi che bàn ngọc.</summary>
        public const float PortraitBattleDrop = 22;
        /// <summary><c>o = rộng(m) + 44</c>; <c>w = o + 6</c> khi không có nút, <c>o + rộng(n) + 20</c> khi có.</summary>
        public const float LeftPad = 44, NoButtonPad = 6, ButtonPad = 20;
        // Ảnh tự vẽ: design/ui-art/auto/draw.py (khác game gốc, docs/app/auto-fight-original.md#thanh-hud-vẽ-lại).
        public const string Bar = "ui/auto_bar", Ring = "ui/auto_ring", StopButton = "ui/auto_btn_stop", GoButton = "ui/auto_btn_go";
        public static readonly Vector4 BarSlice = new Vector4(15, 15, 0, 0), ButtonSlice = new Vector4(11, 11, 0, 0);
        /// <summary>Tâm và cạnh vòng loading; một vòng quay hết <see cref="RingSeconds"/> giây, theo chiều kim đồng hồ.</summary>
        public const float RingX = 19, RingY = 15, RingSize = 18, RingSeconds = 1.1f;
        public const float PausedAlpha = 0.5f;
        /// <summary>Chữ <c>m</c> ở <c>x + 38</c>; bản làm lại dịch còn 34 để hở nút. Chữ <c>n</c> ở <c>x + o + 6</c>; neo trái, giữa
        /// theo dòng.</summary>
        public const float TextX = 34, ButtonDx = 6;
        /// <summary>Nút nhỏ ôm chữ <c>n</c>: từ <c>x + o − 3</c>, hở mép phải thanh 5, cao 20.</summary>
        public const float PillDx = -3, PillRight = 5, PillY = 5, PillHeight = 20;
        public const float FontSize = 14;
        public static readonly Color Ink = UiColor.Of(HudColorSpec.SegmentSelected), GoInk = UiColor.Of(HudColorSpec.AutoGoInk);
    }
}
