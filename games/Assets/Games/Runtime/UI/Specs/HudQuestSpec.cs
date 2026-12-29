using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudquestcs
    public static class HudQuestSpec
    {
        public static readonly Rect Root = new Rect(0, 150, 290, 140);
        public static readonly Rect Body = new Rect(0, 0, 290, 140);
        public const float CollapseShift = 260;
        public static readonly Rect Backing = new Rect(26, 29, 234, 106);

        public const float TabY = 7, TabH = 22;
        public const string TabActive = "unclassified/quest-tab-active", TabInactive = "unclassified/quest-tab-inactive";
        public static readonly Vector4 TabSlice = new Vector4(10, 10, 4.5f, 0);
        public const float TabLabelSize = 14;

        public const float TitleSize = 16, GoalSize = 14, HintSize = 14;
        // Chữ dừng ở mép phải nền xám trừ 4 (nền 26 + 234 = 260): tên dài thu nhỏ, mục tiêu dài xuống dòng, chữ không tràn ra ngoài nền.
        public static readonly Rect Title = new Rect(28, 29, 228, 21);
        public static readonly Rect Goal = new Rect(30, 48, 226, 18);
        public static readonly Rect Hint = new Rect(30, 65, 226, 18);
        /// <summary>
        /// Mục tiêu dài xuống tối đa bấy nhiêu dòng; mỗi dòng thêm đẩy dòng gợi ý xuống <see cref="GoalLine"/> (3 dòng: gợi ý ở 99…117,
        /// vẫn trong nền 29…135). Số dòng = bề cao chữ đo được ÷ <see cref="GoalLine"/>, làm tròn.
        /// </summary>
        public const int GoalLines = 3;
        public static float GoalLine => Hint.y - Goal.y;
        /// <summary>Tên nhiệm vụ dài quá ô thì thu chữ, nhỏ nhất bằng cỡ này.</summary>
        public const float TitleMinSize = 12;
        public static string HintIdle => L.T("quest.hud.hint_idle");
        public static string HintFinding => L.T("quest.hud.hint_finding");
        public static readonly Rect Tap = new Rect(0, 29, 260, 106);

        // docs/remake/portrait-mode.md#hud-bản-đồ: v.sqef khi dọc (Frida P-map.tw.log 03/12): khung 0,179 240×106, nền 26,179 214×106,
        // tiêu đề 28,181 210×17.7, dòng 30,201 204×16: cùng chỗ với bản ngang, hẹp hơn 20 (nền) / 40 (chữ).
        public static class Portrait
        {
            public const float Narrow = 20, TextNarrow = 40;
            public static readonly Rect Body = new Rect(0, 0, 270, 140);
            public static readonly Rect Backing = new Rect(26, 29, 214, 106);
            public static readonly Rect Title = new Rect(28, 29, 210, 21);
            public static readonly Rect Goal = new Rect(30, 48, 204, 18);
            public static readonly Rect Hint = new Rect(30, 65, 204, 18);
            public static readonly Rect Tap = new Rect(0, 29, 240, 106);
            public const float CollapseShift = 240;
        }

        /// <summary>
        /// Hàng tab của bảng nhiệm vụ 1.2.0 (<c>com.g.v.sqek</c>, hằng ở <c>com.g.v.sqed</c>; giả lập, docs/app/hud-windows.md#hàng-tab-bảng-nhiệm-vụ).
        /// Lượt 1: rộng = max(72, ⌈W⌉ + 40); tổng 30 + Σrộng + 4(n − 1) quá bề rộng bảng (260, dọc 240) thì lượt 2: max(48, ⌈W⌉ + 20); vẫn
        /// quá thì tab cuối đổi chữ ngắn ("Đấu") và đo lại theo lượt 2. Tab i ở x = 30 + Σ(rộng trước + 4).
        /// </summary>
        public static class TabBar
        {
            public const float X0 = 30, Gap = 4;
            public const float WideMin = 72, WidePad = 40, NarrowMin = 48, NarrowPad = 20;
            public const float PanelWidth = 260, PortraitPanelWidth = 240;

            /// <summary>Vị trí, bề rộng từng tab và tab cuối có dùng chữ ngắn không.</summary>
            public static (float[] x, float[] w, bool shortLast) Layout(System.Collections.Generic.IReadOnlyList<float> labelWidths, float shortLastWidth, float panelWidth)
            {
                int n = labelWidths.Count;
                var w = new float[n];
                bool shortLast = false;
                Fill(w, labelWidths, WideMin, WidePad);
                if (Total(w) > panelWidth)
                {
                    Fill(w, labelWidths, NarrowMin, NarrowPad);
                    if (Total(w) > panelWidth && n > 0)
                    {
                        shortLast = true;
                        w[n - 1] = Width(shortLastWidth, NarrowMin, NarrowPad);
                    }
                }
                var x = new float[n];
                float at = X0;
                for (int i = 0; i < n; i++)
                {
                    x[i] = at;
                    at += w[i] + Gap;
                }
                return (x, w, shortLast);
            }

            static float Width(float label, float min, float pad) => Mathf.Max(min, Mathf.Ceil(label) + pad);

            static void Fill(float[] w, System.Collections.Generic.IReadOnlyList<float> labels, float min, float pad)
            {
                for (int i = 0; i < w.Length; i++) w[i] = Width(labels[i], min, pad);
            }

            static float Total(float[] w)
            {
                float t = X0;
                for (int i = 0; i < w.Length; i++) t += w[i] + (i > 0 ? Gap : 0);
                return t;
            }
        }

        /// <summary>
        /// Thân tab "Đấu" (<c>com.g.v.sqei.draw</c> 1.2.0, docs/app/hud-windows.md#tab-đấu), toạ độ trong thân bảng (y xuống; nền ở y 29, cao
        /// 106: y xuống = 135 − y lên). Tâm dòng y lên 92, 69, 47, 20. Lề trái 32, mép phải 254 (dọc 234), dòng bậc từ x 60.
        /// </summary>
        public static class Arena
        {
            public const float Left = 32, BracketX = 60, Right = 254, PortraitRight = 234, LineH = 20;
            /// <summary>Tâm 4 dòng (y xuống).</summary>
            public static readonly float[] Rows = { 43, 66, 88, 115 };
            public const float TitleSize = 16, TextSize = 14, ButtonLabelSize = 14;
            /// <summary>Khiên bậc (<c>ld_rank_N</c>) 24 × 24 ở (32, 57) y lên.</summary>
            public static readonly Rect Shield = new Rect(32, 54, 24, 24);
            public const string ShieldPrefix = "unclassified/ld_rank_", PipOn = "unclassified/ld_pip_on", PipOff = "unclassified/ld_pip_off";
            /// <summary>Đáy chấm y lên 41 (tâm dòng 2 − 6).</summary>
            public const float PipY = 82;
            /// <summary>Nút Báo danh / Rời hàng: (179, 9, 75, 22) y lên, mép phải ở mép phải chữ.</summary>
            public const float ButtonW = 75, ButtonH = 22, ButtonY = 104;
            /// <summary>Xám <c>sqef.v</c> Color(0.82, 0.82, 0.82) và xanh <c>sqei.h</c> Color(0.45, 0.95, 0.35).</summary>
            public static readonly Color Grey = new Color(0.82f, 0.82f, 0.82f, 1), Green = new Color(0.45f, 0.95f, 0.35f, 1);
        }

        public const string Arrow = "unclassified/menu-tamgiac";
        public static readonly Rect ArrowRect = new Rect(0, 29, 26, 40);
        public static readonly Rect ToggleZone = new Rect(ArrowRect.x, ArrowRect.y, ArrowRect.height, ArrowRect.height);
        public static readonly Rect ToggleEdge = new Rect(ArrowRect.xMax, ToggleZone.y, ToggleZone.xMax - ArrowRect.xMax, ToggleZone.height);
    }
}
