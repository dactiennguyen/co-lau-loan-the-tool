using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs: số đo chép từ HudPanels.cs cũ, nay dùng ở BaoDienWindow.cs, PrivilegeWindow.cs
    public static class HudBaoDienSpec
    {
        public static readonly Rect PlateRect = new Rect(414, 0, 240, 40);
        public static readonly Rect Title = new Rect(0, 0, 240, 40);
        public const float TitleSize = 18;
        public static readonly Rect Tabs = new Rect(0, 0, HudStageSpec.Width, 80);
        public static readonly Vector2 ContentMin = new Vector2(12.5f, 53.3f), ContentMax = new Vector2(-12.5f, -84.4f);
        public const float EmptySize = 16;
        public const float TabX = 418, TabStep = 117.8f, TabY = 42, TabW = 113, TabH = 28;
        public static readonly Rect CloseRect = new Rect(1015, 20, 32, 32);

        /// <summary>Khi dọc: hàm dựng Java <c>com.g.e.sqr</c> (và <c>sqfn</c>) dùng W × H của stage dọc, tấm và tab giữa như ngang.
        /// Nút đóng <c>sqr.h()</c> 0x2875c2c / <c>sqfn.j()</c> 0x2b81af8 giả lập: (W − 40, 4) cỡ 36 (ngang (W − 54, 18)); ảnh 32 của remake
        /// đặt lệch như <see cref="CloseRect"/> so với ô 36 ngang.</summary>
        public static class Portrait
        {
            public static Rect Close(float stageW) => new Rect(stageW - 40 + (CloseRect.x - 1014), 4 + (CloseRect.y - 18), CloseRect.width, CloseRect.height);
            public static float PlateX(float stageW) => (stageW - PlateRect.width) / 2;
            public static float Tab0X(float stageW) => TabX - (HudStageSpec.Width - stageW) / 2;
        }
    }
}
