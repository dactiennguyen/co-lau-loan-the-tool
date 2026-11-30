using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ HUD nhóm A: Nạp Lượng (com.g.g.sqag), Tự động (com.g.b.sqa), Sổ danh hiệu (com.g.r.sqa), Nhiệm vụ (com.g.e.sqir),
    /// Bạn bè (com.g.e.sqbe), Sứ quân (com.g.p.sqi). Chữ lấy từ bảng chuỗi native của từng lớp (docs/app/hud-windows.md); khung,
    /// chỗ đặt, cỡ chữ và màu đo trên ảnh máy captures/ui2-2026-11-30 (p10–p18, 30/11) [Đo ảnh, ±1 đơn vị stage]. Toạ độ trong mỗi
    /// cửa sổ tính từ góc trên-trái khung ngoài. Không nối server: bấm nút chỉ đổi trên máy, không gửi gì, Nạp không mua gì.
    /// </summary>
    sealed partial class HudWindows
    {
        // Màu chữ lấy từ code [Đo code]; chỗ dùng chọn theo ảnh p10–p18 (màu đo trên ảnh gần nhất), xem docs/app/hud-windows.md.
        static readonly Color NavyA = Hu.Hex(0x0b1b59);      // com.tlgdx.twelvelord.sqb.p "0b1b59" (clinit 0x2544304); ảnh 0c1c5a
        static readonly Color SlateA = Hu.Hex(0x26324f);     // com.g.p.sqcj / com.g.r.sqa "26324f" (bảng chuỗi); ảnh 34405b
        static readonly Color GreyA = Hu.Hex(0x5f6b85);      // com.g.p.sqcj "5f6b85"; ảnh 727e95
        static readonly Color MissingInk = Hu.Hex(0x5f6b85); // com.g.r.sqa "5f6b85"; ảnh 5f6b85
        static readonly Color StatusInk = Hu.Hex(0x5f6b85);  // com.g.r.sqa "5f6b85"; ảnh 767c87 (chữ regular14 mảnh nên nhạt hơn)
        static readonly Color DescInk = Hu.Hex(0x26324f);    // com.g.r.sqa "26324f"; ảnh 3d4964
        static readonly Color SourceInk = Hu.Hex(0xd06a10);  // com.g.r.sqa "d06a10"; ảnh d17b2e
        static readonly Color OwnedInk = Hu.Hex(0x1f8a3a), ExpireInk = Hu.Hex(0xd06a10), DarkInk = Hu.Hex(0x26324f); // com.g.r.sqa
        static readonly Color GreenA = Hu.Hex(0x228b22);     // Color.FOREST (com.g.a.sqc.a: dòng bạn online); ảnh 2f9131 / 309232
        static readonly Color MemberInk = Hu.Hex(0xd06a10);  // com.g.p.sqcj "d06a10"; ảnh d06b11
        static readonly Color GoalDoneInk = Hu.Hex(0x1f8a3a); // com.g.p.sqcj "1f8a3a"; ảnh 31934b
        static readonly Color LightGrayA = Hu.Hex(0xbfbfbf); // Color.LIGHT_GRAY (com.g.a.sqc.a: dòng bạn offline)
        static readonly Color RedA = Hu.Hex(0xff0000);       // Color.RED: tên nhiệm vụ regular18 ff0000 [Đo Frida 30/11 com.a.sqd a13]
        // Màu của com.g.g.sqag: clinit 0x3025a0c dựng 10 màu bằng sqag.a(r, g, b) ("(III)Lcom/badlogic/gdx/graphics/Color;"; r = w8,
        // g = w4, b = w9): 82321e, be1e1e, 8a281a, fffaf0, 4a2c18, 5c2818, 48423e, 5c2e16, fff4d6, 862c12. [Đo code] Chỗ dùng theo ảnh
        // p16: nhãn và số 5c2e16 (ảnh 5d2f16 / 5b2e16), tên gói 4a2c18 (ảnh 4b2c18), dòng ghi chú 82321e (ảnh 82331f).
        static readonly Color NapBrown = Hu.Hex(0x5c2e16), NapPlate = Hu.Hex(0x4a2c18), NapNote = Hu.Hex(0x82321e);

        /// <summary>
        /// Khung Dialog của game (xem <see cref="Dialog"/>) ở hộp ngoài (<paramref name="left"/>, <paramref name="top"/>) trên stage,
        /// cỡ <paramref name="w"/> × <paramref name="h"/> theo đơn vị của cửa sổ. Cửa sổ cao quá stage thì game thu cả Dialog (Sổ danh hiệu
        /// 1068/1143 = 0,9344, Bản thân 1068/1079), <paramref name="scale"/> làm như vậy quanh góc trên-trái. [Đo Frida 30/11 treewalk.js]
        /// Trả khung (gốc toạ độ = góc trên-trái khung ngoài, đơn vị cửa sổ).
        /// </summary>
        RectTransform Win(string name, string title, float left, float top, float w, float h, float scale = 1)
        {
            RectTransform c = Dialog(name, title, left, top, w, h);
            if (scale != 1) c.parent.localScale = new Vector3(scale, scale, 1);
            return c;
        }

        static Text TA(Transform parent, string name, string text, float size, Color color, bool bold, TextAnchor align,
            float x, float y, float w, float h) => Hu.Txt(parent, name, text, size, color, bold, align, x, y, w, h);

        /// <summary>Nút chữ kiểu skin: btn-yellow-bd-16 (btn_yellow), btn-red-bd-16 (btn_red), btn-green-bd-16 (btn_green),
        /// blue-bd-2-16 / btn-blue-bd-14 (btn_blue), btn-gray-bd-16 (btn_gray).</summary>
        static Button BtnA(Transform parent, string label, string style, float x, float y, float w, float h, Action click, float size = 17)
        {
            string key = "ui/x1/btn_" + style;
            Image bg = Hu.Nine(parent, label, key, 14, 14, 12, 12, x, y, w, h);
            Color stroke = Color.black; // TextButton btn-*-bd-16: chelthmbd16 trắng viền BLACK [Đo code com.g.sqe.a()]
            Hu.Txt(bg.transform, "Label", label, size, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL, 1, stroke);
            return Hu.Click(bg, click);
        }

        /// <summary>Ô tích skin (checkbox_off/on ×1) và nhãn bên phải; bấm đổi trên máy.</summary>
        /// <summary>CheckBox style default của skin: ảnh checkbox_off/on vẽ 32 × 32, nhãn chelthm14 0b1b59 cách ô 6, cao 16, giữa ô
        /// (CheckBox 32 cao; Cài đặt, Tự động) [Đo Frida 30/11 treewalk.js / stagewalk.js].</summary>
        static Image CheckA(Transform parent, string label, bool on, float x, float y, Action<bool> changed, float size = 14, float box = 32)
        {
            Image b = Hu.Img(parent, "Check " + label, on ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off", x, y, box, box);
            Text t = string.IsNullOrEmpty(label) ? null
                : Hu.Txt(parent, "CheckLabel " + label, label, size, NavyA, false, TextAnchor.MiddleLeft, x + box + 6, y + box / 2 - 8, 420, 16);
            bool state = on;
            void Toggle()
            {
                state = !state;
                Hu.SetSprite(b, state ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off");
                changed?.Invoke(state);
            }
            Hu.Click(b, Toggle);
            if (t != null) Hu.Click(t, Toggle).transition = Selectable.Transition.None;
            return b;
        }

        /// <summary>Ô nhập tf-18 (chelthm18 0b1b59, docs/app/ui-colors.md). Nền: CÒN MỞ (default/tf-14 dùng NinePatch khung-12 10×4;
        /// nền của tf-18 chưa đọc), tạm vẽ input_bg ×1 9 mảnh.</summary>
        static InputField FieldA(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h)
        {
            const string bg = "ui/x1/input_bg";
            var style = new InputStyle
            {
                sprite = Hu.Art != null ? Hu.Art.Sliced(bg, 6, 6, 6, 6) : null,
                pixelsPerUnitMultiplier = HudArt.Density(bg) / Hu.S,
                font = Hu.Art != null ? Hu.Art.body : null,
                fontSize = Mathf.RoundToInt(16 * Hu.S),
                text = Ink,
                placeholder = Hu.Hex(0x8a94a8),
                caret = Ink,
                padding = new Vector2(8 * Hu.S, 4 * Hu.S),
                transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input(name, parent, placeholder, InputKind.Text, max, style);
            Hu.Put((RectTransform)input.transform, x, y, w, h);
            return input;
        }

        static void ClearA(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>Bề rộng chữ theo đơn vị stage (để đặt icon ngay sau số).</summary>
        static float WidthA(Text t) => t.preferredWidth / Hu.S;

        /// <summary>"Còn 3 ngày 5 giờ" / "Vĩnh viễn" / "Đã hết hạn" / "Còn dưới 1 phút" như com.mh.ae.sqe.a(long, long). [Đo-bin chuỗi;
        /// CÒN MỞ: thứ tự ghép trong sqe.a8 0x2305760 chưa đọc]</summary>
        public static string ExpiryText(long ms)
        {
            if (ms == 0) return "Vĩnh viễn";
            if (ms < 0) return "Đã hết hạn";
            if (ms < 60000) return "Còn dưới 1 phút";
            long d = ms / 86400000, h = ms % 86400000 / 3600000, m = ms % 3600000 / 60000;
            if (d > 0) return h > 0 ? $"Còn {d} ngày {h} giờ" : $"Còn {d} ngày";
            if (h > 0) return m > 0 ? $"Còn {h} giờ {m} phút" : $"Còn {h} giờ";
            return $"Còn {m} phút";
        }

        // ------------------------------------------------------------------------------------------------ Nạp Lượng

        /// <summary>
        /// Nạp Lượng com.g.g.sqag (lớp nền com.g.g.sqf). Đọc trên đối tượng đang chạy [Đo Frida 30/11 heapfields.js + treewalk.js]:
        /// khung sqf k, l, m, n = (34, 42) 1000 × 454; vùng thẻ ScrollPane com.g.g.sqj (58, 78) 952 × 400; com.g.g.sqai: dải đầu 48, thẻ
        /// rộng 146, cao 332, cách 8, lề trái 18 (6 thẻ: 916). Chữ (lệnh vẽ com.a.sqd, toạ độ trong sqj): "Lượng hiện có:" chelthm16
        /// 5c2e16 giữa x 88, đỉnh 10; số Lượng chelthm18 82321e trái x 190; ghi chú chelthm16 82321e; trong thẻ: "Gói n" chelthm14 4a2c18
        /// giữa, đỉnh 27; số Lượng chelthm18 5c2e16 đỉnh 189 (số + thỏi vàng giữa thẻ); giá chelthmbd16 trắng giữa, đỉnh 294.
        /// CÒN MỞ (giữ số đo ảnh p16): chỗ vẽ ảnh thẻ trong ô 146 × 332 (thấy lùi ~2 hai bên, xuống 11,5), tấm tiêu đề cam, nút đóng, nhãn
        /// vàng, hình iap_pile và nút giá; thẻ HOT, đã mua, tặng thêm. Chỉ là giao diện: bấm thẻ không mua.
        /// </summary>
        public void TopUp()
        {
            HudState s = hud.State;
            RectTransform root = Begin("TopUp", false);
            RectTransform fit = Hu.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = 1068;
            RectTransform w = Hu.Node(fit, "Window", 0, 0, Hu.W0, Hu.H0, Edge.C);
            Image frame = Hu.Nine(w, "Frame", "ui/gift_frame", 40, 40, 40, 40, 34, 42, 1000, 454);
            frame.raycastTarget = true;
            Image plate = Hu.Img(w, "TitlePlate", "ui/gift_title_orange", 372, 4, 331, 88.3f);
            Hu.Txt(plate.transform, "Title", "Nạp Lượng", 19, Color.white, true, TextAnchor.MiddleCenter, 0, 17, 331, 34, Edge.TL, 1, Color.black); // chelthmbd18 viền BLACK
            Hu.Click(Hu.Img(w, "Close", "ui/gift_btn_close", 1011, 28, 36, 36), Close);

            Image have = Hu.Img(w, "HaveLabel", "ui/gift_label_gold", 58, 82, 175, 26.5f);
            Hu.Txt(w, "HaveText", "Lượng hiện có:", 16, NapBrown, false, TextAnchor.UpperCenter, 58 + 88 - 100, 88, 200, 20);
            Text value = Hu.Txt(w, "Have", Dots(s.luong), 18, NapNote, false, TextAnchor.UpperLeft, 58 + 190, 87, 200, 22);
            Hu.Img(w, "HaveIcon", "unclassified/m-gold", 248 + WidthA(value) + 3, 89.5f, 26, 16);
            string note = s.topUpPending > 0 ? s.topUpPending + " giao dịch đang xử lý, Lượng sẽ về hộp thư."
                : "Lượng được gửi vào hộp thư sau khi thanh toán.";
            Hu.Txt(w, "Note", note, 16, NapNote, false, TextAnchor.MiddleRight, 510, 85, 500, 26);

            const float tx = 60, ty = 126, tw = 948, th = 349;
            Hu.Nine(w, "Trough", "ui/gift_trough", 24, 24, 24, 24, tx, ty, tw, th);
            if (!s.topUpOpen || s.topUpPacks.Count == 0)
            {
                Hu.Txt(w, "Closed", s.topUpOpen ? "Đang tải danh sách gói..." : "Cửa hàng nạp tạm đóng, vui lòng quay lại sau.", 16,
                    NapBrown, true, TextAnchor.MiddleCenter, tx, ty + th / 2 - 12, tw, 24);
                return;
            }
            // Ô thẻ theo com.g.g.sqai (146 × 332, cách 8, lề 18; hơn 6 gói thì cuộn ngang, lề 10). Ảnh thẻ vẽ lùi trong ô như ảnh p16.
            int n = s.topUpPacks.Count;
            for (int i = 0; i < n; i++) TopUpCard(w, s.topUpPacks[i], i, 58 + 18 + 154 * i, 78 + 48, 146, 332);
        }

        static void TopUpCard(RectTransform page, HudState.TopUpPack p, int i, float slotX, float slotY, float slotW, float slotH)
        {
            float x = slotX + 1.8f, y = slotY + 11.5f, w = slotW - 4.3f, h = slotH - 3; // CÒN MỞ: lùi đo ảnh p16
            string key = p.bought ? "unclassified/iap_card_off" : p.hot ? "unclassified/iap_card_hot" : "unclassified/iap_card";
            Image card = Hu.Nine(page, "Card " + i, key, 24, 24, 44, 34, x, y, w, h);
            Hu.Click(card, null); // chỉ giao diện: không mua
            Transform c = card.transform;
            bool hot = p.hot && !p.bought;
            float ox = slotX - x, oy = slotY - y; // gốc ô của game trong thẻ
            Hu.Txt(c, "Title", p.title, 14, hot ? Color.white : NapPlate, false, TextAnchor.UpperCenter, ox, oy + 27, slotW, 18);
            // Hình iap_pile_1…6 (272 × 232 ×2 = 136 × 116 gốc) vẽ gần nguyên cỡ (rộng thẻ − 8), giữa y 98,5 trong thẻ. [Đo ảnh p16]
            float pileW = Mathf.Min(w - 8, 136), pileH = pileW * 116f / 136f;
            Hu.Img(c, "Pile", "unclassified/iap_pile_" + Mathf.Clamp(i + 1, 1, 6), (w - pileW) / 2, 98.5f - pileH / 2, pileW, pileH);
            Text amount = Hu.Txt(c, "Amount", p.luong.ToString(), 18, hot ? Color.white : NapBrown, false, TextAnchor.UpperLeft, 0, oy + 189, 200, 22);
            float aw = WidthA(amount), gx = ox + (slotW - (aw + 2 + 26)) / 2;
            Hu.Put(amount.rectTransform, gx, oy + 189, aw + 2, 22);
            Hu.Img(c, "AmountIcon", "unclassified/m-gold", gx + aw + 2, oy + 192, 26, 16);
            if (p.bonus > 0) // CÒN MỞ: chưa thấy gói có tặng thêm, chỗ vẽ chưa đọc
            {
                float bw = Mathf.Min(w - 12, 104);
                Image bonus = Hu.Img(c, "Bonus", "unclassified/iap_bonus", (w - bw) / 2, 212, bw, 26);
                Hu.Txt(bonus.transform, "Text", "Tặng thêm " + p.bonus, 13, Color.white, true, TextAnchor.MiddleCenter, 0, 0, bw, 26,
                    Edge.TL, 1, Color.black);
            }
            string price = p.bought ? "Đã mua" : string.IsNullOrEmpty(p.price) ? "Chưa có giá" : p.price;
            float bwid = Mathf.Min(122, w - 18);
            Image btn = Hu.Nine(c, "Price", p.bought ? "ui/x1/btn_gray" : "ui/x1/btn_yellow", 14, 14, 12, 12, (w - bwid) / 2, 270.5f, bwid, 43);
            Hu.Txt(c, "PriceText", price, 16, Color.white, true, TextAnchor.UpperCenter, ox, oy + 294, slotW, 20, Edge.TL, 1, Color.black);
            if (hot)
            {
                Image ribbon = Hu.Img(c, "Ribbon", "unclassified/iap_ribbon", -6, -6, 66, 22.5f);
                Hu.Txt(ribbon.transform, "Text", "HOT", 13, Color.white, true, TextAnchor.MiddleCenter, 0, 0, 66, 22.5f, Edge.TL, 1, Color.black);
            }
        }

        // ------------------------------------------------------------------------------------------------ Tự động

        /// <summary>
        /// Tự động com.g.b.sqa (sqba "Tự động"). Vị trí mọi nhãn đọc lúc chạy (stagewalk.js, 30/11) [Đo Frida], khớp hàm dựng Java
        /// [Đo code]: khung 284,14 500 × 466 (cột rộng 460 = sqa.f2356c ở (20, 44); vùng cuộn cao 348: nút "Bắt đầu" 130 × 40 ở (185, 400)
        /// trong khung, cách 8). Toạ độ dưới đây tính trong vùng cuộn: nhãn chelthm14 0b1b59 cao 16: "Giờ tự động còn" 10, dòng hai 28,
        /// "Chọn quái" 54, danh sách 74…254 (CheckBox 32 ở x 18, đỉnh 90 + 34n), "Kỹ năng" 262, dải 282…352 (com.g.b.sqi 42 × 42; bước và
        /// ô tích bên dưới: CÒN MỞ, đo ảnh), ghi chú 354, bình máu 376 (ô 32 ở x 0, TextField 64 × 36, "%" x 294), "Thứ tự ưu tiên" 422,
        /// lời dẫn 442 (2 dòng, 31), quân 36 trong ô 50 bước 54 (đỉnh 477) và số thứ tự chelthm14 1…7 dưới quân (521), trạng thái 539,
        /// nút 100 / 100 / 110 × 36 ở x 0 / 108 / 216 đỉnh 561, ô "Ưu tiên ăn hàng 4, 5" 603, lời chú x 24 đỉnh 637, ô "HP thấp" 674,
        /// "Chỉ tự dừng" 714, "Nhặt rương" 742, lời chú 762 (31), "Tự nhặt" 797, "Tự sửa" 833, 7 ô sửa đồ x 24 / 103 / 179 / 302 đỉnh 869
        /// + 36n (mờ 0,35 khi tắt "Tự sửa", như Cài đặt). <paramref name="bottom"/>: cuộn xuống cuối.
        /// </summary>
        public void Auto(bool bottom = false)
        {
            HudState s = hud.State;
            const float W = 460, scrollH = 348;
            RectTransform f = Win("Auto", "Tự động", 284, 14, 500, 466);
            RectTransform c = Scroll(f, "Body", 20, 44, W, scrollH, out ScrollRect scroll);
            Text L(string name, string text, float y, float x = 0, float h = 16, bool wrap = false) =>
                wrap ? Hu.Para(c, name, text, 14, NavyA, false, TextAnchor.UpperLeft, x, y, W - x, h)
                     : Hu.Txt(c, name, text, 14, NavyA, false, TextAnchor.UpperLeft, x, y, W - x, h);
            int sec = Mathf.Max(0, s.autoSeconds);
            L("Status", $"Giờ tự động còn: {sec / 3600}:{sec % 3600 / 60:00}:{sec % 60:00}", 10);
            L("Second", s.autoFreeUsed >= 0 ? $"Miễn phí hôm nay: {s.autoFreeUsed} / {s.autoFreeMax} (đặt lại lúc 0:00)"
                : "Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Lượng.", 28);
            L("MobsTitle", "Chọn quái đánh (bản đồ đang đứng):", 54);
            Panel(c, "Mobs", 0, 74, W, 180);
            if (s.autoMobs.Count == 0)
                Hu.Txt(c, "NoMobs", "Bản đồ này không có quái thường.", 14, NavyA, false, TextAnchor.UpperLeft, 18, 90, W - 30, 16);
            for (int i = 0; i < s.autoMobs.Count; i++)
            {
                HudState.AutoMob m = s.autoMobs[i];
                CheckA(c, $"{m.name} (Lv.{m.level})", m.selected, 18, 90 + 34 * i, v => m.selected = v);
            }
            L("SkillTitle", "Kỹ năng tự dùng khi đủ nội lực (chọn 1):", 262);
            Text skillNote = null;
            var boxes = new List<Image>();
            for (int i = 0; i < s.autoSkillIds.Count; i++)
            {
                int k = i, id = s.autoSkillIds[i];
                string sheet = "skills/skill" + Mathf.Clamp(id / 1000, 1, 4);
                Image icon = Hu.Img(c, "Skill " + i, sheet, 52 * i, 282, 42, 42);
                if (Hu.Art != null && Hu.Art.Cell(sheet, 9, id % 1000) is Sprite cell) icon.sprite = cell;
                Image box = Hu.Img(c, "SkillCheck " + i, s.autoSkill == i ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off", 52 * i + 12, 331, 17, 17);
                boxes.Add(box);
                void Pick()
                {
                    s.autoSkill = s.autoSkill == k ? -1 : k;
                    for (int j = 0; j < boxes.Count; j++) Hu.SetSprite(boxes[j], s.autoSkill == j ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off");
                    if (skillNote != null) skillNote.text = SkillNote(s.autoSkill);
                }
                Hu.Click(icon, Pick);
                Hu.Click(box, Pick);
            }
            if (s.autoSkillIds.Count == 0) L("NoSkill", "Chưa học kỹ năng nào.", 292);
            skillNote = L("SkillNote", SkillNote(s.autoSkill), 354);
            CheckA(c, "Dùng bình máu khi HP dưới", s.autoPotion, 0, 376, v => s.autoPotion = v);
            InputField pct = FieldA(c, "Percent", "", 3, 224, 374, 64, 36);
            pct.text = s.autoPotionPct.ToString();
            pct.characterValidation = InputField.CharacterValidation.Integer;
            L("PercentSign", "%", 384, 294, 16);
            L("PieceTitle", "Thứ tự ưu tiên ăn quân:", 422);
            PieceOrder(c, s, W);
            L("StopNote", "Chỉ tự dừng khi hết giờ tự động.", 714);
            L("PickTitle", "Nhặt rương, sửa đồ (miễn phí):", 742);
            L("PickNote", "Tích là có hiệu lực ngay, không cần bấm Bắt đầu và không tốn giờ tự động.", 762, 0, 31, true);
            CheckA(c, "Tự nhặt rương rơi trong tầm", s.autoPickChest, 0, 797, v => s.autoPickChest = v);
            var parts = new List<Image>();
            CheckA(c, "Tự sửa đồ hỏng sau trận", s.autoRepair, 0, 833, v =>
            {
                s.autoRepair = v;
                foreach (Image p in parts) p.color = new Color(1, 1, 1, v ? 1 : 0.35f);
            });
            // com.mh.a.sqo.f6863c: Nón, Áo, Vũ khí, Nhẫn, Cánh, Giày, Dây chuyền; 4 cột. [Đo code + Đo Frida]
            string[] names = { "Nón", "Áo", "Vũ khí", "Nhẫn", "Cánh", "Giày", "Dây chuyền" };
            float[] px = { 24, 103, 179, 302 };
            for (int i = 0; i < names.Length; i++)
            {
                int bit = 1 << i;
                Image b = CheckA(c, names[i], (s.autoRepairMask & bit) != 0, px[i % 4], 869 + 36 * (i / 4),
                    v => s.autoRepairMask = v ? s.autoRepairMask | bit : s.autoRepairMask & ~bit);
                b.color = new Color(1, 1, 1, s.autoRepair ? 1 : 0.35f);
                parts.Add(b);
            }
            ContentHeight(c, 869 + 36 * 2 + 4);
            if (bottom) scroll.verticalNormalizedPosition = 0;

            BtnA(f, s.autoRunning ? "Dừng" : "Bắt đầu", s.autoRunning ? "red" : "blue", 185, 400, 130, 40, () =>
            {
                bool any = false;
                foreach (HudState.AutoMob m in s.autoMobs) any |= m.selected;
                UiKit.Toast(f, any ? "Chưa nối máy chủ" : "Hãy chọn ít nhất một loại quái.");
            });
        }

        static string SkillNote(int skill) =>
            skill < 0 ? "Không dùng kỹ năng (chạm vào một kỹ năng để chọn)." : "Đã chọn: kỹ năng " + (skill + 1);

        /// <summary>com.g.b.sqp [Đo Frida 30/11 stagewalk + Đo code hằng 36/50/4/36]: lời dẫn (2 dòng), hàng quân 36 trong ô 50 bước 54, số
        /// thứ tự dưới mỗi quân, dòng trạng thái, nút "&lt; Trước" / "Sau &gt;" 100 × 36, "Mặc định" 110 × 36 (cách 8), hai ô tích.</summary>
        void PieceOrder(RectTransform c, HudState s, float W)
        {
            Hu.Para(c, "PieceHelp", "Quân xếp trước được ưu tiên ăn trước. Chạm một quân rồi bấm \"< Trước\" / \"Sau >\" để dời.", 14, NavyA, false,
                TextAnchor.UpperLeft, 0, 442, W, 31);
            string[] names = { "Thanh kiếm", "Trái tim", "Âm dương", "Trái đào", "Giọt nước", "Ngôi sao", "Thỏi vàng" };
            int chosen = -1;
            RectTransform row = Hu.Node(c, "Pieces", 0, 477, W, 62);
            Text state = Hu.Txt(c, "PieceState", "", 14, NavyA, false, TextAnchor.UpperLeft, 0, 539, W, 16);
            void Draw()
            {
                ClearA(row);
                for (int i = 0; i < s.autoPieceOrder.Length; i++)
                {
                    int piece = s.autoPieceOrder[i], k = i;
                    if (i == chosen) Hu.Nine(row, "Focus", "ui/x1/row_card_selected", 8, 8, 8, 8, 54 * i + 4, -3, 42, 42);
                    string key = "unclassified/chess_piece_" + piece;
                    Image img = Hu.Img(row, names[piece], key, 54 * i + 7, 0, 36, 36);
                    if (Hu.Art != null && Hu.Art.Cell(key, 7, 0) is Sprite cell) img.sprite = cell;
                    Hu.Click(img, () => { chosen = k; Draw(); });
                    Hu.Txt(row, "N" + i, (i + 1).ToString(), 14, NavyA, false, TextAnchor.UpperCenter, 54 * i, 44, 50, 16);
                }
                bool def = true;
                for (int i = 0; i < s.autoPieceOrder.Length; i++) def &= s.autoPieceOrder[i] == i;
                state.text = chosen >= 0 ? $"Đang chọn: {names[s.autoPieceOrder[chosen]]} (hạng {chosen + 1})."
                    : def ? "Đang dùng thứ tự mặc định." : "Đang dùng thứ tự tự đặt.";
            }
            Draw();
            void Move(int d)
            {
                if (chosen < 0) return;
                int to = chosen + d;
                if (to < 0 || to >= s.autoPieceOrder.Length) return;
                (s.autoPieceOrder[chosen], s.autoPieceOrder[to]) = (s.autoPieceOrder[to], s.autoPieceOrder[chosen]);
                chosen = to;
                Draw();
            }
            BtnA(c, "< Trước", "blue", 0, 561, 100, 36, () => Move(-1));
            BtnA(c, "Sau >", "blue", 108, 561, 100, 36, () => Move(1));
            BtnA(c, "Mặc định", "blue", 216, 561, 110, 36, () => { for (int i = 0; i < s.autoPieceOrder.Length; i++) s.autoPieceOrder[i] = i; chosen = -1; Draw(); });
            CheckA(c, "Ưu tiên ăn hàng 4, 5 (được thêm lượt)", s.autoRows45, 0, 603, v => s.autoRows45 = v);
            Hu.Para(c, "Rows45Note", "Bỏ tích: ăn đúng theo thứ tự trên, hàng 4, 5 chỉ dùng khi hai nước bằng điểm.", 14, NavyA, false,
                TextAnchor.UpperLeft, 24, 637, W - 24, 31);
            CheckA(c, "HP thấp thì ưu tiên ăn tim", s.autoHeartWhenLow, 0, 674, v => s.autoHeartWhenLow = v);
        }

        // ------------------------------------------------------------------------------------------------ Sổ danh hiệu

        /// <summary>Cỡ khung đầu (điểm ảnh) của sheet danh hiệu vfx/battle/9260…9291, đọc từ &lt;id&gt;.fx.bytes (bản ghi đầu: x, y,
        /// w, h big-endian ở byte 12). Khung đầu luôn ở góc trên-trái sheet. [Đo-bin tệp fx]</summary>
        static readonly Dictionary<int, Vector2> TitleArtSize = new Dictionary<int, Vector2>
        {
            {9260, new Vector2(262, 118)}, {9261, new Vector2(206, 106)}, {9262, new Vector2(300, 110)}, {9263, new Vector2(206, 130)},
            {9264, new Vector2(298, 160)}, {9265, new Vector2(280, 158)}, {9266, new Vector2(216, 154)}, {9267, new Vector2(270, 156)},
            {9268, new Vector2(338, 162)}, {9269, new Vector2(302, 164)}, {9270, new Vector2(288, 164)}, {9271, new Vector2(306, 156)},
            {9272, new Vector2(332, 184)}, {9273, new Vector2(316, 176)}, {9274, new Vector2(314, 172)}, {9275, new Vector2(314, 172)},
            {9276, new Vector2(268, 118)}, {9277, new Vector2(254, 116)}, {9278, new Vector2(226, 122)}, {9279, new Vector2(258, 120)},
            {9280, new Vector2(290, 120)}, {9281, new Vector2(248, 122)}, {9282, new Vector2(258, 120)}, {9283, new Vector2(246, 122)},
            {9284, new Vector2(280, 138)}, {9285, new Vector2(260, 136)}, {9286, new Vector2(256, 132)}, {9287, new Vector2(256, 134)},
            {9288, new Vector2(238, 150)}, {9289, new Vector2(244, 154)}, {9290, new Vector2(230, 134)}, {9291, new Vector2(192, 190)},
        };

        static readonly Dictionary<int, Sprite> titleArt = new Dictionary<int, Sprite>();

        /// <summary>Khung đầu của hình danh hiệu <paramref name="graphic"/>, hoặc null nếu chưa có trong HudArt.</summary>
        static Sprite TitleArt(int graphic, out Vector2 size)
        {
            size = TitleArtSize.TryGetValue(graphic, out Vector2 v) ? v : Vector2.zero;
            if (titleArt.TryGetValue(graphic, out Sprite s)) return s;
            Sprite src = Hu.Art != null ? Hu.Art.Get("vfx/battle/" + graphic) : null;
            if (src == null || size == Vector2.zero) return null;
            Rect r = src.rect;
            s = Sprite.Create(src.texture, new Rect(r.x, r.y + r.height - size.y, size.x, size.y), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            titleArt[graphic] = s;
            return s;
        }

        /// <summary>
        /// Menu → Danh hiệu: "Sổ danh hiệu" com.g.r.sqa (sqba). Số đo đọc trên cây scene2d lúc chạy (treewalk.js, đơn vị cửa sổ, cửa sổ thu
        /// 0,9344 quanh góc trên-trái ở stage 207,4; 4,8) [Đo Frida 30/11]: khung 700 × 518; tab com.g.t.sqfj ở y 46, TextButton cao 32,
        /// rộng 116 (138 cho "Sứ quân / Châu"), x 103 / 221 / 361 / 479; danh sách (20, 86) 340 × 400, dòng com.g.r.sqm (50, 106 + 66n)
        /// 280 × 60; cột phải: hình (372, 86) 308 × 72, khung chi tiết (372, 162) 308 × 272, chữ lùi 14. Chữ (lệnh vẽ com.a.sqd, Frida
        /// nativecolors.js): dòng: tên chelthm16 ở (66, 11), trạng thái regular14 ở (66, 33); chi tiết: tên chelthm18 giữa, đỉnh 14; trạng
        /// thái regular14 giữa, đỉnh 42; mô tả regular14 đỉnh 65, dòng cao 20, "Cách lấy" ngay sau. Nút Đeo / Tháo 120 × 40 dưới khung chi
        /// tiết cách 8 (Java hàm dựng sqa: table3 72 + 4 + 272 + 8). Màu: bảng chuỗi sqa (Frida statfields: c 0b1b59, d 26324f, e 5f6b85,
        /// f 1f8a3a, g d06a10).
        /// </summary>
        public void Titles()
        {
            HudState s = hud.State;
            const float sc = 1068f / 1143f;
            RectTransform f = Win("Titles", "Sổ danh hiệu", 207.4f, 4.8f, 700, 518, sc);
            string[] groups = { "Chung", "Sứ quân / Châu", "Sự kiện", "Mùa" };
            float[] tx = { 103.1f, 221, 361, 479 }, tw = { 116, 138, 116, 116 };
            var tabs = new Image[groups.Length];
            Panel(f, "List", 20, 86, 340, 400);
            RectTransform list = Scroll(f, "Rows", 20, 86, 340, 400, out _);
            RectTransform right = Hu.Node(f, "Right", 0, 0, 700, 518);
            int selected = -1;
            var shown = new List<HudState.TitleEntry>();

            void ShowGroup(int g)
            {
                for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == g);
                shown.Clear();
                foreach (HudState.TitleEntry e in s.titles) if (e.group == g) shown.Add(e);
                selected = shown.Count > 0 ? 0 : -1;
                for (int i = 0; i < shown.Count; i++) if (shown[i].itemId == s.titleWorn) selected = i;
                DrawList();
                DrawDetail();
            }

            void DrawList()
            {
                ClearA(list);
                if (shown.Count == 0)
                    TA(list, "Empty", "Chưa có danh hiệu nào trong nhóm này.", 14, StatusInk, false, TextAnchor.MiddleCenter, 0, 189, 340, 22);
                for (int i = 0; i < shown.Count; i++)
                {
                    HudState.TitleEntry e = shown[i];
                    int k = i;
                    Image row = Hu.Nine(list, "Row " + i, i == selected ? "ui/x1/row_card_selected" : "ui/x1/row_card_dim", 8, 8, 8, 8,
                        30, 20 + 66 * i, 280, 60);
                    Hu.Click(row, () => { selected = k; DrawList(); DrawDetail(); }).transition = Selectable.Transition.None;
                    var info = TitleInfo(e);
                    Image icon = ItemIconA(row.transform, "Icon", info.icon, 6, 6, 48);
                    if (!e.owned) icon.color = new Color(0.55f, 0.57f, 0.62f, 1);
                    TA(row.transform, "Name", info.name, 16, e.owned ? DarkInk : MissingInk, false, TextAnchor.UpperLeft, 66, 11, 206, 20);
                    TA(row.transform, "State", TitleState(e, s.titleWorn), 14, TitleColor(e), false, TextAnchor.UpperLeft, 66, 33, 206, 18);
                }
                ContentHeight(list, Mathf.Max(400, 20 + 66 * shown.Count + 6));
            }

            void DrawDetail()
            {
                ClearA(right);
                Panel(right, "Detail", 372, 162, 308, 272);
                if (selected < 0) return;
                HudState.TitleEntry e = shown[selected];
                var info = TitleInfo(e);
                if (TitleArt(info.graphic, out Vector2 size) is Sprite art)
                {
                    Image img = UiKit.Image("Art", right, Color.white, art);
                    img.raycastTarget = false;
                    float aw = size.x * 0.45f, ah = size.y * 0.45f; // com.g.r.sqm.f5075d = 0,45
                    Hu.Put(img.rectTransform, 372 + (308 - aw) / 2, 86 + (72 - ah) / 2, aw, ah);
                }
                TA(right, "Name", info.name, 18, e.owned ? DarkInk : MissingInk, false, TextAnchor.UpperCenter, 386, 176, 272, 22);
                TA(right, "State", TitleState(e, s.titleWorn), 14, TitleColor(e), false, TextAnchor.UpperCenter, 386, 204, 272, 18);
                string body = (string.IsNullOrEmpty(info.desc) ? "" : info.desc + "\n") +
                    "<color=#" + ColorUtility.ToHtmlStringRGB(SourceInk) + ">Cách lấy: " + e.source + "</color>";
                Text desc = Hu.Para(right, "Desc", body, 14, DescInk, false, TextAnchor.UpperLeft, 386, 227, 272, 200);
                desc.lineSpacing = 20f / (14 * 1.16f); // dòng cao 20 (đỉnh 65 → 85 → 105)
                bool worn = e.itemId == s.titleWorn;
                if (e.owned && e.expiresMs >= 0)
                    BtnA(right, worn ? "Tháo" : "Đeo", worn ? "red" : "yellow", 372 + (308 - 120) / 2, 442, 120, 40, () =>
                    {
                        s.titleWorn = worn ? -1 : e.itemId;
                        DrawList();
                        DrawDetail();
                    });
            }

            for (int i = 0; i < groups.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(f, groups[i], i == 0, tx[i], 46, tw[i], 32, () => ShowGroup(k));
            }
            ShowGroup(0);
        }

        /// <summary>Tên, mô tả, hình và icon của danh hiệu: lấy ở mục, thiếu thì tra bảng vật phẩm (ItemArt.Catalog) như game (sqa.b).</summary>
        static (string name, string desc, int graphic, int icon) TitleInfo(HudState.TitleEntry e)
        {
            Games.Core.Items.ItemDef d = string.IsNullOrEmpty(e.name) || string.IsNullOrEmpty(e.desc) || e.graphic < 0 || e.icon < 0
                ? ItemArt.Catalog.Get(e.itemId) : null;
            string name = !string.IsNullOrEmpty(e.name) ? e.name : !string.IsNullOrEmpty(d?.name) ? d.name : "Danh hiệu #" + e.itemId;
            return (name, !string.IsNullOrEmpty(e.desc) ? e.desc : d?.description ?? "", e.graphic >= 0 ? e.graphic : d?.graphic ?? -1,
                e.icon >= 0 ? e.icon : d?.icon ?? -1);
        }

        /// <summary>Icon vật phẩm: HudArt items/i&lt;icon&gt;, không có thì ItemArt.</summary>
        static Image ItemIconA(Transform parent, string name, int icon, float x, float y, float size)
        {
            Image img = Hu.Img(parent, name, "items/i" + icon, x, y, size, size);
            if (img.sprite == null && ItemArt.Icon(icon) is Sprite sp) { img.sprite = sp; img.color = Color.white; }
            return img;
        }

        static string TitleState(HudState.TitleEntry e, int worn)
        {
            if (!e.owned) return "Chưa có";
            string left = ExpiryText(e.expiresMs);
            return e.itemId == worn ? "Đang đeo · " + left : left;
        }

        static Color TitleColor(HudState.TitleEntry e) =>
            !e.owned ? StatusInk : e.expiresMs < 0 ? MissingInk : e.expiresMs > 0 && e.expiresMs < 7L * 86400000 ? ExpireInk : OwnedInk;

        // ------------------------------------------------------------------------------------------------ Nhiệm vụ

        /// <summary>
        /// Nhiệm vụ com.g.e.sqir [Đo Frida 30/11 treewalk.js + nativecolors.js]: khung 233,65 602 × 364; tab com.g.t.sqfj "Chính" /
        /// "Phụ" TextButton 116 × 32 ở (183, 44) / (301, 44); Stack nội dung (20, 76) 562 × 268 (ScrollPane inventory-detail), com.g.t.sqcn
        /// lùi 14 (534 × 240). Chữ com.g.t.sqcn: tên regular18 RED giữa, đỉnh 14; bước regular16 trái x 14, đỉnh 36 + 20n (xong
        /// LIGHT_GRAY, đang làm FOREST, sau BLACK); mô tả regular16 BLACK ngay sau bước cuối, dòng cao 20. Phụ: "Chưa có thông tin nhiệm
        /// vụ." regular16 BLACK. Dữ liệu s2c/39, mở bảng không gửi gói.
        /// </summary>
        public void Quests(int tab = 0)
        {
            HudState s = hud.State;
            RectTransform f = Win("Quests", "Nhiệm vụ", 233, 65, 602, 364);
            var tabs = new Image[2];
            RectTransform page = Hu.Node(f, "Page", 0, 0, 602, 364);
            void Show(int k)
            {
                for (int j = 0; j < 2; j++) SetTab(tabs[j], j == k);
                ClearA(page);
                Panel(page, "Detail", 20, 76, 562, 268);
                if (k == 1 || s.questSteps.Count == 0)
                {
                    TA(page, "Empty", "Chưa có thông tin nhiệm vụ.", 16, Color.black, false, TextAnchor.MiddleCenter, 34, 90, 534, 240);
                    return;
                }
                RectTransform body = Scroll(page, "Body", 20, 76, 562, 268, out _);
                TA(body, "Name", s.questName, 18, RedA, false, TextAnchor.UpperCenter, 14, 14, 534, 22);
                float y = 36;
                for (int i = 0; i < s.questSteps.Count; i++)
                {
                    HudState.QuestStep st = s.questSteps[i];
                    bool done = i < s.questStep, now = i == s.questStep;
                    string count = st.required > 1 ? $" ({(done ? st.required : now ? s.questProgress : 0)}/{st.required})" : "";
                    Color col = now ? GreenA : done ? LightGrayA : Color.black;
                    TA(body, "Step " + i, "- " + st.text + count, 16, col, false, TextAnchor.UpperLeft, 14, y, 534, 20);
                    y += 20;
                }
                Text desc = Hu.Para(body, "Desc", s.questDescription, 16, Color.black, false, TextAnchor.UpperLeft, 14, y, 534, 80);
                desc.lineSpacing = 20f / (16 * 1.16f);
                y += Mathf.Ceil(desc.preferredHeight / Hu.S) + 14;
                ContentHeight(body, Mathf.Max(268, y));
            }
            tabs[0] = Tab(f, "Chính", tab == 0, 183, 44, 116, 32, () => Show(0));
            tabs[1] = Tab(f, "Phụ", tab == 1, 301, 44, 116, 32, () => Show(1));
            Show(tab);
        }

        // ------------------------------------------------------------------------------------------------ Bạn bè

        /// <summary>
        /// Bạn bè com.g.e.sqbe [Đo Frida 30/11 treewalk.js + nativecolors.js]: khung 300,70 468 × 354; ScrollPane "inventory" (20, 44)
        /// 428 × 290, danh sách com.g.t.sqbn lùi 14 (400 × 262). Dòng com.g.a.sqc: tên regular18 0b1b59 ở (24, 14) trong ScrollPane, dòng
        /// hai "Lv n - Đang online" regular16 FOREST ở (24, 36); offline " - Đang offline" LIGHT_GRAY (chuỗi + màu trong com.g.a.sqc.a,
        /// Đo code). Bước dòng 46 (hằng com.g.a.sqc.a = 46 đọc Frida, sqbe.b() nạp 46). Chạm dòng: popup com.g.h.sqbe "Chat với …" / "Xóa"
        /// (hỏi "Xóa … khỏi danh sách bạn bè?", Xóa / Hủy). Chấm online và popup: Còn mở (xem docs). Không gửi gì.
        /// </summary>
        public void Friends()
        {
            HudState s = hud.State;
            const float W = 428, H = 290, RowH = 46;
            RectTransform f = Win("Friends", "Bạn bè", 300, 70, 468, 354);
            Panel(f, "List", 20, 44, W, H);
            RectTransform rows = Scroll(f, "Rows", 20, 44, W, H, out _);
            RectTransform popup = null;
            void Draw()
            {
                ClearA(rows);
                if (s.friends.Count == 0)
                    TA(rows, "Empty", "Chưa có bạn bè.", 16, NavyA, false, TextAnchor.MiddleCenter, 14, 14, 400, 262);
                for (int i = 0; i < s.friends.Count; i++)
                {
                    HudState.Friend fr = s.friends[i];
                    float top = 14 + RowH * i;
                    Image row = Hu.Hit(rows, "Row " + i, 14, top, 400, RowH);
                    TA(rows, "Name " + i, fr.name, 18, NavyA, false, TextAnchor.UpperLeft, 24, top, 340, 22);
                    TA(rows, "Level " + i, "Lv " + fr.level + (fr.online ? " - Đang online" : " - Đang offline"), 16,
                        fr.online ? GreenA : LightGrayA, false, TextAnchor.UpperLeft, 24, top + 22, 340, 20);
                    Hu.Img(rows, "Dot " + i, fr.online ? "unclassified/online" : "unclassified/stat8_offline", 389.5f, top + 15.5f, 13, 13);
                    float rowY = top;
                    Hu.Click(row, () => Popup(fr, rowY)).transition = Selectable.Transition.None;
                }
                ContentHeight(rows, Mathf.Max(H, 28 + RowH * s.friends.Count));
            }
            void Popup(HudState.Friend fr, float rowY)
            {
                if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
                popup = Hu.Node(f, "Popup", 468 - 230, Mathf.Clamp(44 + rowY + 40, 40, 354 - 110), 200, 104);
                Image bg = Hu.Nine(popup, "Panel", "ui/popup_panel", 20, 20, 20, 20, 0, 0, 200, 104);
                bg.raycastTarget = true;
                void Item(string text, float y, Action act)
                {
                    Image it = Hu.Img(popup, text, "ui/popup_item_normal", 8, y, 184, 44);
                    TA(it.transform, "Label", text, 15, DarkInk, false, TextAnchor.MiddleCenter, 0, 0, 184, 44);
                    Hu.Click(it, act);
                }
                Item("Chat với " + fr.name, 8, () => { UnityEngine.Object.Destroy(popup.gameObject); UiKit.Toast(f, "Chưa nối máy chủ"); });
                Item("Xóa", 52, () =>
                {
                    UnityEngine.Object.Destroy(popup.gameObject);
                    UiKit.Confirm(f, "Bạn bè", "Xóa " + fr.name + " khỏi danh sách bạn bè?", () => { s.friends.Remove(fr); Draw(); }, null, "Xóa", "Hủy");
                });
            }
            Draw();
        }

        // ------------------------------------------------------------------------------------------------ Sứ quân

        // Sứ quân com.g.p.sqi: khung 274,16 520 × 462; nội dung (Stack) từ (20, 44) rộng 480. [Đo Frida 30/11 treewalk.js]
        const float ClanL = 24, ClanW = 472;

        /// <summary>
        /// Sứ quân com.g.p.sqi (sqba "Sứ quân") [Đo Frida 30/11 treewalk.js + nativecolors.js, đơn vị trong khung]: khung 274,16
        /// 520 × 462; tab com.g.t.sqfj (ScrollPane 480 × 36 ở (20, 44)) TextButton 116 × 32 ở x 24 / 142 / 260 / 378, y 46; nội dung
        /// Stack (20, 80) 480 × 350. Tài khoản thành viên có 4 tab "Tổng quan", "Hoạt động", "Thành viên", "Nhật ký". Màn chưa vào sứ quân
        /// và các nút của Chủ soái: Còn mở (chưa có tài khoản ở trạng thái đó). Không gửi gì.
        /// </summary>
        public void Clan(int tab = 0)
        {
            HudState s = hud.State;
            RectTransform f = Win("Clan", "Sứ quân", 274, 16, 520, 462);
            if (string.IsNullOrEmpty(s.clanName)) ClanList(f, s);
            else ClanMine(f, s, tab);
        }

        // Màn chưa vào sứ quân: chữ từ bảng chuỗi com.g.p.sqi [Đo code]; chỗ đặt CÒN MỞ (giữ bố cục cũ, chưa có trạng thái này để đọc).
        void ClanList(RectTransform f, HudState s)
        {
            float L = ClanL, W = ClanW;
            FieldA(f, "Search", "Tìm theo tên sứ quân", 20, L, 50, W - 100, 34);
            BtnA(f, "Tìm", "blue", L + W - 92, 50, 92, 34, null);
            Panel(f, "List", 20, 92, 480, 290);
            RectTransform rows = Scroll(f, "Rows", 20, 94, 480, 286, out _);
            if (s.clans.Count == 0)
                TA(rows, "Empty", "Chưa có sứ quân nào.", 16, SlateA, false, TextAnchor.MiddleCenter, 0, 130, W, 22);
            const float RowH = 70;
            for (int i = 0; i < s.clans.Count; i++)
            {
                HudState.Clan c = s.clans[i];
                Image row = Hu.Nine(rows, "Row " + i, "ui/x1/row_card", 8, 8, 8, 8, 4, 8 + RowH * i, W, RowH - 6);
                Hu.Img(row.transform, "Flag", "ui/sq_tag_" + Mathf.Clamp(c.flag, 0, 7), 12, (RowH - 6 - 36) / 2, 29, 36);
                TA(row.transform, "Name", c.name, 18, NavyA, false, TextAnchor.UpperLeft, 52, 5, 260, 22);
                TA(row.transform, "Info", "Cấp " + c.level + ", " + c.members + " / " + c.capacity + " quân", 16, SlateA, false,
                    TextAnchor.UpperLeft, 52, 27, 260, 20);
                TA(row.transform, "Leader", "Chủ soái: " + c.leader, 14, GreyA, false, TextAnchor.UpperLeft, 52, 46, 260, 18);
                if (c.members < c.capacity) BtnA(row.transform, "Xin vào", "blue", W - 100, (RowH - 6 - 34) / 2, 90, 34, null, 16);
            }
            ContentHeight(rows, Mathf.Max(286, RowH * s.clans.Count + 10));
            BtnA(f, "<", "blue", L, 396, 40, 40, null);
            TA(f, "Page", "Trang 1", 16, SlateA, false, TextAnchor.MiddleCenter, L + 44, 396, 80, 40);
            BtnA(f, ">", "blue", L + 128, 396, 40, 40, null);
            BtnA(f, "12 châu", "blue", L + W - 252, 396, 110, 40, null);
            BtnA(f, "Lập sứ quân", "yellow", L + W - 134, 396, 134, 40, null);
        }

        void ClanMine(RectTransform f, HudState s, int tab)
        {
            string[] names = { "Tổng quan", "Hoạt động", "Thành viên", "Nhật ký" };
            var tabs = new Image[names.Length];
            RectTransform page = Hu.Node(f, "Page", 0, 0, 520, 462);
            void Show(int k)
            {
                for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == k);
                ClearA(page);
                switch (k)
                {
                    case 0: ClanOverview(page, s); break;
                    case 1: ClanActivity(page, s); break;
                    case 2: ClanMembers(page, s); break;
                    default: ClanLog(page, s); break;
                }
            }
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(f, names[i], i == tab, 24 + 118 * i, 46, 116, 32, () => Show(k));
            }
            Show(Mathf.Clamp(tab, 0, names.Length - 1));
        }

        /// <summary>Tổng quan [Đo Frida 30/11]: cờ com.g.p.sqa (28, 88) 64 × 80 (sq_banner_n); com.g.p.sqcx (106, 88) 386 × 80: tên
        /// chelthm18 0b1b59 đỉnh 89, "Cấp n, a / b quân" và "Chủ soái: …" regular16 26324f đỉnh 111 / 131; bốn dòng chỉ số đỉnh 176 + 30n,
        /// cao 30: icon com.g.p.sqa (31) 24 × 30, nhãn sqcx (63) 126 rộng regular16 0b1b59, thanh com.g.p.sqat (189) 150 rộng, số sqcx (339)
        /// 150 rộng căn phải regular16 26324f, chữ cách đỉnh dòng 5; cáo thị com.g.p.sqce (24, 306) 472 × 74 (lề 10, 10, 4, 4), chữ regular16
        /// 26324f đỉnh 333; nút "Góp" btn-yellow-bd-16 và "Rời" btn-red-bd-16 124 × 40 ở (131, 384) / (265, 384).</summary>
        static void ClanOverview(RectTransform page, HudState s)
        {
            Hu.Img(page, "Banner", "ui/sq_banner_" + Mathf.Clamp(s.clanFlag, 0, 7), 28, 88, 64, 80);
            TA(page, "Name", s.clanName, 18, NavyA, false, TextAnchor.UpperLeft, 106, 89, 386, 22);
            int count = s.clanMembers.Count;
            TA(page, "Level", "Cấp " + s.clanLevel + ", " + count + " / " + s.clanCapacity + " quân", 16, SlateA, false,
                TextAnchor.UpperLeft, 106, 111, 386, 20);
            string leader = !string.IsNullOrEmpty(s.clanLeader) ? s.clanLeader : count > 0 ? s.clanMembers[0].name : "";
            TA(page, "Leader", "Chủ soái: " + leader, 16, SlateA, false, TextAnchor.UpperLeft, 106, 131, 386, 20);
            (string label, string icon, string value, float ratio, string bar)[] rows =
            {
                ("Thanh thế", "ui/sq_icon_prestige", Dots(s.clanPrestige) + " / " + Dots(s.clanPrestigeNext),
                    s.clanPrestigeNext > 0 ? (float)s.clanPrestige / s.clanPrestigeNext : 0, "ui/x1/bar_prestige"),
                ("Quân lương", "ui/sq_icon_fund", Dots(s.clanFund) + " / " + Dots(s.clanFundMax),
                    s.clanFundMax > 0 ? (float)s.clanFund / s.clanFundMax : 0, "ui/x1/hud_bar_exp"),
                ("Quân công tuần", "ui/sq_icon_merit", s.clanWeekMerit + "  (góp " + s.clanDonated + " / " + s.clanDonateMax + ")", -1, null),
                ("Duy trì / tuần", "unclassified/m-xu", Dots(s.clanUpkeep) + " Xu", -1, null),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float top = 176 + 30 * i;
                Hu.Img(page, rows[i].label + " Icon", rows[i].icon, 31, top + 3, 24, 24);
                TA(page, rows[i].label, rows[i].label, 16, NavyA, false, TextAnchor.UpperLeft, 63, top + 5, 126, 20);
                if (rows[i].bar != null)
                {
                    // Ống và thanh trong com.g.p.sqat (150 × 30): cỡ vẽ 150 × 14 giữa ô là CÒN MỞ (đo ảnh).
                    Hu.Img(page, rows[i].label + " Trough", "ui/x1/hud_bar_trough", 189, top + 8, 150, 14);
                    Image fill = Hu.Img(page, rows[i].label + " Fill", rows[i].bar, 190.5f, top + 9.5f, 147, 11);
                    fill.type = Image.Type.Filled;
                    fill.fillMethod = Image.FillMethod.Horizontal;
                    fill.fillAmount = Mathf.Clamp01(rows[i].ratio);
                }
                TA(page, rows[i].label + " Value", rows[i].value, 16, SlateA, false, TextAnchor.UpperRight, 339, top + 5, 150, 20);
            }
            Hu.Nine(page, "NoticeBox", "ui/x1/row_card", 8, 8, 8, 8, 24, 306, 472, 74);
            TA(page, "Notice", string.IsNullOrEmpty(s.clanNotice) ? "Cáo thị: (chưa có)" : "Cáo thị: " + s.clanNotice, 16, SlateA, false,
                TextAnchor.UpperLeft, 34, 333, 452, 22);
            BtnA(page, "Góp", "yellow", 131, 384, 124, 40, null);
            BtnA(page, "Rời", "red", 265, 384, 124, 40, null);
        }

        /// <summary>Hoạt động [Đo Frida 30/11]: ScrollPane (20, 80) 480 × 350, thẻ com.g.p.sqce rộng 472 ở x 4: Tiễu phỉ / Phỉ tướng / Tranh
        /// hùng đỉnh 6 / 72 / 138 cao 60 (icon com.g.p.sqa 48 ở (14, +6); tên chelthm18 0b1b59 ở (72, +11); dòng phụ regular14 5f6b85 ở
        /// (72, +33); nút "Xem" 90 × 34 ở (376, +13)); thẻ trạng thái đỉnh 206 cao 53 (chelthm16 0b1b59 giữa +8; regular14 5f6b85 giữa
        /// +28); "Mục tiêu tuần" chelthm16 0b1b59 ở (4, 271); mục tiêu đỉnh 297 + 50n cao 46: icon 28 ở (14, +9), tên regular16 26324f ở
        /// (52, +5), "Bạn góp n" regular14 5f6b85 ở (52, +25), bên phải ô 150 ở x 316: "Đã đạt" regular14 1f8a3a hay "a / b" regular14
        /// 26324f căn phải +8, thanh com.g.p.sqat 150 × 14 ở +26.</summary>
        static void ClanActivity(RectTransform page, HudState s)
        {
            RectTransform c = Scroll(page, "Body", 20, 80, 480, 350, out _);
            void Box(string name, float y, float h) => Hu.Nine(c, name, "ui/x1/row_card", 8, 8, 8, 8, 4, y, ClanW, h);
            void Act(string name, string icon, string title, string sub, float y)
            {
                Box(name, y, 60);
                Hu.Img(c, name + " Icon", icon, 14, y + 6, 48, 48);
                TA(c, name + " Title", title, 18, NavyA, false, TextAnchor.UpperLeft, 72, y + 11, 394, 22);
                TA(c, name + " Sub", sub, 14, GreyA, false, TextAnchor.UpperLeft, 72, y + 33, 394, 18);
            }
            Act("Raid", "ui/sq_act_raid", "Tiễu phỉ", $"Còn {s.clanRaidLeft} / {s.clanRaidMax} lượt tuần này", 6);
            Act("Boss", "ui/sq_act_boss", "Phỉ tướng", $"Còn {s.clanBossLeft} / {s.clanBossMax} lượt tuần này", 72);
            Act("War", "ui/sq_tag_" + Mathf.Clamp(s.clanFlag, 0, 7), "Tranh hùng 12 châu", "Công thành Chủ nhật 19:00 đến 21:00", 138);
            BtnA(c, "Xem", "blue", 376, 151, 90, 34, null);
            Box("Status", 206, 53);
            TA(c, "Status Title", "Chưa có lượt nào đang diễn ra", 16, NavyA, false, TextAnchor.UpperCenter, 16, 214, 448, 20);
            TA(c, "Status Sub", "Gặp NPC Quân Sư Trại trong doanh trại để khởi binh (Thống lĩnh trở lên).", 14, GreyA, false,
                TextAnchor.UpperCenter, 16, 234, 448, 18);
            TA(c, "GoalsTitle", "Mục tiêu tuần", 16, NavyA, false, TextAnchor.UpperLeft, 4, 271, 472, 20);
            float y = 297;
            for (int i = 0; i < s.clanGoals.Count; i++, y += 50)
            {
                HudState.ClanGoal g = s.clanGoals[i];
                Box("Goal " + i, y, 46);
                Hu.Img(c, "Goal Icon " + i, "ui/sq_goal_" + Mathf.Clamp(g.icon, 1, 3), 14, y + 9, 28, 28);
                TA(c, "Goal Name " + i, g.name, 16, SlateA, false, TextAnchor.UpperLeft, 52, y + 5, 264, 20);
                TA(c, "Goal Mine " + i, "Bạn góp " + g.mine, 14, GreyA, false, TextAnchor.UpperLeft, 52, y + 25, 264, 18);
                if (g.done) TA(c, "Goal Done " + i, "Đã đạt", 14, GoalDoneInk, false, TextAnchor.UpperRight, 316, y + 8, 150, 18);
                Hu.Img(c, "Goal Trough " + i, "ui/x1/hud_bar_trough", 316, y + 26, 150, 14);
                Image fill = Hu.Img(c, "Goal Fill " + i, "ui/x1/bar_prestige", 317, y + 27, 148, 12);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = Mathf.Clamp01(g.done ? 1 : g.progress);
            }
            ContentHeight(c, Mathf.Max(350, y + 4));
        }

        /// <summary>Thành viên [Đo Frida 30/11]: đầu cột (bảng 480 × 26 ở (20, 82)) chelthm16 0b1b59 đỉnh 85: "Thành viên" trái x 43 (196),
        /// "Cấp" giữa ô (239, 46), "Chức" giữa ô (285, 96), "Quân công" phải ô (381, 92); danh sách com.g.p.sqcb (20, 108) 480 × 266; dòng
        /// com.g.p.sqce (44, 128 + 46n) 432 × 40: chấm online 14 × 15 ở (54, +13), mũ theo chức 20 × 20 ở (74, +10), tên chelthm16 ở
        /// (100, +10) ô 150 (Chủ soái 0b1b59, còn lại d06a10 bảng chuỗi sqcj), cấp / chức regular16 26324f giữa ô (250, 46) / (296, 96),
        /// icon quân công 20 ở (396, +10), số regular16 26324f phải ô (416, 50). Mũ: Chủ soái sq_role_4, Tinh binh sq_role_1 (ảnh p13);
        /// chức khác CÒN MỞ.</summary>
        static void ClanMembers(RectTransform page, HudState s)
        {
            TA(page, "HeadName", "Thành viên", 16, NavyA, false, TextAnchor.UpperLeft, 43, 85, 196, 20);
            TA(page, "HeadLevel", "Cấp", 16, NavyA, false, TextAnchor.UpperCenter, 239, 85, 46, 20);
            TA(page, "HeadRole", "Chức", 16, NavyA, false, TextAnchor.UpperCenter, 285, 85, 96, 20);
            TA(page, "HeadMerit", "Quân công", 16, NavyA, false, TextAnchor.UpperRight, 381, 85, 92, 20);
            Panel(page, "List", 20, 108, 480, 266);
            RectTransform rows = Scroll(page, "Rows", 20, 108, 480, 266, out _);
            for (int i = 0; i < s.clanMembers.Count; i++)
            {
                HudState.ClanMember m = s.clanMembers[i];
                float top = 20 + 46 * i;
                Hu.Nine(rows, "Row " + i, "ui/x1/row_card", 8, 8, 8, 8, 24, top, 432, 40);
                bool leader = m.role == "Chủ soái";
                Hu.Img(rows, "Dot " + i, m.online ? "unclassified/online" : "unclassified/stat8_offline", 34, top + 13, 14, 15);
                Hu.Img(rows, "Role " + i, "ui/sq_role_" + (leader ? 4 : m.role == "Tinh binh" ? 1 : 0), 54, top + 10, 20, 20);
                TA(rows, "Name " + i, m.name, 16, leader ? NavyA : MemberInk, false, TextAnchor.UpperLeft, 80, top + 10, 150, 20);
                TA(rows, "Level " + i, m.level.ToString(), 16, SlateA, false, TextAnchor.UpperCenter, 230, top + 10, 46, 20);
                TA(rows, "RoleName " + i, m.role, 16, SlateA, false, TextAnchor.UpperCenter, 276, top + 10, 96, 20);
                Hu.Img(rows, "MeritIcon " + i, "ui/sq_icon_merit", 376, top + 10, 20, 20);
                TA(rows, "Merit " + i, Dots(m.merit), 16, SlateA, false, TextAnchor.UpperRight, 396, top + 10, 50, 20);
            }
            ContentHeight(rows, Mathf.Max(266, 26 + 46 * s.clanMembers.Count));
        }

        /// <summary>Nhật ký [Đo Frida 30/11]: com.g.p.sqcb (20, 84) 480 × 342; dòng com.g.p.sqce (36, 104 + 53n) 448 × 47 (lề 10, 10, 4, 4):
        /// giờ regular14 5f6b85 ở (+10, +5), nội dung regular16 26324f ở (+10, +22). Trống: "Chưa có nhật ký." (bảng chuỗi).</summary>
        static void ClanLog(RectTransform page, HudState s)
        {
            Panel(page, "List", 20, 84, 480, 342);
            RectTransform rows = Scroll(page, "Rows", 20, 84, 480, 342, out _);
            if (s.clanLogs.Count == 0)
                TA(rows, "Empty", "Chưa có nhật ký.", 16, SlateA, false, TextAnchor.MiddleCenter, 0, 160, 480, 22);
            for (int i = 0; i < s.clanLogs.Count; i++)
            {
                HudState.ClanLog l = s.clanLogs[i];
                float top = 20 + 53 * i;
                Hu.Nine(rows, "Row " + i, "ui/x1/row_card", 8, 8, 8, 8, 16, top, 448, 47);
                TA(rows, "Time " + i, l.time, 14, GreyA, false, TextAnchor.UpperLeft, 26, top + 5, 428, 18);
                TA(rows, "Text " + i, l.text, 16, SlateA, false, TextAnchor.UpperLeft, 26, top + 22, 428, 20);
            }
            ContentHeight(rows, Mathf.Max(342, 26 + 53 * s.clanLogs.Count));
        }

        /// <summary>Dữ liệu giả "đã vào sứ quân" cho mock hud-clan-member, cùng số với ảnh p13 nhưng tên là chỗ giữ chỗ.</summary>
        internal static void DemoClan(HudState s)
        {
            s.clanName = "SuQuanA"; s.clanLevel = 3; s.clanFlag = 0; s.clanCapacity = 30; s.clanLeader = "NguoiChoiA";
            s.clanPrestige = 12692; s.clanPrestigeNext = 9500; s.clanFund = 123011; s.clanFundMax = 150000;
            s.clanWeekMerit = 30; s.clanDonated = 0; s.clanDonateMax = 50; s.clanUpkeep = 15000;
            s.clanNotice = "Tối nay 21:00 đi Bạch Hổ.";
            s.clanRaidLeft = 2; s.clanRaidMax = 2; s.clanBossLeft = 1; s.clanBossMax = 1;
            s.clanMembers.Clear();
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiA", level = 124, role = "Chủ soái", merit = 36, online = true });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiB", level = 134, role = "Tinh binh", merit = 51, online = true });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiC", level = 131, role = "Tinh binh", merit = 36, online = true });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiD", level = 121, role = "Tinh binh", merit = 36 });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiE", level = 102, role = "Tinh binh", merit = 30 });
            s.clanGoals.Clear();
            s.clanGoals.Add(new HudState.ClanGoal { name = "Thắng trận đánh quái", icon = 1, progress = 1, done = true });
            s.clanGoals.Add(new HudState.ClanGoal { name = "Đi bản đồ", icon = 2, progress = 0.4f });
            s.clanLogs.Clear();
            s.clanLogs.Add(new HudState.ClanLog { time = "00:05 30/11", text = "Mục tiêu tuần 2026W48: đạt 3 / 3 mục, Thanh thế +900" });
            s.clanLogs.Add(new HudState.ClanLog { time = "00:05 30/11", text = "Đã trả duy trì tuần này 15.000 Xu" });
            foreach (string n in new[] { "NguoiChoiF", "NguoiChoiE", "NguoiChoiD", "NguoiChoiB" })
                s.clanLogs.Add(new HudState.ClanLog { time = "00:05 30/11", text = n + " được phong Tinh binh" });
        }
    }
}
