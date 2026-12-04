using Games.Core.Specs;

namespace Games.Core.World
{
    // docs/app/checklist/01-map.md#sửa-sau-xác-minh-lần-4
    /// <summary>
    /// Bộ đếm tick logic của bản đồ (<c>sqir</c>), quay về 0 ở <see cref="AttackSpec.TickWrap"/>; nhịp chọn mục tiêu đọc nó
    /// (<see cref="MapAttack.SelectTick"/>). Vòng khung chính (<c>GameTicker.Main</c>) giữ một bộ và bước nó mỗi tick.
    /// </summary>
    public sealed class MapTicks
    {
        public int Frame { get; private set; }

        public void Advance()
        {
            Frame++;
            if (Frame >= AttackSpec.TickWrap) Frame = 0;
        }

        public void Reset() => Frame = 0;
    }
}
