using System;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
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
            float rowH = BattleDialogLayout.SettingsRowH, rowW = 2 * S.Button + 2 * S.SliderPad + S.SliderW;
            float top = BattleDialogLayout.SettingsContentTop, inner = BattleDialogLayout.SettingsInnerWidth, left = HudFrameSpec.Dialog.FrameSlice.x;
            float by = top + S.Rows.Length * rowH + S.DefaultTop, cy = by + S.DefaultH + S.BodyBottom;
            float h = BattleDialogLayout.SettingsHeight(cy, SetSpec.Check.Size);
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
            float plateX = left + (inner - S.TitleW) / 2, plateY = BattleDialogLayout.SettingsPlateTop;
            Hu.Nine(frame.transform, "Plate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, plateX, plateY, S.TitleW, HudFrameSpec.Dialog.PlateH);
            Hu.Txt(frame.transform, "Title", S.Title, HudFrameSpec.Dialog.TitleSize, Color.white, true, TextAnchor.MiddleCenter, plateX, plateY, S.TitleW,
                HudFrameSpec.Dialog.PlateH, Edge.TL, 0.5f, Color.black);
            int[] values = { HudPrefs.BoardScale, HudPrefs.CharacterScale, HudPrefs.NoticeScale };
            int boardMax = StageMode.Portrait ? BattlePortrait.MaxScale((int)stageW, (int)stageH)
                : BattleGeometry.MaxScale((int)stageW, (int)stageH, Mathf.RoundToInt(Bu.SafeInset()));
            int[] max = { boardMax, S.Max[1], S.Max[2] };
            string[] maxMarks = { S.MaxPrefix + max[0] + S.Percent, S.MaxMark[1], S.MaxMark[2] };
            for (int i = 0; i < S.Rows.Length; i++)
            {
                int k = i;
                Row(frame.transform, S.Rows[i], left + (inner - rowW) / 2, top + i * rowH, rowW, S.Min[i], max[i], Mathf.Min(values[i], max[i]), S.MinMark[i], maxMarks[i], v => Store(k, v));
            }
            Image def = Hu.Nine(frame.transform, S.Default, HudFrameSpec.Button.Blue, HudFrameSpec.Button.Slice, (S.Width - S.DefaultW) / 2, by, S.DefaultW, S.DefaultH);
            Hu.Txt(def.transform, "Label", S.Default, HudFrameSpec.Button.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, S.DefaultW, S.DefaultH, Edge.TL,
                HudFontSpec.Outline, Color.black);
            bool vibrate = HudPrefs.CritVibrate;
            Image check = Hu.Img(frame.transform, "Check Vibrate", vibrate ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, left, cy, SetSpec.Check.Size,
                SetSpec.Check.Size);
            Hu.Txt(frame.transform, "Vibrate Label", S.Vibrate, SetSpec.LabelSize, UiColor.Of(Palette.Navy), true, TextAnchor.MiddleLeft,
                left + SetSpec.Check.Size + S.CheckGap, cy, inner - SetSpec.Check.Size - S.CheckGap, SetSpec.Check.Size);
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
            Hu.Txt(parent, label, label, SetSpec.LabelSize, ink, true, TextAnchor.MiddleLeft, x, y, w - S.ValueW, S.HeaderH);
            Text text = Hu.Txt(parent, label + " Value", "", SetSpec.LabelSize, ink, true, TextAnchor.MiddleRight, x + w - S.ValueW, y, S.ValueW, S.HeaderH);
            float sy = y + S.HeaderH, by = sy + (S.SliderH - S.Button) / 2;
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
            float my = y + BattleDialogLayout.SettingsMarkTop;
            Hu.Txt(parent, label + " Min", minMark, S.MarkFont, markInk, false, TextAnchor.MiddleLeft, x, my, S.MarkW, S.MarkH);
            Hu.Txt(parent, label + " Max", maxMark, S.MarkFont, markInk, false, TextAnchor.MiddleRight, x, my, S.MarkW, S.MarkH);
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
                v = BattleGeometry.SliderValue(min, max, t);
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
