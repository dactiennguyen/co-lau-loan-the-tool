using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudworldhudcs
    public static class WorldHudSpec
    {
        public const float FpsSize = 14;
        public static readonly Rect Fps = new Rect(11, 472, 260, 19);

        /// <summary>
        /// Màn dọc khi HUD bản đồ <c>sqlf.p</c> ẩn (trong trận, lúc hộp đối đầu): <c>com.g.t.sqdo.a()</c> 0x3824c14 (gọi mỗi khung, giả lập
        /// 05/12) đặt dòng FPS mép trên cách đỉnh 48 + 5 = 53, mép trái 10, như màn Đăng nhập dọc. Màn ngang, hay dọc khi <c>sqlf.p</c> hiện: (10, 10)
        /// từ đáy (<see cref="Fps"/>). <b>Bản làm lại khác gốc</b> (chủ game 16/12): không có dải 18+ nên dòng lên sát đỉnh, cách
        /// <see cref="FpsPortraitTop"/>; máy có tai thỏ (phần chừa từ <see cref="FpsNotchInset"/>) thì lên dải hở ngay dưới tai thỏ
        /// (<see cref="FpsNotchTop"/>, âm là trong phần chừa).
        /// </summary>
        public const float FpsPortraitLeft = LoginScreenSpec.Portrait.FpsLeft, FpsPortraitTop = 4, FpsNotchTop = -14, FpsNotchInset = 56;
        /// <summary>Bề ngang dòng dài nhất ("FPS: 120 | Ping: 999ms | 21:35") để tránh lỗ camera.</summary>
        public const float FpsPortraitRight = 230;

        /// <summary>Phiên bản app ("v" + Application.version) ở góc dưới-phải, đối xứng dòng FPS (yêu cầu người dùng 03/12, game gốc
        /// không có; dải 18+ ui/x1/age_banner của game gốc đã bỏ khỏi màn bản đồ theo yêu cầu).</summary>
        public static readonly Rect Version = new Rect(HudStageSpec.Width - 11 - 260, 472, 260, 19);

        public const float TargetSize = 14;
        public const float TargetW = 300, TargetH = 20;

        // docs/app/hud-windows.md#thẻ-mục-tiêu
        public static class Card
        {
            public const float Y = 134;
            public const float FocusW = 18, FocusH = 13;
            public static readonly Rect Focus = new Rect(2, Y + 3, FocusW, FocusH);
            public const float TextX = 4 + FocusW, TextY = Y - 2;
            public const float BackingPad = 22, BackingH = 17;
        }
    }
}
