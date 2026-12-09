using System.Collections.Generic;

namespace Games.Core.Art
{
    /// <summary>
    /// Hình thân khi đeo cánh (<c>sqcc.ak</c>). Bộ dựng đứng <c>sqbr.a18</c> có cánh thì dựng động tác 3 với bảng <c>sqhq.g</c>
    /// {{0,0,0},{1}} rồi <c>b_(1)</c>: đứng giữ bước 1 của động tác nhảy (kiếm dựng dọc). Bộ dựng chạy <c>sqbr.b19</c> có cánh đặt hàng 1
    /// = {0}: chạy, bay, lao trong trận giữ bước 0 (chân không chạy). Các động tác khác không đổi.
    /// </summary>
    // docs/app/character-sprites.md#hình-khi-có-cánh
    public static class WingPose
    {
        public static int Motion(int motion, bool winged) => winged && motion == MotionSpec.StandMotion ? WingSpec.StandMotion : motion;

        public static IReadOnlyList<int> Steps(int motion, IReadOnlyList<int> steps, bool winged)
        {
            if (!winged) return steps;
            if (motion == MotionSpec.StandMotion) return WingSpec.StandSteps;
            if (motion == MotionSpec.RunMotion) return WingSpec.RunSteps;
            return steps;
        }
    }
}
