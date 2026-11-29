using System.Collections.Generic;
using Games.Core.Controls;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.Controls
{
    /// <summary>Các thao tác trong game, không gắn với phím hay nút cụ thể (đổi phím ở <see cref="GameInput.Keys"/>).</summary>
    public enum GameAction
    {
        Confirm,
        Cancel,
        Jump,
        Attack,
        Interact,
        Skill1,
        Skill2,
        Skill3,
        Skill4,
    }

    /// <summary>
    /// Một chỗ đọc điều khiển cho gameplay: bàn phím trên máy tính, joystick và nút ảo trên điện thoại.
    /// Script nhân vật chỉ hỏi <see cref="Move"/>, <see cref="Pressed"/>, <see cref="Held"/>, không đọc phím trực tiếp.
    /// Phím bị bỏ qua khi đang gõ vào ô nhập (gõ tên có chữ W không làm nhân vật đi).
    /// </summary>
    public static class GameInput
    {
        static readonly ActionLatch latch = new ActionLatch();
        static Vector2 stick;

        /// <summary>Tắt khi mở hộp thoại, xem phim, chuyển cảnh: mọi hướng và nút trả về không.</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>Phím cho từng thao tác; sửa được lúc chạy (màn cài đặt phím).</summary>
        public static readonly Dictionary<GameAction, KeyCode[]> Keys = DefaultKeys();

        public static Dictionary<GameAction, KeyCode[]> DefaultKeys() => new Dictionary<GameAction, KeyCode[]>
        {
            [GameAction.Confirm] = new[] { KeyCode.Return, KeyCode.KeypadEnter },
            [GameAction.Cancel] = new[] { KeyCode.Escape },
            [GameAction.Jump] = new[] { KeyCode.Space, KeyCode.K },
            [GameAction.Attack] = new[] { KeyCode.J },
            [GameAction.Interact] = new[] { KeyCode.F },
            [GameAction.Skill1] = new[] { KeyCode.Alpha1, KeyCode.U },
            [GameAction.Skill2] = new[] { KeyCode.Alpha2, KeyCode.I },
            [GameAction.Skill3] = new[] { KeyCode.Alpha3, KeyCode.O },
            [GameAction.Skill4] = new[] { KeyCode.Alpha4, KeyCode.L },
        };

        /// <summary>Có ô nhập đang được gõ.</summary>
        public static bool Typing
        {
            get
            {
                GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                if (selected == null) return false;
                InputField field = selected.GetComponent<InputField>();
                return field != null && field.isFocused;
            }
        }

        /// <summary>Máy có màn cảm ứng: nên hiện joystick và nút ảo.</summary>
        public static bool TouchScreen => Application.isMobilePlatform || Input.touchSupported;

        static bool KeysOn => Enabled && !Typing;

        /// <summary>Hướng đi, độ dài 0–1: joystick ảo nếu đang kéo, không thì mũi tên/WASD.</summary>
        public static Vector2 Move
        {
            get
            {
                if (!Enabled) return Vector2.zero;
                if (stick != Vector2.zero) return stick;
                if (!KeysOn) return Vector2.zero;
                var (x, y) = Stick.Keys(
                    Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A),
                    Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D),
                    Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S),
                    Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W));
                return new Vector2(x, y);
            }
        }

        /// <summary>Vừa nhấn trong khung hình này (chỉ đúng một khung cho mỗi lần nhấn).</summary>
        public static bool Pressed(GameAction action)
        {
            if (!Enabled) return false;
            bool button = latch.Pressed((int)action, Time.frameCount);
            if (button) return true;
            if (!KeysOn || !Keys.TryGetValue(action, out KeyCode[] keys)) return false;
            foreach (KeyCode k in keys)
                if (Input.GetKeyDown(k)) return true;
            return false;
        }

        /// <summary>Đang giữ.</summary>
        public static bool Held(GameAction action)
        {
            if (!Enabled) return false;
            if (latch.Held((int)action)) return true;
            if (!KeysOn || !Keys.TryGetValue(action, out KeyCode[] keys)) return false;
            foreach (KeyCode k in keys)
                if (Input.GetKey(k)) return true;
            return false;
        }

        internal static void SetStick(Vector2 value) => stick = value;
        internal static void ButtonDown(GameAction action) => latch.Down((int)action);
        internal static void ButtonUp(GameAction action) => latch.Up((int)action);

        /// <summary>Thả hết nút ảo và joystick (khi đổi màn).</summary>
        public static void Release()
        {
            latch.Clear();
            stick = Vector2.zero;
        }

        // Khi tắt "Reload Domain" lúc vào Play, biến static còn giữ từ lần chạy trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Release();
            Enabled = true;
            Keys.Clear();
            foreach (var pair in DefaultKeys()) Keys[pair.Key] = pair.Value;
        }
    }
}
