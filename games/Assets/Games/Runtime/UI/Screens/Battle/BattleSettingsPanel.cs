using System;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using O = Games.UI.Specs.BattleUiSpec.Open;
using S = Games.UI.Specs.BattleUiSpec.Settings;
using SetSpec = Games.UI.Specs.HudSettingsSpec;

namespace Games.UI.Screens
{
    sealed class BattleSettingsPanel : MonoBehaviour
    {
        RectTransform _box, _keep;
        Action _closed;

        public static BattleSettingsPanel Open(Transform parent, float stageWidth, float stageHeight, RectTransform keep, Action closed)
        {
            RectTransform root = Hu.Fill(parent, "Battle Settings");
            BattleSettingsPanel p = root.gameObject.AddComponent<BattleSettingsPanel>();
            p._keep = keep;
            p._closed = closed;
            p.Build(root, stageWidth, stageHeight);
            return p;
        }

        void Build(RectTransform root, float stageW, float stageH)
        {
            float rowH = O.LabelH + S.SliderH + O.MarkH + O.RowGap;
            float bodyH = S.BodyTop + S.Rows.Length * rowH + S.DefaultTop + S.DefaultH + S.BodyBottom;
            float h = S.TitleH - S.TitleLift + bodyH + SetSpec.Check.Size + S.CheckBottom + 2 * O.FramePad;
            float x = Mathf.Max(0, stageW - S.Width - S.Right);
            float y = stageH - Mathf.Max(S.MinY, stageH - S.Top - h) - h;
            Image frame = Hu.Nine(root, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x, y, S.Width, h);
            frame.raycastTarget = true;
            _box = frame.rectTransform;
            float c = S.CornerSize;
            Hu.Img(frame.transform, "TL", HudFrameSpec.Corner.TL, 0, 0, c, c);
            Hu.Img(frame.transform, "TR", HudFrameSpec.Corner.TR, S.Width - c, 0, c, c);
            Hu.Img(frame.transform, "BL", HudFrameSpec.Corner.BL, 0, h - c, c, c);
            Hu.Img(frame.transform, "BR", HudFrameSpec.Corner.BR, S.Width - c, h - c, c, c);
            float plateX = (S.Width - S.TitleW) / 2, plateY = -S.TitleLift;
            Hu.Nine(frame.transform, "Plate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, plateX, plateY, S.TitleW, HudFrameSpec.Dialog.PlateH);
            Hu.Txt(frame.transform, "Title", S.Title, HudFrameSpec.Dialog.TitleSize, Color.white, true, TextAnchor.MiddleCenter, plateX, plateY, S.TitleW,
                HudFrameSpec.Dialog.PlateH, Edge.TL, 0.5f, Color.black);
            float inner = S.Width - 2 * O.FramePad, top = O.FramePad + S.TitleH - S.TitleLift + S.BodyTop;
            int[] values = { HudPrefs.BoardScale, HudPrefs.CharacterScale, HudPrefs.NoticeScale };
            int[] max = { BattleGeometry.MaxScale((int)stageW, (int)stageH, Mathf.RoundToInt(Bu.SafeInset())), S.Max[1], S.Max[2] };
            string[] maxMarks = { S.MaxPrefix + max[0] + S.Percent, S.MaxMark[1], S.MaxMark[2] };
            for (int i = 0; i < S.Rows.Length; i++)
            {
                int k = i;
                Row(frame.transform, S.Rows[i], O.FramePad, top + i * rowH, inner, S.Min[i], max[i], Mathf.Min(values[i], max[i]), S.MinMark[i], maxMarks[i], v => Store(k, v));
            }
            float by = top + S.Rows.Length * rowH + S.DefaultTop;
            Image def = Hu.Nine(frame.transform, S.Default, HudFrameSpec.Button.Blue, HudFrameSpec.Button.Slice, (S.Width - S.DefaultW) / 2, by, S.DefaultW, S.DefaultH);
            Hu.Txt(def.transform, "Label", S.Default, HudFrameSpec.Button.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, S.DefaultW, S.DefaultH, Edge.TL,
                HudFontSpec.Outline, Color.black);
            float cy = by + S.DefaultH + S.BodyBottom;
            bool vibrate = HudPrefs.CritVibrate;
            Image check = Hu.Img(frame.transform, "Check Vibrate", vibrate ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, O.FramePad, cy, SetSpec.Check.Size,
                SetSpec.Check.Size);
            Hu.Txt(frame.transform, "Vibrate Label", S.Vibrate, SetSpec.LabelSize, UiColor.Of(Palette.Navy), true, TextAnchor.MiddleLeft,
                O.FramePad + SetSpec.Check.Size + S.CheckGap, cy, inner - SetSpec.Check.Size - S.CheckGap, SetSpec.Check.Size);
            Hu.Click(check, () =>
            {
                vibrate = !vibrate;
                HudPrefs.CritVibrate = vibrate;
                Hu.SetSprite(check, vibrate ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off);
            });
            Hu.Click(def, () =>
            {
                for (int i = 0; i < S.Rows.Length; i++) Store(i, S.Default100);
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
            Hu.Txt(parent, label, label, SetSpec.LabelSize, ink, true, TextAnchor.MiddleLeft, x, y, w - S.ValueW, O.LabelH);
            Text text = Hu.Txt(parent, label + " Value", "", SetSpec.LabelSize, ink, true, TextAnchor.MiddleRight, x + w - S.ValueW, y, S.ValueW, O.LabelH);
            float sy = y + O.LabelH, by = sy + (S.SliderH - S.Button) / 2;
            Image minus = Hu.Img(parent, label + " Minus", SetSpec.Slider.Minus, x, by, S.Button, S.Button);
            Image plus = Hu.Img(parent, label + " Plus", HudCommonSpec.IconPlus, x + S.Button + 2 * S.SliderPad + S.SliderW, by, S.Button, S.Button);
            float tx = x + S.Button + S.SliderPad, ty = sy + (S.SliderH - SetSpec.Slider.TroughH) / 2;
            const float inset = SetSpec.Slider.FillInset, knobSize = SetSpec.Slider.KnobSize;
            Hu.Img(parent, label + " Trough", SetSpec.Slider.Trough, tx, ty, S.SliderW, SetSpec.Slider.TroughH);
            Image fill = Hu.Img(parent, label + " Fill", SetSpec.Slider.Fill, tx + inset, ty + (SetSpec.Slider.TroughH - SetSpec.Slider.FillH) / 2, S.SliderW - 2 * inset,
                SetSpec.Slider.FillH);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Image knob = Hu.Img(parent, label + " Knob", SetSpec.Slider.Knob, 0, sy + (S.SliderH - knobSize) / 2, knobSize, knobSize);
            Color markInk = UiColor.Of(HudColorSpec.SliderMark);
            float my = sy + S.SliderH;
            Hu.Txt(parent, label + " Min", minMark, O.MarkFont, markInk, false, TextAnchor.UpperLeft, tx, my, S.SliderW / 2, O.MarkH);
            Hu.Txt(parent, label + " Max", maxMark, O.MarkFont, markInk, false, TextAnchor.UpperRight, tx + S.SliderW / 2, my, S.SliderW / 2, O.MarkH);
            int v = value;
            void Show()
            {
                float t = Mathf.InverseLerp(min, max, v);
                fill.fillAmount = t;
                Hu.Put(knob.rectTransform, tx + inset + (S.SliderW - 2 * inset) * t - knobSize / 2, sy + (S.SliderH - knobSize) / 2, knobSize, knobSize);
                text.text = v + " %";
            }
            Image hit = UiKit.Image(label + " Drag", parent, Color.clear);
            Hu.Put(hit.rectTransform, Edge.TL, tx, sy, S.SliderW, S.SliderH);
            SliderDrag drag = hit.gameObject.AddComponent<SliderDrag>();
            drag.Moved = t =>
            {
                v = Mathf.Clamp(min + Mathf.RoundToInt((max - min) * t / SetSpec.Slider.Step) * SetSpec.Slider.Step, min, max);
                set(v);
                Show();
            };
            Hu.Click(minus, () => { v = Mathf.Max(min, v - SetSpec.Slider.Step); set(v); Show(); });
            Hu.Click(plus, () => { v = Mathf.Min(max, v + SetSpec.Slider.Step); set(v); Show(); });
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
