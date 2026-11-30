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
        /// Khung kiểu sqba / Dialog draw-bg-dlg-white đặt ở hộp ngoài (<paramref name="left"/>, <paramref name="top"/>,
        /// <paramref name="w"/>, <paramref name="h"/>) đo trên ảnh. Tấm tiêu đề thấy rộng 231 (vẽ 235 × 35, lồi 4 trên mép), nút đóng
        /// 34 × 34 cách mép phải 37, mép trên 0,5. [Đo ảnh p18: khung 284,7…784,3 × 13,9…478,7, tấm 417,1…647,7 × 9,7…44,9, nút
        /// 750…782 × 15,7…47,7] Trả khung (gốc toạ độ = góc trên-trái khung ngoài).
        /// </summary>
        RectTransform Win(string name, string title, float left, float top, float w, float h)
        {
            RectTransform c = Dialog(name, title, left, top, w, h);
            Transform f = c.parent;
            if (f.Find("TitlePlate") is RectTransform plate)
            {
                Hu.Put(plate, (w - 235) / 2, -4, 235, 35);
                if (plate.Find("Title") is RectTransform t) Hu.Put(t, 0, 0, 235, 35);
            }
            if (f.Find("Close") is RectTransform close) Hu.Put(close, w - 37, 0.5f, 34, 34);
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
        static Image CheckA(Transform parent, string label, bool on, float x, float y, Action<bool> changed, float size = 14.5f, float box = 20)
        {
            Image b = Hu.Img(parent, "Check " + label, on ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off", x, y, box, box);
            Text t = string.IsNullOrEmpty(label) ? null
                : Hu.Txt(parent, "CheckLabel " + label, label, size, NavyA, true, TextAnchor.MiddleLeft, x + box + 6, y + box / 2 - 10, 420, 20);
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

        /// <summary>Ô nhập tf-18 (nền input_bg ×1, 9 mảnh) [Suy luận: tf-18 vẽ input_bg].</summary>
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
        /// Suy luận: cách ghép]</summary>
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
        /// Nạp Lượng com.g.g.sqag (lớp nền com.g.g.sqf như Phúc lợi): khung gift_frame 33,8…1030,6 × 42,1…494,4, tấm tiêu đề cam
        /// gift_title_orange 372…703 × 6…59, nút gift_btn_close 1011…1047 × 28…64; nhãn gift_label_gold "Lượng hiện có:" + số + thỏi
        /// vàng, dòng "Lượng được gửi vào hộp thư sau khi thanh toán." căn phải tới 1010; máng gift_trough 60…1008 × 126…475; 6 thẻ
        /// iap_card 141,7 × 329 bước 154,2 từ (77,8; 137,5): tên "Gói n" trên tấm, hình iap_pile_n, số Lượng + thỏi vàng, nút giá
        /// btn_yellow 122 × 43. Không có tab bên phải. [Đo ảnh p16-nap] Hơn 6 gói: thẻ hẹp lại theo bề rộng máng [Suy luận].
        /// Chỉ là giao diện: bấm thẻ không mua (game gọi Google Play). Dữ liệu s2c/1249 (<see cref="HudState.topUpPacks"/>).
        /// </summary>
        public void TopUp()
        {
            HudState s = hud.State;
            RectTransform root = Begin("TopUp", false);
            RectTransform fit = Hu.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = 1068;
            RectTransform w = Hu.Node(fit, "Window", 0, 0, Hu.W0, Hu.H0, Edge.C);
            Image frame = Hu.Nine(w, "Frame", "ui/gift_frame", 40, 40, 40, 40, 33.8f, 42.1f, 996.8f, 452.3f);
            frame.raycastTarget = true;
            Image plate = Hu.Img(w, "TitlePlate", "ui/gift_title_orange", 372, 4, 331, 88.3f);
            Hu.Txt(plate.transform, "Title", "Nạp Lượng", 19, Color.white, true, TextAnchor.MiddleCenter, 0, 17, 331, 34, Edge.TL, 1, Color.black); // chelthmbd18 viền BLACK
            Hu.Click(Hu.Img(w, "Close", "ui/gift_btn_close", 1011, 28, 36, 36), Close);

            Image have = Hu.Img(w, "HaveLabel", "ui/gift_label_gold", 58, 82, 175, 26.5f);
            Hu.Txt(have.transform, "Text", "Lượng hiện có:", 16, NapBrown, true, TextAnchor.MiddleCenter, 0, 0, 175, 26.5f);
            Text value = Hu.Txt(w, "Have", Dots(s.luong), 18, NapNote, true, // chelthm18 82321e [Đo Frida 30/11]
                TextAnchor.MiddleLeft, 247, 85, 200, 26);
            Hu.Img(w, "HaveIcon", "unclassified/m-gold", 247 + WidthA(value) + 3, 89.5f, 26, 16);
            string note = s.topUpPending > 0 ? s.topUpPending + " giao dịch đang xử lý, Lượng sẽ về hộp thư."
                : "Lượng được gửi vào hộp thư sau khi thanh toán.";
            Hu.Txt(w, "Note", note, 16, NapNote, true, TextAnchor.MiddleRight, 510, 85, 500, 26);

            const float tx = 60, ty = 126, tw = 948, th = 349;
            Hu.Nine(w, "Trough", "ui/gift_trough", 24, 24, 24, 24, tx, ty, tw, th);
            if (!s.topUpOpen || s.topUpPacks.Count == 0)
            {
                Hu.Txt(w, "Closed", s.topUpOpen ? "Đang tải danh sách gói..." : "Cửa hàng nạp tạm đóng, vui lòng quay lại sau.", 16,
                    NapBrown, true, TextAnchor.MiddleCenter, tx, ty + th / 2 - 12, tw, 24);
                return;
            }
            int n = s.topUpPacks.Count;
            const float gap = 12.5f, side = 17.8f;
            float cardW = Mathf.Min(141.7f, (tw - 2 * side - (n - 1) * gap) / n);
            float rowW = n * cardW + (n - 1) * gap;
            float left = tx + (tw - rowW) / 2;
            for (int i = 0; i < n; i++) TopUpCard(w, s.topUpPacks[i], i, left + i * (cardW + gap), 137.5f, cardW, 329);
        }

        static void TopUpCard(RectTransform page, HudState.TopUpPack p, int i, float x, float y, float w, float h)
        {
            string key = p.bought ? "unclassified/iap_card_off" : p.hot ? "unclassified/iap_card_hot" : "unclassified/iap_card";
            Image card = Hu.Nine(page, "Card " + i, key, 24, 24, 44, 34, x, y, w, h);
            Hu.Click(card, null); // chỉ giao diện: không mua
            Transform c = card.transform;
            bool hot = p.hot && !p.bought;
            Hu.Txt(c, "Title", p.title, 15, hot ? Color.white : NapPlate, true, TextAnchor.MiddleCenter, 0, 14, w, 22);
            // Hình iap_pile_1…6 (272 × 232 ×2 = 136 × 116 gốc) vẽ gần nguyên cỡ (rộng thẻ − 8), giữa y 98,5 trong thẻ. [Đo ảnh p16]
            float pileW = Mathf.Min(w - 8, 136), pileH = pileW * 116f / 136f;
            Hu.Img(c, "Pile", "unclassified/iap_pile_" + Mathf.Clamp(i + 1, 1, 6), (w - pileW) / 2, 98.5f - pileH / 2, pileW, pileH);
            Text amount = Hu.Txt(c, "Amount", p.luong.ToString(), 18, hot ? Color.white : NapBrown, true, TextAnchor.MiddleLeft, 0, 177, 200, 22);
            float aw = WidthA(amount), gx = (w - (aw + 2 + 26)) / 2;
            Hu.Put(amount.rectTransform, gx, 177, aw + 2, 22);
            Hu.Img(c, "AmountIcon", "unclassified/m-gold", gx + aw + 2, 180, 26, 16);
            if (p.bonus > 0) // [Suy luận: chưa thấy gói có tặng thêm]
            {
                float bw = Mathf.Min(w - 12, 104);
                Image bonus = Hu.Img(c, "Bonus", "unclassified/iap_bonus", (w - bw) / 2, 212, bw, 26);
                Hu.Txt(bonus.transform, "Text", "Tặng thêm " + p.bonus, 13, Color.white, true, TextAnchor.MiddleCenter, 0, 0, bw, 26,
                    Edge.TL, 1, Color.black);
            }
            string price = p.bought ? "Đã mua" : string.IsNullOrEmpty(p.price) ? "Chưa có giá" : p.price;
            float bwid = Mathf.Min(122, w - 18);
            Image btn = Hu.Nine(c, "Price", p.bought ? "ui/x1/btn_gray" : "ui/x1/btn_yellow", 14, 14, 12, 12, (w - bwid) / 2, 270.5f, bwid, 43);
            Hu.Txt(btn.transform, "Text", price, 16, Color.white, true, TextAnchor.MiddleCenter, 0, 0, bwid, 43, Edge.TL, 1, Color.black);
            if (hot)
            {
                Image ribbon = Hu.Img(c, "Ribbon", "unclassified/iap_ribbon", -6, -6, 66, 22.5f);
                Hu.Txt(ribbon.transform, "Text", "HOT", 13, Color.white, true, TextAnchor.MiddleCenter, 0, 0, 66, 22.5f, Edge.TL, 1, Color.black);
            }
        }

        // ------------------------------------------------------------------------------------------------ Tự động

        /// <summary>
        /// Tự động com.g.b.sqa (sqba "Tự động"): khung 284,7…784,3 × 13,9…478,7 [Đo ảnh p18]. Một cột rộng 460 (sqa.f2356c) bắt đầu
        /// ở (20, 44) trong khung, cuộn cao 349, đúng thứ tự và khoảng cách của hàm dựng Java [Đo-bin]; nhãn đậm cỡ 16 màu 0c1c5a, cao
        /// 16 [Đo ảnh]. Hàng: "Giờ tự động còn: H:MM:SS", dòng hai của com.mh.a.sqf ("Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng
        /// Lượng." hay "Miễn phí hôm nay: a / b (đặt lại lúc 0:00)"), "Chọn quái đánh (bản đồ đang đứng):" + danh sách 460 × 180
        /// (trống: "Bản đồ này không có quái thường." ở góc trên-trái), "Kỹ năng tự dùng khi đủ nội lực (chọn 1):" + dải cao 70: icon
        /// 41 bước 52, ô tích 17 dưới mỗi icon [Đo ảnh]; phần dưới (bình máu, thứ tự ăn quân, sửa đồ) theo Java, chưa thấy trên ảnh.
        /// Nút "Bắt đầu" 130 × 38 ở (184,8; 401,4) [Đo ảnh]; đang chạy "Dừng" (btn-red-bd-16). <paramref name="bottom"/>: cuộn xuống cuối.
        /// </summary>
        public void Auto(bool bottom = false)
        {
            HudState s = hud.State;
            const float W = 460, scrollH = 349;
            RectTransform f = Win("Auto", "Tự động", 284.7f, 13.9f, 499.6f, 464.8f);
            RectTransform c = Scroll(f, "Body", 20, 44, W, scrollH, out ScrollRect scroll);
            float y = 0;
            Text Line(string name, string text, float padTop, float h = 16, bool wrap = false, float x = 0)
            {
                y += padTop;
                Text t = wrap ? Hu.Para(c, name, text, 14.5f, NavyA, true, TextAnchor.UpperLeft, x, y, W - x, h)
                    : Hu.Txt(c, name, text, 14.5f, NavyA, true, TextAnchor.MiddleLeft, x, y, W - x, h);
                y += h;
                return t;
            }
            int sec = Mathf.Max(0, s.autoSeconds);
            Line("Status", $"Giờ tự động còn: {sec / 3600}:{sec % 3600 / 60:00}:{sec % 60:00}", 10);
            Line("Second", s.autoFreeUsed >= 0 ? $"Miễn phí hôm nay: {s.autoFreeUsed} / {s.autoFreeMax} (đặt lại lúc 0:00)"
                : "Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Lượng.", 2);
            Line("MobsTitle", "Chọn quái đánh (bản đồ đang đứng):", 10);
            y += 4;
            Panel(c, "Mobs", 0, y, W, 180);
            if (s.autoMobs.Count == 0)
                Hu.Txt(c, "NoMobs", "Bản đồ này không có quái thường.", 14.5f, NavyA, true, TextAnchor.MiddleLeft, 18.5f, y + 20, W - 30, 16);
            for (int i = 0; i < s.autoMobs.Count; i++) // [Suy luận: dòng quái chưa thấy trên ảnh]
            {
                HudState.AutoMob m = s.autoMobs[i];
                CheckA(c, $"{m.name} (Lv.{m.level})", m.selected, 14, y + 12 + 36 * i, v => m.selected = v);
            }
            y += 180;
            Line("SkillTitle", "Kỹ năng tự dùng khi đủ nội lực (chọn 1):", 8);
            y += 4;
            Text skillNote = null;
            var boxes = new List<Image>();
            for (int i = 0; i < s.autoSkillIds.Count; i++)
            {
                int k = i, id = s.autoSkillIds[i];
                string sheet = "skills/skill" + Mathf.Clamp(id / 1000, 1, 4);
                Image icon = Hu.Img(c, "Skill " + i, sheet, 52 * i, y + 0.5f, 41, 41);
                if (Hu.Art != null && Hu.Art.Cell(sheet, 9, id % 1000) is Sprite cell) icon.sprite = cell;
                Image box = Hu.Img(c, "SkillCheck " + i, s.autoSkill == i ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off", 52 * i + 12, y + 49, 17, 17);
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
            if (s.autoSkillIds.Count == 0)
                Hu.Txt(c, "NoSkill", "Chưa học kỹ năng nào.", 16, NavyA, true, TextAnchor.MiddleLeft, 0, y + 10, W, 16);
            y += 70;
            skillNote = Line("SkillNote", SkillNote(s.autoSkill), 2);
            y += 4;
            CheckA(c, "Dùng bình máu khi HP dưới", s.autoPotion, 0, y + 8, v => s.autoPotion = v);
            InputField pct = FieldA(c, "Percent", "", 3, 250, y, 64, 36);
            pct.text = s.autoPotionPct.ToString();
            pct.characterValidation = InputField.CharacterValidation.Integer;
            TA(c, "PercentSign", "%", 16, NavyA, true, TextAnchor.MiddleLeft, 320, y, 30, 36);
            y += 36;
            Line("PieceTitle", "Thứ tự ưu tiên ăn quân:", 12);
            y += 4;
            y = PieceOrder(c, s, y, W);
            Line("StopNote", "Chỉ tự dừng khi hết giờ tự động.", 8);
            Line("PickTitle", "Nhặt rương, sửa đồ (miễn phí):", 12);
            y += 4;
            Line("PickNote", "Tích là có hiệu lực ngay, không cần bấm Bắt đầu và không tốn giờ tự động.", 0, 36, true);
            y += 4;
            CheckA(c, "Tự nhặt rương rơi trong tầm", s.autoPickChest, 0, y + 2, v => s.autoPickChest = v);
            y += 28;
            CheckA(c, "Tự sửa đồ hỏng sau trận", s.autoRepair, 0, y + 2, v => s.autoRepair = v);
            y += 28;
            // com.mh.a.sqo.f6863c: Nón, Áo, Vũ khí, Nhẫn, Cánh, Giày, Dây chuyền; 4 cột vì 460 − 24 ≥ 420. [Đo-bin]
            string[] parts = { "Nón", "Áo", "Vũ khí", "Nhẫn", "Cánh", "Giày", "Dây chuyền" };
            for (int i = 0; i < parts.Length; i++)
            {
                int bit = 1 << i;
                CheckA(c, parts[i], (s.autoRepairMask & bit) != 0, 24 + 108 * (i % 4), y + 2 + 28 * (i / 4),
                    v => s.autoRepairMask = v ? s.autoRepairMask | bit : s.autoRepairMask & ~bit);
            }
            y += 28 * ((parts.Length + 3) / 4) + 6;
            ContentHeight(c, y);
            if (bottom) scroll.verticalNormalizedPosition = 0;

            BtnA(f, s.autoRunning ? "Dừng" : "Bắt đầu", s.autoRunning ? "red" : "blue", 184.8f, 401.4f, 130, 38, () =>
            {
                bool any = false;
                foreach (HudState.AutoMob m in s.autoMobs) any |= m.selected;
                UiKit.Toast(f, any ? "Chưa nối máy chủ" : "Hãy chọn ít nhất một loại quái.");
            });
        }

        static string SkillNote(int skill) =>
            skill < 0 ? "Không dùng kỹ năng (chạm vào một kỹ năng để chọn)." : "Đã chọn: kỹ năng " + (skill + 1);

        /// <summary>com.g.b.sqp: lời dẫn, hàng quân (ô 36, bước 50 [Suy luận: hằng 36/50/4/36]), dòng trạng thái, ba nút, hai ô tích.</summary>
        float PieceOrder(RectTransform c, HudState s, float y, float W)
        {
            Hu.Para(c, "PieceHelp", "Quân xếp trước được ưu tiên ăn trước. Chạm một quân rồi bấm \"< Trước\" / \"Sau >\" để dời.", 16, NavyA, true,
                TextAnchor.UpperLeft, 0, y, W, 36);
            y += 40;
            string[] names = { "Thanh kiếm", "Trái tim", "Âm dương", "Trái đào", "Giọt nước", "Ngôi sao", "Thỏi vàng" };
            int chosen = -1;
            RectTransform row = Hu.Node(c, "Pieces", 0, y, W, 36);
            Text state = null;
            void Draw()
            {
                ClearA(row);
                for (int i = 0; i < s.autoPieceOrder.Length; i++)
                {
                    int piece = s.autoPieceOrder[i], k = i;
                    if (i == chosen) Hu.Nine(row, "Focus", "ui/x1/row_card_selected", 8, 8, 8, 8, 50 * i - 3, -3, 42, 42);
                    string key = "unclassified/chess_piece_" + piece;
                    Image img = Hu.Img(row, names[piece], key, 50 * i, 0, 36, 36);
                    if (Hu.Art != null && Hu.Art.Cell(key, 7, 0) is Sprite cell) img.sprite = cell;
                    Hu.Click(img, () => { chosen = k; Draw(); });
                }
                if (state != null)
                {
                    bool def = true;
                    for (int i = 0; i < s.autoPieceOrder.Length; i++) def &= s.autoPieceOrder[i] == i;
                    state.text = chosen >= 0 ? $"Đang chọn: {names[s.autoPieceOrder[chosen]]} (hạng {chosen + 1})."
                        : def ? "Đang dùng thứ tự mặc định." : "Đang dùng thứ tự tự đặt.";
                }
            }
            y += 36 + 2;
            state = Hu.Txt(c, "PieceState", "", 16, NavyA, true, TextAnchor.MiddleLeft, 0, y, W, 16);
            Draw();
            y += 16 + 6;
            void Move(int d)
            {
                if (chosen < 0) return;
                int to = chosen + d;
                if (to < 0 || to >= s.autoPieceOrder.Length) return;
                (s.autoPieceOrder[chosen], s.autoPieceOrder[to]) = (s.autoPieceOrder[to], s.autoPieceOrder[chosen]);
                chosen = to;
                Draw();
            }
            BtnA(c, "< Trước", "blue", 0, y, 100, 36, () => Move(-1));
            BtnA(c, "Sau >", "blue", 108, y, 100, 36, () => Move(1));
            BtnA(c, "Mặc định", "blue", 216, y, 110, 36, () => { for (int i = 0; i < s.autoPieceOrder.Length; i++) s.autoPieceOrder[i] = i; chosen = -1; Draw(); });
            y += 36 + 6;
            CheckA(c, "Ưu tiên ăn hàng 4, 5 (được thêm lượt)", s.autoRows45, 0, y + 2, v => s.autoRows45 = v);
            y += 26;
            Hu.Para(c, "Rows45Note", "Bỏ tích: ăn đúng theo thứ tự trên, hàng 4, 5 chỉ dùng khi hai nước bằng điểm.", 16, NavyA, true,
                TextAnchor.UpperLeft, 24, y, W - 24, 36);
            y += 38 + 6;
            CheckA(c, "HP thấp thì ưu tiên ăn tim", s.autoHeartWhenLow, 0, y + 2, v => s.autoHeartWhenLow = v);
            return y + 26;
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
        /// Menu → Danh hiệu: "Sổ danh hiệu" com.g.r.sqa (sqba). Khung 208,3…861,6 × 5,6…487,5; tab com.g.t.sqfj "Chung", "Sứ quân /
        /// Châu", "Sự kiện", "Mùa" (bảng chuỗi com.mh.ae.sqe 16–19) cao 29,5 ở y 42,7, rộng 106 / 128 / 107 / 106 (theo chữ), cách
        /// 3,5, giữa khung; danh sách panel_list (17,6; 81,9) 317,6 × 367,6, dòng row_card_dim / row_card_selected (vàng, đang chọn)
        /// 260,6 × 55 bước 61,7 lùi 28,3, icon 46 (tối đi khi chưa có), tên đậm 17, trạng thái 15; bên phải: hình danh hiệu (khung đầu
        /// sheet vfx/battle/&lt;graphic&gt;, ×0,45 = com.g.r.sqm.f5075d) giữa x 490, khung chi tiết panel_list (346,8; 150,4) 288 ×
        /// 252,8 với tên đậm giữa, trạng thái giữa, mô tả, "Cách lấy: …" màu cam; nút "Đeo" (btn-yellow-bd-16) / "Tháo"
        /// (btn-red-bd-16) 120 × 40 dưới khung chi tiết chỉ khi đã có. [Đo ảnh p10 + Đo-bin chuỗi] Chỗ nút: theo Java [Suy luận].
        /// </summary>
        public void Titles()
        {
            HudState s = hud.State;
            RectTransform f = Win("Titles", "Sổ danh hiệu", 208.3f, 5.6f, 653.3f, 482);
            string[] groups = { "Chung", "Sứ quân / Châu", "Sự kiện", "Mùa" };
            float[] tx = { 95.9f, 205.7f, 336.9f, 447.3f }, tw = { 106, 128, 107, 106.4f };
            var tabs = new Image[groups.Length];
            Panel(f, "List", 17.6f, 81.9f, 317.6f, 367.6f);
            RectTransform list = Scroll(f, "Rows", 17.6f, 84, 317.6f, 362, out _);
            RectTransform right = Hu.Node(f, "Right", 0, 0, 653.3f, 482);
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
                    TA(list, "Empty", "Chưa có danh hiệu nào trong nhóm này.", 15, StatusInk, false, TextAnchor.MiddleCenter, 0, 160, 317.6f, 22);
                for (int i = 0; i < shown.Count; i++)
                {
                    HudState.TitleEntry e = shown[i];
                    int k = i;
                    Image row = Hu.Nine(list, "Row " + i, i == selected ? "ui/x1/row_card_selected" : "ui/x1/row_card_dim", 8, 8, 8, 8,
                        28.3f, 14.8f + 61.7f * i, 260.6f, 55);
                    Hu.Click(row, () => { selected = k; DrawList(); DrawDetail(); }).transition = Selectable.Transition.None;
                    var info = TitleInfo(e);
                    Image icon = ItemIconA(row.transform, "Icon", info.icon, 6.8f, 4.6f, 46);
                    if (!e.owned) icon.color = new Color(0.55f, 0.57f, 0.62f, 1);
                    string name = info.name;
                    TA(row.transform, "Name", name, 15.5f, e.owned ? DarkInk : MissingInk, true, TextAnchor.MiddleLeft, 61.4f, 8.9f, 195, 20);
                    TA(row.transform, "State", TitleState(e, s.titleWorn), 13.5f, TitleColor(e), false, TextAnchor.MiddleLeft, 61.4f, 29.9f, 195, 18);
                }
                ContentHeight(list, Mathf.Max(362, 14.8f + 61.7f * shown.Count));
            }

            void DrawDetail()
            {
                ClearA(right);
                Panel(right, "Detail", 346.8f, 150.4f, 288, 252.8f);
                if (selected < 0) return;
                HudState.TitleEntry e = shown[selected];
                var info = TitleInfo(e);
                if (TitleArt(info.graphic, out Vector2 size) is Sprite art)
                {
                    Image img = UiKit.Image("Art", right, Color.white, art);
                    img.raycastTarget = false;
                    float aw = size.x * 0.45f, ah = size.y * 0.45f;
                    Hu.Put(img.rectTransform, 490.2f - aw / 2, 111.9f - ah / 2, aw, ah);
                }
                string name = info.name;
                TA(right, "Name", name, 16, e.owned ? DarkInk : MissingInk, true, TextAnchor.MiddleCenter, 346.8f, 162.3f, 288, 22);
                TA(right, "State", TitleState(e, s.titleWorn), 13.5f, TitleColor(e), false, TextAnchor.MiddleCenter, 346.8f, 188.8f, 288, 19);
                // Mô tả rồi "Cách lấy: …" (cam) trong một khối chữ, dòng cách 14, thêm khoảng 4 trước "Cách lấy" như ảnh p10.
                string body = (string.IsNullOrEmpty(info.desc) ? "" : info.desc + "\n<size=" + Mathf.RoundToInt(4 * Hu.S) + "> </size>\n") +
                    "<color=#" + ColorUtility.ToHtmlStringRGB(SourceInk) + ">Cách lấy: " + e.source + "</color>";
                Text desc = Hu.Para(right, "Desc", body, 13.5f, DescInk, false, TextAnchor.UpperLeft, 358.7f, 212.5f, 250, 180);
                desc.lineSpacing = 0.85f;
                bool worn = e.itemId == s.titleWorn;
                if (e.owned && e.expiresMs >= 0)
                    BtnA(right, worn ? "Tháo" : "Đeo", worn ? "red" : "yellow", 346.8f + (288 - 120) / 2, 411, 120, 40, () =>
                    {
                        s.titleWorn = worn ? -1 : e.itemId;
                        DrawList();
                        DrawDetail();
                    });
            }

            for (int i = 0; i < groups.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(f, groups[i], i == 0, tx[i], 42.7f, tw[i], 29.5f, () => ShowGroup(k));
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
        /// Nhiệm vụ com.g.e.sqir: khung 232,9…833,8 × 61,6…427,6 (cùng nền draw-bg-dlg-white, tiêu đề, nút đóng); tab "Chính" / "Phụ"
        /// 114 × 30,6 ở (183,8 / 301,5; 47,8), giữa khung; khung nội dung panel_list (21,1; 80,1) 560,5 × 266,3. Chính: tên nhiệm vụ
        /// đỏ fd0d0e cỡ 18 giữa (tâm y 104), các bước "- …" cỡ 16 lùi 33,8, tâm y 125,1 + 20 × n: bước xong xám c1c2c3, bước đang làm
        /// xanh 309232 kèm "(tiến độ/cần)", bước sau đen 0d0e0f; rồi mô tả (đen, xuống dòng) ngay sau bước cuối. [Đo ảnh p11] Phụ:
        /// "Chưa có thông tin nhiệm vụ." [Đo 11-panels.md + bảng chuỗi]. Dữ liệu s2c/39, mở bảng không gửi gói.
        /// </summary>
        public void Quests(int tab = 0)
        {
            HudState s = hud.State;
            RectTransform f = Win("Quests", "Nhiệm vụ", 232.9f, 61.6f, 601, 366);
            var tabs = new Image[2];
            RectTransform page = Hu.Node(f, "Page", 0, 0, 601, 366);
            void Show(int k)
            {
                for (int j = 0; j < 2; j++) SetTab(tabs[j], j == k);
                ClearA(page);
                Panel(page, "Detail", 21.1f, 80.1f, 560.5f, 266.3f);
                if (k == 1 || s.questSteps.Count == 0)
                {
                    TA(page, "Empty", "Chưa có thông tin nhiệm vụ.", 16, Color.black, false, TextAnchor.MiddleCenter, 21.1f, 202, 560.5f, 22);
                    return;
                }
                RectTransform body = Scroll(page, "Body", 21.1f, 82, 560.5f, 262, out _);
                const float bx = 12.7f, top = 94 - 82; // gốc vùng cuộn y 82
                TA(body, "Name", s.questName, 18, RedA, false, TextAnchor.MiddleCenter, 0, top, 560.5f, 20);
                float y = 125.1f - 82 - 10;
                for (int i = 0; i < s.questSteps.Count; i++)
                {
                    HudState.QuestStep st = s.questSteps[i];
                    bool done = i < s.questStep, now = i == s.questStep;
                    string count = st.required > 1 ? $" ({(done ? st.required : now ? s.questProgress : 0)}/{st.required})" : "";
                    Color col = now ? GreenA : done ? LightGrayA : Color.black; // com.g.t.sqcn.draw: BLACK [Đo code]; LIGHT_GRAY, FOREST [Đo code giá trị, Đo ảnh chỗ dùng]
                    TA(body, "Step " + i, "- " + st.text + count, 16, col, false, TextAnchor.MiddleLeft, bx, y, 535, 20);
                    y += 20;
                }
                Text desc = Hu.Para(body, "Desc", s.questDescription, 16, Color.black, false, TextAnchor.UpperLeft, bx, y + 1, 522, 60);
                desc.lineSpacing = 0.85f;
                y += 2 + Mathf.Ceil(desc.preferredHeight / Hu.S);
                ContentHeight(body, Mathf.Max(262, y + 6));
            }
            tabs[0] = Tab(f, "Chính", tab == 0, 183.8f, 47.8f, 114, 30.6f, () => Show(0));
            tabs[1] = Tab(f, "Phụ", tab == 1, 301.5f, 47.8f, 114, 30.6f, () => Show(1));
            Show(tab);
        }

        // ------------------------------------------------------------------------------------------------ Bạn bè

        /// <summary>
        /// Bạn bè com.g.e.sqbe: khung 300,9…766,7 × 66,7…421,7, danh sách panel_list (19,7; 47,3) 427,7 × 290 (com.g.t.sqbn trong
        /// ScrollPane "inventory"); mỗi bạn (dòng com.g.a.sqc): tên cỡ 18 màu 0e1e5c lùi 22,2 (tâm y 24,3), dòng hai "Lv n - Đang online"
        /// xanh 2f9131 cỡ 16 (tâm y 46), chấm online 13 ở (389,5; 29,5) trong danh sách; không có nền dòng. [Đo ảnh p12 + Đo-bin chuỗi
        /// com.g.a.sqc: "Lv ", " - Đang online", " - Đang offline"] Dòng cao 60 (com.g.t.sqbn.f5474a) [Suy luận: ảnh chỉ có một bạn];
        /// màu dòng offline và chấm stat8_offline [Suy luận]. Chạm dòng: popup com.g.h.sqbe "Chat với …" / "Xóa" (hỏi "Xóa … khỏi
        /// danh sách bạn bè?", Xóa / Hủy) [Đo-bin chuỗi; Suy luận chỗ vẽ]. Rỗng: "Chưa có bạn bè.". Không gửi gì.
        /// </summary>
        public void Friends()
        {
            HudState s = hud.State;
            const float W = 427.7f, H = 290, RowH = 60;
            RectTransform f = Win("Friends", "Bạn bè", 300.9f, 66.7f, 465.8f, 355);
            Panel(f, "List", 19.7f, 47.3f, W, H);
            RectTransform rows = Scroll(f, "Rows", 19.7f, 47.3f, W, H, out _);
            RectTransform popup = null;
            void Draw()
            {
                ClearA(rows);
                if (s.friends.Count == 0)
                    TA(rows, "Empty", "Chưa có bạn bè.", 16, NavyA, false, TextAnchor.MiddleCenter, 0, H / 2 - 11, W, 22);
                for (int i = 0; i < s.friends.Count; i++)
                {
                    HudState.Friend fr = s.friends[i];
                    Image row = Hu.Hit(rows, "Row " + i, 0, RowH * i, W, RowH);
                    TA(row.transform, "Name", fr.name, 18, NavyA, false, TextAnchor.MiddleLeft, 22.2f, 13.3f, 340, 22);
                    TA(row.transform, "Level", "Lv " + fr.level + (fr.online ? " - Đang online" : " - Đang offline"), 16,
                        fr.online ? GreenA : LightGrayA, false, TextAnchor.MiddleLeft, 22.2f, 36, 340, 20);
                    Hu.Img(row.transform, "Dot", fr.online ? "unclassified/online" : "unclassified/stat8_offline", 389.5f, 29.5f, 13, 13);
                    float rowY = RowH * i;
                    Hu.Click(row, () => Popup(fr, rowY)).transition = Selectable.Transition.None;
                }
                ContentHeight(rows, Mathf.Max(H, RowH * s.friends.Count));
            }
            void Popup(HudState.Friend fr, float rowY)
            {
                if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
                popup = Hu.Node(f, "Popup", 465.8f - 230, Mathf.Clamp(47.3f + rowY + 40, 40, 355 - 110), 200, 104);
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

        // Khung Sứ quân 274,1…792,6 × 12,5…476,5; nội dung lùi 24,9, rộng 470,4. [Đo ảnh p13]
        const float ClanL = 24.9f, ClanW = 470.4f;

        /// <summary>
        /// Sứ quân com.g.p.sqi (sqba "Sứ quân"), khung 274,1…792,6 × 12,5…476,5 [Đo ảnh p13]. Đã vào sứ quân (thành viên): bốn tab
        /// "Tổng quan", "Hoạt động", "Thành viên", "Nhật ký" 113,3 × 30,5 bước 118,2 từ (24,9; 50,3) [Đo ảnh]; tab "Đơn xin" chỉ người
        /// có quyền mới có [Suy luận: không thấy ở tài khoản thành viên]. Chưa vào (s2c/1265 lệnh 0 toàn 0): ô "Tìm theo tên sứ quân"
        /// + "Tìm", danh sách "Xin vào", "&lt;" "Trang n" "&gt;", "12 châu", "Lập sứ quân" [Đo-bin bảng chuỗi; Suy luận chỗ đặt: chưa có
        /// ảnh]. Không gửi gì.
        /// </summary>
        public void Clan(int tab = 0)
        {
            HudState s = hud.State;
            RectTransform f = Win("Clan", "Sứ quân", 274.1f, 12.5f, 518.5f, 464);
            if (string.IsNullOrEmpty(s.clanName)) ClanList(f, s);
            else ClanMine(f, s, tab);
        }

        void ClanList(RectTransform f, HudState s)
        {
            float L = ClanL, W = ClanW;
            FieldA(f, "Search", "Tìm theo tên sứ quân", 20, L, 50, W - 100, 34);
            BtnA(f, "Tìm", "blue", L + W - 92, 50, 92, 34, null);
            Panel(f, "List", L - 4.6f, 92, W + 9.2f, 290);
            RectTransform rows = Scroll(f, "Rows", L - 4.6f, 94, W + 9.2f, 286, out _);
            if (s.clans.Count == 0)
                TA(rows, "Empty", "Chưa có sứ quân nào.", 16, SlateA, false, TextAnchor.MiddleCenter, 0, 130, W, 22);
            const float RowH = 70;
            for (int i = 0; i < s.clans.Count; i++)
            {
                HudState.Clan c = s.clans[i];
                Image row = Hu.Nine(rows, "Row " + i, "ui/x1/row_card", 8, 8, 8, 8, 10, 8 + RowH * i, W - 11, RowH - 6);
                Hu.Img(row.transform, "Flag", "ui/sq_tag_" + Mathf.Clamp(c.flag, 0, 7), 12, (RowH - 6 - 36) / 2, 29, 36);
                TA(row.transform, "Name", c.name, 18, NavyA, true, TextAnchor.MiddleLeft, 52, 5, 260, 20);
                TA(row.transform, "Info", "Cấp " + c.level + ", " + c.members + " / " + c.capacity + " quân", 15, SlateA, false,
                    TextAnchor.MiddleLeft, 52, 27, 260, 16);
                TA(row.transform, "Leader", "Chủ soái: " + c.leader, 15, GreyA, false, TextAnchor.MiddleLeft, 52, 45, 260, 16);
                if (c.members < c.capacity) BtnA(row.transform, "Xin vào", "blue", W - 11 - 100, (RowH - 6 - 32) / 2, 90, 32, null, 16);
            }
            ContentHeight(rows, Mathf.Max(286, RowH * s.clans.Count + 10));
            BtnA(f, "<", "blue", L, 396, 40, 38, null);
            TA(f, "Page", "Trang 1", 16, SlateA, false, TextAnchor.MiddleCenter, L + 44, 396, 80, 38);
            BtnA(f, ">", "blue", L + 128, 396, 40, 38, null);
            BtnA(f, "12 châu", "blue", L + W - 252, 396, 110, 38, null);
            BtnA(f, "Lập sứ quân", "yellow", L + W - 134, 396, 134, 38, null);
        }

        void ClanMine(RectTransform f, HudState s, int tab)
        {
            string[] names = { "Tổng quan", "Hoạt động", "Thành viên", "Nhật ký" };
            var tabs = new Image[names.Length];
            RectTransform page = Hu.Node(f, "Page", 0, 0, 518.5f, 464);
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
                tabs[i] = Tab(f, names[i], i == tab, ClanL + 118.2f * i, 50.3f, 113.3f, 30.5f, () => Show(k));
            }
            Show(Mathf.Clamp(tab, 0, names.Length - 1));
        }

        /// <summary>Tổng quan: cờ sq_banner_n 63 × 79 ở (28,5; 91,9), tên đậm 18, "Cấp n, a / b quân", "Chủ soái: …"; bốn dòng chỉ số
        /// tâm y 194,2 + 30 × n (icon 24, nhãn 17, thanh 150 × 14 ở x 188,7 cho Thanh thế bar_prestige / Quân lương hud_bar_exp, số căn
        /// phải tới 490); ô cáo thị row_card (24,9; 309,5) 470,4 × 73,6; nút "Góp" vàng, "Rời" đỏ 121 × 37,2 ở y 389,2. [Đo ảnh p13]</summary>
        static void ClanOverview(RectTransform page, HudState s)
        {
            Hu.Img(page, "Banner", "ui/sq_banner_" + Mathf.Clamp(s.clanFlag, 0, 7), 28.5f, 91.9f, 63, 79);
            TA(page, "Name", s.clanName, 18, NavyA, true, TextAnchor.MiddleLeft, 105.3f, 91.5f, 380, 22);
            int count = s.clanMembers.Count;
            TA(page, "Level", "Cấp " + s.clanLevel + ", " + count + " / " + s.clanCapacity + " quân", 16, SlateA, false,
                TextAnchor.MiddleLeft, 105.3f, 114.2f, 380, 20);
            string leader = !string.IsNullOrEmpty(s.clanLeader) ? s.clanLeader : count > 0 ? s.clanMembers[0].name : "";
            TA(page, "Leader", "Chủ soái: " + leader, 16, SlateA, false, TextAnchor.MiddleLeft, 105.3f, 134.7f, 380, 20);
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
                float cy = 194.2f + 30 * i;
                Hu.Img(page, rows[i].label + " Icon", rows[i].icon, 31.5f, cy - 12, 24, 24);
                TA(page, rows[i].label, rows[i].label, 16.5f, NavyA, false, TextAnchor.MiddleLeft, 61.9f, cy - 11, 130, 22);
                if (rows[i].bar != null)
                {
                    Hu.Img(page, rows[i].label + " Trough", "ui/x1/hud_bar_trough", 188.7f, cy - 7, 150, 14);
                    Image fill = Hu.Img(page, rows[i].label + " Fill", rows[i].bar, 190.2f, cy - 5.5f, 147, 11);
                    fill.type = Image.Type.Filled;
                    fill.fillMethod = Image.FillMethod.Horizontal;
                    fill.fillAmount = Mathf.Clamp01(rows[i].ratio);
                }
                TA(page, rows[i].label + " Value", rows[i].value, 16, SlateA, false, TextAnchor.MiddleRight, 290, cy - 11, 200, 22);
            }
            Hu.Nine(page, "NoticeBox", "ui/x1/row_card", 8, 8, 8, 8, ClanL, 309.5f, ClanW, 73.6f);
            TA(page, "Notice", string.IsNullOrEmpty(s.clanNotice) ? "Cáo thị: (chưa có)" : "Cáo thị: " + s.clanNotice, 16, SlateA, false,
                TextAnchor.MiddleLeft, 32.9f, 335.5f, 455, 22);
            BtnA(page, "Góp", "yellow", 132.6f, 389.2f, 121, 37.2f, null);
            BtnA(page, "Rời", "red", 266.5f, 389.2f, 121, 37.2f, null);
        }

        /// <summary>Hoạt động (cuộn từ y 90): thẻ row_card 470,4 × 58,2 cho Tiễu phỉ (sq_act_raid), Phỉ tướng (sq_act_boss) "Còn a / b
        /// lượt tuần này", Tranh hùng 12 châu (sq_tag_n, "Công thành Chủ nhật 19:00 đến 21:00", nút "Xem" 87 × 31,5); thẻ trạng thái
        /// "Chưa có lượt nào đang diễn ra"; "Mục tiêu tuần" và các mục tiêu (sq_goal_n, "Bạn góp n", thanh 149,5 × 11, "Đã đạt" xanh).
        /// [Đo ảnh p13-suquan-hoatdong] Bước giữa hai mục tiêu [Suy luận].</summary>
        static void ClanActivity(RectTransform page, HudState s)
        {
            RectTransform c = Scroll(page, "Body", ClanL, 90.3f, ClanW, 342, out _);
            void Box(string name, float y, float h) => Hu.Nine(c, name, "ui/x1/row_card", 8, 8, 8, 8, 0, y, ClanW, h);
            void Act(string name, string icon, string title, string sub, float y)
            {
                Box(name, y, 58.2f);
                Hu.Img(c, name + " Icon", icon, 12, y + 6, 46, 46);
                TA(c, name + " Title", title, 18, NavyA, true, TextAnchor.MiddleLeft, 66.6f, y + 9.5f, 380, 22);
                TA(c, name + " Sub", sub, 15, GreyA, false, TextAnchor.MiddleLeft, 66.6f, y + 32.6f, 390, 18);
            }
            Act("Raid", "ui/sq_act_raid", "Tiễu phỉ", $"Còn {s.clanRaidLeft} / {s.clanRaidMax} lượt tuần này", 0);
            Act("Boss", "ui/sq_act_boss", "Phỉ tướng", $"Còn {s.clanBossLeft} / {s.clanBossMax} lượt tuần này", 66.1f);
            Box("War", 132.2f, 58.2f);
            Hu.Img(c, "War Icon", "ui/sq_tag_" + Mathf.Clamp(s.clanFlag, 0, 7), 22, 132.2f + 15, 22, 28);
            TA(c, "War Title", "Tranh hùng 12 châu", 18, NavyA, true, TextAnchor.MiddleLeft, 66.6f, 132.2f + 9.5f, 300, 22);
            TA(c, "War Sub", "Công thành Chủ nhật 19:00 đến 21:00", 15, GreyA, false, TextAnchor.MiddleLeft, 66.6f, 132.2f + 32.6f, 300, 18);
            BtnA(c, "Xem", "blue", 372, 132.2f + 13, 87, 31.5f, null);
            Box("Status", 200, 51.2f);
            TA(c, "Status Title", "Chưa có lượt nào đang diễn ra", 17, NavyA, true, TextAnchor.MiddleCenter, 0, 200 + 5.6f, ClanW, 22);
            TA(c, "Status Sub", "Gặp NPC Quân Sư Trại trong doanh trại để khởi binh (Thống lĩnh trở lên).", 15, GreyA, false,
                TextAnchor.MiddleCenter, 0, 200 + 27, ClanW, 18);
            TA(c, "GoalsTitle", "Mục tiêu tuần", 17, NavyA, true, TextAnchor.MiddleLeft, -2, 262.9f, 300, 22);
            float y = 290.2f;
            for (int i = 0; i < s.clanGoals.Count; i++, y += 52)
            {
                HudState.ClanGoal g = s.clanGoals[i];
                Box("Goal " + i, y, 46);
                Hu.Img(c, "Goal Icon " + i, "ui/sq_goal_" + Mathf.Clamp(g.icon, 1, 3), 11, y + 10.6f, 24, 24);
                TA(c, "Goal Name " + i, g.name, 17, SlateA, false, TextAnchor.MiddleLeft, 46.6f, y + 4, 260, 22);
                TA(c, "Goal Mine " + i, "Bạn góp " + g.mine, 15, GreyA, false, TextAnchor.MiddleLeft, 46.6f, y + 25, 200, 18);
                if (g.done) TA(c, "Goal Done " + i, "Đã đạt", 15, GoalDoneInk, false, TextAnchor.MiddleRight, 361, y + 7, 100, 18);
                Hu.Img(c, "Goal Trough " + i, "ui/x1/hud_bar_trough", 311, y + 27.6f, 149.5f, 11);
                Image fill = Hu.Img(c, "Goal Fill " + i, "ui/x1/bar_prestige", 312, y + 28.6f, 147.5f, 9);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = Mathf.Clamp01(g.done ? 1 : g.progress);
            }
            ContentHeight(c, Mathf.Max(342, y + 4));
        }

        /// <summary>Thành viên: đầu cột đậm 17 ("Thành viên" trái x 42,6; "Cấp", "Chức", "Quân công" giữa x 261,5 / 333,1 / 433,7; tâm y
        /// 98,1), danh sách panel_list (20,3; 112,5) 479,5 × 264, dòng row_card 431,7 × 39 bước 46,1 lùi 23,9: chấm online 14, mũ
        /// sq_role_n, tên đậm 17 (Chủ soái xanh 0c1c5a, còn lại cam d06b11), cấp, chức, icon quân công + số căn phải. [Đo ảnh]
        /// Mũ theo chức: Chủ soái sq_role_4 (vàng), Tinh binh sq_role_1 (đồng) [Đo ảnh]; chức khác sq_role_0 [Suy luận].</summary>
        static void ClanMembers(RectTransform page, HudState s)
        {
            TA(page, "HeadName", "Thành viên", 17, NavyA, true, TextAnchor.MiddleLeft, 42.6f, 87, 150, 22);
            TA(page, "HeadLevel", "Cấp", 17, NavyA, true, TextAnchor.MiddleCenter, 231.5f, 87, 60, 22);
            TA(page, "HeadRole", "Chức", 17, NavyA, true, TextAnchor.MiddleCenter, 293.1f, 87, 80, 22);
            TA(page, "HeadMerit", "Quân công", 17, NavyA, true, TextAnchor.MiddleCenter, 383.7f, 87, 100, 22);
            Panel(page, "List", 20.3f, 112.5f, 479.5f, 264);
            RectTransform rows = Scroll(page, "Rows", 20.3f, 114, 479.5f, 261, out _);
            for (int i = 0; i < s.clanMembers.Count; i++)
            {
                HudState.ClanMember m = s.clanMembers[i];
                Image row = Hu.Nine(rows, "Row " + i, "ui/x1/row_card", 8, 8, 8, 8, 23.9f, 17.9f + 46.1f * i, 431.7f, 39);
                Transform r = row.transform;
                bool leader = m.role == "Chủ soái";
                Hu.Img(r, "Dot", m.online ? "unclassified/online" : "unclassified/stat8_offline", 9.5f, 12.5f, 14, 14);
                Hu.Img(r, "Role", "ui/sq_role_" + (leader ? 4 : m.role == "Tinh binh" ? 1 : 0), 31.2f, 11, 16, 16);
                TA(r, "Name", m.name, 17, leader ? NavyA : MemberInk, true, TextAnchor.MiddleLeft, 55, 8.5f, 150, 22);
                TA(r, "Level", m.level.ToString(), 16, SlateA, false, TextAnchor.MiddleCenter, 198.4f, 8.5f, 60, 22);
                TA(r, "RoleName", m.role, 16, SlateA, false, TextAnchor.MiddleCenter, 250, 8.5f, 100, 22);
                Hu.Img(r, "MeritIcon", "ui/sq_icon_merit", 353, 10.5f, 18, 18);
                TA(r, "Merit", Dots(m.merit), 16, SlateA, false, TextAnchor.MiddleRight, 362.3f, 8.5f, 60, 22);
            }
            ContentHeight(rows, Mathf.Max(261, 17.9f + 46.1f * s.clanMembers.Count));
        }

        /// <summary>Nhật ký: panel_list (20,3; 88,5) 479,5 × 339,7, mỗi dòng row_card 448 × 46,3 bước 52,8 lùi 14,6: giờ "HH:mm dd/MM"
        /// xám 14, nội dung 16. Trống: "Chưa có nhật ký." [Đo ảnh p13-suquan-nhatky; chữ trống: Đo-bin]</summary>
        static void ClanLog(RectTransform page, HudState s)
        {
            Panel(page, "List", 20.3f, 88.5f, 479.5f, 339.7f);
            RectTransform rows = Scroll(page, "Rows", 20.3f, 90, 479.5f, 336, out _);
            if (s.clanLogs.Count == 0)
                TA(rows, "Empty", "Chưa có nhật ký.", 16, SlateA, false, TextAnchor.MiddleCenter, 0, 150, 479.5f, 22);
            for (int i = 0; i < s.clanLogs.Count; i++)
            {
                HudState.ClanLog l = s.clanLogs[i];
                Image row = Hu.Nine(rows, "Row " + i, "ui/x1/row_card", 8, 8, 8, 8, 14.6f, 17.9f + 52.8f * i, 448, 46.3f);
                TA(row.transform, "Time", l.time, 14, GreyA, false, TextAnchor.MiddleLeft, 10.4f, 4, 300, 18);
                TA(row.transform, "Text", l.text, 16, SlateA, false, TextAnchor.MiddleLeft, 10.4f, 20.6f, 430, 20);
            }
            ContentHeight(rows, Mathf.Max(336, 17.9f + 52.8f * s.clanLogs.Count));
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
