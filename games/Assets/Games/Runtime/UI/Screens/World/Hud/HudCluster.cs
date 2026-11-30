using System;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cụm góc trên-phải com.g.t.sqfq (WidgetGroup, setBounds(W − 300, H − 150, 300, 150)): 4 nút tròn (Thư, Nạp, Menu,
    /// Bản đồ), tên map, ô "Khu N", hàng sự kiện thu/mở được. Hằng của lớp (Java): c = 44 cỡ icon, d = 10 khoảng cách,
    /// i = 40 cỡ nút tròn, j = 14, s = 10 lề phải, w = 0,25f thời gian trượt; chạm xử lý ở com.g.t.sqfr.touchDown
    /// (native 0x390d584). Vị trí từng phần đo trên 00-map.png / 26-collapsed.png (±1 đơn vị) vì các Rectangle D…N của sqfq
    /// chỉ tính lúc chạy. Mọi phần neo góc trên-phải (x ghi theo stage rộng 1068).
    /// </summary>
    sealed class HudCluster
    {
        public sealed class Actions
        {
            public Action mail, topup, menu, map, zone, events, welfare, baoDien, bachHo, auto;
        }

        readonly Text mapName, zoneText;
        readonly GameObject mailDot, welfareDot;
        readonly RectTransform row;
        readonly HudSlide slide;
        bool open;
        Vector2 rowHome;

        /// <summary>Hàng thu lại thì trượt sang phải 280 = 5 × 54 + 10 (26-collapsed: mũi tên 764,6 → 1044,4). [Đo-ảnh]</summary>
        const float CollapseShift = 280;

        public HudCluster(RectTransform parent, Actions a)
        {
            RectTransform root = UiKit.Stretch(UiKit.Node("Cluster", parent));

            // Nền mờ sau tên map và ô Khu: đen trong suốt 918…1068 × 22…50 (ảnh tối đi ~0,42, khớp ui/x1/dim_overlay alpha 0,4).
            // [Đo-ảnh; tên ảnh: CÒN MỞ — com.g.t.sqfq tự vẽ, không có trong cây actor]
            Hu.Img(root, "NameBacking", "ui/x1/dim_overlay", 918, 22, 150, 28, Edge.TR);
            // Nút tròn vẽ 44 × 44 (hằng c = U = 44; phần đặc đo 42,7 khớp 86/88 của ảnh), bước 50, mép trên 14 (hằng j = 14):
            // thư 718, nạp 768, menu 818, bản đồ 868 (W − 350 … W − 200), tâm 740/790/840/890 × 36. [Đo-ảnh + hằng]
            Round(root, "Mail", "ui/btn_mail", 718, a.mail);
            Round(root, "Topup", "ui/btn_topup", 768, a.topup);
            Round(root, "Menu", "unclassified/iconmenu", 818, a.menu);
            Round(root, "Map", "ui/btn_map", 868, a.map);
            // Chấm đỏ thư: tròn ~12 tâm (752,5; 18,5). [Đo-ảnh; tên ảnh badge_dot_red: CÒN MỞ]
            mailDot = Hu.Img(root, "MailDot", "ui/x1/badge_dot_red", 746.5f, 12.5f, 12, 12, Edge.TR).gameObject;

            // Tên map: chữ thường trắng, tâm (992, 35). [Đo-ảnh]
            mapName = Hu.Txt(root, "MapName", "", 16.5f, Color.white, false, // regular16 trắng [Đo Frida 30/11 com.a.sqd a14]
                TextAnchor.MiddleCenter, 912, 24, 160, 22, Edge.TR);

            // Ô Khu 919,5…1067,5 × 53…78 (phần vàng quét được 921,5…1065 × 54,9…75,8): 9 mảnh A = new sql(sqh.bn = quest-tab-active, 20, 20, 9, 0) (lề tính theo điểm ảnh bản ×2 = 10, 10, 4,5, 0 đơn vị) — lề dưới 0 nên vẽ nửa trên rồi
            // lật dọc cho nửa dưới (ảnh chụp đối xứng trên/dưới, hai vệt sáng ở mép trái). [Đo-bin 9 mảnh; Đo-ảnh chỗ; cách lật nửa dưới: CÒN MỞ]
            RectTransform zone = Hu.Node(root, "Zone", 919.5f, 53, 148, 25, Edge.TR);
            Hu.Nine(zone, "Top", "unclassified/quest-tab-active", 10, 10, 4.5f, 0, 0, 0, 148, 12.5f);
            Image bottom = Hu.Nine(zone, "Bottom", "unclassified/quest-tab-active", 10, 10, 4.5f, 0, 0, 25, 148, 12.5f);
            bottom.rectTransform.localScale = new Vector3(1, -1, 1);
            zoneText = Hu.Txt(zone, "Text", "", 14, Color.white, true, TextAnchor.MiddleCenter, 40, 1, 51, 23, Edge.TL, 1);
            // Mũi tên menu-tamgiac2 (40 × 26) vẽ 14 × 9,5 ở 1043…1056, 62,5…72. [Đo-ảnh]
            Hu.Img(zone, "Arrow", "unclassified/menu-tamgiac2", 123.5f, 9.5f, 14, 9.5f);
            Hu.Click(Hu.Hit(zone, "Tap", 0, 0, 148, 25), a.zone);

            // Hàng sự kiện: mũi tên menu-tamgiac vẽ nguyên cỡ 26 × 40, tâm (775,25; 102,25); icon c = 44 bước c + d = 54, icon phải nhất
            // ở W − s − c = 1014, mép trên 88; nhãn dưới icon tâm y 137,5, chữ đậm trắng viền đen. [Đo-ảnh + hằng c, d, s]
            row = Hu.Node(root, "QuickRow", 0, 0, Hu.W0, 150, Edge.TR);
            rowHome = row.anchoredPosition;
            slide = row.gameObject.AddComponent<HudSlide>();
            slide.seconds = 0.25f; // sqfq.w = 0,25f, sqfd(0.25f, sqlr.g())
            // Ảnh menu-tamgiac gốc chỉ sang phải; trên màn chỉ sang trái ở cả hai trạng thái (00-map, 26-collapsed) → vẽ lật ngang.
            // Nền mờ của hàng 790…1068 × 83…146 (dim_overlay), trượt cùng hàng: ảnh 26-collapsed không còn vệt tối. [Đo-ảnh]
            Hu.Img(row, "RowBacking", "ui/x1/dim_overlay", 790, 83, 278, 63);
            Image arrow = Hu.Img(row, "Toggle", "unclassified/menu-tamgiac", 762.25f, 82.25f, 26, 40);
            Hu.FlipX(arrow.rectTransform);
            Hu.Click(arrow, Toggle);
            string[] names = { "Sự kiện", "Phúc lợi", "Bảo điển", "Bạch Hổ", "Tự động" };
            string[] icons = { "unclassified/i-event", "unclassified/icon10", "unclassified/i-book", "unclassified/i-tiger", "unclassified/i-auto" };
            Action[] taps = { a.events, a.welfare, a.baoDien, a.bachHo, a.auto };
            for (int i = 0; i < names.Length; i++)
            {
                float x = 1014 - (names.Length - 1 - i) * 54;
                Image icon = Hu.Img(row, names[i], icons[i], x, 88, 44, 44);
                Hu.Click(icon, taps[i]);
                {
                    // chelthmsd12: chelthm 12 trắng, bóng sqb.v = Color(0, 0, 0, 0.75) (không viền) [Đo Frida 30/11 com.a.sqd a12; Đo code sqey + bảng màu]
                    Text label = Hu.Txt(row, names[i] + " Label", names[i], 12, Color.white, true, TextAnchor.MiddleCenter, x - 13, 128, 70, 15, Edge.TL);
                    var shadow = label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color(0, 0, 0, 0.75f);
                    shadow.effectDistance = new Vector2(1 * Hu.S, -1 * Hu.S);
                }
                if (i == 1) welfareDot = Hu.Img(row, "WelfareDot", "ui/x1/badge_dot_red", x + 32, 86.7f, 12, 12).gameObject;
            }
            open = HudPrefs.QuickGridOpen;
            Place(true);
        }

        void Round(RectTransform root, string name, string key, float x, Action tap)
        {
            Image img = Hu.Img(root, name, key, x, 14, 44, 44, Edge.TR);
            Hu.Click(img, tap);
        }

        public bool Open => open;

        public void Toggle()
        {
            open = !open;
            HudPrefs.QuickGridOpen = open;
            Place(false);
        }

        void Place(bool instant) => slide.Go(rowHome + new Vector2(open ? 0 : CollapseShift * Hu.S, 0), instant);

        public void SetOpen(bool value, bool instant)
        {
            open = value;
            Place(instant);
        }

        public void Show(string map, HudState s)
        {
            mapName.text = map ?? "";
            zoneText.text = "Khu " + s.zone;
            mailDot.SetActive(s.mailDot);
            welfareDot.SetActive(s.welfareDot);
        }
    }
}
