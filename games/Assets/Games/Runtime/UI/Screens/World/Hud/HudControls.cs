using System;
using Games.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Nút điều khiển com.g.t.sqag (setBounds(0, 0, W, 150)), toạ độ trong constructor (Java, y lên):
    /// tấn công btn-analog-4 (ảnh a04; W − 105 − 100, 20, 100, 100), đổi mục tiêu btn-analog-10 (W − 100, 120, 44, 44), nhảy
    /// btn-analog-jump (W − 206, 129, 72, 72) — đổi sang y xuống: (863, 380), (968, 336), (862, 299); khớp ảnh 00-map ±2.
    /// Joystick com.g.t.sqct (hằng 15 vùng chết, 175 cỡ vẽ, 140, 1,8, 8, 250 ms) và 4 nút btn-analog-0..3 (bước k = 66).
    /// Chế độ đọc từ cài đặt move_mode (sqlr.d()). Joystick/4 nút ghi hướng vào <see cref="GameInput"/>; nhảy và tấn công là
    /// <see cref="GameAction.Jump"/> / <see cref="GameAction.Attack"/>; đổi mục tiêu chưa có GameAction nên gọi <see cref="SwitchTarget"/>.
    /// </summary>
    sealed class HudControls
    {
        readonly GameObject stick, dpad;
        // Các nút 4 hướng đang giữ (mỗi nút một phím riêng như game, sqcf.e[0..3]): giữ lên + phải là nhảy chéo.
        readonly System.Collections.Generic.HashSet<Vector2> held = new System.Collections.Generic.HashSet<Vector2>();

        public event Action SwitchTarget;

        public HudControls(RectTransform parent)
        {
            RectTransform root = UiKit.Stretch(UiKit.Node("Controls", parent));

            // Joystick: vòng joystick_ring và núm joystick_knob (320 × 320, bản ×2) cùng vẽ 175 × 175 (hằng 175): vòng ngoài thấy
            // được Ø160 và mép núm Ø95 đo trên ảnh khớp đúng 294/320 và 173/320 của hai ảnh. Tâm đo (198,5; 378), trùng tâm nút
            // "lên" của chế độ 4 nút. (Binary ghi sqct(…, 199, 114): 114 theo y lên là 386, lệch 8 so với ảnh; dùng số đo.)
            // Vùng chạm = actor com.g.t.sqct 449 × 250 ở góc dưới-trái (0, 250…500) [Đo Frida 30/11 treewalk.js]. Núm đi tối đa 40:
            // CÒN MỞ (giữ (175 − 95) / 2, chưa đọc hằng của sqct).
            const float cx = 198.5f, cy = 378, size = 175, areaW = 449, areaH = 250, areaY = 250;
            Image zone = UiKit.Image("Joystick", root, new Color(0, 0, 0, 0));
            Hu.Put(zone.rectTransform, Edge.BL, 0, areaY, areaW, areaH);
            stick = zone.gameObject;
            Image ring = Hu.Img(zone.transform, "Ring", "ui/x1/joystick_ring", cx - size / 2, cy - areaY - size / 2, size, size);
            Image knob = Hu.Img(ring.transform, "Knob", "ui/x1/joystick_knob", 0, 0, size, size);
            // VirtualJoystick dời núm theo anchoredPosition tính từ tâm vòng: neo núm vào giữa.
            knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            knob.rectTransform.anchoredPosition = Vector2.zero;
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ring.rectTransform.anchoredPosition = Vector2.zero;
            var joystick = zone.gameObject.AddComponent<VirtualJoystick>();
            joystick.Setup(ring.rectTransform, knob.rectTransform, 40 * Hu.S, false);

            // 4 nút btn-analog-0..3 = ảnh a00 lên, a01 trái, a02 phải, a03 xuống (ảnh nhấn a05…a08; 112 × 112 bản ×2) vẽ 56 × 56
            // (hằng sqag.p = 56; vành vàng đo ~52 khớp phần đặc 3…109 của ảnh); tâm lên (199, 378), trái (132,6; 444,5), xuống
            // (199, 444,5), phải (264,6; 444,5), bước 66 = hằng k. Thứ tự đặt a(button, cột, hàng) của sqag: 0 → (1,1) lên,
            // 1 → (0,0) trái, 2 → (2,0) phải, 3 → (1,0) xuống. [Đo-bin bước + thứ tự; Đo-ảnh 12-4buttons tâm]
            RectTransform pad = UiKit.Stretch(UiKit.Node("Dpad", root));
            dpad = pad.gameObject;
            Pad(pad, "Up", 0, 199, 378, Vector2.up);
            Pad(pad, "Left", 1, 132.6f, 444.5f, Vector2.left);
            Pad(pad, "Right", 2, 264.6f, 444.5f, Vector2.right);
            Pad(pad, "Down", 3, 199, 444.5f, Vector2.down);

            // Nhảy: btn-analog-jump = sqh btn_jump / btn_jump_down (72 × 72).
            Image jump = Hu.Img(root, "Jump", "ui/btn_jump", 862, 299, 72, 72, Edge.BR);
            HudPress.On(jump, "ui/btn_jump", "ui/btn_jump_down", () => GameInput.ButtonDown(GameAction.Jump), () => GameInput.ButtonUp(GameAction.Jump));
            // Đổi mục tiêu: a10 / a11 (44 × 44).
            Image target = Hu.Img(root, "Target", "unclassified/a10", 968, 336, 44, 44, Edge.BR);
            HudPress.On(target, "unclassified/a10", "unclassified/a11", () => SwitchTarget?.Invoke(), null);
            // Tấn công: btn-analog-4 = ảnh a04 (200 × 200 bản ×2), nhấn a09; vẽ 100 × 100.
            Image attack = Hu.Img(root, "Attack", "unclassified/a04", 863, 380, 100, 100, Edge.BR);
            HudPress.On(attack, "unclassified/a04", "unclassified/a09", () => GameInput.ButtonDown(GameAction.Attack), () => GameInput.ButtonUp(GameAction.Attack));

            SetMode(HudPrefs.Dpad);
        }

        void Pad(RectTransform parent, string name, int analog, float cx, float cy, Vector2 v)
        {
            const float size = 56;
            string normal = "unclassified/a0" + analog, pressed = "unclassified/a0" + (analog + 5);
            Image img = Hu.Img(parent, name, normal, cx - size / 2, cy - size / 2, size, size, Edge.BL);
            HudPress.On(img, normal, pressed,
                () => { held.Add(v); ApplyHeld(); },
                () => { held.Remove(v); ApplyHeld(); });
        }

        /// <summary>Hướng gộp của các nút đang giữ, chuẩn hoá về độ dài 1 (lên + phải → (0,707; 0,707)).</summary>
        void ApplyHeld()
        {
            Vector2 sum = Vector2.zero;
            foreach (Vector2 v in held) sum += v;
            GameInput.SetStick(sum.sqrMagnitude > 0 ? sum.normalized : Vector2.zero);
        }

        /// <summary>Chế độ di chuyển: 4 nút (true) hay joystick (false, mặc định), như Cài đặt → Di chuyển.</summary>
        public void SetMode(bool fourButtons)
        {
            stick.SetActive(!fourButtons);
            dpad.SetActive(fourButtons);
            held.Clear();
            GameInput.SetStick(Vector2.zero);
        }
    }
}
