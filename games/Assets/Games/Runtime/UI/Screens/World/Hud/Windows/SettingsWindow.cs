using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using SetSpec = Games.UI.Specs.HudSettingsSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Settings()
        {
            bool portrait = StageMode.Portrait;
            _sliderNarrow = portrait ? SetSpec.Portrait.SliderNarrow : 0;
            Rect box = SetSpec.Box, body = SetSpec.Body;
            if (portrait)
            {
                float h = StageSize.Current().h - SetSpec.Portrait.Top - SetSpec.Portrait.Bottom;
                box = FromStage(new Rect(0, SetSpec.Portrait.Top, SetSpec.Portrait.W, h));
                body = new Rect(SetSpec.Portrait.BodyX, SetSpec.Portrait.BodyY, SetSpec.Portrait.BodyW, h - SetSpec.Portrait.BodyY - SetSpec.Portrait.BodyBottom);
            }
            RectTransform f = Dialog("Settings", "Cài đặt", box);
            RectTransform c = Scroll(f, "Body", body, out _);
            ContentHeight(c, SetSpec.ContentHeight);
            void Sec(string t, float y) => Label(c, t, t, SetSpec.LabelSize, Ink, false, TextAnchor.UpperLeft, SetSpec.SectionX, y, SetSpec.SectionW, SetSpec.LabelH);
            void Row(string t, float y, float x = SetSpec.RowX) => Label(c, t, t, SetSpec.LabelSize, Ink, false, TextAnchor.UpperLeft, x, y, SetSpec.RowW, SetSpec.LabelH);
            Image Check(string t, bool on, Vector2 at, Action<bool> set)
            {
                float x = at.x, y = at.y;
                Image box = HudUi.Img(c, "Check " + t, on ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, x, y, SetSpec.Check.Size, SetSpec.Check.Size);
                Label(c, t + " Label", t, SetSpec.LabelSize, Ink, false, TextAnchor.UpperLeft, x + SetSpec.Check.LabelDx, y + SetSpec.Check.LabelDy,
                    SetSpec.Check.LabelW, SetSpec.LabelH);
                bool v = on;
                HudUi.Click(box, () => { v = !v; HudUi.SetSprite(box, v ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off); set?.Invoke(v); });
                return box;
            }

            Sec("ĐIỀU KHIỂN", SetSpec.RowY.ControlSection);
            Row("Di chuyển", SetSpec.RowY.Move);
            Segments(c, "Move", new[] { "Joystick", "4 nút" }, HudPrefs.Dpad ? 1 : 0, SetSpec.MoveSegments, i =>
            {
                HudPrefs.Dpad = i == 1;
                _hud.SetControlMode(i == 1);
            });
            Sec("MÀN HÌNH", SetSpec.RowY.ScreenSection);
            Row("Hướng", SetSpec.RowY.Orientation);
            Segments(c, "Orientation", new[] { "Ngang", "Dọc" }, HudPrefs.Orientation, SetSpec.OrientationSegments, i =>
            {
                // docs/remake/portrait-mode.md#cài-đặt: lưu ngay (sqlr "screen_orient"), áp dụng khi mở lại game; hộp com.g.e.sqam Thoát | Hủy.
                HudPrefs.Orientation = i;
                if (StageMode.NeedsRestart(i))
                    UiKit.Ask(f, i == StageMode.PortraitValue ? SetSpec.RestartPortrait : SetSpec.RestartLandscape, Application.Quit, null,
                        SetSpec.RestartQuit, SetSpec.RestartCancel);
            });
            Sec("KHUNG CẢNH", SetSpec.RowY.SceneSection);
            Row("Thời gian", SetSpec.RowY.Time);
            Segments(c, "Time", new[] { "Tự động", "Sáng", "Hoàng hôn", "Đêm" }, HudPrefs.TimeOfDay, portrait ? SetSpec.Portrait.TimeSegments : SetSpec.TimeSegments, i => HudPrefs.TimeOfDay = i);
            Check("Hiệu ứng vũ khí người khác", HudPrefs.OtherWeaponFx, SetSpec.Check.WeaponFx, v => HudPrefs.OtherWeaponFx = v);
            Sec("TRẬN ĐẤU", SetSpec.RowY.BattleSection);
            Row("Bảng ghép", SetSpec.RowY.Board);
            SliderRow(c, "Board", SetSpec.Slider.Board, SetSpec.Slider.BoardMin, portrait ? SetSpec.Portrait.BoardMax : SetSpec.Slider.BoardMax, HudPrefs.BoardScale, v => HudPrefs.BoardScale = v);
            Marks(c, SetSpec.Slider.BoardMarkY, "50 %", portrait ? SetSpec.Portrait.BoardMark : "tối đa 120 %", SetSpec.Slider.BoardMarkW);
            Row("Nhân vật", SetSpec.RowY.Character);
            SliderRow(c, "Character", SetSpec.Slider.Character, SetSpec.Slider.CharacterMin, SetSpec.Slider.CharacterMax, HudPrefs.CharacterScale,
                v => HudPrefs.CharacterScale = v);
            Marks(c, SetSpec.Slider.CharacterMarkY, "50 %", "200 %", SetSpec.Slider.CharacterMarkW);
            Row("Chữ thông báo", SetSpec.RowY.Notice);
            SliderRow(c, "Notice", SetSpec.Slider.Notice, SetSpec.Slider.NoticeMin, SetSpec.Slider.NoticeMax, SetSpec.Slider.NoticeValue, null);
            Marks(c, SetSpec.Slider.NoticeMarkY, "25 %", "100 %", SetSpec.Slider.NoticeMarkW);
            Btn(c, "Mặc định", true, SetSpec.DefaultButton, null);
            Check("Rung máy khi chí mạng", false, SetSpec.Check.Vibrate, null);
            Sec("TỰ ĐỘNG", SetSpec.RowY.AutoSection);
            HudUi.Para(c, "AutoNote", "Tích là có hiệu lực ngay, không cần bấm Bắt đầu và không tốn giờ tự động.", SetSpec.LabelSize, Ink, false,
                TextAnchor.UpperLeft, SetSpec.AutoNote);
            HudState s = _hud.State;
            Check("Tự nhặt rương rơi trong tầm", s.AutoPickChest, SetSpec.Check.PickChest, v => s.AutoPickChest = v);
            var parts = new System.Collections.Generic.List<Image>();
            Check("Tự sửa đồ hỏng sau trận", s.AutoRepair, SetSpec.Check.Repair,
                v => { s.AutoRepair = v; foreach (Image p in parts) p.color = new Color(1, 1, 1, v ? 1 : HudColorSpec.DisabledAlpha); });
            string[] names = { "Nón", "Áo", "Vũ khí", "Nhẫn", "Cánh", "Giày", "Dây chuyền" };
            float[] px = SetSpec.Check.PartX;
            for (int i = 0; i < names.Length; i++)
            {
                int bit = 1 << i;
                Image b = Check(names[i], (s.AutoRepairMask & bit) != 0,
                    new Vector2(px[i % SetSpec.Check.PartsPerRow], SetSpec.Check.PartY + SetSpec.Check.PartRowStep * (i / SetSpec.Check.PartsPerRow)),
                    v => s.AutoRepairMask = v ? s.AutoRepairMask | bit : s.AutoRepairMask & ~bit);
                b.color = new Color(1, 1, 1, s.AutoRepair ? 1 : HudColorSpec.DisabledAlpha);
                parts.Add(b);
            }
            Sec("ÂM THANH", SetSpec.RowY.SoundSection);
            Check("Bật âm thanh", true, SetSpec.Check.Sound, null);
            Check("Nhạc nền", true, SetSpec.Check.Music, null);
            Check("Hiệu ứng", true, SetSpec.Check.Effects, null);
            Row("Âm lượng", SetSpec.RowY.Volume);
            SliderRow(c, "Volume", SetSpec.Slider.Volume, SetSpec.Slider.VolumeMin, SetSpec.Slider.VolumeMax, SetSpec.Slider.VolumeValue, null);
            Sec("THÔNG BÁO", SetSpec.RowY.NoticeSection);
            Check("Thông báo boss, chat thế giới", true, SetSpec.Check.BossNotice, null);
            Sec("TÀI KHOẢN", SetSpec.RowY.AccountSection);
            Row("ID nhân vật", SetSpec.RowY.Id);
            Label(c, "Id", s.Id.ToString(), SetSpec.LabelSize, Ink, false, TextAnchor.UpperLeft, SetSpec.IdValue);
            Image copy = HudUi.Img(c, "Copy", HudCommonSpec.Copy, SetSpec.CopyRect);
            HudUi.Click(copy, () => GUIUtility.systemCopyBuffer = s.Id.ToString());
            Btn(c, "Danh sách chặn (0)", true, SetSpec.BlockButton, null);
            Image del = HudUi.Nine(c, "Xóa tài khoản", SetSpec.Delete, SetSpec.DeleteSlice, SetSpec.DeleteRect);
            HudUi.Txt(del.transform, "Label", "Xóa tài khoản", SetSpec.DeleteSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0,
                SetSpec.DeleteRect.width, SetSpec.DeleteRect.height, Edge.TL, HudFontSpec.Outline, Color.black);
        }

        // Khi dọc thanh trượt ngắn hơn 20: e.sqgr dọc (Frida P-settings.tw.log) nút + ở 238 (ngang 258), rãnh 198, "100 %" ở 270, mốc phải 356.
        static float _sliderNarrow;

        static void Marks(RectTransform c, float y, string min, string max, float maxW)
        {
            Color ink = UiColor.Of(HudColorSpec.SliderMark);
            HudUi.Txt(c, "Min " + min, min, SetSpec.Mark.Size, ink, false, TextAnchor.UpperLeft, SetSpec.Mark.MinX, y, SetSpec.Mark.MinW, SetSpec.Mark.H);
            HudUi.Txt(c, "Max " + max, max, SetSpec.Mark.Size, ink, false, TextAnchor.UpperRight, SetSpec.Mark.MaxRight - _sliderNarrow - maxW - SetSpec.Mark.MaxPad, y,
                maxW + SetSpec.Mark.MaxPad, SetSpec.Mark.H);
        }

        static void Section(RectTransform f, string text, float cy) =>
            Label(f, text, text, SetSpec.SectionHeadSize, Ink, true, TextAnchor.MiddleLeft, SetSpec.SectionHeadX, cy - SetSpec.SectionHeadH / 2,
                SetSpec.SectionHeadW, SetSpec.SectionHeadH);

        static void RowLabel(RectTransform f, string text, float cy) =>
            Label(f, text, text, SetSpec.SectionHeadSize, Ink, true, TextAnchor.MiddleLeft, SetSpec.RowLabelX, cy - SetSpec.SectionHeadH / 2,
                SetSpec.RowLabelW, SetSpec.SectionHeadH);

        static void Segments(RectTransform f, string name, string[] options, int selected, Rect r, Action<int> pick) =>
            Segments(f, name, options, selected, r.x, r.y, r.width, r.height, pick);

        static void Segments(RectTransform f, string name, string[] options, int selected, float x, float y, float w, float h, Action<int> pick)
        {
            const float inset = SetSpec.Segment.Inset, onInset = SetSpec.Segment.OnInset;
            Color picked = UiColor.Of(HudColorSpec.SegmentSelected);
            Image track = HudUi.Nine(f, name, SetSpec.Segment.Track, SetSpec.Segment.TrackSlice, x, y, w, h);
            float cell = (w - 2 * inset) / options.Length;
            Image on = HudUi.Nine(track.transform, "On", SetSpec.Segment.On, SetSpec.Segment.OnSlice, inset + cell * selected, onInset, cell, h - 2 * onInset);
            var labels = new Text[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                labels[i] = HudUi.Txt(track.transform, options[i], options[i], SetSpec.Segment.FontSize, i == selected ? picked : Color.white, true,
                    TextAnchor.MiddleCenter, inset + cell * i, 0, cell, h);
                Image hit = HudUi.Hit(track.transform, options[i] + " Tap", inset + cell * i, 0, cell, h);
                HudUi.Click(hit, () =>
                {
                    HudUi.Put(on.rectTransform, inset + cell * k, onInset, cell, h - 2 * onInset);
                    for (int j = 0; j < labels.Length; j++) labels[j].color = j == k ? picked : Color.white;
                    pick(k);
                });
            }
        }

        static void SliderRow(RectTransform f, string name, Vector2 at, int min, int max, int value, Action<int> set) =>
            SliderRow(f, name, at.x, at.y, min, max, value, set);

        static void SliderRow(RectTransform f, string name, float x, float y, int min, int max, int value, Action<int> set)
        {
            const float button = SetSpec.Slider.ButtonSize, knobSize = SetSpec.Slider.KnobSize, inset = SetSpec.Slider.FillInset;
            Image minus = HudUi.Img(f, name + " Minus", SetSpec.Slider.Minus, x, y + SetSpec.Slider.ButtonDy, button, button);
            Image plus = HudUi.Img(f, name + " Plus", HudCommonSpec.IconPlus, x + SetSpec.Slider.PlusDx - _sliderNarrow, y + SetSpec.Slider.ButtonDy, button, button);
            float tx = x + SetSpec.Slider.TroughDx, tw = SetSpec.Slider.TroughW - _sliderNarrow;
            HudUi.Img(f, name + " Trough", SetSpec.Slider.Trough, tx, y + SetSpec.Slider.TroughDy, tw, SetSpec.Slider.TroughH);
            Image fill = HudUi.Img(f, name + " Fill", SetSpec.Slider.Fill, tx + inset, y + SetSpec.Slider.FillDy, tw - 2 * inset, SetSpec.Slider.FillH);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Image knob = HudUi.Img(f, name + " Knob", SetSpec.Slider.Knob, 0, y + SetSpec.Slider.KnobDy, knobSize, knobSize);
            Text text = Label(f, name + " Value", "", SetSpec.Slider.ValueSize, Ink, false, TextAnchor.UpperRight, x + SetSpec.Slider.ValueDx - _sliderNarrow,
                y + SetSpec.Slider.ValueDy, SetSpec.Slider.ValueW, SetSpec.Slider.ValueH);
            int v = value;
            void Show()
            {
                float t = Mathf.InverseLerp(min, max, v);
                fill.fillAmount = t;
                HudUi.Put(knob.rectTransform, tx + inset + (tw - 2 * inset) * t - knobSize / 2, y + SetSpec.Slider.KnobDy, knobSize, knobSize);
                text.text = v + " %";
            }
            HudUi.Click(minus, () => { v = Mathf.Max(min, v - SetSpec.Slider.Step); set?.Invoke(v); Show(); });
            HudUi.Click(plus, () => { v = Mathf.Min(max, v + SetSpec.Slider.Step); set?.Invoke(v); Show(); });
            Show();
        }
    }
}
