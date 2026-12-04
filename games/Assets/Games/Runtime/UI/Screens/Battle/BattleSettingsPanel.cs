using System;
using Games.Core.Battle.Presentation;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using SettingsUi = Games.UI.Specs.BattleUiSpec.Settings;
using SetSpec = Games.UI.Specs.HudSettingsSpec;

namespace Games.UI.Screens
{
    sealed class BattleSettingsPanel : MonoBehaviour
    {
        RectTransform _box, _keep;
        Action _closed;

        public static BattleSettingsPanel Open(Transform parent, float stageWidth, float stageHeight, RectTransform keep, Action closed)
        {
            RectTransform root = UiKit.Fill(parent, "Battle Settings");
            BattleSettingsPanel p = root.gameObject.AddComponent<BattleSettingsPanel>();
            p._keep = keep;
            p._closed = closed;
            p.Build(root, stageWidth, stageHeight);
            return p;
        }

        void Build(RectTransform root, float stageW, float stageH)
        {
            float rowH = BattleDialogLayout.SettingsRowH, rowW = 2 * SettingsUi.Button + 2 * SettingsUi.SliderPad + SettingsUi.SliderW;
            float top = BattleDialogLayout.SettingsContentTop, inner = BattleDialogLayout.SettingsInnerWidth, left = HudFrameSpec.Dialog.FrameSlice.x;
            float by = top + SettingsUi.Rows.Count * rowH + SettingsUi.DefaultTop, cy = by + SettingsUi.DefaultH + SettingsUi.BodyBottom;
            float h = BattleDialogLayout.SettingsHeight(cy, SetSpec.Check.Size);
            float x = Mathf.Max(0, stageW - SettingsUi.Width - SettingsUi.Right);
            float y = stageH - Mathf.Max(SettingsUi.MinY, stageH - SettingsUi.Top - h) - h;
            Image frame = UiKit.Nine(root, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x, y, SettingsUi.Width, h);
            frame.raycastTarget = true;
            _box = frame.rectTransform;
            float c = SettingsUi.CornerSize;
            UiKit.Img(frame.transform, "TL", HudFrameSpec.Corner.TL, 0, 0, c, c);
            UiKit.Img(frame.transform, "TR", HudFrameSpec.Corner.TR, SettingsUi.Width - c, 0, c, c);
            UiKit.Img(frame.transform, "BL", HudFrameSpec.Corner.BL, 0, h - c, c, c);
            UiKit.Img(frame.transform, "BR", HudFrameSpec.Corner.BR, SettingsUi.Width - c, h - c, c, c);
            float plateX = left + (inner - SettingsUi.TitleW) / 2, plateY = BattleDialogLayout.SettingsPlateTop;
            UiKit.Nine(frame.transform, "Plate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, plateX, plateY, SettingsUi.TitleW, HudFrameSpec.Dialog.PlateH);
            UiKit.Txt(frame.transform, "Title", SettingsUi.Title, TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(0.5f), plateX, plateY, SettingsUi.TitleW,
                HudFrameSpec.Dialog.PlateH);
            int[] values = { HudPrefs.BoardScale, HudPrefs.CharacterScale, HudPrefs.NoticeScale };
            int boardMax = StageMode.Portrait ? BattlePortrait.MaxScale((int)stageW, (int)stageH)
                : BattleGeometry.MaxScale((int)stageW, (int)stageH, Mathf.RoundToInt(StageSize.SafeInset()));
            int[] max = { boardMax, SettingsUi.Max[1], SettingsUi.Max[2] };
            string[] maxMarks = { SettingsUi.MaxPrefix + max[0] + SettingsUi.Percent, SettingsUi.MaxMark[1], SettingsUi.MaxMark[2] };
            for (int i = 0; i < SettingsUi.Rows.Count; i++)
            {
                int k = i;
                Row(frame.transform, SettingsUi.Rows[i], left + (inner - rowW) / 2, top + i * rowH, rowW, SettingsUi.Min[i], max[i], Mathf.Min(values[i], max[i]), SettingsUi.MinMark[i], maxMarks[i], v => Store(k, v));
            }
            Image def = UiKit.Nine(frame.transform, SettingsUi.Default, HudFrameSpec.Button.Blue, HudFrameSpec.Button.Slice, (SettingsUi.Width - SettingsUi.DefaultW) / 2, by, SettingsUi.DefaultW, SettingsUi.DefaultH);
            UiKit.Txt(def.transform, "Label", SettingsUi.Default, TextStyle.Heading(HudFrameSpec.Button.FontSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, SettingsUi.DefaultW, SettingsUi.DefaultH);
            bool vibrate = HudPrefs.CritVibrate;
            Image check = UiKit.Img(frame.transform, "Check Vibrate", vibrate ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, left, cy, SetSpec.Check.Size,
                SetSpec.Check.Size);
            UiKit.Txt(frame.transform, "Vibrate Label", SettingsUi.Vibrate, TextStyle.Heading(SetSpec.LabelSize, UiColor.Of(Palette.Navy), TextAnchor.MiddleLeft),
                left + SetSpec.Check.Size + SettingsUi.CheckGap, cy, inner - SetSpec.Check.Size - SettingsUi.CheckGap, SetSpec.Check.Size);
            UiKit.Click(check, () =>
            {
                vibrate = !vibrate;
                HudPrefs.CritVibrate = vibrate;
                UiKit.SetSprite(check, vibrate ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off);
            });
            UiKit.Click(def, () =>
            {
                for (int i = 0; i < SettingsUi.Rows.Count; i++) Store(i, SettingsUi.Default100);
                Rebuild(stageW, stageH);
            });
        }

        void Rebuild(float stageW, float stageH)
        {
            transform.ClearChildren();
            Build((RectTransform)transform, stageW, stageH);
        }

        void Store(int row, int v)
        {
            if (row == 0) HudPrefs.BoardScale = v;
            else if (row == 1) HudPrefs.CharacterScale = v;
            else HudPrefs.NoticeScale = v;
        }

        static void Row(Transform parent, string label, float x, float y, float w, int min, int max, int value, string minMark, string maxMark, Action<int> set)
        {
            Color ink = UiColor.Of(Palette.Navy);
            UiKit.Txt(parent, label, label, TextStyle.Heading(SetSpec.LabelSize, ink, TextAnchor.MiddleLeft), x, y, w - SettingsUi.ValueW, SettingsUi.HeaderH);
            Text text = UiKit.Txt(parent, label + " Value", "", TextStyle.Heading(SetSpec.LabelSize, ink, TextAnchor.MiddleRight), x + w - SettingsUi.ValueW, y, SettingsUi.ValueW, SettingsUi.HeaderH);
            float sy = y + SettingsUi.HeaderH, by = sy + (SettingsUi.SliderH - SettingsUi.Button) / 2;
            Image minus = UiKit.Img(parent, label + " Minus", SetSpec.Slider.Minus, x, by, SettingsUi.Button, SettingsUi.Button);
            Image plus = UiKit.Img(parent, label + " Plus", HudCommonSpec.IconPlus, x + SettingsUi.Button + 2 * SettingsUi.SliderPad + SettingsUi.SliderW, by, SettingsUi.Button, SettingsUi.Button);
            float tx = x + SettingsUi.Button + SettingsUi.SliderPad, ty = sy + (SettingsUi.SliderH - SetSpec.Slider.TroughH) / 2;
            const float inset = SetSpec.Slider.FillInset, knobSize = SetSpec.Slider.KnobSize;
            UiKit.Img(parent, label + " Trough", SetSpec.Slider.Trough, tx, ty, SettingsUi.SliderW, SetSpec.Slider.TroughH);
            Image fill = UiKit.Img(parent, label + " Fill", SetSpec.Slider.Fill, tx + inset, ty + (SetSpec.Slider.TroughH - SetSpec.Slider.FillH) / 2, SettingsUi.SliderW - 2 * inset,
                SetSpec.Slider.FillH);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Image knob = UiKit.Img(parent, label + " Knob", SetSpec.Slider.Knob, 0, sy + (SettingsUi.SliderH - knobSize) / 2, knobSize, knobSize);
            Color markInk = UiColor.Of(HudColorSpec.SliderMark);
            float my = y + BattleDialogLayout.SettingsMarkTop;
            UiKit.Txt(parent, label + " Min", minMark, TextStyle.Body(SettingsUi.MarkFont, markInk, TextAnchor.MiddleLeft), x, my, SettingsUi.MarkW, SettingsUi.MarkH);
            UiKit.Txt(parent, label + " Max", maxMark, TextStyle.Body(SettingsUi.MarkFont, markInk, TextAnchor.MiddleRight), x, my, SettingsUi.MarkW, SettingsUi.MarkH);
            int v = value;
            void Show()
            {
                float t = Mathf.InverseLerp(min, max, v);
                fill.fillAmount = t;
                UiKit.Put(knob.rectTransform, tx + inset + (SettingsUi.SliderW - 2 * inset) * t - knobSize / 2, sy + (SettingsUi.SliderH - knobSize) / 2, knobSize, knobSize);
                text.text = v + " %";
            }
            Image hit = UiKit.Image(label + " Drag", parent, Color.clear);
            UiKit.Put(hit.rectTransform, Edge.TL, tx, sy, SettingsUi.SliderW, SettingsUi.SliderH);
            SliderDrag drag = hit.gameObject.AddComponent<SliderDrag>();
            drag.Moved = t =>
            {
                v = BattleGeometry.SliderValue(min, max, t);
                set(v);
                Show();
            };
            UiKit.Click(minus, () => { v = Mathf.Max(min, v - SetSpec.Slider.Step); set(v); Show(); });
            UiKit.Click(plus, () => { v = Mathf.Min(max, v + SetSpec.Slider.Step); set(v); Show(); });
            Show();
        }

        sealed class SliderDrag : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IDragHandler
        {
            public Action<float> Moved;

            void Move(UnityEngine.EventSystems.PointerEventData e)
            {
                var rt = (RectTransform)transform;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out Vector2 local)) return;
                Moved?.Invoke(Mathf.Clamp01((local.x - rt.rect.xMin) / rt.rect.width));
            }

            public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => Move(e);

            public void OnDrag(UnityEngine.EventSystems.PointerEventData e) => Move(e);
        }

        public void Close()
        {
            Destroy(gameObject);
            _closed?.Invoke();
        }

        void Update()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            Vector2 p = Input.mousePosition;
            Camera cam = null;
            if (RectTransformUtility.RectangleContainsScreenPoint(_box, p, cam)) return;
            if (_keep != null && RectTransformUtility.RectangleContainsScreenPoint(_keep, p, cam)) return;
            Close();
        }
    }
}
