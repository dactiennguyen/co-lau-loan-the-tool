using System;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>
    /// Hàng tab: dựng <c>count</c> tab bằng <c>make(i, bấm)</c>, bấm tab k thì (nếu <c>selectOnClick</c>) vẽ lại mọi tab bằng
    /// <c>paint(tab, đang chọn)</c> rồi gọi <c>pick(k)</c>. Ảnh và chữ của tab do cửa sổ quyết định (<c>make</c>, <c>paint</c>).
    /// </summary>
    public sealed class TabStrip
    {
        readonly Image[] _tabs;
        readonly Action<Image, int, bool> _paint;

        public TabStrip(int count, Func<int, Action, Image> make, Action<Image, int, bool> paint, Action<int> pick, bool selectOnClick = true)
        {
            _tabs = new Image[count];
            _paint = paint;
            for (int i = 0; i < count; i++)
            {
                int k = i;
                _tabs[i] = make(i, () =>
                {
                    if (selectOnClick) Select(k);
                    pick?.Invoke(k);
                });
            }
        }

        public TabStrip(int count, Func<int, Action, Image> make, Action<Image, bool> paint, Action<int> pick, bool selectOnClick = true)
            : this(count, make, (tab, _, on) => paint(tab, on), pick, selectOnClick) { }

        public int Count => _tabs.Length;
        public Image this[int i] => _tabs[i];

        /// <summary>Tab đã chọn lần cuối qua <see cref="Select"/>; −1 khi chưa chọn.</summary>
        public int Selected { get; private set; } = -1;

        /// <summary>Vẽ tab <paramref name="k"/> là đang chọn, các tab khác là thường (không gọi <c>pick</c>).</summary>
        public void Select(int k)
        {
            Selected = k;
            for (int j = 0; j < _tabs.Length; j++) _paint(_tabs[j], j, j == k);
        }
    }
}
