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

        // ------------------------------------------------------------------------------------------------ Màu đọc từ code
        // Bảng màu com.tlgdx.twelvelord.sqb (clinit 0x2544304: Color.valueOf chuỗi hex của bảng chuỗi lớp; a = new Color(0,4; 0,4;
        // 0,4; 1)), phẩm chất com.mh.s.sqm.h = {sqb.p, sqb.w, sqb.x, sqb.y} theo field4 0…3 (clinit 0x1edbb98). [Đo code]
        // Kiểm lại trên ảnh máy captures/item1-2026-11-30 (02-worn-weapon, 03-potion): đúng từng màu (ink.py).

        /// <summary>Màu tên vật phẩm theo phẩm chất (com.mh.s.sqm.b): Thường #0b1b59, Hiếm #0f7a24, Quý #1565c0, Sử Thi #8e24aa. [Đo code]</summary>
        static readonly Color[] QualityInk = { Hu.Hex(0x0b1b59), Hu.Hex(0x0f7a24), Hu.Hex(0x1565c0), Hu.Hex(0x8e24aa) };
        static Color QualityOf(int q) => QualityInk[q >= 0 && q < QualityInk.Length ? q : 0];
        /// <summary>
        /// sqb.u #b4cce0: vạch ngăn dưới tên. sqb.a #666666 (new Color(0,4; 0,4; 0,4; 1)): dòng bộ đồ chưa có, người gửi thư; dòng bộ
        /// đồ đang có là sqb.t #165526 (dữ liệu giả chưa có bộ đồ nên chưa vẽ). [Đo code]
        /// </summary>
        static readonly Color LineInk = Hu.Hex(0xb4cce0), SetOffInk = Hu.Hex(0x666666);
        /// <summary>Color.BLUE (dòng chỉ số), Color.RED (thiếu cấp, độ bền dưới 30 %, dòng sửa chữa), Color.BLACK của libGDX. [Đo code]</summary>
        static readonly Color StatInk = new Color(0, 0, 1, 1), WarnInk = new Color(1, 0, 0, 1), TextInk = Color.black;
        /// <summary>"+N" trên ô vật phẩm: Color.GOLD (com.mh.s.sqf.a(Batch, x, y), 0x1e94760). [Đo code; ảnh #ffd701]</summary>
        static readonly Color PlusInk = new Color32(0xff, 0xd7, 0x00, 0xff);

        /// <summary>
        /// Ô vật phẩm như com.mh.s.sqf.a(Batch, x, y) (0x1e94760, ô 48): hình theo icon (ảnh có sẵn khung màu) phủ cả ô; ổ khoá lock2
        /// (sqh.h) góc trên-trái cách 3; chữ góc dưới-phải cách 3, căn phải (Align.right 16), font sqey.t (chelthm 14, viền đen 1,
        /// bóng 1): "+N" màu GOLD với đồ đã cường hoá (field0 ≥ 1), số lượng màu trắng với món xếp chồng (cả khi là 1). Toạ độ theo
        /// cỡ ô <paramref name="size"/> (48 trong game). [Đo code; khớp ảnh 01-self]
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
            float k = size / 48f;
            if (it.locked) Hu.Img(cell.transform, "Lock", "unclassified/lock2", 3 * k, 1 * k, 10 * k, 12 * k);
            bool plus = d != null && d.IsEquipment && it.plus >= 1;
            string corner = plus ? "+" + it.plus : d != null && d.Stackable ? Dots(it.quantity) : "";
            if (corner.Length > 0)
                Hu.Txt(cell.transform, "Qty", corner, 14 * k, plus ? PlusInk : Color.white, true, TextAnchor.LowerRight, 0, 0, size - 3 * k, size - 1 * k,
                    Edge.TL, 1, Color.black);
            if (click != null) Hu.Click(cell, click);
            else cell.raycastTarget = false;
            return cell;
        }

        /// <summary>Thông báo nổi sau mỗi nút của dữ liệu giả: toast của game (<see cref="UiKit.Toast"/>, com.g.o.sqt).</summary>
        void HudToast(string text)
        {
            if (!string.IsNullOrEmpty(text)) UiKit.Toast(hudRoot, text);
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

        /// <summary>
        /// Bảng chi tiết một món như game: khung com.g.e.sqcl (Dialog "Chi tiết vật phẩm", bảng 360 × 380: vùng cuộn
        /// "inventory-detail" 360 × 270, hàng nút com.g.h.sqn cao 42 cách 6; nút "btn-close" 36) và nội dung com.g.a.sqe.a(Batch, sqf,
        /// x, y, w, h) (0x26d997c), theo thứ tự vẽ [Đo code]:
        /// ô vật phẩm 48 giữa trên cùng (com.d.sqk.aM + sqf.a); biểu tượng hệ (sqds) rồi tên + " +N" font sqey.J (chelthm_regular 18)
        /// màu phẩm chất (sqm.b; món không phẩm chất: #0b1b59), căn trái; vạch 1 điểm màu sqb.u dưới tên 5; cách 10 rồi các dòng font
        /// sqey.I (chelthm_regular 16): "Phẩm chất: " đen + tên phẩm màu phẩm chất (sqe.a static, chỉ đồ mặc); "Yêu cầu cấp: N" đen,
        /// đỏ khi cấp nhân vật (sqcc.M) thấp hơn; "Độ bền: r/l" đen, đỏ khi r × 100 / l &lt; 30; từng dòng chỉ số (sqj.a()) màu
        /// Color.BLUE; dòng bộ đồ (sqe.b) sqb.t / sqb.a; mô tả (sqr.c) đen; đồ khác giới tính: "Đồ giành cho NAM/NỮ" đỏ (sqf.n); đồ
        /// có độ bền: "Cần N búa để sửa chữa" (hoặc "Không thể sửa chữa") đỏ. Chạm ra ngoài thì đóng (Dialog không làm tối nền).
        /// Toạ độ đo trên ảnh máy 02-worn-weapon/03-potion (khung ngoài 397 × 356 giữa màn, vùng trong lề 20,6/19,5, dòng 20, nút
        /// btn_blue cao 39 rộng chữ + 30 cách 10). Nút như popup máy: đồ đang mặc "Cởi ra", "Sửa chữa"; đồ trong túi "Trang bị" hay
        /// "Sử dụng", "Vứt bỏ" (com.g.l.sqe). Chỉ đổi dữ liệu trên máy (MockWorld).
        /// </summary>
        public void ItemInfo(ItemStack it, int wornKind, int bagSlot)
        {
            if (current == null || it == null) return;
            HudState s = hud.State;
            CharacterRecord c = hud.Character;
            ItemDef d = Items.Get(it.itemId) ?? new ItemDef { id = it.itemId, name = "Vật phẩm " + it.itemId };

            // Lớp chạm trong suốt phủ màn: chạm ra ngoài bảng thì đóng bảng, cửa sổ dưới vẫn giữ (sqcl: Widget fillParent + sqcm).
            Transform old = current.transform.Find("ItemInfo");
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            Image block = UiKit.Image("ItemInfo", current.transform, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject popup = block.gameObject;
            Hu.Click(block, () => UnityEngine.Object.Destroy(popup)).transition = Selectable.Transition.None;

            // Bảng com.g.e.sqcl: nội dung 360 × (270 + 6 + 42) trong Table nền draw-bg-5 (lề = lề 9 mảnh 20) → 400 × 358 [Đo code],
            // giữa vùng nội dung Dialog cao 494: góc trên-trái (334, 68) trên stage 1068 × 500 [Đo Frida skinprobe.js 30/11].
            const float W = 400, H = 358, X = (1068 - W) / 2, Y = (494 - H) / 2;
            const float IX = 20, IY = 20, IW = 360, IH = 270;              // vùng cuộn 360 × (380 − 110) ở lề 20 [Đo code]
            // Nội dung com.g.a.sqe.a(Batch, món, x, y, w, h) nằm trong vùng cuộn, lùi lề nền 14 (panel_list): x 14, rộng 332. Dòng tên
            // cách đỉnh 54, cao sqey.J.b() = (int)(lineHeight × 1,2) = 22 (com.a.sqd.b 0x6c84fc, chelthm_regular lineHeight 50 ở cỡ 48);
            // vạch dưới dòng tên 5; dòng sau cách 10; mỗi dòng sqey.I.b() = 20. [Đo code]
            const float Left = 14, Width = IW - 28, NameTop = 14 + 54, NameH = 22, Step = 20;
            // Chỗ x của tên khi có biểu tượng hệ: Còn mở (code: x + sqds.b() + một số chưa đọc ra); giữ số cũ 35 đo trên ảnh 02.
            // Nền "draw-bg-5" = NinePatchDrawable(com.d.sqk.Y) = NinePatch(ui/panel_plain, 20, 20, 20, 20) (skin 0x2686108, nạp 0x2426144). [Đo code]
            Image frame = Hu.Nine(block.transform, "Frame", "ui/x1/panel_plain", 20, 20, 20, 20, X, Y, W, H);
            frame.raycastTarget = true; // chạm trong bảng không đóng bảng
            RectTransform f = frame.rectTransform;
            Corners(f, W, H);
            // Vùng cuộn "inventory-detail": nền NinePatch(ui/panel_list, 14, 14, 14, 14) (com.d.sqk.aB, nạp 0x24355a0). [Đo code]
            Image inner = Hu.Nine(f, "Detail", "ui/x1/panel_list", 14, 14, 14, 14, IX, IY, IW, IH);
            RectTransform b = inner.rectTransform;
            Image close = Hu.Img(f, "Close", "ui/x1/btn_close", W - 24, -12, 36, 36); // nút btn-close 36 ở (710, 56) [Đo Frida]
            Hu.Click(close, () => UnityEngine.Object.Destroy(popup));

            // Ô 48: com.d.sqk.aM = ui/slot_empty (nạp 0x241a9ac) rồi hình món (com.g.a.sqe.a 0x26d9c28…0x26d9ecc). [Đo code]
            Hu.Img(b, "IconFrame", "ui/x1/slot_empty", (IW - 48) / 2, 14, 48, 48);
            ItemSlot(b, "Icon", it, (IW - 48) / 2, 14, 48, null);
            float nx = Left;
            if (it.element > 0)
            {
                int ei = it.element == 1 ? 0 : it.element == 2 ? 1 : 2;
                // com.mh.sqds.a(Batch, x, y, hệ): ô elementsicon 60 × 15 chia 4 (sqds.b/c = 15), đáy ở dòng tên − (22 + 15) / 2. [Đo code]
                Image el = Hu.Img(b, "Element", "unclassified/elementsicon", Left, NameTop + 3, 15, 15);
                if (Hu.Art != null && Hu.Art.Cell("unclassified/elementsicon", 4, ei) is Sprite cell) el.sprite = cell;
                nx = 35;
            }
            bool quality = d.IsEquipment;
            string title = d.name + (it.plus >= 1 ? " +" + it.plus : "");
            Label(b, "Name", title, 18, quality ? QualityOf(it.quality) : QualityOf(0), false, TextAnchor.MiddleLeft, nx, NameTop, IW - nx - Left, NameH);
            Image sep = UiKit.Image("Line", b, LineInk);
            sep.raycastTarget = false;
            Hu.Put(sep.rectTransform, Left, NameTop + NameH + 5, Width, 1);

            float cy = NameTop + NameH + 10 + Step / 2; // tâm dòng đầu
            void Line(string name, string text, Color color)
            {
                Label(b, name, text, 16, color, false, TextAnchor.MiddleLeft, Left, cy - 10, IW - Left * 2, 20);
                cy += Step;
            }
            if (quality)
            {
                string label = "Phẩm chất: ";
                Text t = Label(b, "Quality", label, 16, TextInk, false, TextAnchor.MiddleLeft, Left, cy - 10, 200, 20);
                Label(b, "QualityName", ItemCatalog.QualityNames[Mathf.Clamp(it.quality, 0, 3)], 16, QualityOf(it.quality), false, TextAnchor.MiddleLeft,
                    Left + t.preferredWidth / Hu.S, cy - 10, 200, 20);
                cy += Step;
            }
            Line("Level", "Yêu cầu cấp: " + d.level, c != null && c.level < d.level ? WarnInk : TextInk);
            if (d.durability > 0 && it.durability >= 0)
                Line("Durability", $"Độ bền: {it.durability}/{d.durability}", it.durability * 100 / d.durability < 30 ? WarnInk : TextInk);
            foreach (var st in it.stats) Line("Stat", Items.StatText(st.Key, st.Value), StatInk);
            if (!d.IsEquipment && d.description.Length > 0)
            {
                Text desc = Hu.Para(b, "Desc", d.description, 16, TextInk, false, TextAnchor.UpperLeft, Left, cy - 10, IW - Left * 2, 80);
                cy += Step * Mathf.Max(1, Mathf.CeilToInt(desc.preferredHeight / Hu.S / 20f));
            }
            int myGender = c != null && c.appearance != null && c.appearance.gender == 1 ? 1 : 0;
            if (d.gender <= 1 && d.gender != myGender) Line("Gender", d.gender == 0 ? "Đồ giành cho NAM" : "Đồ giành cho NỮ", WarnInk);
            if (d.durability > 0) Line("Repair", "Cần 1 búa để sửa chữa", WarnInk);

            void Done(string msg)
            {
                UnityEngine.Object.Destroy(popup);
                hud.OpenSelf(0);
                hud.LookChanged();
                HudToast(msg);
            }

            var buttons = new List<(string label, Action act)>();
            if (wornKind >= 0)
            {
                buttons.Add(("Cởi ra", () => Done(MockWorld.Unequip(s, c, wornKind))));
                if (d.durability > 0) buttons.Add(("Sửa chữa", () => Done(MockWorld.Repair(s, wornKind))));
            }
            else if (bagSlot >= 0)
            {
                if (d.IsEquipment) buttons.Add(("Trang bị", () => Done(MockWorld.Equip(s, c, bagSlot))));
                else if (d.type == 20 || d.type == 23 || d.type == 24 || d.type == 29)
                    buttons.Add(("Sử dụng", () => Done(MockWorld.Use(s, bagSlot))));
                buttons.Add(("Vứt bỏ", () =>
                    UiKit.Confirm(current.transform, "Vứt bỏ", $"Vứt bỏ {d.name}? Món sẽ mất hẳn.", () => Done(MockWorld.Drop(s, bagSlot)))));
            }
            // Hàng nút com.g.h.sqn cao 42, cách 8 [Đo code]. Rộng nút: Còn mở (com.g.c.sqa(chữ, font) cho max(140, chữ + 30), không khớp máy); giữ chữ + 30.
            const float bh = 42, gap = 8, by = IY + IH + 6;                // hàng nút com.g.h.sqn cao 42, cách trên 6; nút cách 8 [Đo code]
            var widths = new List<float>();
            foreach (var bt in buttons)
            {
                Text probe = Hu.Txt(f, "Probe", bt.label, 16, Color.white, false, TextAnchor.MiddleCenter, 0, 0, 10, 10); // rộng như ảnh: Cởi ra 77, Vứt bỏ 78, Sử dụng 80,5, Sửa chữa 89
                widths.Add(probe.preferredWidth / Hu.S + 30);
                UnityEngine.Object.DestroyImmediate(probe.gameObject);
            }
            float total = gap * Mathf.Max(0, buttons.Count - 1);
            foreach (float w in widths) total += w;
            float bx = (W - total) / 2;
            for (int i = 0; i < buttons.Count; i++)
            {
                Image bg = Hu.Nine(f, buttons[i].label, "ui/x1/btn_blue", 14, 14, 14, 14, bx, by, widths[i], bh); // com.d.sqk.ab: NinePatch(btn_blue, 14, 14, 14, 14) [Đo code]
                Hu.Txt(bg.transform, "Label", buttons[i].label, 17, Color.white, true, TextAnchor.MiddleCenter, 0, 0, widths[i], bh, Edge.TL, 1, Hu.Hex(0x123a78));
                Hu.Click(bg, buttons[i].act);
                bx += widths[i] + gap;
            }
        }

        /// <summary>
        /// Hòm thư: chạm một dòng thì khung phải hiện tiêu đề, người gửi, nội dung và quà đính kèm (ô vật phẩm, chạm xem chi tiết);
        /// nút Nhận / Nhận hết nhận quà vào túi trên máy. Chỗ đặt trong khung HudPanels.Mail: Còn mở (com.g.t.sqcy.layout chưa đọc hết).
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
                // com.g.t.sqda (0x37d9c44): tiêu đề font sqey.r (chelthm 16) màu sqb.p #0b1b59; người gửi, giờ font sqey.y
                // (chelthm_regular 14) màu sqb.a #666666; nội dung đen; vạch sqb.u trước phần quà. [Đo code màu, font]; chỗ đặt: Còn mở.
                Label(detail, "Title", m.title, 16, QualityOf(0), true, TextAnchor.MiddleLeft, 14, 10, 310, 22);
                Label(detail, "From", "Người gửi: " + m.sender + "    " + m.time, 14, SetOffInk, false, TextAnchor.MiddleLeft, 14, 34, 310, 18);
                Hu.Para(detail, "Body", extra?.body ?? "", 14, TextInk, false, TextAnchor.UpperLeft, 14, 58, 310, 150);
                // Vạch ngăn trước phần quà: dùng vạch "Line" có sẵn của HudPanels.Mail (y 309), màu game là sqb.u #b4cce0.
                if (f.Find("Line") is Transform ln && ln.GetComponent<Image>() is Image li) li.color = LineInk;
                bool hasItems = extra != null && extra.items.Count > 0;
                if (none != null) none.gameObject.SetActive(!hasItems);
                if (hasItems)
                    for (int i = 0; i < extra.items.Count && i < 6; i++)
                    {
                        ItemStack it = extra.items[i];
                        // com.g.t.sqdc (0x37e41ac): ô 48 bước 50; thư đã nhận vẽ mờ (Batch.setColor alpha 0,4). [Đo code]
                        Image cell = ItemSlot(detail, "Gift " + i, it, 14 + 50 * i, 236, 48, () => ItemInfo(it, -1, -1));
                        if (m.claimed) foreach (Graphic g in cell.GetComponentsInChildren<Graphic>()) g.color = new Color(g.color.r, g.color.g, g.color.b, 0.4f);
                    }
                if (m.claimed && hasItems)
                    Label(detail, "Claimed", "Đã nhận", 14, SetOffInk, false, TextAnchor.MiddleRight, 14, 200, 310, 20);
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
                HudToast(msg);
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
