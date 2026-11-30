using System;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bảng nhiệm vụ bên trái: com.g.t.sqeb, cỡ (260, 106) (240 khi màn dọc), setPosition(0, H − 285) → y 179…285; tab
    /// com.g.t.sqdz (x 30, rộng 72, cao 22, khoảng 10; ảnh quest-tab-active / quest-tab-inactive 104 × 22, 9 mảnh). Chuỗi của
    /// lớp: "NHIỆM VỤ", "Chưa có nhiệm vụ", "Nhiệm vụ hằng ngày", "Đang tìm đường...". Thu/mở bằng sqfd(0,25, sqlr.f()), nhớ ở
    /// <c>hud_quest_panel</c>. Chạm dòng nhiệm vụ = tự tìm đường. Chữ đo trên 00-map.png. [Đo-bin + Đo-ảnh]
    /// </summary>
    sealed class HudQuest
    {
        readonly Image mainTab, sideTab, arrow;
        readonly Text title, goal, hint;
        readonly RectTransform body;
        readonly HudSlide slide;
        Vector2 home;
        bool side, open;
        HudState state;

        public event Action PathFind;

        public HudQuest(RectTransform parent)
        {
            RectTransform root = Hu.Node(parent, "Quest", 0, 150, 290, 140);
            body = Hu.Node(root, "Body", 0, 0, 290, 140);
            home = body.anchoredPosition;
            slide = body.gameObject.AddComponent<HudSlide>();
            slide.seconds = 0.25f;

            // Tab Chính 30…102, Phụ 112…184, y 157…179 (toạ độ trong root: trừ 150).
            mainTab = Tab(body, "Chính", 30, () => Select(false));
            sideTab = Tab(body, "Phụ", 112, () => Select(true));

            // Tiêu đề vàng đậm (mép trái 28, chữ hoa 183…195), mục tiêu xanh lá (mép trái 30, tâm ~207), "Ấn để tìm đường" xám (tâm ~224).
            title = Hu.Txt(body, "Title", "", 16, new Color32(0xff, 0xd7, 0x00, 0xff), true, TextAnchor.MiddleLeft, 28, 29, 250, 21); // Color.GOLD [Đo code com.g.t.sqeb.k/m/n]
            goal = Hu.Txt(body, "Goal", "", 14, Hu.Hex(0x00ff00), true, TextAnchor.MiddleLeft, 30, 48, 250, 18); // Color.GREEN [Đo code com.g.t.sqeb.a/n]
            hint = Hu.Txt(body, "Hint", "Ấn để tìm đường", 14, Hu.Hex(0xd1d1d1), true, TextAnchor.MiddleLeft, 30, 65, 250, 18); // d1d1d1 [Đo Frida 30/11 Label, chelthm14]
            Image tap = Hu.Hit(body, "Tap", 26, 29, 234, 77);
            Hu.Click(tap, () => PathFind?.Invoke());

            // Mũi tên thu bảng: menu-tamgiac nguyên cỡ 26 × 40, phần đặc 2,8…23,6 × 182…215,4 (quét điểm ảnh). [Đo-ảnh]
            arrow = Hu.Img(root, "Toggle", "unclassified/menu-tamgiac", 0.2f, 28.7f, 26, 40);
            Hu.Click(arrow, Toggle);
            open = HudPrefs.QuestPanelOpen;
            Place(true);
        }

        Image Tab(RectTransform parent, string label, float x, Action tap)
        {
            // 9 mảnh (20, 20, 9, 0) theo điểm ảnh của bản ×2 = 10, 10, 4,5, 0 đơn vị: góc bo nhỏ như ảnh chụp (tab thấy rộng ~69).
            Image bg = Hu.Nine(parent, label, "unclassified/quest-tab-active", 10, 10, 4.5f, 0, x, 7, 72, 22);
            Hu.Txt(bg.transform, "Label", label, 14, Color.white, true, TextAnchor.MiddleCenter, 0, 0, 72, 22, Edge.TL, 1);
            Hu.Click(bg, tap);
            return bg;
        }

        void SetTab(Image tab, bool active)
        {
            string key = active ? "unclassified/quest-tab-active" : "unclassified/quest-tab-inactive";
            tab.sprite = Hu.Art != null ? Hu.Art.Sliced(key, 10, 10, 4.5f, 0) : null;
        }

        void Select(bool sideQuest)
        {
            side = sideQuest;
            if (state != null) Show(state);
        }

        void Toggle()
        {
            open = !open;
            HudPrefs.QuestPanelOpen = open;
            Place(false);
        }

        /// <summary>Thu lại: bảng trượt ra mép trái, mũi tên lật quay sang phải. CÒN MỞ: chưa đọc trạng thái thu (khoảng trượt −290 giữ tạm).</summary>
        void Place(bool instant)
        {
            slide.Go(home + new Vector2(open ? 0 : -290 * Hu.S, 0), instant);
            // Mở: mũi tên chỉ sang trái (ảnh gốc chỉ phải, vẽ lật) như 00-map; thu: chỉ sang phải.
            Hu.Put(arrow.rectTransform, 0.2f, 28.7f, 26, 40);
            Hu.FlipX(arrow.rectTransform, open);
        }

        public void Show(HudState s)
        {
            state = s;
            SetTab(mainTab, !side);
            SetTab(sideTab, side);
            string t = side ? s.sideQuestTitle : s.questTitle, g = side ? s.sideQuestGoal : s.questGoal;
            bool has = !string.IsNullOrEmpty(t);
            title.text = has ? t : "Chưa có nhiệm vụ";
            goal.text = has && !string.IsNullOrEmpty(g) ? "- " + g : "";
            hint.gameObject.SetActive(has);
        }
    }
}
