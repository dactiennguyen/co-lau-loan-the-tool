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
            RectTransform root = HudUi.Fill(parent, "Battle Settings");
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
            float by = top + SettingsUi.Rows.Length * rowH + SettingsUi.DefaultTop, cy = by + SettingsUi.DefaultH + SettingsUi.BodyBottom;
            float h = BattleDialogLayout.SettingsHeight(cy, SetSpec.Check.Size);
            float x = Mathf.Max(0, stageW - SettingsUi.Width - SettingsUi.Right);
            float y = stageH - Mathf.Max(SettingsUi.MinY, stageH - SettingsUi.Top - h) - h;
            Image frame = HudUi.Nine(root, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x, y, SettingsUi.Width, h);
            frame.raycastTarget = true;
            _box = frame.rectTransform;
            float c = SettingsUi.CornerSize;
            HudUi.Img(frame.transform, "TL", HudFrameSpec.Corner.TL, 0, 0, c, c);
            HudUi.Img(frame.transform, "TR", HudFrameSpec.Corner.TR, SettingsUi.Width - c, 0, c, c);
            HudUi.Img(frame.transform, "BL", HudFrameSpec.Corner.BL, 0, h - c, c, c);
            HudUi.Img(frame.transform, "BR", HudFrameSpec.Corner.BR, SettingsUi.Width - c, h - c, c, c);
            float plateX = left + (inner - SettingsUi.TitleW) / 2, plateY = BattleDialogLayout.SettingsPlateTop;
            HudUi.Nine(frame.transform, "Plate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, plateX, plateY, SettingsUi.TitleW, HudFrameSpec.Dialog.PlateH);
            HudUi.Txt(frame.transform, "Title", SettingsUi.Title, HudFrameSpec.Dialog.TitleSize, Color.white, true, TextAnchor.MiddleCenter, plateX, plateY, SettingsUi.TitleW,
                HudFrameSpec.Dialog.PlateH, Edge.TL, 0.5f, Color.black);
            int[] values = { HudPrefs.BoardScale, HudPrefs.CharacterScale, HudPrefs.NoticeScale };
            int boardMax = StageMode.Portrait ? BattlePortrait.MaxScale((int)stageW, (int)stageH)
                : BattleGeometry.MaxScale((int)stageW, (int)stageH, Mathf.RoundToInt(BattleUi.SafeInset()));
            int[] max = { boardMax, SettingsUi.Max[1], SettingsUi.Max[2] };
            string[] maxMarks = { SettingsUi.MaxPrefix + max[0] + SettingsUi.Percent, SettingsUi.MaxMark[1], SettingsUi.MaxMark[2] };
            for (int i = 0; i < SettingsUi.Rows.Length; i++)
            {
                int k = i;
                Row(frame.transform, SettingsUi.Rows[i], left + (inner - rowW) / 2, top + i * rowH, rowW, SettingsUi.Min[i], max[i], Mathf.Min(values[i], max[i]), SettingsUi.MinMark[i], maxMarks[i], v => Store(k, v));
            }
            Image def = HudUi.Nine(frame.transform, SettingsUi.Default, HudFrameSpec.Button.Blue, HudFrameSpec.Button.Slice, (SettingsUi.Width - SettingsUi.DefaultW) / 2, by, SettingsUi.DefaultW, SettingsUi.DefaultH);
            HudUi.Txt(def.transform, "Label", SettingsUi.Default, HudFrameSpec.Button.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, SettingsUi.DefaultW, SettingsUi.DefaultH, Edge.TL,
                HudFontSpec.Outline, Color.black);
            bool vibrate = HudPrefs.CritVibrate;
            Image check = HudUi.Img(frame.transform, "Check Vibrate", vibrate ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, left, cy, SetSpec.Check.Size,
                SetSpec.Check.Size);
            HudUi.Txt(frame.transform, "Vibrate Label", SettingsUi.Vibrate, SetSpec.LabelSize, UiColor.Of(Palette.Navy), true, TextAnchor.MiddleLeft,
                left + SetSpec.Check.Size + SettingsUi.CheckGap, cy, inner - SetSpec.Check.Size - SettingsUi.CheckGap, SetSpec.Check.Size);
            HudUi.Click(check, () =>
            {
                vibrate = !vibrate;
                HudPrefs.CritVibrate = vibrate;
                HudUi.SetSprite(check, vibrate ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off);
            });
            HudUi.Click(def, () =>
            {
                for (int i = 0; i < SettingsUi.Rows.Length; i++) Store(i, SettingsUi.Default100);
                Rebuild(stageW, stageH);
            });
        }

        void Rebuild(float stageW, float stageH)
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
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
            HudUi.Txt(parent, label, label, SetSpec.LabelSize, ink, true, TextAnchor.MiddleLeft, x, y, w - SettingsUi.ValueW, SettingsUi.HeaderH);
            Text text = HudUi.Txt(parent, label + " Value", "", SetSpec.LabelSize, ink, true, TextAnchor.MiddleRight, x + w - SettingsUi.ValueW, y, SettingsUi.ValueW, SettingsUi.HeaderH);
            float sy = y + SettingsUi.HeaderH, by = sy + (SettingsUi.SliderH - SettingsUi.Button) / 2;
            Image minus = HudUi.Img(parent, label + " Minus", SetSpec.Slider.Minus, x, by, SettingsUi.Button, SettingsUi.Button);
            Image plus = HudUi.Img(parent, label + " Plus", HudCommonSpec.IconPlus, x + SettingsUi.Button + 2 * SettingsUi.SliderPad + SettingsUi.SliderW, by, SettingsUi.Button, SettingsUi.Button);
            float tx = x + SettingsUi.Button + SettingsUi.SliderPad, ty = sy + (SettingsUi.SliderH - SetSpec.Slider.TroughH) / 2;
            const float inset = SetSpec.Slider.FillInset, knobSize = SetSpec.Slider.KnobSize;
            HudUi.Img(parent, label + " Trough", SetSpec.Slider.Trough, tx, ty, SettingsUi.SliderW, SetSpec.Slider.TroughH);
            Image fill = HudUi.Img(parent, label + " Fill", SetSpec.Slider.Fill, tx + inset, ty + (SetSpec.Slider.TroughH - SetSpec.Slider.FillH) / 2, SettingsUi.SliderW - 2 * inset,
                SetSpec.Slider.FillH);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Image knob = HudUi.Img(parent, label + " Knob", SetSpec.Slider.Knob, 0, sy + (SettingsUi.SliderH - knobSize) / 2, knobSize, knobSize);
            Color markInk = UiColor.Of(HudColorSpec.SliderMark);
            float my = y + BattleDialogLayout.SettingsMarkTop;
            HudUi.Txt(parent, label + " Min", minMark, SettingsUi.MarkFont, markInk, false, TextAnchor.MiddleLeft, x, my, SettingsUi.MarkW, SettingsUi.MarkH);
            HudUi.Txt(parent, label + " Max", maxMark, SettingsUi.MarkFont, markInk, false, TextAnchor.MiddleRight, x, my, SettingsUi.MarkW, SettingsUi.MarkH);
            int v = value;
            void Show()
            {
                float t = Mathf.InverseLerp(min, max, v);
                fill.fillAmount = t;
                HudUi.Put(knob.rectTransform, tx + inset + (SettingsUi.SliderW - 2 * inset) * t - knobSize / 2, sy + (SettingsUi.SliderH - knobSize) / 2, knobSize, knobSize);
                text.text = v + " %";
            }
            Image hit = UiKit.Image(label + " Drag", parent, Color.clear);
            HudUi.Put(hit.rectTransform, Edge.TL, tx, sy, SettingsUi.SliderW, SettingsUi.SliderH);
            SliderDrag drag = hit.gameObject.AddComponent<SliderDrag>();
            drag.Moved = t =>
            {
                v = BattleGeometry.SliderValue(min, max, t);
                set(v);
                Show();
            };
            HudUi.Click(minus, () => { v = Mathf.Max(min, v - SetSpec.Slider.Step); set(v); Show(); });
            HudUi.Click(plus, () => { v = Mathf.Min(max, v + SetSpec.Slider.Step); set(v); Show(); });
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
