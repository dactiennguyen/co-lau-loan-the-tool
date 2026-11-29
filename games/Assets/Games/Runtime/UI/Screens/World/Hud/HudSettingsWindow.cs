using System;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cài đặt com.g.e.sqgn (Menu → Cài đặt; ảnh 09-settings): ĐIỀU KHIỂN — Di chuyển [Joystick | 4 nút] (move_mode, đổi thật
    /// chế độ điều khiển của HUD); MÀN HÌNH — Hướng [Ngang | Dọc]; KHUNG CẢNH — Thời gian [Tự động | Sáng | Hoàng hôn | Đêm]
    /// (time_of_day), "Hiệu ứng vũ khí người khác"; TRẬN ĐẤU — Bảng ghép (50–120 %), Nhân vật. Ảnh set_seg_track / set_seg_on,
    /// set_slider_*, checkbox-0/1, icon_minus / icon_plus. [Đo-bin chuỗi + tên ảnh; Đo-ảnh vị trí, khung 277…790 × 24…467]
    /// Các mục ngoài Di chuyển chỉ lưu trên máy.
    /// </summary>
    sealed partial class HudWindows
    {
        public void Settings()
        {
            RectTransform f = Dialog("Settings", "Cài đặt", 277, 24, 513, 443, 3, 2, 4, 5);
            Section(f, "ĐIỀU KHIỂN", 56);
            RowLabel(f, "Di chuyển", 88);
            Segments(f, "Move", new[] { "Joystick", "4 nút" }, HudPrefs.Dpad ? 1 : 0, 144.3f, 70.4f, 236, 31, i =>
            {
                HudPrefs.Dpad = i == 1;
                hud.SetControlMode(i == 1);
            });
            Section(f, "MÀN HÌNH", 122.7f);
            RowLabel(f, "Hướng", 155);
            Segments(f, "Orientation", new[] { "Ngang", "Dọc" }, HudPrefs.Orientation, 144.3f, 138, 236, 31, i => HudPrefs.Orientation = i);
            Section(f, "KHUNG CẢNH", 190.4f);
            RowLabel(f, "Thời gian", 210.4f);
            Segments(f, "Time", new[] { "Tự động", "Sáng", "Hoàng hôn", "Đêm" }, HudPrefs.TimeOfDay, 27.7f, 222.6f, 469, 32, i => HudPrefs.TimeOfDay = i);
            Image check = Hu.Img(f, "WeaponFx", HudPrefs.OtherWeaponFx ? "unclassified/checkbox-1" : "unclassified/checkbox-0", 31, 263.8f, 29, 29);
            Label(f, "WeaponFxLabel", "Hiệu ứng vũ khí người khác", 14, Ink, true, TextAnchor.MiddleLeft, 65.4f, 267, 300, 22);
            Hu.Click(check, () =>
            {
                HudPrefs.OtherWeaponFx = !HudPrefs.OtherWeaponFx;
                Hu.SetSprite(check, HudPrefs.OtherWeaponFx ? "unclassified/checkbox-1" : "unclassified/checkbox-0");
            });
            Section(f, "TRẬN ĐẤU", 315);
            RowLabel(f, "Bảng ghép", 347);
            SliderRow(f, "Board", 333.7f, 50, 120, HudPrefs.BoardScale, v => HudPrefs.BoardScale = v);
            Label(f, "Min", "50 %", 13, Muted, false, TextAnchor.MiddleLeft, 174, 364, 80, 17);
            Label(f, "Max", "tối đa 120 %", 13, Muted, false, TextAnchor.MiddleRight, 292, 364, 100, 17);
            RowLabel(f, "Nhân vật", 400.4f);
            // Khoảng của "Nhân vật" chưa đọc được; 50–200 khớp chỗ núm ở 100 % trên ảnh (1/3 thanh). [Suy luận]
            SliderRow(f, "Character", 387, 50, 200, HudPrefs.CharacterScale, v => HudPrefs.CharacterScale = v);
        }

        static void Section(RectTransform f, string text, float cy) =>
            Label(f, text, text, 14, Ink, true, TextAnchor.MiddleLeft, 16.6f, cy - 9, 300, 18);

        static void RowLabel(RectTransform f, string text, float cy) =>
            Label(f, text, text, 14, Ink, true, TextAnchor.MiddleLeft, 27.7f, cy - 9, 120, 18);

        /// <summary>Thanh chọn: rãnh set_seg_track (120 × 34, 9 mảnh), viên set_seg_on (100 × 28) dưới mục đang chọn.</summary>
        static void Segments(RectTransform f, string name, string[] options, int selected, float x, float y, float w, float h, Action<int> pick)
        {
            Image track = Hu.Nine(f, name, "unclassified/set_seg_track", 17, 17, 0, 0, x, y, w, h);
            float cell = (w - 8) / options.Length;
            Image on = Hu.Nine(track.transform, "On", "unclassified/set_seg_on", 14, 14, 0, 0, 4 + cell * selected, 3, cell, h - 6);
            var labels = new Text[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                labels[i] = Hu.Txt(track.transform, options[i], options[i], 15, i == selected ? Hu.Hex(0x3a2400) : Color.white, true,
                    TextAnchor.MiddleCenter, 4 + cell * i, 0, cell, h);
                Image hit = Hu.Hit(track.transform, options[i] + " Tap", 4 + cell * i, 0, cell, h);
                Hu.Click(hit, () =>
                {
                    Hu.Put(on.rectTransform, 4 + cell * k, 3, cell, h - 6);
                    for (int j = 0; j < labels.Length; j++) labels[j].color = j == k ? Hu.Hex(0x3a2400) : Color.white;
                    pick(k);
                });
            }
        }

        /// <summary>Hàng thanh trượt: nút − (icon_minus), rãnh set_slider_trough + set_slider_fill + núm set_slider_knob, nút +, "N %".</summary>
        static void SliderRow(RectTransform f, string name, float y, int min, int max, int value, Action<int> set)
        {
            Image minus = Hu.Img(f, name + " Minus", "ui/x1/icon_minus", 140, y, 30, 30);
            Image plus = Hu.Img(f, name + " Plus", "ui/x1/icon_plus", 397.7f, y, 30, 30);
            Hu.Img(f, name + " Trough", "unclassified/set_slider_trough", 175.5f, y + 7, 216.5f, 16);
            Image fill = Hu.Img(f, name + " Fill", "unclassified/set_slider_fill", 179.5f, y + 10, 208.5f, 10);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Image knob = Hu.Img(f, name + " Knob", "unclassified/set_slider_knob", 0, y + 1, 28, 28);
            Text text = Label(f, name + " Value", "", 15, Ink, true, TextAnchor.MiddleLeft, 444, y + 4, 80, 22);
            int v = value;
            void Show()
            {
                float t = Mathf.InverseLerp(min, max, v);
                fill.fillAmount = t;
                Hu.Put(knob.rectTransform, 179.5f + 208.5f * t - 14, y + 1, 28, 28);
                text.text = v + " %";
            }
            Hu.Click(minus, () => { v = Mathf.Max(min, v - 10); set(v); Show(); });
            Hu.Click(plus, () => { v = Mathf.Min(max, v + 10); set(v); Show(); });
            Show();
        }
    }
}
