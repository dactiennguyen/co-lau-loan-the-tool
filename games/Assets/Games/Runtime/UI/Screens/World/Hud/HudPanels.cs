using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Các cửa sổ một chạm từ HUD: Hòm thư, Khu vực, Lật hình may mắn (Sự kiện), Bảo Điển, Kết quả Bạch Hổ, Phúc lợi (Điểm danh),
    /// Bản đồ thế giới. Lớp game và chuỗi theo hud.md §2/§6; toạ độ đo trên ảnh UI1 (ước lượng ±2 đơn vị). Dữ liệu server chưa
    /// có: danh sách lấy từ <see cref="HudState"/> (rỗng mặc định), nút chỉ chạy trên máy.
    /// </summary>
    sealed partial class HudWindows
    {
        // ------------------------------------------------------------------------------------------------ Hòm thư (05)

        /// <summary>
        /// Hòm thư: danh sách com.g.t.sqdf, nội dung com.g.t.sqda; tab Danh sách thư / Thư đã gửi / Gửi thư; nút Xóa hết, Xóa,
        /// Nhận, Nhận hết. Khung 170…896 × 24…467. Dữ liệu thật: c2s/1215 → s2c/1215. Không nối server: các nút chỉ báo trên máy
        /// (không có Xóa hết thật — xem cảnh báo c2s/1221 xoá cả thư chưa nhận).
        /// </summary>
        public void Mail()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Mail", "HÒM THƯ", 170, 24, 726, 443, 4, 1, 6, 4); // khung 166,23 736 × 448 [Đo Frida treewalk]
            var tabs = new Image[3];
            string[] names = { "Danh sách thư", "Thư đã gửi", "Gửi thư" };
            float[] tx = { 178, 314.7f, 431 }, tw = { 133, 113.3f, 116 };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                tabs[i] = Tab(f, names[i], i == 0, tx[i], 45, tw[i], 29, () => { for (int j = 0; j < 3; j++) SetTab(tabs[j], j == k); });
            }
            Panel(f, "List", 17, 81.5f, 345.5f, 294.5f);
            Panel(f, "Detail", 371.4f, 81.5f, 338.6f, 294.5f);
            RectTransform list = Scroll(f, "Rows", 17, 81.5f, 345.5f, 294.5f, out _);
            for (int i = 0; i < s.mails.Count; i++) MailRow(list, s.mails[i], 13, 13.5f + 54 * i);
            ContentHeight(list, Mathf.Max(294.5f, 13.5f + 54 * s.mails.Count));
            Label(f, "Pick", "Chọn thư để xem nội dung.", 14, Ink, false, TextAnchor.MiddleCenter, 371.4f, 187, 338.6f, 22);
            Image line = UiKit.Image("Line", f, Hu.Hex(0x9fb8d8));
            line.raycastTarget = false;
            Hu.Put(line.rectTransform, 385, 309, 310, 1);
            Label(f, "NoItem", "(Không có vật phẩm)", 14, Ink, false, TextAnchor.MiddleCenter, 371.4f, 327, 338.6f, 22);
            Btn(f, "Xóa hết", true, 18, 387, 105.6f, 38, () => UiKit.Toast(f, "Chưa nối máy chủ"));
            Btn(f, "Xóa", false, 133.6f, 387, 106.4f, 38, null);
            Btn(f, "Nhận", false, 487, 387, 105.5f, 38, null);
            Btn(f, "Nhận hết", true, 603.5f, 387, 106.5f, 38, () => UiKit.Toast(f, "Chưa nối máy chủ"));
            MockMail(f, list, s); // MOCK DATA: nội dung, quà đính kèm, Nhận (HudMock.cs)
        }

        static void MailRow(RectTransform list, HudState.Mail m, float x, float y)
        {
            Image row = Card(list, m.title, m.read ? "ui/x1/row_card_dim" : "ui/x1/row_card", x, y, 300, 49);
            Hu.Img(row.transform, "Icon", m.read ? "ui/x1/icon_mail_open" : "ui/x1/icon_mail_closed", 8, 7.5f, 35, 33);
            if (!m.read) Hu.Img(row.transform, "Dot", "ui/x1/badge_dot_red", 33, 4, 12, 12);
            Label(row.transform, "Title", m.title, 14, m.read ? Hu.Hex(0x666666) : Ink, true, // chelthm14 0b1b59 / 666666 [Đo Frida 30/11 com.a.sqd]
                TextAnchor.MiddleLeft, 51.4f, 6, 200, 20);
            Label(row.transform, "From", m.sender, 13, m.read ? Hu.Hex(0x666666) : Ink, false, TextAnchor.MiddleLeft, 51.4f, 24, 120, 18);
            // Giờ căn phải ở 292; thư đã nhận có dấu "ĐÃ NHẬN" (stamp_claimed, nghiêng) ở 231…292 nên giờ lùi về 226. [Đo-ảnh 05]
            Label(row.transform, "Time", m.time, 13, Hu.Hex(0x666666), false, TextAnchor.MiddleRight, m.claimed ? 106 : 172, 24, 120, 18);
            if (m.claimed)
            {
                Image stamp = Hu.Img(row.transform, "Claimed", "unclassified/stamp_claimed", 233, 9, 57, 25);
                stamp.rectTransform.localEulerAngles = new Vector3(0, 0, 8);
            }
            else if (m.gift) Label(row.transform, "Gift", "quà", 13, new Color32(0xff, 0xa5, 0x00, 0xff), false, TextAnchor.MiddleRight, 232, 6, 60, 18);
        }

        // ------------------------------------------------------------------------------------------------ Khu vực (16)

        /// <summary>
        /// Khu vực com.g.e.sqks ("Khu vực", "Khu vực: N"), ô khu com.g.t.sqgc ("Dân số: n/20"): lưới 2 cột, ô số slot_zone. Khung
        /// 316…751 × 78…413. Chọn khu = c2s/1173 (08-server-map-zone.md#zone-list); ở đây gọi <see cref="WorldHud.ZoneSelected"/>.
        /// </summary>
        public void Zone()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Zone", "Khu vực", 316, 78, 435, 335, 2, 0, 3, 4); // khung 314,78 440 × 339 [Đo Frida treewalk]
            Label(f, "Map", hud.MapName, 16, Ink, false, TextAnchor.MiddleLeft, 17.6f, 49, 250, 20);
            Label(f, "Current", "Khu vực: " + s.zone, 16, new Color32(0xff, 0xa5, 0x00, 0xff), false, TextAnchor.MiddleRight, 217.6f, 49, 200, 20);
            Panel(f, "Inner", 19.8f, 69.8f, 397.8f, 246.6f);
            RectTransform list = Scroll(f, "Zones", 19.8f, 69.8f, 397.8f, 246.6f, out _);
            int rows = (s.zoneCount + 1) / 2;
            for (int i = 0; i < s.zoneCount; i++)
            {
                int zone = i;
                float x = i % 2 == 0 ? 12.2f : 206.7f, y = 12.9f + 54 * (i / 2);
                Image cell = Card(list, "Zone " + i, "ui/x1/row_card", x, y, 175.6f, 46.7f);
                Image box = Hu.Img(cell.transform, "Number", "ui/x1/slot_zone", 0, 0, 48, 46.7f);
                int popN = i < s.zonePopulation.Length ? s.zonePopulation[i] : 0;
                bool full = (i < s.zoneStatus.Length ? s.zoneStatus[i] : 0) == 2; // squd.g = 2: số khu và số người RED ff0000 [Đo Frida 30/11 heap + com.a.sqd]
                Hu.Txt(box.transform, "N", i.ToString(), 18, full ? Color.red : Color.white, true, TextAnchor.MiddleCenter, 0, 0, 48, 46.7f, Edge.TL, 1, Color.black); // chelthmbd18 viền BLACK [Đo code com.g.t.sqgc.draw]
                int pop = i < s.zonePopulation.Length ? s.zonePopulation[i] : 0;
                Label(cell.transform, "Population", full ? $"Dân số: <color=#ff0000>{pop}/{s.zoneCapacity}</color>" : $"Dân số: {pop}/{s.zoneCapacity}", 16, Color.black, false, TextAnchor.MiddleLeft, 54, 0, 120, 46.7f);
                Hu.Click(cell, () => { Close(); hud.SelectZone(zone); });
            }
            ContentHeight(list, Mathf.Max(246.6f, 12.9f + 54 * rows));
        }

        // ------------------------------------------------------------------------------------------------ Sự kiện (18)

        /// <summary>
        /// Sự kiện → Lật hình may mắn com.g.e.sqcp: lưới 3 × 3 thẻ úp (slot_card_back 48), khung thông tin, "Số lượt lật còn lại của
        /// bạn là: n", nút Chọn / Lật x10. Khung 288…779 × 78…413.
        /// </summary>
        public void Events()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Events", "Lật hình may mắn", 288, 78, 491, 335, 2, -1, 2, 3); // khung 286,79 495 × 337 [Đo Frida treewalk]
            Panel(f, "Cards", 19, 45, 199, 199);
            Panel(f, "Info", 224.5f, 45, 246.5f, 199);
            Hu.Para(f, "Text", "Chọn vật phẩm để xem thông tin.", 16, Color.black, false, // regular16 000000 [Đo Frida 30/11]
                TextAnchor.MiddleCenter, 240, 110, 215, 60);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                {
                    // Thẻ úp: ô tím nhạt (màu ô vật phẩm bậc tím trong túi) + dấu hỏi vàng sqh r = quest (25 × 25; ảnh 43 × 59).
                    // CÒN MỞ: thẻ do com.g.t.sqfs tự vẽ (lưới 172 × 172 ở (34, 58) trong khung, Frida treewalk 30/11), ảnh và cách ghép chưa đọc được;
                    // giữ số đo ảnh 18 (ảnh slot_card_back của skin là thẻ xanh, không giống ảnh chụp).
                    Image card = Card(f, $"Card {r}{c}", "ui/x1/row_card", 36.7f + 56.7f * c, 64 + 56.2f * r, 48, 48);
                    card.color = Hu.Hex(0xDCC6F2);
                    // Dấu hỏi vẽ ~30 × 41 (đo; tức ảnh 43 × 59 gần 1 : 1 điểm ảnh), giữa thẻ.
                    Hu.Img(card.transform, "Mark", "unclassified/quest", 9, 3.5f, 30, 41);
                    Hu.Click(card, null);
                }
            Label(f, "Flips", "Số lượt lật còn lại của bạn là: " + s.luckyFlips, 16, Color.black, false, TextAnchor.MiddleCenter, 0, 250, 491, 22);
            Btn(f, "Chọn", true, 111, 276.4f, 127, 37.6f, () => UiKit.Toast(f, "Chưa nối máy chủ"));
            Btn(f, "Lật x10", true, 251, 276.4f, 127, 37.6f, () => UiKit.Toast(f, "Chưa nối máy chủ"));
        }

        // ------------------------------------------------------------------------------------------------ Bảo Điển (22)

        /// <summary>
        /// Bảo Điển com.g.e.sqr (chứa com.g.t.sqg, sqc): toàn màn, nền ui/x1/bg_fullscreen, tấm tiêu đề, tab Bảo Điển / Nhiệm vụ,
        /// khung nội dung 12,5…W−12,5 × 84…447. Không có mùa: "Hiện chưa có mùa Bảo Điển nào" (ảnh 22). Dữ liệu c2s/1240, 1241.
        /// </summary>
        public void BaoDien()
        {
            RectTransform root = Begin("BaoDien", false);
            Image bg = Hu.Img(root, "Background", "ui/x1/bg_fullscreen", 0, 0, 0, 0);
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1376f / 768f;
            Image plate = Hu.Nine(root, "TitlePlate", "ui/x1/title_plate", 20, 20, 8, 8, 418, 5.5f, 230, 30, Edge.T);
            Hu.Txt(plate.transform, "Title", "Bảo Điển", 18, Color.white, true, TextAnchor.MiddleCenter, 0, 0, 230, 30, Edge.TL, 1, Hu.Hex(0x123a78));
            RectTransform top = Hu.Node(root, "Tabs", 0, 0, Hu.W0, 80, Edge.T);
            Image content = Panel(root, "Content", 0, 0, 0, 0);
            content.rectTransform.anchorMin = new Vector2(0, 0);
            content.rectTransform.anchorMax = new Vector2(1, 1);
            content.rectTransform.offsetMin = new Vector2(12.5f * Hu.S, 53.3f * Hu.S);
            content.rectTransform.offsetMax = new Vector2(-12.5f * Hu.S, -84.4f * Hu.S);
            Text empty = Hu.Txt(content.transform, "Empty", "Hiện chưa có mùa Bảo Điển nào", 16, Hu.Hex(0x666666), false, // regular16 666666 [Đo Frida 30/11 Label]
                TextAnchor.MiddleCenter, 0, 0, 0, 0);
            UiKit.Stretch(empty.rectTransform);
            var tabs = new Image[2];
            string[] names = { "Bảo Điển", "Nhiệm vụ" };
            for (int i = 0; i < 2; i++)
            {
                int k = i;
                tabs[i] = Tab(top, names[i], i == 0, 418 + 117.8f * i, 42, 113, 28, () =>
                {
                    for (int j = 0; j < 2; j++) SetTab(tabs[j], j == k);
                    empty.gameObject.SetActive(k == 0);
                });
            }
            Image close = Hu.Img(root, "Close", "ui/x1/btn_close", 1015, 20, 32, 32, Edge.TR);
            Hu.Click(close, Close);
        }

        // ------------------------------------------------------------------------------------------------ Bạch Hổ (24)

        /// <summary>
        /// Kết quả Bạch Hổ com.g.e.sqjv: dòng trạng thái, phiên, người kết liễu; tab Bậc 1–4; dòng "Cấp a - b  Ngưỡng n  m người";
        /// bảng hạng (3 hạng đầu nền hồng, số đỏ/xanh/cam); "Bạn: Bậc n, hạng m"; nút Làm mới. Khung 235…835 × 13…478. Dữ liệu
        /// c2s/1275 (17-bach-ho.md).
        /// </summary>
        public void BachHo()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("BachHo", "Kết quả Bạch Hổ", 235, 13, 600, 465, 2, 0, 0, 4); // khung 233,13 602 × 469 [Đo Frida treewalk]
            Label(f, "Status", s.bossStatus, 18, Ink, false, // regular18 0b1b59 [Đo Frida 30/11 Label]
                TextAnchor.MiddleCenter, 0, 48, 600, 20);
            Label(f, "Session", s.bossSession, 13, Hu.Hex(0x3f3f3f), false, // regular14 DARK_GRAY
                TextAnchor.MiddleCenter, 0, 68, 600, 16);
            Label(f, "Killer", s.bossKiller, 16.5f, Hu.Hex(0xfe0000), false, // regular16 sqb.r fe0000
                TextAnchor.MiddleCenter, 0, 83, 600, 20);
            Text info = Label(f, "TierInfo", "", 14, Hu.Hex(0x3f3f3f), false, // regular14 DARK_GRAY [Đo Frida 30/11]
                TextAnchor.MiddleCenter, 0, 140, 600, 16);
            Panel(f, "List", 18.6f, 160, 561, 218);
            RectTransform list = Scroll(f, "Rows", 18.6f, 160, 561, 218, out ScrollRect scroll);
            var tabs = new Image[4];
            void Fill(int tier)
            {
                foreach (Transform child in list) UnityEngine.Object.Destroy(child.gameObject);
                info.text = s.bossTierInfo.Length > tier ? s.bossTierInfo[tier] : "";
                List<HudState.BossRow> rows = s.bossTiers.Length > tier ? s.bossTiers[tier] : new List<HudState.BossRow>();
                for (int i = 0; i < rows.Count; i++) BossRow(list, i, rows[i]);
                ContentHeight(list, Mathf.Max(218, 16 + 33.3f * rows.Count));
                scroll.verticalNormalizedPosition = 1;
            }
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                tabs[i] = Tab(f, "Bậc " + (i + 1), i == s.bossTier, 19 + 117.6f * i, 107, 113, 30, () =>
                {
                    for (int j = 0; j < 4; j++) SetTab(tabs[j], j == k);
                    Fill(k);
                });
            }
            Fill(s.bossTier);
            Label(f, "Mine", s.bossMine, 18, Ink, false, TextAnchor.MiddleLeft, 43, 385, 300, 20);
            Label(f, "MineValue", s.bossMineValue, 18, Ink, false, TextAnchor.MiddleRight, 353, 385, 200, 20);
            Btn(f, "Làm mới", true, 244, 410, 109, 31, () => UiKit.Toast(f, "Chưa nối máy chủ"));
        }

        static void BossRow(RectTransform list, int i, HudState.BossRow r)
        {
            bool top3 = i < 3;
            Image row = UiKit.Image("Row " + i, list, top3 ? Hu.Hex(0xF4C9CC) : Hu.Hex(0xE6EEF8));
            row.raycastTarget = false;
            Hu.Put(row.rectTransform, 3.4f, 16 + 33.3f * i, 531, 31.3f);
            // Hạng chelthm18: RED / BLUE / ORANGE cho 3 hạng đầu, BLACK còn lại; cấp và sát thương regular18 BLACK [Đo Frida 30/11 com.a.sqd a12]
            Color rank = i == 0 ? Color.red : i == 1 ? Color.blue : i == 2 ? new Color32(0xff, 0xa5, 0x00, 0xff) : Color.black;
            Label(row.transform, "Rank", (i + 1).ToString(), 18, rank, true, TextAnchor.MiddleCenter, 22, 0, 26, 31.3f);
            Label(row.transform, "Name", r.name, 18, Color.black, false, // regular18 000000 [Đo Frida 30/11 com.a.sqd]
                TextAnchor.MiddleLeft, 56.8f, 0, 220, 31.3f);
            Label(row.transform, "Level", "Lv " + r.level, 18, Color.black, false, TextAnchor.MiddleLeft, 352, 0, 80, 31.3f);
            Label(row.transform, "Damage", Dots(r.damage), 18, Color.black, false, TextAnchor.MiddleRight, 418, 0, 100, 31.3f);
        }

        // ------------------------------------------------------------------------------------------------ Phúc lợi (20)

        /// <summary>
        /// Phúc lợi com.g.g.sqc, mở ở tab Điểm danh: khung gift_frame, tấm tiêu đề gift_title_plum, nút đóng gift_btn_close, 6 tab
        /// phải gift_tab / gift_tab_on (Online, Tri ân, Mua chung, Điểm danh, Giftcode, Nạp đầu), nội dung gift_trough. Chỉ tab Điểm
        /// danh dựng bố cục (thẻ "Ngày n", "Quà hôm nay", "Có thể nhận được", nút Đã điểm danh); tab khác "Chưa làm". Khung
        /// 18…940 × 44…489; tab 940…1063, bước 71 từ y 58. Icon tab theo tên ảnh gift_ic_* (CÒN MỞ: chưa đọc tab nào dùng ảnh nào). Dữ liệu 18-players-checkin.md.
        /// </summary>
        public void Welfare()
        {
            HudState s = hud.State;
            RectTransform root = Begin("Welfare", false);
            // Màn hẹp hơn 1068 (16:9): thu nhỏ đều cả cửa sổ quanh tâm để không tràn mép. CÒN MỞ: cách game xử lý màn hẹp chưa đọc.
            RectTransform fit = Hu.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = 1068;
            RectTransform w = Hu.Node(fit, "Window", 18, 9, 1045, 480, Edge.C);
            // Khung đo trên ảnh 20 bắt đầu ở x 13 (so ảnh), tấm tiêu đề 318…646.
            Image frame = Hu.Nine(w, "Frame", "ui/gift_frame", 40, 40, 40, 40, -5, 35, 927, 445);
            frame.raycastTarget = true;
            // HUD group B: tấm tiêu đề vẽ giãn 352,4 × 77,8 ở stage (304,7; 5,1) — đo ở ảnh p07 (30/11) theo dải tím 14,8…53,7 và
            // 341,7…621,3 khớp hàng/cột tím của ảnh 600 × 160 (tỉ lệ ngang 0,587, dọc 0,486). Chữ giữa dải tím. [Đo ảnh]
            Image plate = Hu.Img(w, "TitlePlate", "ui/gift_title_plum", 286.7f, -3.9f, 352.4f, 77.8f);
            Text title = Hu.Txt(plate.transform, "Title", "Điểm Danh", 18, Color.white, true, TextAnchor.MiddleCenter, 0, 9.2f, 352.4f, 40, Edge.TL, 1, Color.black); // chelthmbd18 [Đo Frida]
            Image close = Hu.Img(w, "Close", "ui/gift_btn_close", 911, 18.8f, 33.4f, 33.2f);
            Hu.Click(close, Close);

            RectTransform page = Hu.Node(w, "Page", 0, 0, 922, 480);
            string[] names = { "Online", "Tri ân", "Mua chung", "Điểm danh", "Giftcode", "Nạp đầu" };
            string[] icons = { "ui/gift_ic_tri_an", "ui/gift_ic_tri_an", "ui/gift_ic_mua_chung", "ui/gift_ic_diem_danh", "ui/gift_ic_ma_qua", "ui/gift_ic_tri_an" };
            var tabs = new Image[6];
            void Show(int k)
            {
                foreach (Transform child in page) UnityEngine.Object.Destroy(child.gameObject);
                title.text = WelfareTitle(k, names, title.transform.parent); // HUD group B: HudWelfareB.cs (đổi cả ảnh tấm tiêu đề)
                for (int j = 0; j < 6; j++)
                {
                    tabs[j].sprite = Hu.Art != null ? Hu.Art.Get(j == k ? "ui/gift_tab_on" : "ui/gift_tab") : null;
                    WelfareTabLabel(tabs[j], j == k); // HUD group B: chelthmsd14 trắng / chelthm14 6e320a [Đo Frida]
                }
                if (k == 3) Checkin(page, s);
                else WelfareTab(k, page, s, hud.Character != null ? hud.Character.level : 0); // HUD group B
            }
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                tabs[i] = Hu.Img(w, names[i], i == 3 ? "ui/gift_tab_on" : "ui/gift_tab", 922, 48.8f + 71 * i, 122.6f, 62);
                Hu.Img(tabs[i].transform, "Icon", icons[i], 42, 2, 34, 34);
                Hu.Txt(tabs[i].transform, "Label", names[i], 14, Color.white, true, TextAnchor.MiddleCenter, 10.5f, 36, 100, 20);
                Hu.Click(tabs[i], () => Show(k));
            }
            if (s.welfareDot) Hu.Img(w, "Dot", "ui/x1/badge_dot_red", 1027, 46, 12, 12);
            Show(3);
        }

        static void Checkin(RectTransform page, HudState s)
        {
            page = CheckinScroll(page); // HUD group B: trang cuộn dọc (HudWelfareB) [Đo Frida]
            Hu.Nine(page, "Trough", "ui/gift_trough", 24, 24, 24, 24, 22.3f, 68.8f, 878.7f, 344.2f);
            Image label = Hu.Img(page, "Today", "ui/gift_label_gold", 350, 83, 230, 28);
            Hu.Txt(label.transform, "Text", "Quà hôm nay", 16 /* chelthm16 [Đo Frida] */, Hu.Hex(0x5c2e16) /* HUD group B: com.g.g.sqd.a [Đo code] */, true, TextAnchor.MiddleCenter, 0, 0, 230, 28);
            // Thẻ ngày: gift_card_done (đã điểm danh, dấu tích) / gift_card_on (hôm nay), 292 × 404 ×2 vẽ 126 × 176 (đo 51…177 ×
            // 124…300, đúng tỉ lệ ảnh). Rương checkin_chest giữa vòng tròn. [Đo-ảnh 20]
            Hu.Img(page, "DayCard", s.checkedIn ? "ui/gift_card_done" : "ui/gift_card_on", 51.4f, 124.5f, 126, 176);
            Hu.Txt(page, "Day", "Ngày " + s.checkinDay, 16, Hu.Hex(0x5c2800) /* sqd.e [Đo code] */, true, TextAnchor.MiddleCenter, 64.4f, 136, 100, 20);
            Hu.Img(page, "Chest", "unclassified/checkin_chest", 87, 186, 55, 53);
            Hu.Txt(page, "Can", "Có thể nhận được", 14, Hu.Hex(0x82321e) /* sqd.b [Đo code] */, true, TextAnchor.MiddleCenter, 450, 128, 200, 20);
            CheckinCells(page, s); // HUD group B: 10 quà ngày (HudWelfareB)
            // Nút vàng btn_yellow "Điểm danh" / btn_yellow_disabled "Đã điểm danh" (ảnh p07, 20). [Đo ảnh]
            GiftBtn(page, s.checkedIn ? "Đã điểm danh" : "Điểm danh", s.checkedIn ? "ui/btn_yellow_disabled" : "ui/btn_yellow", false,
                394.5f, 360, 138.8f, 33.6f, null);
            Hu.Nine(page, "Month", "ui/gift_trough", 24, 24, 24, 24, 22.3f, 435, 878.7f, 44);
            Hu.Txt(page, "MonthLabel", "Mốc tháng", 16, Hu.Hex(0x5c2e16) /* sqd.a [Đo code] */, true, TextAnchor.MiddleLeft, 38, 440, 200, 22);
            CheckinCalendar(page, s); // HUD group B: lịch tháng + mốc tháng (HudWelfareB) [Đo Frida]
        }

        // ------------------------------------------------------------------------------------------------ Bản đồ thế giới (14)

        /// <summary>
        /// Bản đồ thế giới (J2ME, com.mh.sqlf/sqla; c2s/11 "M99" → s2c/11, 08-server-map-zone.md#world-map): toàn màn, tên vùng và
        /// "(Lv.n)" ở chỗ đo trên 14-worldmap.png, vùng đang đứng chữ đỏ, nút "Vào thành", nút đóng. Ảnh nền giấy cát và hình thành
        /// trì của game chưa tìm được trong GameAssets: nền là màu cát lấy mẫu từ ảnh (tạm).
        /// </summary>
        public void WorldMap()
        {
            RectTransform root = Begin("WorldMap", false);
            Image bg = UiKit.Image("Sand", root, Hu.Hex(0xE9D2A0));
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            RectTransform map = Hu.Node(root, "Map", 0, 0, Hu.W0, Hu.H0, Edge.C);
            Hu.Put(map, Edge.C, 0, 0, Hu.W0, Hu.H0);
            // (tên, tâm tên x, y, tâm "(Lv.n)" x, y, cấp yêu cầu; −1 = không ghi). [Đo-ảnh 14]
            var towns = new (string name, float x, float y, float lx, float ly, int level)[]
            {
                ("Lam Linh", 347, 36.7f, 348, 88.9f, 120), ("Cửu Phong", 570, 30, 570.2f, 48.9f, 30), ("Thiên Môn", 818, 36.7f, 0, 0, -1),
                ("Bạch Nham", 474.7f, 86.7f, 474.7f, 106.7f, 50), ("Nguyệt Đàm", 693.6f, 61, 731.3f, 80, 100), ("Tân Trạch", 636, 96.7f, 637, 161, 110),
                ("Luyện Ngục", 287, 181, 287, 200, 30), ("Lạc Cốc", 543.6f, 194.4f, 543.6f, 214.4f, 40), ("Hồng Giang", 784.6f, 175.5f, 784.6f, 195.5f, 20),
                ("Thanh Khê", 423.6f, 287.8f, 0, 0, -1), ("Vân Sơn", 739, 264.4f, 739, 284.4f, 10), ("Cổ Phong", 247, 354.4f, 247, 373.3f, 130),
            };
            int level = hud.Character != null ? hud.Character.level : 0;
            // Vùng đang chọn chữ đỏ + bàn tay (unclassified/hand) phía trên: ảnh 14 chụp khi đứng ở Hang Bạch Hổ mà "Thanh Khê" đỏ, nên
            // đỏ là vùng đang chọn (mặc định Thanh Khê). Chạm tên vùng để chọn. Màu đỏ ff0000 [Đo Frida 30/11 Label sqbz]; CÒN MỞ: đỏ theo vùng
            // đang chọn hay vùng đang đứng (lần đọc Frida đứng ở Làng Thanh Khê nên không phân biệt được).
            var names = new Text[towns.Length];
            Image hand = null;
            void Select(int k)
            {
                for (int j = 0; j < names.Length; j++) names[j].color = j == k ? Color.red : Color.white; // ff0000 [Đo Frida 30/11 Label sqbz]
                Hu.Put(hand.rectTransform, towns[k].x - 1.6f, towns[k].y - 32, 22.5f, 27);
            }
            for (int i = 0; i < towns.Length; i++)
            {
                var t = towns[i];
                int k = i;
                names[i] = Hu.Txt(map, t.name, t.name, 21, Color.white, true, TextAnchor.MiddleCenter,
                    t.x - 80, t.y - 13, 160, 26, Edge.TL, 1.4f, Color.black); // azukibd24 viền BLACK
                if (Hu.Art != null && Hu.Art.title != null) names[i].font = Hu.Art.title;
                Hu.Click(names[i], () => Select(k));
                if (t.level >= 0)
                    Hu.Txt(map, t.name + " Lv", $"(Lv.{t.level})", 14, level < t.level ? Hu.Hex(0xff7366) : Color.black, false, // regular14 000000 / ff7366 [Đo Frida 30/11]
                   
                        TextAnchor.MiddleCenter, t.lx - 50, t.ly - 8, 100, 16);
            }
            hand = Hu.Img(map, "Hand", "unclassified/hand", 0, 0, 22, 26);
            Select(9);
            Btn(root, "Vào thành", true, 464.7f, 449, 136.6f, 37.7f, Close).transform.SetAsLastSibling();
            Hu.Put((RectTransform)root.Find("Vào thành"), Edge.B, 464.7f, 449, 136.6f, 37.7f);
            Image close = Hu.Img(root, "Close", "ui/x1/btn_close", 1015, 19, 33, 33, Edge.TR);
            Hu.Click(close, Close);
        }
    }
}
