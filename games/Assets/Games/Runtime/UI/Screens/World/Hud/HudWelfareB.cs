using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Các tab Phúc lợi ngoài Điểm danh (com.g.g.sqc, mảng tab sqab: 0 Online com.g.g.sqv, 1 Tri ân sqae, 2 Mua chung sqs,
    /// 3 Điểm danh sql, 4 Giftcode sqn, 5 Nạp đầu = null → hộp riêng com.g.g.sqb "Quà Nạp Đầu"). Chữ từ bảng chuỗi từng lớp
    /// [Đo-bin]; chỗ đặt đo trên ảnh máy 30/11 (captures/ui2-2026-11-30/p08-wel-*.png, máy 2400 × 1080 lỗ camera bên phải:
    /// đơn vị stage = px × 500 / 1080) [Đo ảnh, ±1]. Toạ độ trong code là toạ độ của trang Phúc lợi (= stage − (18, 9)).
    /// Dữ liệu: s2c/1236 (mốc) + s2c/1239 (trạng thái 0 chưa đủ / 1 nhận được / 2 đã nhận) theo khoá LEVEL_UP, ONLINE_DAILY,
    /// RECHARGE_TOTAL, SPEND_TOTAL, FIRST_CHARGE (18-players-checkin.md). Nút không gửi gì.
    /// </summary>
    sealed partial class HudWindows
    {
        // Bảng màu com.g.g.sqd (clinit 1292: 12 lần sqd.a(r, g, b), theo thứ tự khai báo f3807a…f3818l) [Đo code]:
        // a 5c2e16, b 82321e, c 826450, d fff4d6, e 5c2800, f 4a2c18, g ffd640, h 96281e, i 6e503c, j 96877d, k 6e320a, l ffffff.
        // Java xác nhận a, c: ô Giftcode TextField fontColor = sqd.f3807a, messageFontColor = sqd.f3809c. Chỗ dùng các màu khác gán theo
        // ảnh p07/p08 (mỗi màu đo trên ảnh khớp đúng một màu trong bảng).
        static readonly Color GiftInk = Hu.Hex(0x5c2e16), GiftAccent = Hu.Hex(0x82321e), GiftMuted = Hu.Hex(0x826450),
            GiftCream = Hu.Hex(0xfff4d6), GiftDark = Hu.Hex(0x5c2800), GiftCardInk = Hu.Hex(0x4a2c18), GiftYellow = Hu.Hex(0xffd640),
            GiftRed = Hu.Hex(0x96281e), GiftBrown = Hu.Hex(0x6e503c), GiftGray = Hu.Hex(0x96877d), GiftRust = Hu.Hex(0x6e320a);

        /// <summary>
        /// Tiêu đề tấm theo tab ("Quà Online", "Quà Tri Ân", "Quà Mua Chung", "Điểm Danh", "Giftcode" [Đo-bin + Đo ảnh]); đổi luôn ảnh
        /// tấm: Online gift_title_orange, các tab khác gift_title_plum (ảnh p07, p08). <paramref name="plateHost"/> là cha của chữ tiêu đề.
        /// </summary>
        static string WelfareTitle(int tab, string[] names, Transform plateHost = null)
        {
            if (plateHost != null && plateHost.GetComponent<Image>() is Image plate)
                Hu.SetSprite(plate, tab == 0 ? "ui/gift_title_orange" : "ui/gift_title_plum");
            return tab switch
            {
                0 => "Quà Online",
                1 => "Quà Tri Ân",
                2 => "Quà Mua Chung",
                3 => "Điểm Danh",
                5 => "Quà Nạp Đầu",
                _ => names[tab],
            };
        }

        /// <summary>
        /// Chữ tab cột phải của Phúc lợi: tab thường chelthmsd14 trắng có bóng đen 75 % (sqb.v), tab đang chọn chelthm14 sqd.k 6e320a,
        /// không viền, không bóng. Tiêu đề tấm: chelthmbd18 trắng viền đen. [Đo Frida b6-*]
        /// </summary>
        static void WelfareTabLabel(Image tab, bool active)
        {
            Text t = tab.transform.Find("Label")?.GetComponent<Text>();
            if (t == null) return;
            t.color = active ? GiftRust : Color.white;
            foreach (Shadow sh in t.GetComponents<Shadow>()) UnityEngine.Object.DestroyImmediate(sh);
            if (!active)
            {
                var shadow = t.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0, 0, 0, 0.75f);
                shadow.effectDistance = new Vector2(1 * Hu.S, -1 * Hu.S);
            }
        }

        /// <summary>Dựng tab Phúc lợi <paramref name="tab"/> (khác 3) vào trang. Tab 5 mở hộp "Quà Nạp Đầu" riêng (ảnh p08-wel-napdau).</summary>
        void WelfareTab(int tab, RectTransform page, HudState s, int level)
        {
            switch (tab)
            {
                case 0: WelfareOnline(page, s, level); break;
                case 1: WelfareThanks(page, s); break;
                case 2: WelfareGroupBuy(page, s); break;
                case 4: WelfareGiftcode(page, s); break;
                case 5: FirstCharge(); break;
            }
        }

        /// <summary>Nút ảnh 9 mảnh (btn_yellow / btn_red / btn_plum, CDN ×2), chữ trắng viền; <paramref name="dim"/> tô tối 50 % như
        /// nút "Nhận quà" khi không còn mốc nhận được (ảnh p08: nâu = btn_red × 0,5, tím = btn_plum × 0,5). [Đo ảnh]</summary>
        static Button GiftBtn(Transform parent, string label, string key, bool dim, float x, float y, float w, float h, Action click)
        {
            Image bg = Hu.Nine(parent, label, key, 24, 24, 20, 20, x, y, w, h);
            if (dim) bg.color = new Color(0.5f, 0.5f, 0.5f, 1);
            // Chữ nút: chelthmbd16 trắng viền đen ("Nhận quà", "Xác nhận", "Mở khoá", "Nạp", "Điểm danh"). [Đo Frida b6-*]
            Hu.Txt(bg.transform, "Label", label, 16, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL, 1, Color.black);
            return Hu.Click(bg, click);
        }

        static Button GiftBtn(Transform parent, string label, bool enabled, float x, float y, float w, float h, Action click) =>
            GiftBtn(parent, label, "ui/btn_yellow", !enabled, x, y, w, h, click);

        /// <summary>Số lượng gọn như ô quà của game: &lt; 10.000 viết đủ ("3000"), từ 10.000 "10K", từ 1.000.000 "1.5Tr" / "1Tr".
        /// [Đo Frida b6-trian: "1.5Tr", "1Tr"]</summary>
        static string ShortQty(int q) =>
            q >= 1000000 ? (q / 1000000f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "Tr"
            : q >= 10000 ? (q / 1000) + "K" : q.ToString();

        /// <summary>Ô quà 47 × 47: nền row_card, hình, ổ khoá lock2 góc trên-trái, số lượng góc dưới-phải; <paramref name="dim"/> tô tối
        /// (thẻ đã nhận hay gói chưa mở khoá, ảnh p08-wel-online/muachung). [Đo ảnh]</summary>
        static void GiftCell(Transform parent, string name, HudState.Reward r, bool dim, float x, float y, float size = 47)
        {
            Image cell = Card(parent, name, "ui/x1/row_card", x, y, size, size);
            Image icon = null;
            if (r.icon >= 0) icon = Hu.Img(cell.transform, "Icon", "items/i" + r.icon, size * 0.08f, size * 0.08f, size * 0.84f, size * 0.84f);
            else Hu.Para(cell.transform, "Name", r.name, 10, Muted, false, TextAnchor.MiddleCenter, 2, 2, size - 4, size - 4);
            if (dim)
            {
                cell.color = Hu.Hex(0x50607a);
                if (icon != null) icon.color = new Color(0.55f, 0.55f, 0.55f, 1);
            }
            // Game ghi cả số 1 (ảnh p08: "1" ở góc ô). [Đo ảnh]
            // Số lượng chelthmbd14 trắng; ô tối (thẻ đã nhận / gói khoá) vẽ 737373. [Đo Frida b6-online, b6-muachung]
            Hu.Txt(cell.transform, "Qty", ShortQty(r.quantity), 14, dim ? Hu.Hex(0x737373) : Color.white, true, TextAnchor.LowerRight, 0, 0,
                size - 2, size, Edge.TL, 1, Color.black);
            if (r.locked) Hu.Img(cell.transform, "Lock", "unclassified/lock2", 2, 1, 10, 12);
        }

        /// <summary>
        /// Thẻ mốc: gift_card_done (đã nhận, dấu tích) / gift_card_on (nhận được) / gift_card_off (chưa đủ) / gift_card_lock (gói chưa
        /// mở khoá); nhãn trên tấm đầu thẻ ở 12 % chiều cao; ô quà 47 cách nhau 52, hai ô một hàng, đầu hàng ở <paramref name="cellTop"/>.
        /// [Đo ảnh p08]
        /// </summary>
        static Image GiftCard(Transform parent, string name, HudState.Milestone m, string label, bool locked, float x, float y, float w, float h,
            float cellTop, bool goldLabel = false)
        {
            string key = locked ? "ui/gift_card_lock" : m.state == 2 ? "ui/gift_card_done" : m.state == 1 ? "ui/gift_card_on" : "ui/gift_card_off";
            Image card = Hu.Img(parent, name, key, x, y, w, h);
            float ly = h * 0.122f;
            // Nhãn thẻ chelthm16: thẻ nhận được (gift_card_on) sqd.e 5c2800, thẻ khác sqd.f 4a2c18 ("30'" và "60'" ở b6-online). [Đo Frida]
            Color labelInk = !locked && m.state == 1 ? GiftDark : GiftCardInk;
            if (goldLabel)
            {
                // "40 [thỏi vàng]": số rồi hình m-gold (ảnh p08-wel-trian).
                Hu.Txt(card.transform, "Label", label, 16, labelInk, true, TextAnchor.MiddleRight, 0, ly - 11, w / 2 + 6, 22);
                Hu.Img(card.transform, "Gold", "unclassified/m-gold", w / 2 + 8, ly - 8, 17, 16);
            }
            else Hu.Txt(card.transform, "Label", label, 16, labelInk, true, TextAnchor.MiddleCenter, 0, ly - 11, w, 22);
            bool dim = locked || m.state == 2;
            int n = m.rewards.Count;
            for (int i = 0; i < n; i++)
            {
                int row = i / 2, inRow = Mathf.Min(2, n - row * 2);
                float cx = (w - (inRow * 52 - 5)) / 2 + 52 * (i % 2);
                GiftCell(card.transform, "Reward " + i, m.rewards[i], dim, cx, cellTop + 52 * row);
            }
            if (!string.IsNullOrEmpty(m.note))
            {
                // Hộp xám dưới quà: rộng 87 % thẻ, cao 40, chữ trắng đậm hai dòng (ảnh p08-wel-trian). [Đo ảnh]
                float bw = w * 0.865f, by = cellTop + 52 * ((n + 1) / 2) + 6;
                Image box = UiKit.Image("Note", card.transform, new Color(0.57f, 0.52f, 0.46f, 0.92f));
                box.raycastTarget = false;
                Hu.Put(box.rectTransform, (w - bw) / 2, by, bw, 40);
                Hu.Para(box.transform, "Text", m.note, 14, Color.white, true, TextAnchor.MiddleCenter, 0, 0, bw, 40);
            }
            return card;
        }

        /// <summary>Vùng cuộn dọc của trang (dưới tấm tiêu đề): trang (0, 46, 922, 428). Trả nội dung; toạ độ con = toạ độ trang − 46.</summary>
        static RectTransform WelfareScroll(RectTransform page, float height)
        {
            RectTransform content = Scroll(page, "Scroll", 0, 46, 922, 428, out _);
            ContentHeight(content, Mathf.Max(428, height));
            return content;
        }

        /// <summary>Máng gift_trough chứa một hàng thẻ cuộn ngang (Tri ân có 7 thẻ dài hơn máng). Trả nội dung hàng.</summary>
        static RectTransform CardRow(Transform parent, string name, float x, float y, float w, float h, float contentW)
        {
            Hu.Nine(parent, name + " Bg", "ui/gift_trough", 24, 24, 24, 24, x, y, w, h);
            RectTransform view = Hu.Node(parent, name, x + 6, y, w - 12, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(Mathf.Max(w - 12, contentW) * Hu.S, h * Hu.S);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = contentW > w - 12;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        /// <summary>
        /// Cuộn hàng thẻ để thấy thẻ đầu tiên chưa nhận (hết thẻ chưa nhận thì cuộn tới cuối): ảnh p08-wel-online có 7 mốc đã nhận và
        /// hàng cuộn sát phải (thẻ cuối cách mép 9, thẻ đầu bị che). Quy tắc cuộn: [Còn mở] (log nativecolors b6-online: thẻ "Lv.21" ở x 61, không cuộn hết).
        /// </summary>
        static void FocusRow(RectTransform row, List<HudState.Milestone> list, float x0, float step, float cardW, float viewW = 877)
        {
            if (list.Count == 0) return;
            int idx = list.FindIndex(m => m.state != 2);
            if (idx < 0) idx = list.Count - 1;
            float contentW = row.sizeDelta.x / Hu.S;
            float offset = Mathf.Clamp(x0 + step * idx + cardW + 3 - viewW, 0, Mathf.Max(0, contentW - viewW));
            row.anchoredPosition = new Vector2(-offset * Hu.S, 0);
        }

        /// <summary>
        /// Hàng đầu một phần: tấm nhãn gift_label_gold / gift_label_plum 161 × 30 ở x 26,4, chữ tiến độ ở x 203 (nâu đỏ đậm 17), nút
        /// "Nhận quà" 140,5 × 35 ở x 762,6. [Đo ảnh p08-wel-online/trian]
        /// </summary>
        static void SectionHeader(Transform parent, string name, string label, bool plum, string progress, string extra, string btnKey,
            bool claimable, float y, bool goldIcon = false)
        {
            Image plate = Hu.Img(parent, name + " Label", plum ? "ui/gift_label_plum" : "ui/gift_label_gold", 26.4f, y, 161, 30);
            // Chữ nhãn chelthm16: nhãn vàng sqd.a 5c2e16, nhãn tím sqd.d fff4d6, không viền. [Đo Frida b6-online]
            Hu.Txt(plate.transform, "Text", label, 16, plum ? GiftCream : GiftInk, true, TextAnchor.MiddleCenter, 0, 0, 161, 30);
            Text p = Hu.Txt(parent, name + " Progress", progress, 16, GiftAccent, true, TextAnchor.MiddleLeft, 203, y, 400, 30);
            float px = 203 + p.preferredWidth / Hu.S;
            if (goldIcon) { Hu.Img(parent, name + " Gold", "unclassified/m-gold", px + 3, y + 6, 20, 18); px += 26; }
            if (!string.IsNullOrEmpty(extra))
                Hu.Txt(parent, name + " Extra", extra, 16, GiftRed, true, TextAnchor.MiddleLeft, px + 16, y, 300, 30);
            Transform host = parent;
            GiftBtn(parent, "Nhận quà", btnKey, !claimable, 762.6f, y - 2.5f, 140.5f, 35,
                () => UiKit.Toast(host, claimable ? Offline : "Chưa có mốc nào nhận được."));
        }

        /// <summary>
        /// 10 ô "Có thể nhận được" của tab Điểm danh: quà ngày CHECKIN_MONTHLY (s2c/1236, chỉ số 0…9), mỗi ô GiftCell 47 ở chỗ cũ của
        /// HudPanels.Checkin (bước 55,6, hai hàng y 152 / 244); ảnh p07 có hình, ổ khoá và số lượng. Ô quà hôm nay (khi đã điểm danh,
        /// <see cref="HudState.checkinRewardIndex"/>) đóng khung. [Đo ảnh p07; dữ liệu 18-players-checkin.md]
        /// </summary>
        static void CheckinCells(RectTransform page, HudState s)
        {
            for (int i = 0; i < 10; i++)
            {
                float x = 414.5f + 55.6f * (i % 5), y = 152 + 92 * (i / 5);
                if (i < s.checkinRewards.Count) GiftCell(page, "Reward " + i, s.checkinRewards[i], false, x, y, 46);
                else Card(page, "Reward " + i, "ui/x1/row_card", x, y, 46, 46);
                if (i == s.checkinRewardIndex) Hu.Nine(page, "Today " + i, "ui/x1/slot_frame_gold", 6, 6, 6, 6, x - 2, y - 2, 50, 50);
            }
        }

        /// <summary>
        /// Trang Điểm danh cuộn dọc như game (com.g.g.sql vẽ trong ScrollPane của khung sqf): vùng nhìn (0, 46, 922, 428) của trang; trả nút
        /// "Inner" có toạ độ bằng toạ độ trang để code cũ của Checkin giữ nguyên số. Cao nội dung 1100: chữ thấp nhất ("Đã điểm danh n /
        /// N ngày") ở toạ độ trang 1074. [Đo Frida b6-welfare: toạ độ vẽ trong nội dung, trang = (x + 18,5; 1099 − y)]
        /// </summary>
        static RectTransform CheckinScroll(RectTransform page)
        {
            const float height = 1100;
            RectTransform content = Scroll(page, "Scroll", 0, 46, 922, 428, out _);
            ContentHeight(content, height - 46);
            return Hu.Node(content, "Inner", 0, -46, 922, height);
        }

        /// <summary>
        /// Lịch tháng và mốc tháng của Điểm danh, chữ đặt đúng toạ độ Frida đọc lúc chạy (nativecolors b6-welfare, đổi sang toạ độ trang
        /// x + 18,5, 1099 − y): "Tháng m / yyyy" chelthm16 sqd.a tâm (464,5; 643); thứ "T2"…"CN" chelthm14 sqd.i tâm x 284,5 + 60·k, y 684;
        /// số ngày chelthm14 canh trái x 263,5 + 60·cột, y 711 + 60·hàng (ngày đã điểm danh và hôm nay sqd.a, ngày khác sqd.j); "Đã điểm danh
        /// n / N ngày" chelthm14 sqd.a canh trái (257,5; 1074); mốc tháng: "n / 28 ngày" chelthmbd14 trắng tâm (466,5; 554), "7 / 14 / 21 / 28
        /// ngày" chelthm14 sqd.i tâm x 257,5 / 466,5 / 675,5 / 862,5, y 584. [Đo Frida] Ô lịch, thanh mốc và quà mốc: chưa đọc được, chưa vẽ.
        /// </summary>
        static void CheckinCalendar(RectTransform page, HudState s)
        {
            void At(string name, string text, float size, Color color, bool bold, TextAnchor align, float x, float y, float outline = 0)
            {
                float w = 300, left = align == TextAnchor.MiddleLeft ? x : align == TextAnchor.MiddleRight ? x - w : x - w / 2;
                Hu.Txt(page, name, text, size, color, bold, align, left, y - 10, w, 20, Edge.TL, outline, Color.black);
            }
            At("MonthTitle", $"Tháng {s.checkinMonth} / {s.checkinYear}", 16, GiftInk, true, TextAnchor.MiddleCenter, 464.5f, 643);
            string[] week = { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };
            for (int k = 0; k < 7; k++) At("Week " + k, week[k], 14, GiftBrown, true, TextAnchor.MiddleCenter, 284.5f + 60 * k, 684);
            int first = ((int)new DateTime(s.checkinYear, s.checkinMonth, 1).DayOfWeek + 6) % 7; // 0 = thứ Hai
            int done = 0;
            for (int d = 1; d <= s.checkinDaysInMonth; d++)
            {
                int cell = first + d - 1, col = cell % 7, row = cell / 7;
                bool checkedDay = (s.checkinMask & (1 << (d - 1))) != 0;
                if (checkedDay) done++;
                bool bright = checkedDay || d == s.checkinDay;
                At("Day " + d, d.ToString(), 14, bright ? GiftInk : GiftGray, true, TextAnchor.MiddleLeft, 263.5f + 60 * col, 711 + 60 * row);
            }
            At("Summary", $"Đã điểm danh {done} / {s.checkinDaysInMonth} ngày", 14, GiftInk, true, TextAnchor.MiddleLeft, 257.5f, 1074);
            At("MonthBar", $"{done} / 28 ngày", 14, Color.white, true, TextAnchor.MiddleCenter, 466.5f, 554, 1);
            float[] mx = { 257.5f, 466.5f, 675.5f, 862.5f };
            for (int i = 0; i < 4; i++) At("Mark " + i, (7 * (i + 1)) + " ngày", 14, GiftBrown, true, TextAnchor.MiddleCenter, mx[i], 584);
        }

        // ---------------------------------------------------------------- Online (com.g.g.sqv: LEVEL_UP + ONLINE_DAILY)

        /// <summary>
        /// Tab Online (ảnh p08-wel-online): "Quà thăng cấp:" (nhãn vàng, "Cấp hiện tại: N", nút btn_red) + hàng thẻ 141 × 196 bước 150,
        /// nhãn "Lv.N"; "Quà online:" (nhãn tím, "Hôm nay đã online N phút", nút btn_plum) + thẻ 124 × 172 bước 134, nhãn "N'". Mỗi
        /// nút "Nhận quà" nhận mọi mốc đủ điều kiện (c2s/1233 i64 sự kiện 65 / 21). [Đo ảnh; chữ Đo-bin sqv]
        /// </summary>
        static void WelfareOnline(RectTransform page, HudState s, int level)
        {
            RectTransform c = WelfareScroll(page, 561);
            SectionHeader(c, "LevelUp", "Quà thăng cấp:", false, "Cấp hiện tại: " + level, null, "ui/btn_red",
                s.levelUpMilestones.Exists(m => m.state == 1), 28);
            RectTransform row = CardRow(c, "LevelUpCards", 19.8f, 64.4f, 889, 214, 18 + 150 * s.levelUpMilestones.Count);
            for (int i = 0; i < s.levelUpMilestones.Count; i++)
            {
                HudState.Milestone m = s.levelUpMilestones[i];
                GiftCard(row, "Card " + i, m, "Lv." + m.need, false, 3 + 150 * i, 8.4f, 141, 196, 89);
            }
            FocusRow(row, s.levelUpMilestones, 3, 150, 141);
            SectionHeader(c, "Online", "Quà online:", true, "Hôm nay đã online " + s.onlineMinutes + " phút", null, "ui/btn_plum",
                s.onlineMilestones.Exists(m => m.state == 1), 300.6f);
            row = CardRow(c, "OnlineCards", 19.8f, 336.7f, 889, 214, 18 + 134 * s.onlineMilestones.Count);
            for (int i = 0; i < s.onlineMilestones.Count; i++)
            {
                HudState.Milestone m = s.onlineMilestones[i];
                GiftCard(row, "Card " + i, m, m.need + "'", false, 3.4f + 134 * i, 9.3f, 124, 172, 78);
            }
            FocusRow(row, s.onlineMilestones, 3.4f, 134, 124);
            // "n / N phút" chelthmbd14 trắng viền đen, tâm ở toạ độ Frida (718; 110) của nội dung sqv = trang (736; 477), N = mốc lớn nhất.
            // [Đo Frida b6-online] Thanh tiến độ phía sau (sqd.a(batch, q, r, s, …) với q/r/s tính trong sqv.a6) chưa đọc ra số: chưa vẽ.
            int maxNeed = 0; foreach (HudState.Milestone m in s.onlineMilestones) maxNeed = Mathf.Max(maxNeed, m.need);
            if (maxNeed > 0)
                Hu.Txt(c, "OnlineBar", $"{Mathf.Min(s.onlineMinutes, maxNeed)} / {maxNeed} phút", 14, Color.white, true, TextAnchor.MiddleCenter,
                    586, 477 - 46 - 10, 300, 20, Edge.TL, 1, Color.black);
        }

        // ---------------------------------------------------------------- Tri ân (com.g.g.sqae: RECHARGE_TOTAL + SPEND_TOTAL)

        /// <summary>Tab Tri ân (ảnh p08-wel-trian): "Quà nạp:" / "Quà tiêu:" (nhãn vàng, nút btn_red), "Đã nạp N [thỏi vàng]",
        /// "Chưa đạt mốc" đỏ khi chưa đủ mốc nạp nào; thẻ 126,7 × 174,4 bước 134, nhãn "N [thỏi vàng]", hộp thưởng thêm xám. [Đo ảnh;
        /// chữ Đo-bin sqae, "Chưa đạt mốc" Đo ảnh]</summary>
        static void WelfareThanks(RectTransform page, HudState s)
        {
            RectTransform c = WelfareScroll(page, 545);
            bool reached = s.rechargeMilestones.Exists(m => m.state > 0);
            SectionHeader(c, "Recharge", "Quà nạp:", false, "Đã nạp " + Dots(s.rechargeTotal), reached ? null : "Chưa đạt mốc", "ui/btn_red",
                s.rechargeMilestones.Exists(m => m.state == 1), 28, true);
            RectTransform row = CardRow(c, "RechargeCards", 19.8f, 64.4f, 889, 193.4f, 16 + 134 * s.rechargeMilestones.Count);
            for (int i = 0; i < s.rechargeMilestones.Count; i++)
                GiftCard(row, "Card " + i, s.rechargeMilestones[i], Dots(s.rechargeMilestones[i].need), false, 1.8f + 134 * i, 9.6f, 126.7f, 174.4f, 75, true);
            SectionHeader(c, "Spend", "Quà tiêu:", false, "Đã tiêu " + Dots(s.spendTotal), null, "ui/btn_red",
                s.spendMilestones.Exists(m => m.state == 1), 300.6f, true);
            row = CardRow(c, "SpendCards", 19.8f, 338, 889, 193.4f, 16 + 134 * s.spendMilestones.Count);
            for (int i = 0; i < s.spendMilestones.Count; i++)
                GiftCard(row, "Card " + i, s.spendMilestones[i], Dots(s.spendMilestones[i].need), false, 1.8f + 134 * i, 9.6f, 126.7f, 174.4f, 75, true);
        }

        // ---------------------------------------------------------------- Mua chung (com.g.g.sqs)

        /// <summary>
        /// Tab Mua chung (ảnh p08-wel-muachung): "Mở bán đến hết ngày dd-MM-yyyy" (trái) và "Càng nhiều người mua, quà càng nhiều." (phải);
        /// huy hiệu gift_medal 60 + thanh gift_bar_track / gift_bar_fill "n/N" (N = mốc lớn nhất); mỗi gói một phần: nhãn vàng "Tên:",
        /// máng có thẻ gói gift_pack_gold 164 × 157 (tên, ô quà, nút "Mở khoá" / "Mua thêm") rồi thẻ mốc 129 × 176,7 bước 136 nhãn số người
        /// mua, gói chưa mở khoá vẽ gift_card_lock và ô quà tối. [Đo ảnh; chữ Đo-bin sqs]
        /// </summary>
        static void WelfareGroupBuy(RectTransform page, HudState s)
        {
            int packs = s.groupPacks.Count;
            RectTransform c = WelfareScroll(page, 160.6f + 249 * Mathf.Max(1, packs));
            string until = string.IsNullOrEmpty(s.groupBuyUntil) ? "Chương trình chưa mở" : "Mở bán đến hết ngày " + s.groupBuyUntil;
            Hu.Txt(c, "Until", until, 16, GiftInk, true, TextAnchor.MiddleLeft, 25.3f, 22.4f, 500, 24);
            Hu.Txt(c, "Hint", "Càng nhiều người mua, quà càng nhiều.", 14, GiftAccent, true, TextAnchor.MiddleRight, 403, 22.4f, 500, 24);
            int max = 1;
            foreach (HudState.GroupPack p in s.groupPacks)
                foreach (HudState.Milestone m in p.milestones) max = Mathf.Max(max, m.need);
            Image track = Hu.Nine(c, "BarTrack", "ui/gift_bar_track", 14, 14, 12, 12, 82, 72.8f, 583, 24);
            float frac = Mathf.Clamp01(s.groupBuyers / (float)max);
            if (frac > 0) Hu.Nine(track.transform, "Fill", "ui/gift_bar_fill", 10, 10, 9, 9, 2, 2.5f, Mathf.Max(20, 579 * frac), 19);
            Hu.Txt(track.transform, "Text", s.groupBuyers + "/" + max, 14, Color.white, true, TextAnchor.MiddleCenter, 0, -2.5f, 583, 24,
                Edge.TL, 1, Color.black); // chelthmbd14 [Đo Frida]
            Hu.Img(c, "Medal", "ui/gift_medal", 23.7f, 54.4f, 60, 60);
            for (int pi = 0; pi < packs; pi++)
            {
                HudState.GroupPack pack = s.groupPacks[pi];
                float top = 124 + 249 * pi;
                Image plate = Hu.Img(c, $"Pack {pi} Label", "ui/gift_label_gold", 26.4f, top, 161, 30);
                Hu.Txt(plate.transform, "Text", pack.name + ":", 16, GiftInk, true, TextAnchor.MiddleCenter, 0, 0, 161, 30);
                RectTransform row = CardRow(c, $"Pack {pi} Cards", 19.8f, top + 36.6f, 889, 196.4f, 190 + 136 * pack.milestones.Count);
                Image card = Hu.Img(row, "Pack", pi % 2 == 0 ? "ui/gift_pack_gold" : "ui/gift_pack_plum", 6.2f, 20.4f, 164, 157);
                Hu.Txt(card.transform, "Name", pack.name, 16, GiftCream, true, TextAnchor.MiddleCenter, 0, 1, 164, 22, Edge.TL, 1, Color.black); // chelthmbd16 fff4d6 [Đo Frida]
                for (int r = 0; r < pack.rewards.Count && r < 2; r++)
                    GiftCell(card.transform, "Reward " + r, pack.rewards[r], false, 32 + 52 * r, 48.4f);
                bool open = !string.IsNullOrEmpty(s.groupBuyUntil);
                Transform host = page;
                GiftBtn(card.transform, pack.unlocked ? "Mua thêm" : "Mở khoá", open, 31.7f, 115, 101.7f, 32, () => UiKit.Toast(host, Offline));
                for (int i = 0; i < pack.milestones.Count; i++)
                {
                    HudState.Milestone m = pack.milestones[i];
                    GiftCard(row, "Card " + i, m, m.need.ToString(), !pack.unlocked, 189.2f + 136 * i, 9.4f, 129, 176.7f, 79);
                }
            }
        }

        // ---------------------------------------------------------------- Giftcode (com.g.g.sqn)

        /// <summary>
        /// Tab Giftcode (ảnh p08-wel-giftcode): hai máng gift_trough. Trái 378 × 393: vé gift_ic_ma_qua 64, "Nhập mã quà tặng của bạn:",
        /// ô gift_input 330,6 × 54 (gợi ý "Nhập mã tại đây", tối đa 32, chữ giữa), hai dòng "Lưu ý…" đỏ nâu, "Phần thưởng sẽ được gửi vào
        /// hộp thư." nhạt, nút "Xác nhận" vàng 140,5 × 34. Phải 497 × 393: nhãn vàng "Danh sách mã quà", dòng gift_row_dim 472 × 72 (mã,
        /// ghi chú, "Đã nhập" bên phải, chữ xám khi đã nhập). [Đo ảnh; chữ Đo-bin sqn]
        /// </summary>
        static void WelfareGiftcode(RectTransform page, HudState s)
        {
            Hu.Nine(page, "Left", "ui/gift_trough", 24, 24, 24, 24, 19.8f, 70, 378, 393);
            Hu.Nine(page, "Right", "ui/gift_trough", 24, 24, 24, 24, 411.5f, 70, 497, 393);
            Hu.Img(page, "Ticket", "ui/gift_ic_ma_qua", 176.4f, 130, 64, 64);
            Hu.Txt(page, "Prompt", "Nhập mã quà tặng của bạn:", 18, GiftInk, true, TextAnchor.MiddleCenter, 19.8f, 197, 378, 24);
            Image box = Hu.Nine(page, "InputBg", "ui/gift_input", 24, 24, 24, 24, 43, 227, 330.6f, 54);
            var style = new InputStyle
            {
                sprite = null,
                background = new Color(0, 0, 0, 0),
                font = Hu.Art != null ? Hu.Art.body : null,
                fontSize = Mathf.RoundToInt(16 * Hu.S),
                text = GiftInk,
                placeholder = GiftMuted,
                caret = GiftInk,
                padding = new Vector2(10 * Hu.S, 4 * Hu.S),
                transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input("Code", box.transform, "Nhập mã tại đây", InputKind.Text, 32, style);
            input.textComponent.alignment = TextAnchor.MiddleCenter;
            if (input.placeholder is Text ph) ph.alignment = TextAnchor.MiddleCenter;
            Hu.Put((RectTransform)input.transform, 0, 0, 330.6f, 54);
            Hu.Txt(page, "Warn1", "Lưu ý: Nếu nhập sai quá 5 lần, bạn sẽ", 14, GiftAccent, true, TextAnchor.MiddleCenter, 19.8f, 293, 378, 18);
            Hu.Txt(page, "Warn2", "không thể nhập tiếp trong vòng 24h.", 14, GiftAccent, true, TextAnchor.MiddleCenter, 19.8f, 311, 378, 18);
            Hu.Txt(page, "Mail", "Phần thưởng sẽ được gửi vào hộp thư.", 14, GiftMuted, true /* chelthm14 [Đo Frida] */, TextAnchor.MiddleCenter, 19.8f, 331, 378, 18);
            Transform host = page;
            GiftBtn(page, "Xác nhận", true, 137.6f, 358.8f, 140.5f, 34,
                () => UiKit.Toast(host, input.text.Trim().Length == 0 ? "Bạn chưa nhập mã quà tặng." : Offline));

            Image plate = Hu.Img(page, "ListHeader", "ui/gift_label_gold", 546, 82.7f, 228, 29);
            Hu.Txt(plate.transform, "Text", "Danh sách mã quà", 16, GiftInk, true, TextAnchor.MiddleCenter, 0, 0, 228, 29);
            if (s.giftCodes.Count == 0)
                Hu.Txt(page, "Empty", "Chưa có danh sách mã quà tặng.", 16, GiftMuted, false, TextAnchor.MiddleCenter, 411.5f, 250, 497, 24);
            for (int i = 0; i < s.giftCodes.Count && i < 4; i++)
            {
                HudState.GiftCode code = s.giftCodes[i];
                float y = 128.8f + 80 * i;
                Image row = Hu.Nine(page, "Code " + i, code.used ? "ui/gift_row_dim" : "ui/gift_row", 24, 24, 24, 24, 423.7f, y, 472, 72);
                Color ink = code.used ? GiftGray : GiftInk;
                Hu.Txt(row.transform, "Code", code.code, 18, ink, true, TextAnchor.MiddleLeft, 17.8f, 9, 300, 26);
                Hu.Txt(row.transform, "Note", code.note, 14, ink, true /* chelthm14 [Đo Frida] */, TextAnchor.MiddleLeft, 17.8f, 38, 360, 22);
                if (code.used) Hu.Txt(row.transform, "Used", "Đã nhập", 14, GiftGray, true, TextAnchor.MiddleRight, 0, 25, 454.3f, 22);
            }
        }

        // ---------------------------------------------------------------- Nạp đầu (hộp riêng com.g.g.sqb "Quà Nạp Đầu")

        /// <summary>
        /// Hộp "Quà Nạp Đầu" com.g.g.sqb (khung sqf như Phúc lợi, không có cột tab; ảnh p08-wel-napdau): khung gift_frame 996 × 450 ở
        /// (36, 44), tấm gift_title_red, nút đóng gift_btn_close; mỗi mốc FIRST_CHARGE một thẻ gift_column_red 245,6 × 359 (bước 290 từ
        /// x 121), nhãn gift_price_tab 188 × 43 ("20K", nâu đậm 20), ô quà hai ô một hàng quanh giữa thẻ, nút "Nạp" vàng 140,5 × 34. [Đo
        /// ảnh; chữ Đo-bin sqb]. Không bao giờ nạp: nút chỉ báo trên máy.
        /// </summary>
        public void FirstCharge()
        {
            HudState s = hud.State;
            RectTransform root = Begin("FirstCharge", false);
            RectTransform fit = Hu.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = 1068;
            RectTransform w = Hu.Node(fit, "Window", 0, 0, 1068, 500, Edge.C);
            Image frame = Hu.Nine(w, "Frame", "ui/gift_frame", 40, 40, 40, 40, 36, 44, 996, 450);
            frame.raycastTarget = true;
            // Tấm tiêu đề cùng cỡ với Phúc lợi (352,4 × 77,8, y 5,1), giữa khung (tâm x 534). [Đo ảnh p08-wel-napdau]
            Image plate = Hu.Img(w, "TitlePlate", "ui/gift_title_red", 357.8f, 5.1f, 352.4f, 77.8f);
            Hu.Txt(plate.transform, "Title", "Quà Nạp Đầu", 18, Color.white, true, TextAnchor.MiddleCenter, 0, 9.2f, 352.4f, 40, Edge.TL, 1, Color.black); // chelthmbd18 [Đo Frida]
            Image close = Hu.Img(w, "Close", "ui/gift_btn_close", 1012, 28, 33.4f, 33.2f);
            Hu.Click(close, Close);
            for (int i = 0; i < s.firstChargeMilestones.Count && i < 3; i++)
            {
                HudState.Milestone m = s.firstChargeMilestones[i];
                float x = 121 + 290 * i, y = 109.4f;
                Image card = Hu.Nine(w, "Card " + i, "ui/gift_column_red", 40, 40, 60, 60, x, y, 245.6f, 359);
                Image tab = Hu.Img(card.transform, "Price", "ui/gift_price_tab", 29, -23.4f, 188, 43);
                Hu.Txt(tab.transform, "Text", ShortQty(m.need), 18, GiftDark /* chelthm18 5c2800 [Đo Frida] */, true, TextAnchor.MiddleCenter, 0, 0, 188, 43);
                int n = m.rewards.Count, rows = (n + 1) / 2;
                float top = 154 - (rows * 52 - 5) / 2f;
                for (int r = 0; r < n; r++)
                {
                    int inRow = Mathf.Min(2, n - (r / 2) * 2);
                    float cx = (245.6f - (inRow * 52 - 5)) / 2 + 52 * (r % 2);
                    GiftCell(card.transform, "Reward " + r, m.rewards[r], false, cx, top + 52 * (r / 2));
                }
                Transform host = root;
                GiftBtn(card.transform, "Nạp", true, 52.6f, 298.6f, 140.5f, 34, () => UiKit.Toast(host, Offline));
            }
        }
    }
}
