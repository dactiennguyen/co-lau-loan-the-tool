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

        bool _down;

        public bool IsDown => _down;

        public void OnPointerDown(PointerEventData e)
        {
            if (_down) return;
            _down = true;
            transform.localScale = Vector3.one * pressedScale;
            GameInput.ButtonDown(action);
        }

        public void OnPointerUp(PointerEventData e) => Release();

        void OnDisable() => Release();

        void Release()
        {
            if (!_down) return;
            _down = false;
            transform.localScale = Vector3.one;
            GameInput.ButtonUp(action);
        }
    }
}
