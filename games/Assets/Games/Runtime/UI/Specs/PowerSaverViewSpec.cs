using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/auto-power-saver.md
    /// <summary>Bố cục màn treo máy (bản làm lại tự thiết kế): nền đen kín, khối chữ giữa màn, toạ độ khung 1068 × 500 neo giữa.</summary>
    public static class PowerSaverViewSpec
    {
        /// <summary>Trên mọi màn, hộp, thông báo của canvas chính (thứ tự 0).</summary>
        public const int SortingOrder = 1000;

        public const float BlockW = 600, LineH = 32;
        public const float ClockY = 132, TitleY = 182, StatusY = 226, CountY = 258, HintY = 318;
        public const float ClockSize = 44, TitleSize = 26, StatusSize = 18, CountSize = 16, HintSize = 14;
        public const uint TitleInk = 0xE8C35A, StatusInk = 0xDDDDDD, CountInk = 0xAAAAAA, HintInk = 0x777777, ClockInk = 0xFFFFFF;
        /// <summary>Màu dòng trạng thái khi đang nối lại, khi tự động đã dừng.</summary>
        public const uint WaitingInk = 0xF2B84B, StoppedInk = 0xFF8A5C;
        /// <summary>Màu con số: giờ tự động còn lại, số trận đã đánh, số trận thua (0 thì để màu dòng).</summary>
        public const uint TimeLeftInk = 0x6FC7F2, FightsInk = 0x7ED957, LossesInk = 0xFF6B5E;

        /// <summary>Các chỗ khối chữ lần lượt dời tới (đơn vị stage), mỗi <see cref="Games.Core.AutoFarm.PowerSaverSpec.DriftSeconds"/> giây.</summary>
        public static readonly IReadOnlyList<Vector2> Drift = new[]
        {
            Vector2.zero, new Vector2(-70, -40), new Vector2(60, 35), new Vector2(-45, 55), new Vector2(70, -30),
        };
    }
}
