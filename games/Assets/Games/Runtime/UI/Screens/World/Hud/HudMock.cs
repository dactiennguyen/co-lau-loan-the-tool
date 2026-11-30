using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// MOCK DATA: túi đồ, ô trang bị, phần đính kèm của thư — dữ liệu chưa có trường trong các phần HudState khác. Đổ bởi
    /// <see cref="MockWorld"/> khi chưa có server; gói server (s2c/9 đuôi trang bị, s2c/42, s2c/1187, s2c/1215) sẽ đổ vào đây sau.
    /// </summary>
    public sealed partial class HudState
    {
        /// <summary>Túi: ô i là <c>bagItems[i]</c> (null: ô trống), tối đa <see cref="bagOpen"/> ô.</summary>
        public List<ItemStack> bagItems = new List<ItemStack>();
        /// <summary>Đồ đang mặc theo ô của cửa sổ Bản thân (<see cref="ItemCatalog.EquipKind"/>: 0 nón … 9 dây chuyền).</summary>
        public ItemStack[] equipped = new ItemStack[10];

        /// <summary>Nội dung và quà đính kèm của một thư (s2c/1215 có cả hai; lớp <see cref="Mail"/> chỉ giữ dòng danh sách).</summary>
        public sealed class MailExtra
        {
            public string body = "";
            public List<ItemStack> items = new List<ItemStack>();
        }

        public Dictionary<Mail, MailExtra> mailExtras = new Dictionary<Mail, MailExtra>();
        /// <summary><see cref="MockWorld.Fill"/> đã đổ dữ liệu giả vào đây.</summary>
        public bool mockFilled;
    }

    /// <summary>
    /// MOCK DATA: vẽ đồ thật trong ô trang bị, ô túi của Bản thân, quà trong thư, và bảng chi tiết khi chạm một món. Các nút chỉ
    /// đổi dữ liệu trên máy qua <see cref="MockWorld"/>.
    /// </summary>
    sealed partial class HudWindows
    {
        static ItemCatalog Items => ItemArt.Catalog;

        /// <summary>
        /// Ô vật phẩm như túi đồ của game (ảnh 01): hình i&lt;icon&gt; có sẵn khung màu phủ cả ô; ổ khoá nhỏ góc trên-trái khi khoá
        /// giao dịch; số lượng góc dưới-phải cho món xếp chồng (kể cả 1), "+N" cho đồ đã cường hoá. [Đo-ảnh 01; cỡ chữ ước lượng]
        /// </summary>
        static Image ItemSlot(Transform parent, string name, ItemStack it, float x, float y, float size, Action click)
        {
            ItemDef d = Items.Get(it.itemId);
            Sprite icon = d != null ? ItemArt.Icon(d.icon) : null;
            Image cell;
            if (icon != null)
            {
                cell = UiKit.Image(name, parent, Color.white, icon);
                Hu.Put(cell.rectTransform, x, y, size, size);
            }
            else
            {
                cell = Card(parent, name, "ui/x1/row_card", x, y, size, size);
                Hu.Para(cell.transform, "Name", d?.name ?? it.itemId.ToString(), 10, Muted, false, TextAnchor.MiddleCenter, 2, 2, size - 4, size - 4);
            }
            if (it.durability == 0) cell.color = new Color(1, 0.55f, 0.55f, 1);
            if (it.locked) Hu.Img(cell.transform, "Lock", "unclassified/lock2", 2, 1, 10, 12);
            string corner = d != null && d.Stackable ? Dots(it.quantity) : it.plus > 0 ? "+" + it.plus : "";
            if (corner.Length > 0)
                Hu.Txt(cell.transform, "Qty", corner, 12, Color.white, true, TextAnchor.LowerRight, 0, 0, size - 3, size - 1, Edge.TL, 1);
            if (click != null) Hu.Click(cell, click);
            else cell.raycastTarget = false;
            return cell;
        }

        /// <summary>Đồ đang mặc trong 10 ô quanh nhân vật (cùng toạ độ với <see cref="EquipSlot"/>).</summary>
        void MockEquipment(RectTransform f, HudState s)
        {
            for (int i = 0; i < 5; i++)
            {
                foreach (var (kind, x) in new[] { (EquipLeft[i], 29f), (EquipRight[i], 209f) })
                {
                    ItemStack it = s.equipped[kind];
                    if (it == null) continue;
                    int k = kind;
                    ItemSlot(f, "Worn " + kind, it, x, 70 + 49.5f * i, 47, () => ItemInfo(it, k, -1));
                }
            }
        }

        /// <summary>Đồ trong túi, cùng lưới với <see cref="BagPage"/>; nút Sắp xếp dồn các món về đầu túi.</summary>
        void MockBag(RectTransform page, HudState s)
        {
            for (int i = 0; i < s.bagItems.Count && i < s.bagOpen && i < 50; i++)
            {
                ItemStack it = s.bagItems[i];
                if (it == null) continue;
                int slot = i;
                ItemSlot(page, "Item " + i, it, 314.4f + 49.4f * (i % 10), 91.3f + 49.4f * (i / 10), 46, () => ItemInfo(it, -1, slot));
            }
            Transform sort = page.Find("Sắp xếp");
            if (sort != null && sort.GetComponent<Button>() is Button b)
                b.onClick.AddListener(() => { MockWorld.Sort(s); hud.OpenSelf(0); });
        }

        static string ElementName(int e) => e == 1 ? "Hỏa" : e == 2 ? "Lôi" : e == 4 ? "Thủy" : "";

        /// <summary>
        /// Bảng chi tiết một món (popup game, docs/app/events/12-skills-items.md#hiển-thị-vật-phẩm): hình, biểu tượng hệ + tên (+N)
        /// màu theo phẩm chất, "Phẩm chất: …", loại và yêu cầu cấp, độ bền (đỏ khi 0), từng dòng chỉ số theo mẫu it0, "Bộ cùng hệ
        /// (n/4)", mô tả với vật phẩm thường. Nút như popup trên máy: đồ đang mặc "Cởi ra", "Sửa chữa"; đồ trong túi "Trang bị",
        /// "Vứt bỏ"; vật phẩm dùng được "Sử dụng". [Nội dung Đo (popup 31/10); khung, cỡ, chỗ đặt Suy luận: chưa đọc lớp popup trong .so]
        /// </summary>
        public void ItemInfo(ItemStack it, int wornKind, int bagSlot)
        {
            if (current == null || it == null) return;
            HudState s = hud.State;
            CharacterRecord c = hud.Character;
            ItemDef d = Items.Get(it.itemId) ?? new ItemDef { id = it.itemId, name = "Vật phẩm " + it.itemId };

            // Lớp chặn trong cửa sổ đang mở: chạm ra ngoài bảng thì đóng bảng, cửa sổ dưới vẫn giữ.
            Transform old = current.transform.Find("ItemInfo");
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            Image block = UiKit.Image("ItemInfo", current.transform, new Color(0, 0, 0, 0.35f));
            UiKit.Stretch(block.rectTransform);
            GameObject popup = block.gameObject;
            Hu.Click(block, () => UnityEngine.Object.Destroy(popup)).transition = Selectable.Transition.None;

            var lines = new List<(string text, Color color)>();
            if (d.IsEquipment && it.quality > 0) lines.Add(("Phẩm chất: " + ItemCatalog.QualityNames[Mathf.Clamp(it.quality, 0, 3)], QualityColor(it.quality)));
            if (d.IsEquipment)
                lines.Add(($"{ItemCatalog.TypeName(d.type)}    Yêu cầu cấp: {d.level}", (c != null && c.level < d.level) ? Hu.Hex(0xD02020) : Ink));
            if (d.durability > 0 && it.durability >= 0)
                lines.Add(($"Độ bền: {it.durability}/{d.durability}", it.durability == 0 ? Hu.Hex(0xD02020) : Ink));
            foreach (var st in it.stats) lines.Add((Items.StatText(st.Key, st.Value), Hu.Hex(0x1f9a2e)));
            if (d.IsEquipment && it.element > 0)
            {
                // Bộ 4 món: nón, áo, vũ khí, nhẫn (Cẩm nang: đủ 4 món cùng hệ +8% tấn công, +8% sinh lực). [Bốn ô nào: Suy luận]
                int same = 0;
                foreach (int k in new[] { 0, 1, 4, 5 }) if (s.equipped[k] is ItemStack w && w.element == it.element) same++;
                lines.Add(($"Bộ cùng hệ ({same}/4)", same >= 4 ? Hu.Hex(0x1f9a2e) : Muted));
            }
            if (it.durability == 0) lines.Add(("Cần 1 búa để sửa chữa", Hu.Hex(0xD02020)));
            if (d.Stackable) lines.Add(("Số lượng: " + Dots(it.quantity), Ink));
            if (it.locked) lines.Add(("Đã khoá, không giao dịch được", Muted));

            string desc = d.IsEquipment ? "" : d.description;
            const float W = 380, Pad = 16, Line = 21;
            float descH = desc.Length == 0 ? 0 : 20 * Mathf.Max(1, Mathf.CeilToInt(desc.Length / 40f)) + 4;
            float h = Pad + 60 + 8 + Line * lines.Count + descH + 12 + 40 + Pad;
            float x = (1068 - W) / 2, y = Mathf.Max(20, (500 - h) / 2);
            Image frame = Hu.Nine(block.transform, "Frame", "ui/x1/panel_plain", 16, 16, 16, 16, x, y, W, h);
            frame.raycastTarget = true; // chạm trong bảng không đóng bảng
            RectTransform f = frame.rectTransform;
            Corners(f, W, h);

            ItemSlot(f, "Icon", it, Pad, Pad, 60, null);
            float nx = Pad + 72;
            if (it.element > 0)
            {
                int ei = it.element == 1 ? 0 : it.element == 2 ? 1 : 2;
                Image el = Hu.Img(f, "Element", "unclassified/elementsicon", nx, Pad + 4, 21, 21);
                if (Hu.Art != null && Hu.Art.Cell("unclassified/elementsicon", 4, ei) is Sprite cell) el.sprite = cell;
                nx += 25;
            }
            string title = d.name + (it.plus > 0 ? " +" + it.plus : "");
            Label(f, "Name", title, 18, it.quality > 0 ? QualityColor(it.quality) : Ink, true, TextAnchor.MiddleLeft, nx, Pad + 2, W - nx - Pad, 26);
            string sub = d.IsEquipment && it.element > 0 ? "Hệ " + ElementName(it.element) : d.IsEquipment ? "" : ItemCatalog.TypeName(d.type);
            Label(f, "Sub", sub, 14, Muted, false, TextAnchor.MiddleLeft, Pad + 72, Pad + 32, W - Pad * 2 - 72, 20);

            float ly = Pad + 68;
            for (int i = 0; i < lines.Count; i++)
                Label(f, "Line " + i, lines[i].text, 15, lines[i].color, false, TextAnchor.MiddleLeft, Pad, ly + Line * i, W - Pad * 2, Line);
            ly += Line * lines.Count;
            if (desc.Length > 0)
                Hu.Para(f, "Desc", desc, 14, Muted, false, TextAnchor.UpperLeft, Pad, ly + 2, W - Pad * 2, descH);

            void Done(string msg)
            {
                UnityEngine.Object.Destroy(popup);
                hud.OpenSelf(0);
                hud.LookChanged();
                if (!string.IsNullOrEmpty(msg) && current != null) UiKit.Toast(current.transform, msg);
            }

            var buttons = new List<(string label, bool blue, Action act)>();
            if (wornKind >= 0)
            {
                buttons.Add(("Cởi ra", true, () => Done(MockWorld.Unequip(s, c, wornKind))));
                if (d.durability > 0) buttons.Add(("Sửa chữa", false, () => Done(MockWorld.Repair(s, wornKind))));
            }
            else if (bagSlot >= 0)
            {
                if (d.IsEquipment) buttons.Add(("Trang bị", true, () => Done(MockWorld.Equip(s, c, bagSlot))));
                else if (d.type == 20 || d.type == 23 || d.type == 24 || d.type == 29)
                    buttons.Add(("Sử dụng", true, () => Done(MockWorld.Use(s, bagSlot))));
                buttons.Add(("Vứt bỏ", false, () =>
                    UiKit.Confirm(current.transform, "Vứt bỏ", $"Vứt bỏ {d.name}? Món sẽ mất hẳn.", () => Done(MockWorld.Drop(s, bagSlot)))));
            }
            const float bw = 120, bh = 38, gap = 16;
            float bx = (W - (buttons.Count * bw + Mathf.Max(0, buttons.Count - 1) * gap)) / 2;
            foreach (var b in buttons)
            {
                Btn(f, b.label, b.blue, bx, h - Pad - bh, bw, bh, b.act);
                bx += bw + gap;
            }
        }

        /// <summary>
        /// Hòm thư: chạm một dòng thì khung phải hiện tiêu đề, người gửi, nội dung và quà đính kèm (ô vật phẩm, chạm xem chi tiết);
        /// nút Nhận / Nhận hết nhận quà vào túi trên máy. [Chỗ đặt theo khung có sẵn của HudPanels.Mail; nội dung Suy luận]
        /// </summary>
        void MockMail(RectTransform f, RectTransform list, HudState s)
        {
            if (s.mailExtras.Count == 0) return;
            Transform pick = f.Find("Pick"), none = f.Find("NoItem");
            RectTransform detail = Hu.Node(f, "MailDetail", 371.4f, 81.5f, 338.6f, 294.5f);
            HudState.Mail selected = null;

            void Show(HudState.Mail m)
            {
                selected = m;
                m.read = true;
                for (int i = detail.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(detail.GetChild(i).gameObject);
                if (pick != null) pick.gameObject.SetActive(false);
                s.mailExtras.TryGetValue(m, out HudState.MailExtra extra);
                Label(detail, "Title", m.title, 16, Ink, true, TextAnchor.MiddleLeft, 14, 10, 310, 22);
                Label(detail, "From", "Người gửi: " + m.sender + "    " + m.time, 13, Muted, false, TextAnchor.MiddleLeft, 14, 34, 310, 18);
                Hu.Para(detail, "Body", extra?.body ?? "", 14, Ink, false, TextAnchor.UpperLeft, 14, 58, 310, 160);
                bool hasItems = extra != null && extra.items.Count > 0;
                if (none != null) none.gameObject.SetActive(!hasItems);
                if (hasItems)
                    for (int i = 0; i < extra.items.Count && i < 6; i++)
                    {
                        ItemStack it = extra.items[i];
                        Image cell = ItemSlot(detail, "Gift " + i, it, 14 + 52 * i, 236, 46, () => ItemInfo(it, -1, -1));
                        if (m.claimed) cell.color = new Color(1, 1, 1, 0.45f);
                    }
                if (m.claimed && hasItems)
                    Label(detail, "Claimed", "Đã nhận", 14, Muted, true, TextAnchor.MiddleRight, 14, 214, 310, 20);
            }

            for (int i = 0; i < list.childCount && i < s.mails.Count; i++)
            {
                HudState.Mail m = s.mails[i];
                if (list.GetChild(i).GetComponent<Image>() is Image row) Hu.Click(row, () => Show(m));
            }
            void Claim(bool all)
            {
                string msg = "";
                foreach (HudState.Mail m in all ? new List<HudState.Mail>(s.mails) : new List<HudState.Mail> { selected })
                    if (m != null && !m.claimed && s.mailExtras.TryGetValue(m, out var e) && e.items.Count > 0) msg = MockWorld.ClaimMail(s, m);
                s.mailDot = s.mails.Exists(m => !m.read);
                Mail();
                if (msg.Length > 0 && current != null) UiKit.Toast(current.transform, msg);
            }
            foreach (var (label, all) in new[] { ("Nhận", false), ("Nhận hết", true) })
                if (f.Find(label)?.GetComponent<Button>() is Button b)
                {
                    b.onClick.RemoveAllListeners();
                    bool a = all;
                    b.onClick.AddListener(() => Claim(a));
                }
        }
    }
}
