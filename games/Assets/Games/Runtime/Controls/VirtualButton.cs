using UnityEngine;
using UnityEngine.EventSystems;

namespace Games.Controls
{
    /// <summary>
    /// Nút ảo trên màn cảm ứng cho một <see cref="GameAction"/>: chạm là nhấn, nhấc tay là thả.
    /// Đọc bằng <see cref="GameInput.Pressed"/>/<see cref="GameInput.Held"/> như phím. Tạo sẵn bằng <c>UiKit.ActionButton</c>.
    /// </summary>
    public sealed class VirtualButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public GameAction action;
        [Tooltip("Thu nhỏ khi đang giữ, để biết đã chạm trúng")]
        public float pressedScale = 0.9f;

        bool down;

        public bool IsDown => down;

        public void OnPointerDown(PointerEventData e)
        {
            if (down) return;
            down = true;
            transform.localScale = Vector3.one * pressedScale;
            GameInput.ButtonDown(action);
        }

        public void OnPointerUp(PointerEventData e) => Release();

        void OnDisable() => Release();

        void Release()
        {
            if (!down) return;
            down = false;
            transform.localScale = Vector3.one;
            GameInput.ButtonUp(action);
        }
    }
}
