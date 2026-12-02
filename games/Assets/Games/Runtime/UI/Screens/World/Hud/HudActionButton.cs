using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudControlsSpec.Action;

namespace Games.UI.Screens
{
    // docs/app/battle-ui.md#nút-lệnh-của-hud-comgtsqag
    sealed class HudActionButton
    {
        readonly RectTransform _node;
        readonly Image _art;
        readonly Text _label;
        readonly Sprite _up, _down;
        Action _fire;

        public HudActionButton(Transform parent)
        {
            _node = Hu.Node(parent, "Action", 0, 0, Spec.W, Spec.H, Edge.BL);
            _art = Hu.Nine(_node, "Background", Spec.Up, Spec.Slice, Spec.Slice, Spec.Slice, Spec.Slice, 0, 0, Spec.W, Spec.H);
            _up = _art.sprite;
            _down = Hu.Sliced(Spec.Down, new Vector4(Spec.Slice, Spec.Slice, Spec.Slice, Spec.Slice));
            _label = Hu.Txt(_node, "Label", "", Spec.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, Spec.W, Spec.H);
            _label.raycastTarget = false;
            _art.raycastTarget = true;
            _art.gameObject.AddComponent<HudActionPress>().button = this;
            _node.gameObject.SetActive(false);
        }

        public bool Shown => _node.gameObject.activeSelf;
        public string Label => _label.text;
        public bool Pressed { get; private set; }
        internal RectTransform Node => _node;

        public void Set(string label, Action fire)
        {
            _label.text = label ?? "";
            _fire = fire;
            Place(StageSize.Current(), HudPrefs.Orientation == MapViewSpec.PortraitOrientation);
            _node.gameObject.SetActive(true);
        }

        public void Clear()
        {
            _fire = null;
            Press(false);
            _node.gameObject.SetActive(false);
        }

        internal void Place((int w, int h) stage, bool portrait)
        {
            (int x, int bottom) = At(stage.w, stage.h, portrait);
            Hu.Put(_node, Edge.BL, x, HudStageSpec.Height - bottom - Spec.H, Spec.W, Spec.H);
        }

        // docs/app/battle-ui.md#nút-lệnh-của-hud-comgtsqag
        internal static (int x, int bottom) At(int stageW, int stageH, bool portrait)
        {
            int x = (int)((stageW - Spec.W) * Spec.Half);
            return (x, portrait ? Spec.PortraitBottom + PortraitLift(stageH) : Spec.Bottom);
        }

        internal static int PortraitLift(int stageH) =>
            Math.Max(0, (int)Math.Floor((double)(stageH * (float)Spec.PortraitPer / Spec.PortraitHeight) + Spec.Round) - Spec.PortraitFrom);

        internal void Press(bool down)
        {
            Pressed = down;
            if (_up != null && _down != null) _art.sprite = down ? _down : _up;
            Hu.Put(_label.rectTransform, 0, down ? Spec.PressDrop : 0, Spec.W, Spec.H);
        }

        internal void Release(bool inside)
        {
            if (!Pressed) return;
            Press(false);
            if (inside) _fire?.Invoke();
        }
    }

    sealed class HudActionPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public HudActionButton button;

        public void OnPointerDown(PointerEventData e) => button?.Press(true);

        public void OnPointerUp(PointerEventData e) =>
            button?.Release(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, e.position, e.pressEventCamera));

        void OnDisable() => button?.Press(false);
    }
}
