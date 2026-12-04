using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Battle.Rules
{
    /// <summary>Mặc định và các mức của cài đặt tự chơi trong trận (<see cref="AutoPlayConfig"/>, <c>com.mh.a.sqa</c>).</summary>
    public static class AutoPlaySpec
    {
        // docs/app/auto-fight-levels.md#hai-mức (người dùng chốt 04/12: Thường và Thông minh, cả hai chọn hành động như best_action của Rust)
        public static class Levels
        {
            public const int Normal = 0, Smart = 1;
            public const int Default = Smart;
            public static readonly IReadOnlyList<string> Names = new TextList("auto.level.normal", "auto.level.smart");

            /// <summary>Mức đang dùng: Thường giữ Thường; mọi giá trị khác (Siêu cấp = 1 đã lưu, Giỏi = 2 của bản ba mức, số lạ) là Thông minh.</summary>
            public static int Clamp(int level) => level == Normal ? Normal : Smart;

            /// <summary>Số mẫu phá thử cho mỗi kỹ năng (samples của ActionOptions): Thông minh 16 như Rust, Thường 8 (nhanh hơn, kém chính xác hơn).</summary>
            public static int Samples(int level) => Clamp(level) == Normal ? 8 : 16;
        }

        // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác
        /// <summary>Thứ tự quân mặc định <c>sqs.h</c> (clinit 0x1a2120c) = 0, 1, 2, 3, 5, 4, 70 theo mã quân của game: Ngôi sao
        /// hạng 5, Giọt nước hạng 6. Bản làm lại đánh số 0…6 (4 Giọt nước, 5 Ngôi sao, 6 Thỏi vàng). Chỉ đọc: chép trước khi sửa.</summary>
        public static readonly IReadOnlyList<int> DefaultPieceOrder = new int[] { 0, 1, 2, 3, 5, 4, 6 };
    }
}
