using System.Collections.Generic;

namespace Games.Core.Chat
{
    // docs/app/hud-windows.md#thanh-tin-chạy-comgosqi: com.g.o.sqi / sqg / sqp / sqc của game 1.1.2 (giả lập + đọc tĩnh 05/12).
    public static class NoticeTickerSpec
    {
        /// <summary>Cao thanh (<c>sqc</c>), rộng tối đa = cỡ ảnh <c>notice_bg</c>.</summary>
        public const int Height = 32, MaxWidth = 560;

        /// <summary>Lề chữ mỗi bên trong thanh: vùng chữ = (x + 56, rộng w − 112) (<c>sqc.a(I)</c>).</summary>
        public const int TextInset = 56;

        /// <summary>Mép trái, phải của ảnh chín ô <c>ui/notice_bg.png</c> (trên, dưới 0).</summary>
        public const float SliceLeft = 110, SliceRight = 110;

        public const float FadeInSeconds = 0.2f;
        /// <summary>Giữ khi chữ vừa thanh và hàng đợi trống / còn tin chờ / chữ dài phải cuộn (<c>sqp.c</c>).</summary>
        public const float HoldSeconds = 4.0f, HoldQueuedSeconds = 2.5f, HoldScrollSeconds = 1.5f;
        /// <summary>Chạy chữ sang trái, px mỗi giây (<c>sqp.f</c>).</summary>
        public const float ScrollPerSecond = 60f;
        /// <summary>Giữ ở cuối chữ sau khi chạy xong.</summary>
        public const float HoldTailSeconds = 1.5f;
        public const float FadeOutSeconds = 0.25f;
        /// <summary>Nền hiện, tắt dần trong chừng ấy giây (<c>sqg.a(FF)</c>).</summary>
        public const float BackgroundFadeSeconds = 0.2f;

        /// <summary>Mỗi hàng đợi giữ tối đa chừng ấy tin, đầy thì bỏ tin cũ nhất (<c>sqe</c>).</summary>
        public const int QueueMax = 10;

        public static class Landscape
        {
            /// <summary>Trong trận: w = min(560, W − 266), x = max(250, min((W − w) / 2, W − w − 16)), cách mép trên 4.</summary>
            public const int BattleSideRoom = 266, BattleMinX = 250, BattleRightMargin = 16, BattleTop = 4;
            /// <summary>Trên bản đồ: x 262, w = min(560, W − 496), cách mép trên 108.</summary>
            public const int MapX = 262, MapSideRoom = 496, MapTop = 108;
        }

        public static class Portrait
        {
            /// <summary>w = min(560, W − 16), x = max(8, (W − w) / 2); cách mép trên 48 (trận) / 298 (bản đồ) + lề an toàn.</summary>
            public const int SideRoom = 16, MinX = 8, BattleTop = 48, MapTop = 298;
        }

        /// <summary>Màu tiền tố, màu thân theo loại tin (<c>sqi</c> clinit 0x32e5950; trắng = 0xFFFFFF).</summary>
        public static readonly IReadOnlyDictionary<NoticeKind, (uint prefix, uint body)> Colors = new Dictionary<NoticeKind, (uint, uint)>
        {
            [NoticeKind.System] = (0xFFE08A, 0xFFE08A),
            [NoticeKind.World] = (0x8FD3FF, 0xFFFFFF),
            [NoticeKind.Private] = (0xFF9AD5, 0xFFFFFF),
            [NoticeKind.Arena] = (0xFFA34D, 0xFFE08A),
        };
    }
}
