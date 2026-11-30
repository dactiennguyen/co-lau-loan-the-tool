using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Games.Controls
{
    public sealed class VirtualButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public GameAction action;
        [Tooltip("Thu nhỏ khi đang giữ, để biết đã chạm trúng")]
        public float pressedScale = JoystickSpec.Button.PressedScale;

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
