using Games.Core.Map;

namespace Games.Core.Art
{
    /// <summary>
    /// Nhún khi có cánh (<c>sqlp.ai/aq/ap</c>): mỗi tick, có cánh và đang đứng thì đếm; quá <see cref="WingSpec.BobHold"/> lượt thì
    /// hình dời <see cref="WingSpec.BobSteps"/> lần lượt (lên 1 rồi về). Trạng thái khác giữ nguyên bộ đếm và độ dời.
    /// </summary>
    // docs/app/character-sprites.md#nhún-khi-có-cánh
    public sealed class WingBob
    {
        int _count, _phase;

        /// <summary>Độ dời y khi vẽ (đơn vị bản đồ, y hướng xuống): 0 hoặc −1.</summary>
        public int Offset { get; private set; }

        public void Tick(bool wings, MoveState state)
        {
            if (!wings || state != MoveState.Stand) return;
            if (++_count <= WingSpec.BobHold) return;
            Offset += WingSpec.BobSteps[_phase];
            _phase = (_phase + 1) % WingSpec.BobSteps.Count;
            _count = 0;
        }
    }
}
