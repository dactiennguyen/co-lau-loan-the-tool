using System;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cài đặt com.g.e.sqgn (Menu → Cài đặt). Cả cây scene2d đọc lúc chạy [Đo Frida 30/11 treewalk.js, game 1.1.2]: khung 274,22
    /// 520 × 450; ScrollPane (20, 50) 480 × 370, nội dung cao 1112; nhãn chelthm14 0b1b59 cao 16 (mục ở x 0, dòng ở x 12); thanh chọn
    /// com.g.t.sqeq (ảnh sqh cK set_seg_track, cL set_seg_on, cM set_seg_press: bảng chuỗi sqeq) gồm TextButton 116 (115) × 34 cách 2;
    /// CheckBox 32; hàng trượt com.g.h.sqah: − icon_minus 32, thanh com.g.t.sqeu 218 × 44, + icon_plus 32, số chelthm14 căn phải ô 56,
    /// mốc regular14 5a6a80. Thứ tự (y trong nội dung): ĐIỀU KHIỂN 0, Di chuyển 32 [Joystick | 4 nút] 20; MÀN HÌNH 68, Hướng 100
    /// [Ngang | Dọc] 88; KHUNG CẢNH 136, Thời gian 156, [Tự động | Sáng | Hoàng hôn | Đêm] 174; ô "Hiệu ứng vũ khí người khác" 214;
    /// TRẬN ĐẤU 260; Bảng ghép 280 (50 % / tối đa 120 %), Nhân vật 333 (50 % / 200 %), Chữ thông báo 386 (25 % / 100 %), "Mặc định"
    /// 140 × 36 ở (164, 445); ô "Rung máy khi chí mạng" 485; TỰ ĐỘNG 531 (khối com.g.b.sql như cửa sổ Tự động); ÂM THANH 744: "Bật âm
    /// thanh" 764, "Nhạc nền" / "Hiệu ứng" (x 40) 800 / 836, Âm lượng 874; THÔNG BÁO 926: "Thông báo boss, chat thế giới" 946;
    /// TÀI KHOẢN 990: "ID nhân vật" + id + nút copy 20, "Danh sách chặn (n)" 208 × 32 ở 1040, "Xóa tài khoản" 156 × 32 ở 1080.
    /// CÒN MỞ: màu chữ mục đang chọn của thanh chọn (ảnh: nâu 3a2400; Label fontColor đọc được là trắng nên màu đổi lúc vẽ), cách
    /// sqeq / sqeu vẽ rãnh, viên, núm trong ô. Chỉ Di chuyển đổi thật chế độ điều khiển; mục khác lưu trên máy hoặc chưa làm gì.
    /// </summary>
    sealed partial class HudWindows
    {
        public void Settings()
        {
            RectTransform f = Dialog("Settings", "Cài đặt", 274, 22, 520, 450);
            RectTransform c = Scroll(f, "Body", 20, 50, 480, 370, out _);
            ContentHeight(c, 1112);
            void Sec(string t, float y) => Label(c, t, t, 14, Ink, false, TextAnchor.UpperLeft, 0, y, 300, 16);
            void Row(string t, float y, float x = 12) => Label(c, t, t, 14, Ink, false, TextAnchor.UpperLeft, x, y, 110, 16);
            Image Check(string t, bool on, float x, float y, Action<bool> set)
            {
                Image box = Hu.Img(c, "Check " + t, on ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off", x, y, 32, 32);
                Label(c, t + " Label", t, 14, Ink, false, TextAnchor.UpperLeft, x + 38, y + 8, 300, 16);
                bool v = on;
                Hu.Click(box, () => { v = !v; Hu.SetSprite(box, v ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off"); set?.Invoke(v); });
                return box;
            }

            Sec("ĐIỀU KHIỂN", 0);
            Row("Di chuyển", 32);
            Segments(c, "Move", new[] { "Joystick", "4 nút" }, HudPrefs.Dpad ? 1 : 0, 128, 20, 236, 34, i =>
            {
                HudPrefs.Dpad = i == 1;
                hud.SetControlMode(i == 1);
            });
            Sec("MÀN HÌNH", 68);
            Row("Hướng", 100);
            Segments(c, "Orientation", new[] { "Ngang", "Dọc" }, HudPrefs.Orientation, 128, 88, 236, 34, i => HudPrefs.Orientation = i);
            Sec("KHUNG CẢNH", 136);
            Row("Thời gian", 156);
            Segments(c, "Time", new[] { "Tự động", "Sáng", "Hoàng hôn", "Đêm" }, HudPrefs.TimeOfDay, 12, 174, 468, 34, i => HudPrefs.TimeOfDay = i);
            Check("Hiệu ứng vũ khí người khác", HudPrefs.OtherWeaponFx, 12, 214, v => HudPrefs.OtherWeaponFx = v);
            Sec("TRẬN ĐẤU", 260);
            Row("Bảng ghép", 292);
            SliderRow(c, "Board", 122, 280, 50, 120, HudPrefs.BoardScale, v => HudPrefs.BoardScale = v);
            Marks(c, 318, "50 %", "tối đa 120 %", 77);
            Row("Nhân vật", 345);
            SliderRow(c, "Character", 122, 333, 50, 200, HudPrefs.CharacterScale, v => HudPrefs.CharacterScale = v);
            Marks(c, 371, "50 %", "200 %", 37);
            Row("Chữ thông báo", 398);
            SliderRow(c, "Notice", 122, 386, 25, 100, 100, null);
            Marks(c, 424, "25 %", "100 %", 37);
            Btn(c, "Mặc định", true, 164, 445, 140, 36, null);
            Check("Rung máy khi chí mạng", false, 12, 485, null);
            Sec("TỰ ĐỘNG", 531);
            Hu.Para(c, "AutoNote", "Tích là có hiệu lực ngay, không cần bấm Bắt đầu và không tốn giờ tự động.", 14, Ink, false,
                TextAnchor.UpperLeft, 12, 551, 468, 31);
            HudState s = hud.State;
            Check("Tự nhặt rương rơi trong tầm", s.autoPickChest, 12, 586, v => s.autoPickChest = v);
            var parts = new System.Collections.Generic.List<Image>();
            Check("Tự sửa đồ hỏng sau trận", s.autoRepair, 12, 622, v => { s.autoRepair = v; foreach (Image p in parts) p.color = new Color(1, 1, 1, v ? 1 : 0.35f); });
            string[] names = { "Nón", "Áo", "Vũ khí", "Nhẫn", "Cánh", "Giày", "Dây chuyền" };
            float[] px = { 40, 119, 195, 318 };
            for (int i = 0; i < names.Length; i++)
            {
                int bit = 1 << i;
                Image b = Check(names[i], (s.autoRepairMask & bit) != 0, px[i % 4], 658 + 36 * (i / 4),
                    v => s.autoRepairMask = v ? s.autoRepairMask | bit : s.autoRepairMask & ~bit);
                b.color = new Color(1, 1, 1, s.autoRepair ? 1 : 0.35f); // CheckBox màu ffffff/0,35 khi tắt "Tự sửa" [Đo Frida]
                parts.Add(b);
            }
            Sec("ÂM THANH", 744);
            Check("Bật âm thanh", true, 12, 764, null);
            Check("Nhạc nền", true, 40, 800, null);
            Check("Hiệu ứng", true, 40, 836, null);
            Row("Âm lượng", 888);
            SliderRow(c, "Volume", 128, 874, 0, 100, 50, null);
            Sec("THÔNG BÁO", 926);
            Check("Thông báo boss, chat thế giới", true, 12, 946, null);
            Sec("TÀI KHOẢN", 990);
            Row("ID nhân vật", 1012);
            Label(c, "Id", s.id.ToString(), 14, Ink, false, TextAnchor.UpperLeft, 122, 1012, 120, 16);
            Image copy = Hu.Img(c, "Copy", "ui/x1/ic_copy", 198, 1010, 20, 20);
            Hu.Click(copy, () => GUIUtility.systemCopyBuffer = s.id.ToString());
            Btn(c, "Danh sách chặn (0)", true, 12, 1040, 208, 32, null);
            Image del = Hu.Nine(c, "Xóa tài khoản", "ui/x1/btn_red", 14, 14, 14, 14, 12, 1080, 156, 32);
            Hu.Txt(del.transform, "Label", "Xóa tài khoản", 16, Color.white, true, TextAnchor.MiddleCenter, 0, 0, 156, 32, Edge.TL, 1, Color.black);
        }

        /// <summary>Mốc dưới thanh trượt: regular14 màu 5a6a80, trái ở x 158 (đầu thanh), phải kết thúc ở x 376 (cuối thanh).</summary>
        static void Marks(RectTransform c, float y, string min, string max, float maxW)
        {
            Hu.Txt(c, "Min " + min, min, 14, Hu.Hex(0x5a6a80), false, TextAnchor.UpperLeft, 158, y, 80, 15);
            Hu.Txt(c, "Max " + max, max, 14, Hu.Hex(0x5a6a80), false, TextAnchor.UpperRight, 376 - maxW - 20, y, maxW + 20, 15);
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
                labels[i] = Hu.Txt(track.transform, options[i], options[i], 16, i == selected ? Hu.Hex(0x3a2400) : Color.white, true,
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

        /// <summary>Hàng trượt com.g.h.sqah: − (icon_minus 32 ở x, đỉnh +6), thanh com.g.t.sqeu 218 × 44 ở x + 36, + (icon_plus 32 ở
        /// x + 258), số "N %" chelthm14 căn phải ô 56 ở x + 290, đỉnh +14. Rãnh / fill / núm set_slider_* (sqh fm, fn, fo) trong ô sqeu:
        /// chỗ vẽ CÒN MỞ (giữ cỡ cũ, căn giữa ô).</summary>
        static void SliderRow(RectTransform f, string name, float x, float y, int min, int max, int value, Action<int> set)
        {
            Image minus = Hu.Img(f, name + " Minus", "ui/x1/icon_minus", x, y + 6, 32, 32);
            Image plus = Hu.Img(f, name + " Plus", "ui/x1/icon_plus", x + 258, y + 6, 32, 32);
            float tx = x + 36, tw = 218;
            Hu.Img(f, name + " Trough", "unclassified/set_slider_trough", tx, y + 14, tw, 16);
            Image fill = Hu.Img(f, name + " Fill", "unclassified/set_slider_fill", tx + 4, y + 17, tw - 8, 10);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Image knob = Hu.Img(f, name + " Knob", "unclassified/set_slider_knob", 0, y + 8, 28, 28);
            Text text = Label(f, name + " Value", "", 14, Ink, false, TextAnchor.UpperRight, x + 290, y + 14, 56, 16);
            int v = value;
            void Show()
            {
                float t = Mathf.InverseLerp(min, max, v);
                fill.fillAmount = t;
                Hu.Put(knob.rectTransform, tx + 4 + (tw - 8) * t - 14, y + 8, 28, 28);
                text.text = v + " %";
            }
            Hu.Click(minus, () => { v = Mathf.Max(min, v - 10); set?.Invoke(v); Show(); });
            Hu.Click(plus, () => { v = Mathf.Min(max, v + 10); set?.Invoke(v); Show(); });
            Show();
        }
    }
}
