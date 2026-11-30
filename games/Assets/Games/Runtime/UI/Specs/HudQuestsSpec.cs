using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#nhiệm-vụ-comgesqir
    public static class HudQuestsSpec
    {
        public static readonly Rect Box = new Rect(233, 65, 602, 364);
        public static readonly Rect Page = new Rect(0, 0, 602, 364);
        public static readonly Rect Detail = new Rect(20, 76, 562, 268);
        public static readonly Rect Empty = new Rect(34, 90, 534, 240);
        public static readonly Rect Name = new Rect(14, 14, 534, 22);
        public const float StepTop = 36, StepX = 14, StepW = 534, StepH = 20;
        public const float DescH = 80, DescLineHeight = 20f, BottomPad = 14;
        public static readonly Rect MainTab = new Rect(183, 44, 116, 32);
        public static readonly Rect SideTab = new Rect(301, 44, 116, 32);
    }
}
