using System;
using Games.Controls;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudControlsSpec;

namespace Games.UI.Screens
{
    sealed class HudControls
    {
        readonly GameObject _stick, _dpad;
        readonly System.Collections.Generic.Dictionary<Vector2, int> _held = new System.Collections.Generic.Dictionary<Vector2, int>();

        public event Action SwitchTarget;
        public event Action<Vector2> MapTap;
        public GameObject Root { get; }

        public HudControls(RectTransform parent)
        {
            RectTransform root = UiKit.Stretch(UiKit.Node("Controls", parent));
            Root = root.gameObject;

            const float size = Spec.Stick.Size, areaH = Spec.Stick.AreaH, areaY = Spec.Stick.AreaY;
            Image zone = UiKit.Image("Joystick", root, new Color(0, 0, 0, 0));
            Hu.Put(zone.rectTransform, Edge.BL, 0, areaY, Spec.Stick.AreaWidth(HudStageSpec.Width), areaH);
            zone.gameObject.AddComponent<HudStickArea>();
            _stick = zone.gameObject;
            Image ring = Hu.Img(zone.transform, "Ring", Spec.Stick.Ring, 0, 0, size, size);
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = Vector2.zero;
            ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ring.rectTransform.anchoredPosition = new Vector2(Spec.Stick.CenterX, Spec.Stick.RestUp) * HudStageSpec.Scale;
            Image knob = Hu.Img(ring.transform, "Knob", Spec.Stick.Knob, 0, 0, size, size);
            knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            knob.rectTransform.anchoredPosition = Vector2.zero;
            VirtualJoystick joystick = zone.gameObject.AddComponent<VirtualJoystick>();
            joystick.Setup(ring.rectTransform, knob.rectTransform, Spec.Stick.KnobTravel * HudStageSpec.Scale, false);
            joystick.Recenter = Float;
            joystick.TapSlop = Spec.Stick.DeadZone * HudStageSpec.Scale;
            joystick.TapMs = Spec.Stick.TapMs;
            joystick.Tapped += p => MapTap?.Invoke(p);
            Joystick = joystick;

            RectTransform pad = UiKit.Stretch(UiKit.Node("Dpad", root));
            _dpad = pad.gameObject;
            Cell(pad, "UpLeft", Spec.Pad.UpLeft, Vector2.up, Vector2.left);
            Cell(pad, "UpRight", Spec.Pad.UpRight, Vector2.up, Vector2.right);
            Pad(pad, "Up", Spec.Pad.Up, Spec.Pad.UpCenter, Vector2.up);
            Pad(pad, "Left", Spec.Pad.Left, Spec.Pad.LeftCenter, Vector2.left);
            Pad(pad, "Right", Spec.Pad.Right, Spec.Pad.RightCenter, Vector2.right);
            Pad(pad, "Down", Spec.Pad.Down, Spec.Pad.DownCenter, Vector2.down);

            Image jump = Hu.Img(root, "Jump", Spec.Jump, Spec.JumpRect, Edge.BR);
            HudPress.On(jump, Spec.Jump, Spec.JumpDown, () => GameInput.ButtonDown(GameAction.Jump), () => GameInput.ButtonUp(GameAction.Jump));
            Image target = Hu.Img(root, "Target", Spec.Target, Spec.TargetRect, Edge.BR);
            HudPress.On(target, Spec.Target, Spec.TargetDown, () => SwitchTarget?.Invoke(), null);
            Image attack = Hu.Img(root, "Attack", Spec.Attack, Spec.AttackRect, Edge.BR);
            HudPress.On(attack, Spec.Attack, Spec.AttackDown, () => GameInput.ButtonDown(GameAction.Attack), () => GameInput.ButtonUp(GameAction.Attack));
            ActionButton = new HudActionButton(root);

            SetMode(HudPrefs.Dpad);
        }

        internal VirtualJoystick Joystick { get; }
        internal HudActionButton ActionButton { get; }

        static Vector2 Float(Vector2 center, Vector2 touch)
        {
            const float k = HudStageSpec.Scale;
            (int w, int h) = Bu.StageSize();
            (float x, float y) = Games.Core.Controls.Stick.Float(center.x / k, center.y / k, touch.x / k, touch.y / k, Spec.Stick.FloatBeyond, Spec.Stick.FloatHalf, w, h);
            return new Vector2(x, y) * k;
        }

        void Pad(RectTransform parent, string name, int analog, Vector2 center, Vector2 v)
        {
            const float size = Spec.Pad.Size;
            string normal = Spec.Pad.KeyPrefix + analog, pressed = Spec.Pad.KeyPrefix + (analog + Spec.Pad.PressedOffset);
            Image img = Hu.Img(parent, name, normal, center.x - size / 2, center.y - size / 2, size, size, Edge.BL);
            HudPress.On(img, normal, pressed,
                () => Hold(1, v),
                () => Hold(-1, v));
        }

        void Cell(RectTransform parent, string name, Rect r, Vector2 a, Vector2 b)
        {
            Image hit = Hu.Hit(parent, name, r, Edge.BL);
            HudPress.On(hit, null, null,
                () => Hold(1, a, b),
                () => Hold(-1, a, b));
        }

        void Hold(int delta, params Vector2[] dirs)
        {
            foreach (Vector2 d in dirs)
            {
                _held.TryGetValue(d, out int n);
                n = Mathf.Max(0, n + delta);
                if (n == 0) _held.Remove(d);
                else _held[d] = n;
            }
            ApplyHeld();
        }

        void ApplyHeld()
        {
            Vector2 sum = Vector2.zero;
            foreach (Vector2 v in _held.Keys) sum += v;
            GameInput.SetStick(sum.sqrMagnitude > 0 ? sum.normalized : Vector2.zero);
        }

        public void SetMode(bool fourButtons)
        {
            _stick.SetActive(!fourButtons);
            _dpad.SetActive(fourButtons);
            _held.Clear();
            GameInput.SetStick(Vector2.zero);
        }
    }
}

