using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        /// <summary>Hàng cuộn ngang (ScrollPane của <c>sqat.a(Actor)</c> khi dọc): vùng (x, y, w, h), nội dung rộng max(total, w) từ trái.
        /// Trả về nội dung để đặt tab theo x trong hàng.</summary>
        static RectTransform HScroll(Transform parent, string name, float x, float y, float w, float h, float total)
        {
            RectTransform view = HudUi.Node(parent, name, x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }
    }
}
