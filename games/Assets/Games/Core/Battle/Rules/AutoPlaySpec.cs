using System;
using System.Collections.Generic;

namespace Games.Core.Battle.Rules
{
    /// <summary>Mặc định của cài đặt tự chơi trong trận (<see cref="AutoPlayConfig"/>, <c>com.mh.a.sqa</c>).</summary>
    public static class AutoPlaySpec
    {
        // docs/app/auto-fight-levels.md#luật-của-người-chơi
        /// <summary>Số bình máu, số bình mana mỗi trận ("tối thiểu", "tối đa" của cửa sổ Tự động): mặc định 1 và 3 (bình máu), 1 và 10 (bình mana);
        /// tối thiểu từ 0, tối đa từ 1, ô hai chữ số.</summary>
        public static class PotionCount
        {
            public const int DefaultMin = 1, DefaultMax = 3, DefaultManaMax = 10, Least = 0, LeastMax = 1, Most = 99;
            /// <summary>Mặc định tối đa bình mana của bản game cũ (<c>HudPrefs.RaiseOldManaCount</c>).</summary>
            public const int OldManaMax = 3;
            // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
            /// <summary>Chọn Farm nhanh thì tối đa bình máu, bình mana lên ít nhất bấy nhiêu.</summary>
            public const int FastMax = 10;

            /// <summary>Cặp số hợp lệ: kẹp từng số, tối đa nhỏ hơn tối thiểu thì lấy bằng tối thiểu.</summary>
            public static (int min, int max) Clamp(int min, int max)
            {
                min = Math.Max(Least, Math.Min(Most, min));
                return (min, Math.Max(Math.Max(LeastMax, min), Math.Min(Most, max)));
            }
        }

        // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác
        /// <summary>Thứ tự quân mặc định <c>sqs.h</c> (clinit 0x1a2120c) = 0, 1, 2, 3, 5, 4, 70 theo mã quân của game: Ngôi sao
        /// hạng 5, Giọt nước hạng 6. Bản làm lại đánh số 0…6 (4 Giọt nước, 5 Ngôi sao, 6 Thỏi vàng). Chỉ đọc: chép trước khi sửa.</summary>
        public static readonly IReadOnlyList<int> DefaultPieceOrder = new int[] { 0, 1, 2, 3, 5, 4, 6 };
    }
}
