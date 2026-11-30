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
        readonly System.Collections.Generic.HashSet<Vector2> _held = new System.Collections.Generic.HashSet<Vector2>();

        public event Action SwitchTarget;

        public HudControls(RectTransform parent)
        {
            RectTransform root = UiKit.Stretch(UiKit.Node("Controls", parent));

            const float cx = Spec.Stick.CenterX, cy = Spec.Stick.CenterY, size = Spec.Stick.Size, areaW = Spec.Stick.AreaW, areaH = Spec.Stick.AreaH, areaY = Spec.Stick.AreaY;
            Image zone = UiKit.Image("Joystick", root, new Color(0, 0, 0, 0));
            Hu.Put(zone.rectTransform, Edge.BL, 0, areaY, areaW, areaH);
            _stick = zone.gameObject;
            Image ring = Hu.Img(zone.transform, "Ring", Spec.Stick.Ring, cx - size / 2, cy - areaY - size / 2, size, size);
            Image knob = Hu.Img(ring.transform, "Knob", Spec.Stick.Knob, 0, 0, size, size);
            knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            knob.rectTransform.anchoredPosition = Vector2.zero;
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ring.rectTransform.anchoredPosition = Vector2.zero;
            VirtualJoystick joystick = zone.gameObject.AddComponent<VirtualJoystick>();
            joystick.Setup(ring.rectTransform, knob.rectTransform, Spec.Stick.KnobTravel * HudStageSpec.Scale, false);

            RectTransform pad = UiKit.Stretch(UiKit.Node("Dpad", root));
            _dpad = pad.gameObject;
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

            SetMode(HudPrefs.Dpad);
        }

        void Pad(RectTransform parent, string name, int analog, Vector2 center, Vector2 v)
        {
            const float size = Spec.Pad.Size;
            string normal = Spec.Pad.KeyPrefix + analog, pressed = Spec.Pad.KeyPrefix + (analog + Spec.Pad.PressedOffset);
            Image img = Hu.Img(parent, name, normal, center.x - size / 2, center.y - size / 2, size, size, Edge.BL);
            HudPress.On(img, normal, pressed,
                () => { _held.Add(v); ApplyHeld(); },
                () => { _held.Remove(v); ApplyHeld(); });
        }

        void ApplyHeld()
        {
            Vector2 sum = Vector2.zero;
            foreach (Vector2 v in _held) sum += v;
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
