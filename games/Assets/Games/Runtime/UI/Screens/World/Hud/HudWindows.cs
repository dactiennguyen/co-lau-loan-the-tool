using System;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Lớp cửa sổ của HUD (Dialog scene2d của game nằm trên stage): khung, tiêu đề, nút đóng, tab, nút bấm dựng từ ảnh skin
    /// ui/x1 (panel_dialog_white, panel_plain, title_plate, btn_close, tab, tab_active, btn_blue, btn_gray, panel_list,
    /// row_card, frame_corner_*). Mỗi lần chỉ một cửa sổ; mở cửa sổ mới thì đóng cửa sổ cũ. Game không làm tối nền sau cửa sổ
    /// (ảnh 01, 05, 09, 16…), nhưng chặn chạm xuống bản đồ. Toạ độ cửa sổ đo trên ảnh chụp UI1 (ước lượng ±2).
    /// </summary>
    sealed partial class HudWindows
    {
        /// <summary>Chữ xanh đậm trong cửa sổ (đo ảnh 01: tên, ID, nhãn chỉ số).</summary>
        public static readonly Color Ink = Hu.Hex(0x0b1b59); // [Đo code] bảng màu com.tlgdx.twelvelord.sqb.p = "0b1b59" (clinit 0x2544304)
        /// <summary>Tiêu đề nhóm của Menu ("Nhân vật", "Xã hội"…), xanh nhạt. [Đo-ảnh 07]</summary>
        public static readonly Color GroupInk = Hu.Hex(0x416cae); // [Đo code] com.tlgdx.twelvelord.sqb.n = "416cae"
        public static readonly Color Muted = Hu.Hex(0x5f6b85); // [Đo code] "5f6b85" (bảng chuỗi com.g.r.sqa, com.g.p.sqcj, com.g.a.sqn)

        readonly RectTransform hudRoot;
        readonly WorldHud hud;
        RectTransform layer;
        GameObject current;
        string currentName;

        public HudWindows(RectTransform hudRoot, WorldHud hud)
        {
            this.hudRoot = hudRoot;
            this.hud = hud;
        }

        RectTransform Layer
        {
            get
            {
                if (layer == null) layer = Hu.Fill(hudRoot, "Windows");
                layer.SetAsLastSibling();
                return layer;
            }
        }

        public string Current => current != null ? currentName : null;

        public void Close()
        {
            if (current != null) UnityEngine.Object.Destroy(current);
            current = null;
            currentName = null;
        }

        /// <summary>Lớp chặn chạm phủ màn (trong suốt); <paramref name="outsideCloses"/>: chạm ra ngoài thì đóng (Menu).</summary>
        RectTransform Begin(string name, bool outsideCloses)
        {
            Close();
            Image block = UiKit.Image(name, Layer, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            if (outsideCloses) Hu.Click(block, Close).transition = Selectable.Transition.None;
            current = block.gameObject;
            currentName = name;
            return block.rectTransform;
        }

        /// <summary>
        /// Cửa sổ có thanh tiêu đề: panel_dialog_white 9 mảnh (viền 10, thanh xanh cao 36; đo trên ảnh ×1: thanh tiêu đề ở hàng
        /// 5…33), 4 góc frame_corner_* (vẽ 26), tấm tiêu đề title_plate (88 × 40, 9 mảnh) rộng 224 cao 35 lồi lên 4 trên mép khung,
        /// chữ trắng đậm viền xanh, nút đóng btn_close 28 × 28 cách mép phải 30, mép trên 1,6. [Đo-ảnh 01: khung 102…966 × 7…488,
        /// tấm tiêu đề 418…649 × 3…38, nút đóng 935…964 × 8…36]
        /// </summary>
        RectTransform Dialog(string name, string title, float x, float y, float w, float h,
            float growL = 0, float growT = 0, float growR = 0, float growB = 0)
        {
            // (x, y, w, h) là hộp mà toạ độ nội dung tính theo; khung thật nới thêm (growL, growT, growR, growB) cho khớp mép khung
            // đo bằng edges.py trên ảnh (mép viền xanh nhạt), không phải dời từng phần tử bên trong.
            RectTransform root = Begin(name, false);
            float fw = w + growL + growR, fh = h + growT + growB;
            // Lề 9 mảnh: 18 hai bên/dưới (gồm cả góc bo của vùng trắng), 44 trên (thanh xanh hàng 5…33 + góc bo) — lề nhỏ hơn làm
            // góc bo trong bị kéo nhoè.
            Image frame = Hu.Nine(root, "Frame", "ui/x1/panel_dialog_white", 18, 18, 44, 18, x - growL, y - growT, fw, fh, Edge.C);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, fw, fh);
            const float plateW = 224;
            Image plate = Hu.Nine(f, "TitlePlate", "ui/x1/title_plate", 20, 20, 8, 8, (fw - plateW) / 2, -4 + growT * 0, plateW, 35);
            Hu.Txt(plate.transform, "Title", title, 18, Color.white, true, TextAnchor.MiddleCenter, 0, 0, plateW, 35, Edge.TL, 1, Color.black); // chelthmbd18: trắng viền BLACK [Đo code com.mh.sqey]
            RectTransform content = Hu.Node(f, "Content", growL, growT, w, h);
            // Nút đóng btn_close vẽ 34 × 34 sát góc trên-phải khung (phần thấy được đo ~27,5, ảnh 09 và 01).
            Image close = Hu.Img(f, "Close", "ui/x1/btn_close", fw - 34, 0, 34, 34);
            Hu.Click(close, Close);
            return content;
        }

        void Corners(RectTransform f, float w, float h)
        {
            const float c = 36; // frame_corner_* 36 × 36 ×1 vẽ 1 : 1 (góc đo ~35 trên ảnh 09)
            Hu.Img(f, "CornerTL", "ui/x1/frame_corner_tl", 0, 0, c, c);
            Hu.Img(f, "CornerTR", "ui/x1/frame_corner_tr", w - c, 0, c, c);
            Hu.Img(f, "CornerBL", "ui/x1/frame_corner_bl", 0, h - c, c, c);
            Hu.Img(f, "CornerBR", "ui/x1/frame_corner_br", w - c, h - c, c, c);
        }

        static Image Panel(Transform parent, string name, float x, float y, float w, float h) =>
            Hu.Nine(parent, name, "ui/x1/panel_list", 8, 8, 8, 8, x, y, w, h);

        static Image Card(Transform parent, string name, string key, float x, float y, float w, float h) =>
            Hu.Nine(parent, name, key, 8, 8, 8, 8, x, y, w, h);

        static Text Label(Transform parent, string name, string text, float size, Color color, bool bold, TextAnchor align,
            float x, float y, float w, float h) => Hu.Txt(parent, name, text, size, color, bold, align, x, y, w, h);

        /// <summary>Nút chữ: btn_blue / btn_gray (×1, 9 mảnh), chữ trắng đậm viền tối.</summary>
        static Button Btn(Transform parent, string label, bool blue, float x, float y, float w, float h, Action click)
        {
            string key = blue ? "ui/x1/btn_blue" : "ui/x1/btn_gray";
            Image bg = Hu.Nine(parent, label, key, 14, 14, 12, 12, x, y, w, h);
            Hu.Txt(bg.transform, "Label", label, 16, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL, 1,
                Color.black); // TextButton btn-*-bd-16: chelthmbd16 trắng viền BLACK [Đo code com.g.sqe.a()]
            return Hu.Click(bg, click);
        }

        /// <summary>Tab: tab_active vàng (đang chọn) / tab xanh (116 × 50 ×1, 9 mảnh), chữ trắng đậm viền tối.</summary>
        static Image Tab(Transform parent, string label, bool active, float x, float y, float w, float h, Action click)
        {
            Image bg = Hu.Nine(parent, label, active ? "ui/x1/tab_active" : "ui/x1/tab", 14, 14, 14, 10, x, y, w, h);
            Hu.Txt(bg.transform, "Label", label, 16, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL, 1,
                Color.black); // btn-tab / btn-tab-active: chelthmbd16 trắng viền BLACK [Đo code com.g.sqe.a()]
            Hu.Click(bg, click);
            return bg;
        }

        static void SetTab(Image tab, bool active)
        {
            tab.sprite = Hu.Art != null ? Hu.Art.Sliced(active ? "ui/x1/tab_active" : "ui/x1/tab", 14, 14, 14, 10) : null;
            var o = tab.GetComponentInChildren<Outline>();
            if (o != null) o.effectColor = Color.black;
        }

        static RectTransform Scroll(Transform parent, string name, float x, float y, float w, float h, out ScrollRect scroll)
        {
            RectTransform view = Hu.Node(parent, name, x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, h * Hu.S);
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;
            return content;
        }

        static void ContentHeight(RectTransform content, float h) => content.sizeDelta = new Vector2(0, h * Hu.S);

        // ---------------------------------------------------------------------------------------------------- Chưa làm

        /// <summary>Mục chưa dựng được giống game: cửa sổ nhỏ "Chưa làm".</summary>
        public void Todo(string title)
        {
            RectTransform f = Dialog("Todo", title, 359, 180, 350, 140);
            Label(f, "Text", "Chưa làm", 16, Ink, false, TextAnchor.MiddleCenter, 0, 50, 350, 40);
        }

        // ---------------------------------------------------------------------------------------------------- Menu ≡

        /// <summary>
        /// Menu ≡: com.g.e.sqbl (Dialog). Rộng 300 (màn dọc: min(300, 0,82 × rộng)), table3.top().right().padTop(150) → khung dính
        /// mép phải, đỉnh ở y 150 (đo 07-menu: 768…1068 × 152…490). Tiêu đề "Menu". Bốn nhóm, mỗi mục com.g.t.sqce(icon, ảnh cũ, nhãn,
        /// id) trong lưới 4 cột com.g.t.sqcc. [Đo-bin sqbl.java:53-97] Đo ảnh: tiêu đề nhóm tâm y 211,7 (+84 mỗi nhóm), icon 44 tâm
        /// +31, nhãn tâm +62,5; cột tâm x 812,5 + 70 × cột; vùng cuộn 200…462. Chạm ra ngoài thì đóng.
        /// </summary>
        public void Menu()
        {
            RectTransform root = Begin("Menu", true);
            // Khung đo (edges.py): 768…1068 × 150…492.
            Image frame = Hu.Nine(root, "Frame", "ui/x1/panel_plain", 16, 16, 16, 16, 768, 150, 300, 342, Edge.TR);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, 300, 342);
            Label(f, "Title", "Menu", 18, Ink, false, TextAnchor.MiddleCenter, 0, 29, 300, 22);

            RectTransform content = Scroll(f, "Items", 4, 50, 292, 262, out _);
            var groups = new (string name, (string icon, string label, Action open)[] items)[]
            {
                ("Nhân vật", new (string, string, Action)[]
                {
                    ("unclassified/i-char", "Nhân vật", () => hud.OpenSelf(0)),           // id 1 → com.g.e.sqca
                    ("unclassified/i-title-badge", "Danh hiệu", Titles),                               // id 14 → com.g.r.sqa
                    ("unclassified/i-task", "Nhiệm vụ", () => Quests()),                 // id 3 → com.g.e.sqir
                    ("unclassified/i-book", "Bảo điển", BaoDien),                          // id 8 → com.g.e.sqr
                }),
                ("Xã hội", new (string, string, Action)[]
                {
                    ("unclassified/i-friend", "Bạn bè", Friends),                        // id 6 → com.g.e.sqbe
                    ("unclassified/i-clan", "Sứ quân", () => Clan()),                     // id 12 → com.g.p.sqi
                    ("unclassified/i-ctg", "Thế Giới", World),                           // id 5 → com.g.e.sqkb (HudWindowsB)
                    ("unclassified/i-social", "Cộng đồng", Community),                      // id 16 → com.g.e.sqai (HudWindowsB)
                }),
                ("Thương quán", new (string, string, Action)[]
                {
                    ("unclassified/i-market", "Bảo Các", Market),                           // id 17 → Chợ trời com.g.e.sqdi [Suy luận] (HudWindowsB)
                    ("ui/btn_topup", "Nạp Lượng", TopUp),                                    // id 18, chỉ khi IAP bật → com.g.g.sqag
                    ("unclassified/i-rank", "BXH", Ranking),                              // id 7 → com.g.e.sqfr, c2s/1254 (HudWindowsB)
                }),
                ("Hệ thống", new (string, string, Action)[]
                {
                    ("unclassified/i-tutorial", "Cẩm nang", Guide),                           // id 9 → com.g.e.sqbw (HudGuide)
                    ("unclassified/i-config", "Cài đặt", Settings),                        // id 13 → com.g.e.sqgn
                    ("unclassified/i-logout", "Đăng xuất", hud.AskLogout),                // id 10
                }),
            };
            // Toạ độ trong vùng cuộn: gốc (772, 200) trên stage.
            for (int g = 0; g < groups.Length; g++)
            {
                float top = 11.7f + 84 * g;
                Label(content, groups[g].name, groups[g].name, 15, GroupInk, false, TextAnchor.MiddleLeft, 6, top - 10, 200, 20);
                for (int i = 0; i < groups[g].items.Length; i++)
                {
                    var item = groups[g].items[i];
                    float cx = 812.5f + 70 * i - 772;
                    Image icon = Hu.Img(content, item.label, item.icon, cx - 22, top + 31 - 22, 44, 44);
                    Action open = item.open;
                    Hu.Click(icon, () => open());
                    Label(icon.transform, "Label", item.label, 14, Ink, false, // regular14 0b1b59 [Đo Frida 30/11 com.a.sqd a12]
                        TextAnchor.MiddleCenter, -13, 44 + 1.5f, 70, 18);
                }
            }
            ContentHeight(content, 84 * groups.Length + 4);
        }
    }
}
