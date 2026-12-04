using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    /// <summary>
    /// Danh sách hàng cách đều trong nội dung của một vùng cuộn dọc: hàng i đặt ở <c>top + step × i</c>, nội dung cao
    /// <c>max(minHeight, pad + step × số hàng)</c> (đơn vị sân khấu). <see cref="Fill"/> dựng lại cả danh sách.
    /// </summary>
    public sealed class ScrollList<T>
    {
        readonly RectTransform _content;
        readonly float _top, _step, _pad, _minHeight;
        readonly Action<RectTransform, int, float, T> _row;

        /// <param name="row">Dựng hàng: (nội dung, chỉ số, đỉnh hàng, phần tử).</param>
        public ScrollList(RectTransform content, float top, float step, float pad, float minHeight, Action<RectTransform, int, float, T> row)
        {
            _content = content;
            _top = top;
            _step = step;
            _pad = pad;
            _minHeight = minHeight;
            _row = row;
        }

        public RectTransform Content => _content;

        /// <summary>Đỉnh hàng <paramref name="i"/>.</summary>
        public float Top(int i) => _top + _step * i;

        /// <summary>Dựng các hàng (không xoá hàng cũ: gọi <see cref="UiNode.ClearChildren"/> trước nếu cần) và đặt chiều cao nội dung.</summary>
        public void Fill(IReadOnlyList<T> items)
        {
            for (int i = 0; i < items.Count; i++) _row(_content, i, Top(i), items[i]);
            _content.sizeDelta = new Vector2(0, Mathf.Max(_minHeight, _pad + _step * items.Count) * HudStageSpec.Scale);
        }
    }
}
