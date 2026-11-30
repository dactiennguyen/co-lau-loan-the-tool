using System.Collections.Generic;
using Games.Core.Controls;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.Controls
{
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

    public static class GameInput
    {
        static readonly ActionLatch latch = new ActionLatch();
        static Vector2 stick;

        public static bool Enabled { get; set; } = true;

        public static readonly Dictionary<GameAction, KeyCode[]> Keys = DefaultKeys();

        public static Dictionary<GameAction, KeyCode[]> DefaultKeys() => GameInputSpec.DefaultKeys();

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

        public static bool TouchScreen => Application.isMobilePlatform || Input.touchSupported;

        static bool KeysOn => Enabled && !Typing;

        public static Vector2 Move
        {
            get
            {
                if (!Enabled) return Vector2.zero;
                if (stick != Vector2.zero) return stick;
                if (!KeysOn) return Vector2.zero;
                var (x, y) = Stick.Keys(
                    Input.GetKey(GameInputSpec.Left) || Input.GetKey(GameInputSpec.LeftAlt),
                    Input.GetKey(GameInputSpec.Right) || Input.GetKey(GameInputSpec.RightAlt),
                    Input.GetKey(GameInputSpec.Down) || Input.GetKey(GameInputSpec.DownAlt),
                    Input.GetKey(GameInputSpec.Up) || Input.GetKey(GameInputSpec.UpAlt));
                return new Vector2(x, y);
            }
        }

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

        public static void Release()
        {
            latch.Clear();
            stick = Vector2.zero;
        }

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
