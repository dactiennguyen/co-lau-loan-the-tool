using Games.Core.Controls;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Games.Controls
{
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] RectTransform ring;
        [SerializeField] RectTransform knob;
        [Tooltip("Bán kính núm đi được, đơn vị giao diện")]
        [SerializeField] float radius = JoystickSpec.Radius;
        [Tooltip("Chạm chỗ nào trong vùng thì vòng nền dời tới đó")]
        [SerializeField] bool floating = true;
        [SerializeField] float deadZone = StickSpec.DefaultDeadZone;

        Vector2 _home;
        int _pointer = int.MinValue;
        long _downMs;
        bool _dragged;

        public Vector2 Value { get; private set; }

        public System.Func<Vector2, Vector2, Vector2> Recenter;
        public System.Action<Vector2> Tapped;
        public float TapSlop;
        public long TapMs;

        public void Setup(RectTransform ring, RectTransform knob, float radius, bool floating)
        {
            this.ring = ring;
            this.knob = knob;
            this.radius = radius;
            this.floating = floating;
            _home = ring.anchoredPosition;
        }

        void Awake()
        {
            if (ring != null) _home = ring.anchoredPosition;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (_pointer != int.MinValue) return;
            _pointer = e.pointerId;
            _downMs = NowMs();
            _dragged = false;
            var area = (RectTransform)ring.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 local))
            {
                if (Recenter != null) PressAt(local - area.rect.min);
                else if (floating) ring.anchoredPosition = local - area.rect.center;
            }
            OnDrag(e);
        }

        internal void PressAt(Vector2 fromBottomLeft)
        {
            if (Recenter != null) ring.anchoredPosition = Recenter(ring.anchoredPosition, fromBottomLeft);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != _pointer) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(ring, e.position, e.pressEventCamera, out Vector2 local))
                return;
            (float kx, float ky) = Stick.Clamp(local.x, local.y, radius);
            knob.anchoredPosition = new Vector2(kx, ky);
            if (Stick.Dragged(kx, ky, TapSlop)) _dragged = true;
            (float x, float y) = Stick.Value(local.x, local.y, radius, deadZone);
            Value = new Vector2(x, y);
            GameInput.SetStick(Value);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != _pointer) return;
            bool tap = Tapped != null && Stick.IsTap(_dragged, NowMs() - _downMs, TapMs);
            Release();
            if (tap) Tapped?.Invoke(e.position);
        }

        static long NowMs() => (long)(GameClock.UnscaledTimeAsDouble * 1000);

        void OnDisable() => Release();

        /// <summary>Mất focus (vuốt về Home) thì EventSystem thôi xử lý chạm, không gọi <see cref="OnPointerUp"/>: tự nhả cần.</summary>
        internal void OnApplicationFocus(bool focused)
        {
            if (!focused && _pointer != int.MinValue) Release();
        }

        void Release()
        {
            _pointer = int.MinValue;
            Value = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            if (ring != null) ring.anchoredPosition = _home;
            GameInput.SetStick(Vector2.zero);
        }
    }
}
