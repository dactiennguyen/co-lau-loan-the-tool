using Games.Core.Controls;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Games.Controls
{
    /// <summary>
    /// Joystick ảo: kéo núm trong vòng nền, hướng đẩy vào <see cref="GameInput.Move"/>.
    /// Gắn vào vùng chạm (Image trong suốt, raycastTarget bật); tạo sẵn bằng <c>UiKit.Joystick</c>.
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] RectTransform ring;
        [SerializeField] RectTransform knob;
        [Tooltip("Bán kính núm đi được, đơn vị giao diện")]
        [SerializeField] float radius = 100;
        [Tooltip("Chạm chỗ nào trong vùng thì vòng nền dời tới đó")]
        [SerializeField] bool floating = true;
        [SerializeField] float deadZone = Stick.DefaultDeadZone;

        Vector2 home;
        int pointer = int.MinValue;

        /// <summary>Hướng hiện tại, độ dài 0–1.</summary>
        public Vector2 Value { get; private set; }

        public void Setup(RectTransform ring, RectTransform knob, float radius, bool floating)
        {
            this.ring = ring;
            this.knob = knob;
            this.radius = radius;
            this.floating = floating;
            home = ring.anchoredPosition;
        }

        void Awake()
        {
            if (ring != null) home = ring.anchoredPosition;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) return;
            pointer = e.pointerId;
            var area = (RectTransform)ring.parent;
            // Điểm chạm tính từ pivot của vùng; vòng nền neo ở giữa vùng nên trừ đi tâm vùng.
            if (floating && RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 local))
                ring.anchoredPosition = local - area.rect.center;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(ring, e.position, e.pressEventCamera, out Vector2 local))
                return;
            var (kx, ky) = Stick.Clamp(local.x, local.y, radius);
            knob.anchoredPosition = new Vector2(kx, ky);
            var (x, y) = Stick.Value(local.x, local.y, radius, deadZone);
            Value = new Vector2(x, y);
            GameInput.SetStick(Value);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == pointer) Release();
        }

        void OnDisable() => Release();

        void Release()
        {
            pointer = int.MinValue;
            Value = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            if (ring != null) ring.anchoredPosition = home;
            GameInput.SetStick(Vector2.zero);
        }
    }
}
