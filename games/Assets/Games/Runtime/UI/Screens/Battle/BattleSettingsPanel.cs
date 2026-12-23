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

        public static BattleSettingsPanel Open(Transform parent, float stageWidth, float stageHeight, RectTransform keep, int buttonTop, Action closed)
        {
            RectTransform root = UiKit.Fill(parent, "Battle Settings");
            BattleSettingsPanel p = root.gameObject.AddComponent<BattleSettingsPanel>();
            p._keep = keep;
            p._buttonTop = buttonTop;
            p._closed = closed;
            p.Build(root, stageWidth, stageHeight);
            return p;
        }

        /// <summary>Đỉnh nút cài đặt so với đỉnh vùng game (<see cref="BattlePortrait.SettingsTop"/>): nút lên bao nhiêu thì hộp lên theo bấy nhiêu.</summary>
        int _buttonTop;

        /// <summary>Tab đang mở khi chia tab (0 Hiển thị, 1 Âm thanh); giữ qua nút Mặc định.</summary>
        int _tab;

        void Build(RectTransform root, float stageW, float stageH)
        {
            float rowH = BattleDialogLayout.SettingsRowH, check = SetSpec.Check.Size, checkStep = check + SettingsUi.CheckRowGap;
            float top = BattleDialogLayout.SettingsContentTop, inner = BattleDialogLayout.SettingsInnerWidth, left = HudFrameSpec.Dialog.FrameSlice.x;
            // Phần Hiển thị: ba thanh, Mặc định, ô rung máy. Phần Âm thanh: thanh Âm lượng, Bật âm thanh, Nhạc nền | Hiệu ứng.
            float viewH = SettingsUi.Rows.Count * rowH + SettingsUi.DefaultTop + SettingsUi.DefaultH + SettingsUi.BodyBottom + check;
            float soundH = rowH + checkStep + check;
            float allH = BattleDialogLayout.SettingsHeight(top + viewH + SettingsUi.SoundTop + soundH - check, check);
            bool tabs = allH > stageH - SettingsUi.Top;
            float partTop = tabs ? top + SettingsUi.TabH + SettingsUi.TabGap : top;
            // Mỗi tab cao vừa phần của nó; đỉnh hộp cố định (48) nên hàng tab không xê dịch khi đổi tab.
            float h = tabs ? BattleDialogLayout.SettingsHeight(partTop + (_tab == 0 ? viewH : soundH) - check, check) : allH;
            float x = Mathf.Max(0, stageW - SettingsUi.Width - SettingsUi.Right);
            float y = stageH - Mathf.Max(SettingsUi.MinY, stageH - SettingsUi.Top - h) - h + _buttonTop;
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
            if (!tabs)
            {
                ViewPart(frame.transform, partTop, stageW, stageH);
                SoundPart(frame.transform, partTop + viewH + SettingsUi.SoundTop);
                return;
            }
            SettingsWindow.Segments(frame.rectTransform, "Tabs", new[] { SettingsUi.TabView, SettingsUi.TabSound }, _tab, left, top, inner, SettingsUi.TabH, k =>
            {
                if (k == _tab) return;
                _tab = k;
                Rebuild(stageW, stageH);
            });
            if (_tab == 0) ViewPart(frame.transform, partTop, stageW, stageH);
            else SoundPart(frame.transform, partTop);
        }

        /// <summary>Ba thanh tỉ lệ, nút Mặc định, ô rung máy (phần của game gốc), đỉnh ở <paramref name="top"/>.</summary>
        void ViewPart(Transform frame, float top, float stageW, float stageH)
        {
            float rowH = BattleDialogLayout.SettingsRowH, rowW = 2 * SettingsUi.Button + 2 * SettingsUi.SliderPad + SettingsUi.SliderW;
            float inner = BattleDialogLayout.SettingsInnerWidth, left = HudFrameSpec.Dialog.FrameSlice.x;
            float by = top + SettingsUi.Rows.Count * rowH + SettingsUi.DefaultTop, cy = by + SettingsUi.DefaultH + SettingsUi.BodyBottom;
            int[] values = { HudPrefs.BoardScale, HudPrefs.CharacterScale, HudPrefs.NoticeScale };
            int boardMax = StageMode.Portrait ? BattlePortrait.MaxScale((int)stageW, (int)stageH)
                : BattleGeometry.MaxScale((int)stageW, (int)stageH, Mathf.RoundToInt(StageSize.SafeInset()));
            int[] max = { boardMax, SettingsUi.Max[1], SettingsUi.Max[2] };
            string[] maxMarks = { SettingsUi.MaxPrefix + max[0] + SettingsUi.Percent, SettingsUi.MaxMark[1], SettingsUi.MaxMark[2] };
            for (int i = 0; i < SettingsUi.Rows.Count; i++)
            {
                int k = i;
                Row(frame, SettingsUi.Rows[i], left + (inner - rowW) / 2, top + i * rowH, rowW, SettingsUi.Min[i], max[i], Mathf.Min(values[i], max[i]), SettingsUi.MinMark[i], maxMarks[i], v => Store(k, v));
            }
            Image def = UiKit.Nine(frame, SettingsUi.Default, HudFrameSpec.Button.Blue, HudFrameSpec.Button.Slice, (SettingsUi.Width - SettingsUi.DefaultW) / 2, by, SettingsUi.DefaultW, SettingsUi.DefaultH);
            UiKit.Txt(def.transform, "Label", SettingsUi.Default, TextStyle.Heading(HudFrameSpec.Button.FontSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, SettingsUi.DefaultW, SettingsUi.DefaultH);
            Check(frame, "Vibrate", SettingsUi.Vibrate, left, cy, inner, HudPrefs.CritVibrate, v => HudPrefs.CritVibrate = v);
            UiKit.Click(def, () =>
            {
                for (int i = 0; i < SettingsUi.Rows.Count; i++) Store(i, SettingsUi.Default100);
                Rebuild(stageW, stageH);
            });
        }

        /// <summary>
        /// Âm thanh (bản làm lại, docs/app/sound-settings.md#trong-trận), đỉnh ở <paramref name="top"/>: như mục ÂM THANH của Cài đặt
        /// (SettingsWindow), cùng tệp prefs; tắt "Bật âm thanh" thì hai ô dưới mờ đi, vẫn bấm được, giữ lựa chọn.
        /// </summary>
        static void SoundPart(Transform frame, float top)
        {
            float rowH = BattleDialogLayout.SettingsRowH, rowW = 2 * SettingsUi.Button + 2 * SettingsUi.SliderPad + SettingsUi.SliderW;
            float inner = BattleDialogLayout.SettingsInnerWidth, left = HudFrameSpec.Dialog.FrameSlice.x;
            float soundTop = top + rowH, mixTop = soundTop + SetSpec.Check.Size + SettingsUi.CheckRowGap, half = inner / 2;
            Row(frame, SettingsUi.Volume, left + (inner - rowW) / 2, top, rowW, Games.Core.Sound.SoundLevels.VolumeMin, Games.Core.Sound.SoundLevels.VolumeMax,
                HudPrefs.Volume, SettingsUi.VolumeMinMark, SettingsUi.VolumeMaxMark, v => HudPrefs.Volume = v);
            Graphic[] mix = new Graphic[4];
            void Dim(bool on)
            {
                foreach (Graphic g in mix) g.color = new Color(g.color.r, g.color.g, g.color.b, on ? 1 : HudColorSpec.DisabledAlpha);
            }
            Check(frame, "Sound", SettingsUi.SoundOn, left, soundTop, inner, HudPrefs.SoundOn, v =>
            {
                HudPrefs.SoundOn = v;
                Dim(v);
            });
            (mix[0], mix[1]) = Check(frame, "Music", SettingsUi.Music, left, mixTop, half, HudPrefs.MusicOn, v => HudPrefs.MusicOn = v);
            (mix[2], mix[3]) = Check(frame, "Effects", SettingsUi.Effects, left + half, mixTop, half, HudPrefs.EffectsOn, v => HudPrefs.EffectsOn = v);
            Dim(HudPrefs.SoundOn);
        }

        /// <summary>Ô tích xanh + nhãn bên phải, rộng <paramref name="w"/>; bấm ô hay nhãn đều đổi.</summary>
        static (Image box, Text label) Check(Transform parent, string name, string label, float x, float y, float w, bool value, Action<bool> set)
        {
            float size = SetSpec.Check.Size;
            Image box = UiKit.Img(parent, "Check " + name, value ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, x, y, size, size);
            Text text = UiKit.Txt(parent, name + " Label", label, TextStyle.Heading(SetSpec.LabelSize, UiColor.Of(HudColorSpec.SettingsInk), TextAnchor.MiddleLeft),
                x + size + SettingsUi.CheckGap, y, w - size - SettingsUi.CheckGap, size);
            bool on = value;
            void Toggle()
            {
                on = !on;
                set(on);
                UiKit.SetSprite(box, on ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off);
            }
            UiKit.Click(box, Toggle);
            UiKit.Click(text, Toggle);
            return (box, text);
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
            Color ink = UiColor.Of(HudColorSpec.SettingsInk);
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
                // Tâm nút chạy trong [nửa nút, rãnh − nửa nút]: ở mức tối đa nút không lấn sang nút "+".
                UiKit.Put(knob.rectTransform, tx + (SettingsUi.SliderW - knobSize) * t, sy + (SettingsUi.SliderH - knobSize) / 2, knobSize, knobSize);
                text.text = v + " %";
            }
            Image hit = UiKit.Image(label + " Drag", parent, Color.clear);
            UiKit.Put(hit.rectTransform, Edge.TL, tx, sy, SettingsUi.SliderW, SettingsUi.SliderH);
            SliderDrag drag = hit.gameObject.AddComponent<SliderDrag>();
            drag.Moved = t =>
            {
                v = BattleGeometry.SliderValue(min, max, Mathf.Clamp01((t * SettingsUi.SliderW - knobSize / 2) / (SettingsUi.SliderW - knobSize)));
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
