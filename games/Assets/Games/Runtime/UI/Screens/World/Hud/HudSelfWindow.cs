using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// "Bản thân" com.g.e.sqca (chạm khung thông tin, hoặc Menu → Nhân vật): tab Trang bị / Chỉ số (com.g.t.sqax: "ĐIỂM TIỀM
    /// NĂNG", "CHỈ SỐ") / Kỹ năng (cây com.g.e.sqv); bên trái tên + hệ, "ID:" + nút copy, 10 ô trang bị quanh nhân vật, thanh
    /// HP/EXP/thể lực, ô "Ẩn Nón" (com.g.h.sqp); dưới là tiền Xu / Xu khoá / Lượng với nút +, nút "Sắp xếp". [Đo-bin chuỗi]
    /// Toạ độ đo trên 01/02/03-avatar.png (khung 102…966 × 7…488), trong khung tính từ góc trên-trái khung.
    /// Dữ liệu túi đồ, trang bị, chỉ số chưa có từ server: ô trống, số tạm trong <see cref="HudState"/>.
    /// </summary>
    sealed partial class HudWindows
    {
        // Ô trang bị: cột trái x 29, cột phải x 209, hàng 70 + 49,5 × n, ô 47 × 47; ảnh chờ ui/x1/equip_slot_placeholders
        // (10 ô: 0 mũ, 1 áo, 2 tóc, 3 huy hiệu, 4 vũ khí, 5 nhẫn, 6 cánh, 7 thú, 8 giày, 9 dây chuyền) theo ảnh 01.
        // Kiểm 30/11 bằng icon món đang mặc trong ảnh 01 so với data/icons: ô trên-trái là Nón (Vòng Anh Hùng, mã 130, icon 73,
        // loại 0, nhân vật đội trên trán; trông như dây chuyền), ô phải hàng 2 là Nhẫn (Nhẫn Quỷ, mã 366, icon 154, loại 3; trông
        // như mũ tím), ô phải hàng 3 là Dây Chuyền Chữ Thập (mã 711, icon 311, loại 9). Ô trống thấy được: trái hàng 4 tóc, hàng 5 huy hiệu; phải hàng 4 cánh,
        // hàng 5 thú. Thứ tự dưới khớp cả mười ô [Đo-ảnh 01 + bảng vật phẩm]; ảnh chờ của ô có đồ thì chưa thấy trên máy.
        static readonly int[] EquipLeft = { 0, 1, 8, 2, 3 }, EquipRight = { 4, 5, 9, 6, 7 };

        public void Self(int tab)
        {
            CharacterRecord c = hud.Character;
            HudState s = hud.State;
            RectTransform f = Dialog("Self", "Bản thân", 102, 7, 864, 481, 1, 2, 1.5f, 1);

            // Bên trái: khung panel_list 20…266 × 42…422.
            Panel(f, "Left", 20, 42, 246, 380);
            int element = c == null ? 0 : c.element == 1 ? 0 : c.element == 2 ? 1 : c.element == 4 ? 2 : 3;
            Image icon = Hu.Img(f, "Element", "unclassified/elementsicon", 31, 48.5f, 21, 21);
            if (Hu.Art != null && Hu.Art.Cell("unclassified/elementsicon", 4, element) is Sprite cell) icon.sprite = cell;
            Label(f, "Name", c != null ? c.name : "", 16, Ink, true, TextAnchor.MiddleLeft, 50.5f, 50, 160, 20);
            Label(f, "Id", "ID: " + s.id, 15, Ink, true, TextAnchor.MiddleLeft, 81, 72, 120, 18);
            Image copy = Hu.Img(f, "Copy", "ui/x1/ic_copy", 182.7f, 73.6f, 16, 16);
            Hu.Click(copy, () => { GUIUtility.systemCopyBuffer = s.id.ToString(); UiKit.Toast(f, "Đã sao chép ID"); });
            for (int i = 0; i < 5; i++)
            {
                EquipSlot(f, EquipLeft[i], 29, 70 + 49.5f * i);
                EquipSlot(f, EquipRight[i], 209, 70 + 49.5f * i);
            }
            MockEquipment(f, s); // MOCK DATA: đồ đang mặc (HudMock.cs)
            // Nhân vật giữa hai cột, chân ở (146, 253), cỡ như trên bản đồ (×0,5), quay phải. [Đo-ảnh 01]
            RectTransform stand = Hu.Node(f, "Character", 146, 253, 0, 0);
            CharacterRig rig = null;
            if (c != null && CharacterSheets.Load() != null)
            {
                rig = new CharacterRig(stand, CharacterSheets.Load(), 0.5f * Hu.S) { FacingRight = true };
                rig.Show(c, hud.Options);
            }
            // Thanh HP / EXP / thể lực: icon 29…52, thanh 55…254 cao 20, hàng 322, 345,5, 369. Rãnh ui/x1/hud_bar_trough, thanh
            // ui/x1/hud_bar_hp / hud_bar_exp / hud_bar_gold (202 × 20 ×1). Chữ trắng đậm viền tối căn giữa.
            StatBar(f, "Hp", "unclassified/i-heart", 24, 22, "ui/x1/hud_bar_hp", 322, s.maxHp > 0 ? (float)s.hp / s.maxHp : 0, $"{s.hp}/{s.maxHp}");
            StatBar(f, "Exp", "unclassified/i-star", 23, 22, "ui/x1/hud_bar_exp", 345.5f, s.expPercent / 100f, HudInfo.Percent(s.expPercent));
            StatBar(f, "Stamina", "unclassified/i-bean", 24, 23, "ui/x1/hud_bar_gold", 369, s.maxStamina > 0 ? (float)s.stamina / s.maxStamina : 0,
                $"{s.stamina}/{s.maxStamina}");
            // Ẩn Nón: ô tích ×1 checkbox_off/on 20 × 20 ở (29, 394). Bấm đổi Ẩn Nón (chỉ trên máy).
            Image hide = Hu.Img(f, "HideHat", c != null && c.hideHat ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off", 29, 394, 20, 20);
            Label(f, "HideHatLabel", "Ẩn Nón", 15, Ink, true, TextAnchor.MiddleLeft, 56, 393, 100, 22);
            Hu.Click(hide, () =>
            {
                if (c == null) return;
                c.hideHat = !c.hideHat;
                Hu.SetSprite(hide, c.hideHat ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off");
                rig?.Show(c, hud.Options);
                hud.LookChanged();
            });

            // Tiền: ô box_money 9 mảnh, icon, số, nút +. [Đo-ảnh 01: 122…281, 290…451, 459…614 × 439…470]
            Money(f, "Xu", "unclassified/m-xu", 20, 159, s.xu, true);
            Money(f, "XuLock", "unclassified/m-xu-lock", 188, 161, s.xuLock, true);
            Money(f, "Luong", "unclassified/m-gold", 356.6f, 155.4f, s.luong, false);

            // Tab: 112 × 31 ở x 386,6 / 503 / 619,4, y 43.
            var tabs = new Image[3];
            var pages = new RectTransform[3];
            string[] names = { "Trang bị", "Chỉ số", "Kỹ năng" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                pages[i] = Hu.Node(f, names[i] + " Page", 0, 0, 864, 481);
                tabs[i] = Tab(f, names[i], i == tab, 386.6f + 116.4f * i, 43, 112, 31, () =>
                {
                    for (int j = 0; j < 3; j++) { SetTab(tabs[j], j == k); pages[j].gameObject.SetActive(j == k); }
                });
            }
            BagPage(pages[0], s);
            MockBag(pages[0], s); // MOCK DATA: đồ trong túi (HudMock.cs)
            StatsPage(pages[1], s);
            SkillsPage(pages[2], s);
            for (int j = 0; j < 3; j++) pages[j].gameObject.SetActive(j == tab);
        }

        static void EquipSlot(RectTransform f, int kind, float x, float y)
        {
            Image slot = Hu.Img(f, "Equip " + kind, "ui/x1/equip_slot_placeholders", x, y, 47, 47);
            if (Hu.Art != null && Hu.Art.Cell("ui/x1/equip_slot_placeholders", 10, kind) is Sprite cell) slot.sprite = cell;
        }

        static void StatBar(RectTransform f, string name, string iconKey, float iw, float ih, string fillKey, float y, float ratio, string text)
        {
            Hu.Img(f, name + " Icon", iconKey, 40.5f - iw / 2, y + 10 - ih / 2, iw, ih);
            Hu.Img(f, name + " Trough", "ui/x1/hud_bar_trough", 55, y - 0.5f, 200, 21);
            Image fill = Hu.Img(f, name + " Fill", fillKey, 55, y, 200, 20);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = Mathf.Clamp01(ratio);
            Hu.Txt(f, name + " Text", text, 14, Color.white, true, TextAnchor.MiddleCenter, 55, y, 200, 20, Edge.TL, 1, Color.black);
        }

        void Money(RectTransform f, string name, string iconKey, float x, float w, long value, bool plus)
        {
            Hu.Nine(f, name, "ui/x1/box_money", 12, 12, 12, 12, x, 432, w, 31);
            // Icon giữ tỉ lệ ảnh: m-xu 21 × 20, m-xu-lock 24 × 20, m-gold 29 × 18 (sqh), phóng ×1,25.
            Vector2 size = iconKey.EndsWith("m-gold") ? new Vector2(29, 18) : iconKey.EndsWith("m-xu-lock") ? new Vector2(24, 20) : new Vector2(21, 20);
            size *= 1.25f;
            Hu.Img(f, name + " Icon", iconKey, x + 18 - size.x / 2, 447.5f - size.y / 2, size.x, size.y);
            Label(f, name + " Value", Dots(value), 16, Color.black, false, // regular16 000000 [Đo Frida 30/11 com.a.sqd a12]
                TextAnchor.MiddleLeft, x + 34, 432, w - 60, 31);
            // Nút + tròn cam: sqh btn_coin_plus (24 × 24), nhấn btn_coin_plus_pressed.
            if (plus) Hu.Click(Hu.Img(f, name + " Plus", "ui/btn_coin_plus", x + w - 31, 435.5f, 24, 24), TopUp);
        }

        /// <summary>Số có dấu chấm ngăn nghìn như game ("9.392.274").</summary>
        public static string Dots(long v) => v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');

        // Tab Trang bị: khung lưới 277…845 × 74…422, 10 × 5 ô 46 × 46 bước 49,4 từ (314,4; 91,3); ô khoá slot_locked. Nút "Sắp xếp"
        // btn_blue 707,7…844 × 429…467.
        void BagPage(RectTransform page, HudState s)
        {
            Panel(page, "Bag", 277, 74, 568, 348);
            for (int r = 0; r < 5; r++)
                for (int col = 0; col < 10; col++)
                {
                    int i = r * 10 + col;
                    float x = 314.4f + 49.4f * col, y = 91.3f + 49.4f * r;
                    if (i < s.bagOpen) Card(page, "Cell " + i, "ui/x1/row_card", x, y, 46, 46);
                    else Hu.Img(page, "Locked " + i, "ui/x1/slot_locked", x, y, 46, 46);
                }
            Btn(page, "Sắp xếp", true, 707.7f, 429, 136.3f, 38, null);
        }

        // Tab Chỉ số (02): "ĐIỂM TIỀM NĂNG" + số điểm còn; 4 thẻ row_card (Cường Lực, Nội Lực / Thân Pháp, Thể Lực) có nút +;
        // "CHỈ SỐ" rồi hai cột chỉ số. Tâm dòng 245 + 20 × n.
        void StatsPage(RectTransform page, HudState s)
        {
            Panel(page, "Stats", 277, 74, 568, 348);
            Label(page, "PotentialTitle", "ĐIỂM TIỀM NĂNG", 15, Ink, false, TextAnchor.MiddleLeft, 289.3f, 88, 220, 18);
            Label(page, "Potential", s.potential.ToString(), 15, Ink, false, TextAnchor.MiddleRight, 730.5f, 88, 100, 18);
            string[] attrs = { "Cường Lực", "Nội Lực", "Thân Pháp", "Thể Lực" };
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 289.3f : 563.8f, y = i < 2 ? 113 : 157.4f, w = i % 2 == 0 ? 267.7f : 265.5f;
                Card(page, attrs[i], "ui/x1/row_card", x, y, w, 36.7f);
                Label(page, attrs[i] + " Name", attrs[i], 16, Color.black, false, // regular16 000000 (một dòng đỏ ff0000 trên máy, chưa rõ luật) [Đo Frida 30/11]
                    TextAnchor.MiddleLeft, x + 6, y, 140, 36.7f);
                Label(page, attrs[i] + " Value", s.attributes.Length > i ? s.attributes[i].ToString() : "0", 16, Color.black, false, TextAnchor.MiddleRight,
                    x + w - 140, y, 104, 36.7f);
                Hu.Img(page, attrs[i] + " Plus", "ui/x1/icon_plus", x + w - 29, y + 6.7f, 23.4f, 23.4f);
            }
            Hu.Img(page, "Line1", "ui/x1/list_row_bg", 289.3f, 205, 541, 1.2f);
            Label(page, "StatsTitle", "CHỈ SỐ", 15, Ink, false, TextAnchor.MiddleLeft, 289.3f, 213, 220, 18);
            List<KeyValuePair<string, string>> stats = s.stats.Count > 0 ? s.stats : DefaultStats;
            int half = (stats.Count + 1) / 2;
            for (int i = 0; i < stats.Count; i++)
            {
                bool right = i >= half;
                int row = right ? i - half : i;
                float y = 236 + 20 * row, x = right ? 562.6f : 289.3f, vx = right ? 721.6f : 449.3f;
                Label(page, stats[i].Key, stats[i].Key, 16, Color.black, false, // tên regular16, số chelthm16, BLACK [Đo Frida 30/11]
                    TextAnchor.MiddleLeft, x, y, 160, 18);
                Label(page, stats[i].Key + " Value", stats[i].Value, 16, Color.black, true, TextAnchor.MiddleRight, vx, y, 100, 18);
            }
        }

        static readonly List<KeyValuePair<string, string>> DefaultStats = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("Cường Lực", "0"), new KeyValuePair<string, string>("Thân Pháp", "0"),
            new KeyValuePair<string, string>("Tấn Công", "0"), new KeyValuePair<string, string>("Chính Xác", "0"),
            new KeyValuePair<string, string>("Sinh Lực", "0"), new KeyValuePair<string, string>("Nội Lực", "0"),
            new KeyValuePair<string, string>("Thể Lực", "0"), new KeyValuePair<string, string>("P.Thủ", "0"),
            new KeyValuePair<string, string>("Né Tránh", "0"), new KeyValuePair<string, string>("Chí Mạng", "0%"),
        };

        // Tab Kỹ năng (03): cây 9 ô (cột x 312,7 / 403,8 / 493,8 tâm; giữa: 109,7, 230,8, 301,9; hai bên: 198,6, 265, 337 tâm y),
        // đường nối vàng; khung chi tiết bên phải "Chọn kỹ năng để xem chi tiết."; "Điểm kỹ năng: n". Ảnh kỹ năng chưa biết theo hệ:
        // ô trống (chờ dữ liệu).
        void SkillsPage(RectTransform page, HudState s)
        {
            Panel(page, "Tree", 277, 74, 253.5f, 348);
            Panel(page, "Detail", 537, 98.5f, 308, 323.5f);
            Label(page, "Points", "Điểm kỹ năng: " + s.skillPoints, 16, Color.black, false, // regular16 000000 [Đo Frida 30/11]
                TextAnchor.MiddleLeft, 536, 76, 200, 20);
            Label(page, "Hint", "Chọn kỹ năng để xem chi tiết.", 16, Color.black, false, TextAnchor.MiddleCenter, 540, 240, 302, 22);
            var gold = Hu.Hex(0xE8B04A);
            void Line(float x, float y, float w, float h)
            {
                Image l = UiKit.Image("Link", page, gold);
                l.raycastTarget = false;
                Hu.Put(l.rectTransform, x, y, w, h);
            }
            float[] cols = { 312.7f, 403.8f, 493.8f };
            Line(403.8f - 1.5f, 131, 3, 30);
            Line(312.7f, 159.7f, 181.1f, 3);
            Line(312.7f - 1.5f, 159.7f, 3, 18);
            Line(493.8f - 1.5f, 159.7f, 3, 18);
            Line(403.8f - 1.5f, 159.7f, 3, 49);
            float[][] rows = { new[] { 198.6f, 265, 337 }, new[] { 109.7f, 230.8f, 301.9f }, new[] { 198.6f, 265, 337 } };
            for (int ci = 0; ci < 3; ci++)
                for (int ri = 0; ri < 3; ri++)
                {
                    float cy = rows[ci][ri];
                    if (ri < 2) Line(cols[ci] - 1.5f, cy + 22, 3, rows[ci][ri + 1] - cy - 44);
                    Image slot = UiKit.Image("Skill " + ci + ri, page, Hu.Hex(0x22305e));
                    slot.raycastTarget = false;
                    Hu.Put(slot.rectTransform, cols[ci] - 22, cy - 22, 44, 44);
                }
        }
    }
}
