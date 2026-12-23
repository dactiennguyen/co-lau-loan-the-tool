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

        // docs/remake/portrait-mode.md#cửa-sổ: e.sqiw khi dọc. Nội dung cao 420 (ngang 300: sqir.a() 0x2d14cfc / 0x2d14d64, 1.1.2); rộng =
        // sqat.a(⌊sqo.f()·0.5⌋, nền) + 28, khi dọc sqat.a7 (0x28f637c) kẹp ở stage − 20 − 20 → 460 + 28 = 488, khung 528 rộng hơn stage nên cả
        // Dialog thu 500/528 (Frida P-quests.tw.log 03/12: gốc 528 × 1127,8, tab (146 / 264, 44), Stack (20, 76) 488 × 388, sqco lùi 14).
        public static class Portrait
        {
            public const float ContentH = 420, Inset = 28, PadW = 40, PadH = 64;
            public static float ContentW(float stageW) => stageW - PadW + Inset;
            public static float W(float stageW) => ContentW(stageW) + PadW;
            public const float H = ContentH + PadH;
            public static Rect Detail(float stageW) => new Rect(20, 76, ContentW(stageW), ContentH - 32);
            public static Rect Empty(float stageW) => new Rect(34, 90, ContentW(stageW) - Inset, ContentH - 32 - Inset);
            public static float TextW(float stageW) => ContentW(stageW) - Inset;
            public static Rect MainTab(float stageW) => new Rect(W(stageW) / 2 - 118, 44, 116, 32);
            public static Rect SideTab(float stageW) => new Rect(W(stageW) / 2, 44, 116, 32);
        }
    }
}
