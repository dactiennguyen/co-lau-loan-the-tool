using System;

namespace Games.UI
{
    /// <summary>
    /// Phần mở (0 đóng … 1 mở) của một khối trượt xuống / thu lên, chạy theo thời gian với đường chậm dần cuối (ease-out). Đổi hướng
    /// giữa chừng thì đi tiếp từ chỗ đang đứng. <c>snap</c> (đồng hồ game đứng yên ở mock) thì tới ngay cuối.
    /// </summary>
    public sealed class UiSlide
    {
        float _from, _to, _t = 1;

        public UiSlide(bool open) => Open = _from = _to = open ? 1 : 0;

        public float Open { get; private set; }

        /// <summary>Đang trượt (chưa tới đầu mút).</summary>
        public bool Moving => Open != _to;

        /// <summary>Một bước: <paramref name="shown"/> là đích (mở / đóng), <paramref name="dt"/> giây đã trôi. Trả true khi phần mở đổi.</summary>
        public bool Step(bool shown, float dt, float seconds, bool snap)
        {
            float to = shown ? 1 : 0;
            if (to != _to)
            {
                _from = Open;
                _to = to;
                _t = 0;
            }
            if (Open == _to) return false;
            _t = snap || seconds <= 0 ? 1 : Math.Min(1, _t + Math.Max(0, dt) / seconds);
            Open = _t >= 1 ? _to : _from + (_to - _from) * EaseOut(_t);
            return true;
        }

        /// <summary>Bậc ba chậm dần: nhanh lúc đầu, êm lúc cuối.</summary>
        public static float EaseOut(float t)
        {
            float u = 1 - Math.Max(0, Math.Min(1, t));
            return 1 - u * u * u;
        }
    }
}
