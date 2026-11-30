using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ nhóm B mở từ Menu ≡: Thế Giới (Trò chuyện, com.g.e.sqkb), Cộng đồng (com.g.e.sqai), Bảo Các (Chợ trời,
    /// com.g.e.sqdi), BXH (com.g.e.sqfr + dòng com.g.a.sqj). Cẩm nang ở HudGuide.cs, các tab Phúc lợi ở HudWelfareB.cs.
    /// Chữ lấy từ bảng chuỗi của lớp trong libgdx-flashds.so (1.1.2) [Đo-bin]; cỡ lấy từ hằng Java/native khi có [Đo-bin], còn lại
    /// lấy từ ảnh máy hay Frida (walkall/stagewalk/nativecolors) ghi ở từng chỗ; số chưa đọc được từ code hay Frida ghi [Còn mở].
    /// Ghi chép: docs/app/hud-windows.md.
    /// Không cửa sổ nào gửi gói: nút mua/gửi/nạp chỉ báo "Chưa nối máy chủ".
    /// </summary>
    sealed partial class HudWindows
    {
        const string Offline = "Chưa nối máy chủ";

        // ---- Bảng màu đọc từ code (docs/app/hud-windows.md#bảng-màu-nhóm-b). [Đo code]
        // com.tlgdx.twelvelord.sqb (clinit 884: Color.valueOf theo thứ tự khai báo, new Color(0,4,0,4,0,4,1), new Color(0,0,0,0,75)).
        static readonly Color SqbGray = Hu.Hex(0x666666), SqbBlue = Hu.Hex(0x416cae), Navy = Hu.Hex(0x0b1b59), SqbRed = Hu.Hex(0xfe0000),
            SqbOrange = Hu.Hex(0xff7f00), SqbTeal = Hu.Hex(0x165526), SqbPale = Hu.Hex(0xb4cce0);
        // Đỏ Color.RED ff0000 (giá, "Trang n/N" ở Chợ trời: Frida đo set = ff0000, không phải sqb.r fe0000). [Đo Frida]
        static readonly Color GdxRed = new Color(1, 0, 0, 1);
        // Hằng màu libGDX: GRAY (0,5), DARK_GRAY (0,25), LIGHT_GRAY (0,75).
        static readonly Color GdxGray = new Color(0.5f, 0.5f, 0.5f, 1), GdxDarkGray = new Color(0.25f, 0.25f, 0.25f, 1),
            GdxLightGray = new Color(0.75f, 0.75f, 0.75f, 1);

        /// <summary>
        /// Tên mở cửa sổ nhóm B cho <see cref="WorldHud.Open"/> (mock, phím tắt): world, chat-near, community, market, market-sell,
        /// market-selling, ranking, ranking-N (tab N), guide, guide-N (tab N), welfare-online, welfare-thanks, welfare-groupbuy,
        /// welfare-giftcode, welfare-firstcharge. Trả false nếu không phải tên của nhóm B.
        /// </summary>
        public bool OpenB(string name)
        {
            string[] welfare = { "welfare-online", "welfare-thanks", "welfare-groupbuy", null, "welfare-giftcode", "welfare-firstcharge" };
            string[] welfareTabs = { "Online", "Tri ân", "Mua chung", "Điểm danh", "Giftcode", "Nạp đầu" };
            int w = Array.IndexOf(welfare, name);
            if (w >= 0) { Welfare(); return Press("Fit/Window/" + welfareTabs[w]); }
            switch (name)
            {
                case "world": World(); return true;
                case "world-empty": hud.State.chatLines.Clear(); World(); return true;
                case "firstcharge": FirstCharge(); return true;
                case "welfare-calendar": Welfare(); return ScrollToEnd("Fit/Window/Page/Scroll");
                case "welfare-online-end": Welfare(); Press("Fit/Window/Online"); return ScrollToEnd("Fit/Window/Page/Scroll");
                case "chat-near": Chat(HudState.ChatNear); return true;
                case "community": Community(); return true;
                case "market": Market(); return true;
                case "market-sell": Market(); return Press("Frame/Content/Bán");
                case "market-selling": Market(); return Press("Frame/Content/Đang bán");
                case "ranking": Ranking(); return true;
                case "guide": Guide(); return true;
            }
            if (name.StartsWith("ranking-") && int.TryParse(name.Substring(8), out int r))
            {
                hud.State.rankTab = r;
                Ranking();
                return true;
            }
            if (name.StartsWith("guide-") && int.TryParse(name.Substring(6), out int g) && g >= 0)
            {
                Guide();
                Transform tabs = current != null ? current.transform.Find("Fit/Page/Tabs/Content") : null;
                return tabs != null && g < tabs.childCount && Press(tabs.GetChild(g));
            }
            return false;
        }

        bool Press(string path) => current != null && Press(current.transform.Find(path));

        /// <summary>Cuộn vùng cuộn <paramref name="path"/> của cửa sổ đang mở xuống cuối (mock lịch Điểm danh, thanh Quà online).</summary>
        bool ScrollToEnd(string path)
        {
            // Trang cũ bị Destroy cuối khung nên có thể còn một "Scroll" cũ: lấy con cùng tên sau cùng.
            int cut = path.LastIndexOf('/');
            Transform parent = current != null ? current.transform.Find(path.Substring(0, cut)) : null;
            ScrollRect sr = null;
            if (parent != null)
                for (int i = 0; i < parent.childCount; i++)
                    if (parent.GetChild(i).name == path.Substring(cut + 1)) sr = parent.GetChild(i).GetComponent<ScrollRect>();
            if (sr == null) return false;
            Canvas.ForceUpdateCanvases();
            sr.verticalNormalizedPosition = 0;
            return true;
        }

        static bool Press(Transform t)
        {
            Button b = t != null ? t.GetComponent<Button>() : null;
            if (b == null) return false;
            b.onClick.Invoke();
            return true;
        }

        /// <summary>Ô nhập: chữ sqb.p, gợi ý DARK_GRAY (style tf-18, com.g.sqe.a() [Đo code]). Ảnh nền ô (input_bg ×1, 9 mảnh 6): [Còn mở].</summary>
        static InputField Field(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h,
            string bgKey = "ui/x1/input_bg", float slice = 6)
        {
            var style = new InputStyle
            {
                sprite = Hu.Art != null ? Hu.Art.Sliced(bgKey, slice, slice, slice, slice) : null,
                pixelsPerUnitMultiplier = HudArt.Density(bgKey) / Hu.S,
                font = Hu.Art != null ? Hu.Art.body : null,
                fontSize = Mathf.RoundToInt(16 * Hu.S),
                text = Navy,
                placeholder = GdxDarkGray,   // skin tf-*: messageFontColor = Color.DARK_GRAY (com.g.sqe) [Đo code]
                caret = Navy,
                padding = new Vector2(8 * Hu.S, 4 * Hu.S),
                transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input(name, parent, placeholder, InputKind.Text, max, style);
            Hu.Put((RectTransform)input.transform, x, y, w, h);
            return input;
        }

        /// <summary>Hàng tab cuộn ngang (com.g.t.sqfj trong ScrollPane khi tab dài hơn chỗ). Trả các tab.</summary>
        static Image[] TabRow(Transform parent, string name, string[] labels, int active, float x, float y, float w, float h,
            float tabW, float gap, Action<int> pick)
        {
            RectTransform view = Hu.Node(parent, name, x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            float total = labels.Length * tabW + (labels.Length - 1) * gap;
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * Hu.S, h * Hu.S);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var tabs = new Image[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(content, labels[i], i == active, (tabW + gap) * i, 0, tabW, h, () =>
                {
                    for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == k);
                    pick?.Invoke(k);
                });
            }
            return tabs;
        }

        /// <summary>Xoá hết con của <paramref name="t"/>: tách khỏi cha trước rồi mới Destroy (Destroy chạy cuối khung), để
        /// childCount / GetChild ngay sau đó chỉ thấy các con mới dựng.</summary>
        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject child = t.GetChild(i).gameObject;
                child.transform.SetParent(null, false);
                UnityEngine.Object.Destroy(child);
            }
        }

        /// <summary>
        /// Thanh cuộn dọc như ScrollPaneStyle "default"/"inventory" của skin (com.g.sqe.a(): vScroll = "kscroll" = ui/scroll_track_v.png,
        /// vScrollKnob = "scroll" = ui/scroll_knob_v.png; skin trace 0x268a600, 0x268d018) [Đo code]: rộng bằng ảnh (15), sát mép phải
        /// của vùng cuộn như libGDX vẽ (x = rộng − 15). Ẩn khi nội dung không dài hơn vùng nhìn.
        /// </summary>
        static void VBar(ScrollRect scroll, float viewW, float viewH)
        {
            Transform view = scroll.transform;
            Image track = Hu.Nine(view, "VScroll", "ui/x1/scroll_track_v", 7, 7, 8, 8, viewW - 15, 0, 15, viewH);
            track.raycastTarget = true;
            Image knob = Hu.Nine(track.transform, "Knob", "ui/x1/scroll_knob_v", 7, 7, 8, 8, 0, 0, 15, 24);
            var rt = knob.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 1); rt.offsetMin = rt.offsetMax = Vector2.zero;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = rt;
            bar.targetGraphic = knob;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.transition = Selectable.Transition.None;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        /// <summary>Đổi chữ sang phông azuki (Hu.Art.title): số hạng BXH azuki24 / azukibd16. [Đo Frida]</summary>
        static Text Azuki(Text t)
        {
            if (Hu.Art != null && Hu.Art.title != null) t.font = Hu.Art.title;
            return t;
        }

        /// <summary>Chặn thẻ rich text trong chữ người chơi/server: chèn ký tự rộng 0 sau mỗi '&lt;' để Text không đọc thành thẻ.</summary>
        static string NoTags(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("<", "<\u200B");

        /// <summary>Ô vật phẩm: nền row_card, hình items/i&lt;icon&gt; nếu có, không thì tên tắt; số lượng góc dưới phải; ổ khoá nhỏ khi khoá.</summary>
        static void ItemCell(Transform parent, string name, int icon, string label, int quantity, bool locked, float x, float y, float size)
        {
            Image cell = Card(parent, name, "ui/x1/row_card", x, y, size, size);
            if (icon >= 0) Hu.Img(cell.transform, "Icon", "items/i" + icon, size * 0.1f, size * 0.1f, size * 0.8f, size * 0.8f);
            else Hu.Para(cell.transform, "Name", label, 10, Muted, false, TextAnchor.MiddleCenter, 2, 2, size - 4, size - 4);
            if (quantity > 1)
                Hu.Txt(cell.transform, "Qty", Dots(quantity), 14, Color.white, true, TextAnchor.LowerRight, 0, 0, size - 3, size - 1, Edge.TL, 1, Color.black); // chelthmbd14 [Đo Frida]
            // Ổ khoá nhỏ góc trên-trái như ô quà Điểm danh (ảnh 20): lock2 10 × 12 (sqh.h) [Đo-bin tên + cỡ; chỗ Đo-ảnh 20 ước lượng].
            if (locked) Hu.Img(cell.transform, "Lock", "unclassified/lock2", 2, 1, 10, 12);
        }

        // ------------------------------------------------------------------------------------------------ Thế Giới (Trò chuyện)

        /// <summary>Tab có hình bên trái chữ (tab kênh chat chat_ch_* 18, tab chợ). Chữ dời sang phải để cả cụm nằm giữa. [Đo ảnh p06]</summary>
        static Image IconTab(Transform parent, string label, string icon, bool active, float x, float y, float w, float h, Action click,
            float iconSize = 18)
        {
            Image tab = Tab(parent, label, active, x, y, w, h, click);
            Text t = tab.transform.Find("Label").GetComponent<Text>();
            float tw = t.preferredWidth / Hu.S, total = iconSize + 5 + tw, x0 = (w - total) / 2;
            Hu.Img(tab.transform, "Icon", icon, x0, (h - iconSize) / 2, iconSize, iconSize);
            Hu.Put(t.rectTransform, x0 + iconSize + 5, 0, tw + 4, h);
            t.alignment = TextAnchor.MiddleLeft;
            return tab;
        }

        /// <summary>
        /// Thế Giới (Menu id 5) và nút mở rộng của khung chat: cửa sổ "Trò chuyện" com.g.e.sqkb (hằng 720 × 436 [Đo-bin]). Đo trên ảnh
        /// p06-thegioi (30/11): khung 157…911 × 14…477 (754 × 463, giữa màn); 6 tab có hình kênh 114 × 30 bước 117,8 từ (23,4; 46): Chung,
        /// Lân cận, Thế giới, Sứ quân, Riêng, Hệ thống; danh sách panel_list xanh nhạt (17,8; 83) 718 × 280, rỗng "Chưa có tin nhắn nào."
        /// đen 17; ô "Ẩn chat thế giới trên màn chơi" (ô 19 ở (18,4; 375), chữ đậm xanh đậm 16); ô nhập (17,8; 407) 620,6 × 38, gợi ý
        /// Thế giới "Chat thế giới mất N lượng / tin" (N = 1 trên ảnh); nút "Gửi" btn_blue (648,4; 408) 87 × 37. [Đo ảnh; chữ Đo-bin]
        /// Gửi Thế giới tốn Lượng: ở đây chỉ báo trên máy (gói gửi chat Thế giới chưa bắt, 09-players-chat.md).
        /// </summary>
        public void World() => Chat(HudState.ChatWorld);

        public void Chat(int channel)
        {
            HudState s = hud.State;
            RectTransform f = Dialog("World", "Trò chuyện", 157, 14, 754, 463);
            const float L = 17.8f, W = 718;
            Image list = Panel(f, "List", L, 83, W, 280);
            RectTransform rows = Scroll(list.transform, "Rows", 6, 4, W - 12, 272, out ScrollRect scroll);
            Text empty = Label(list.transform, "Empty", "Chưa có tin nhắn nào.", 16, Color.black, false, TextAnchor.MiddleCenter, 0, -10, W, 280); // trên tâm 10 (ảnh p06)
            RectTransform bar = Hu.Node(f, "Bar", 18.4f, 375, W, 19);
            InputField input = Field(f, "Input", "", 100, L, 407, 620.6f, 38, "ui/x1/input_bg", 6);
            if (input.placeholder is Text phText) { phText.color = GdxDarkGray; phText.fontSize = Mathf.RoundToInt(16 * Hu.S); }
            input.textComponent.fontSize = Mathf.RoundToInt(16 * Hu.S);
            int shown = channel;
            Btn(f, "Gửi", true, 648.4f, 408, 87, 37, () => Send());

            void Fill(int k)
            {
                shown = k;
                Clear(rows);
                Clear(bar);
                float y = 0;
                int n = 0;
                foreach (HudState.ChatLine line in s.chatLines)
                {
                    if (k != HudState.ChatAll && line.channel != k) continue;
                    if (k == HudState.ChatAll && s.hideWorldChat && line.channel == HudState.ChatWorld) continue;
                    string ch = line.channel >= 0 && line.channel < HudState.ChatChannels.Length ? HudState.ChatChannels[line.channel] : "";
                    string c = ColorUtility.ToHtmlStringRGB(ChannelColor(line.channel));
                    // Tên: com.g.t.sqba.o 9fd3ff; kênh: sqba.a(kênh) [Đo Frida]; màu chữ nội dung tin trong cửa sổ: [Còn mở], giữ sqb.p.
                    string who = string.IsNullOrEmpty(line.name) ? "" : $"<color=#9fd3ff>{NoTags(line.name)}</color>: ";
                    Text t = Hu.Para(rows, "Line " + n, $"<color=#{c}>[{ch}]</color> {who}{NoTags(line.text)}", 16, Navy, false,
                        TextAnchor.UpperLeft, 4, y, W - 24, 20);
                    float hgt = WrapHeight(t, 4, y, W - 24);
                    y += hgt + 2;
                    n++;
                }
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(272, y));
                scroll.verticalNormalizedPosition = 0;
                // Gợi ý ô nhập theo kênh (chuỗi sqkb, com.mh.d.sqi). Thế giới: "Chat thế giới mất N lượng / tin" (ảnh p06). [Đo-bin + Đo ảnh]
                string hint = k switch
                {
                    HudState.ChatAll => "Tab Chung chỉ để xem; chọn một kênh để chat",
                    HudState.ChatNear => "Nhập để chat lân cận",
                    HudState.ChatWorld => $"Chat thế giới mất {s.worldChatPrice} lượng / tin",
                    HudState.ChatClan => "Nhập để chat sứ quân",
                    HudState.ChatPrivate => "Chọn một tin riêng để trả lời",
                    _ => "Kênh Hệ thống chỉ để xem; chọn một kênh để chat",
                };
                input.text = "";
                if (input.placeholder is Text ph) ph.text = hint;
                input.interactable = k == HudState.ChatNear || k == HudState.ChatWorld || k == HudState.ChatClan;
                if (k == HudState.ChatWorld)
                {
                    Image box = Hu.Img(bar, "HideWorld", s.hideWorldChat ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off", 0, 0, 19, 19);
                    Hu.Txt(bar, "HideWorldLabel", "Ẩn chat thế giới trên màn chơi", 14, Navy, true /* CheckBox default: chelthm14 0b1b59 [Đo Frida] */, TextAnchor.MiddleLeft, 25.6f, -3, 320, 25);
                    Hu.Click(box, () => { s.hideWorldChat = !s.hideWorldChat; Hu.SetSprite(box, s.hideWorldChat ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off"); });
                }
            }

            void Send()
            {
                string text = input.text.Trim();
                if (!input.interactable) return;
                if (text.Length == 0) { UiKit.Toast(f, "Chưa nhập nội dung chat."); return; }
                if (shown == HudState.ChatNear)
                {
                    s.chatLines.Add(new HudState.ChatLine { channel = HudState.ChatNear, name = hud.Character != null ? hud.Character.name : "", text = text });
                    hud.AddChat("Lân cận", hud.Character != null ? hud.Character.name : "", text);
                    Fill(shown);
                }
                else UiKit.Toast(f, Offline);
            }

            string[] icons = { "ui/chat_ch_all", "ui/chat_ch_near", "ui/chat_ch_world", "ui/chat_ch_clan", "ui/chat_ch_private", "ui/chat_ch_system" };
            var tabs = new Image[HudState.ChatChannels.Length];
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                tabs[i] = IconTab(f, HudState.ChatChannels[i], icons[i], i == channel, 23.4f + 117.8f * i, 46, 114, 30, () =>
                {
                    for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == k);
                    Fill(k);
                });
            }
            Fill(channel);
        }

        /// <summary>
        /// Màu kênh = com.g.t.sqba.a(int kênh), gọi lúc chạy bằng Frida 30/11 (chan.js): 0 Chung d6d6d6, 1 Lân cận d6d6d6, 2 Thế giới ffb347,
        /// 3 Sứ quân 8fe07a, 4 Riêng ff9ac1, 5 Hệ thống ff7a6e; tên kênh com.mh.d.sqf.a(int) 0…5 = Chung, Lân cận, Thế giới, Sứ quân, Riêng,
        /// Hệ thống (đúng thứ tự tab, = HudState.Chat*). Màu tên com.g.t.sqba.o 9fd3ff. [Đo Frida]
        /// </summary>
        static Color ChannelColor(int channel) => channel switch
        {
            HudState.ChatAll => Hu.Hex(0xd6d6d6),
            HudState.ChatNear => Hu.Hex(0xd6d6d6),
            HudState.ChatWorld => Hu.Hex(0xffb347),
            HudState.ChatClan => Hu.Hex(0x8fe07a),
            HudState.ChatPrivate => Hu.Hex(0xff9ac1),
            _ => Hu.Hex(0xff7a6e),
        };

        // ------------------------------------------------------------------------------------------------ Cộng đồng

        /// <summary>
        /// Cộng đồng (Menu id 16): com.g.e.sqai extends sqba("Cộng đồng"), lưới 3 cột, ô 124 [Đo-bin]. Ảnh p15-congdong: khung 307…761 ×
        /// 146…346 (454 × 200, giữa màn); hình 60 × 60 tâm cách nhau 124 (tâm cột đầu x 103 trong khung), đỉnh 73; nhãn đậm xanh đậm 16
        /// tâm y 149. Link s2c/1271: loại 1 Fanpage, 2 Nhóm Facebook, 3 Zalo (đúng thứ tự trên ảnh). [Đo ảnh]
        /// </summary>
        public void Community()
        {
            HudState s = hud.State;
            int rows = Mathf.Max(1, (s.socialLinks.Count + 2) / 3);
            float h = 200 + (rows - 1) * 96;
            RectTransform f = Dialog("Community", "Cộng đồng", 305, (500 - h) / 2 - 3, 458, h);
            for (int i = 0; i < s.socialLinks.Count; i++)
            {
                HudState.SocialLink link = s.socialLinks[i];
                float cx = 105 + 124 * (i % 3), y = 73.5f + 96 * (i / 3);
                Image hit = Hu.Hit(f, "Link " + i, cx - 62, y, 124, 90);
                (string label, string icon) = SocialStyle(link.type);
                Hu.Img(hit.transform, "Icon", icon, 30.5f, -1.5f, 63, 63);
                Label(hit.transform, "Label", string.IsNullOrEmpty(link.name) ? label : link.name, 14, Navy, true /* chelthm14 0b1b59 [Đo Frida] */, TextAnchor.MiddleCenter,
                    -20, 64, 164, 20);
                string url = link.url;
                Hu.Click(hit, () => { if (!string.IsNullOrEmpty(url)) Application.OpenURL(url); }).transition = Selectable.Transition.None;
            }
        }

        static (string, string) SocialStyle(int type) => type switch
        {
            1 => ("Fanpage", "ui/x1/icon_fb_page"),
            2 => ("Nhóm Facebook", "ui/x1/icon_fb_group"),
            3 => ("Zalo", "ui/x1/icon_zalo"),
            _ => ("Cộng đồng", "ui/x1/icon_social"),
        };

        // ------------------------------------------------------------------------------------------------ BXH

        /// <summary>
        /// BXH (Menu id 7): "Bảng xếp hạng" com.g.e.sqfr, dòng com.g.a.sqj [Đo-bin]. Ảnh p17-bxh: khung 288…779 × 44…447 (491 × 403); tab
        /// 114 × 30,5 bước 117,8 từ (19,4; 45), hàng tab rộng 453,6 cuộn ngang; panel_list (18,4; 77) 455 × 308,5; đầu bảng đậm xanh đậm 16
        /// tâm y 101: "Hạng" tâm x 63,7, "Tên nhân vật" 212, cột số 383,7; dòng = thẻ row_card trắng 405,6 × 38 ở x 33, bước 43,9 từ y 117;
        /// huy hiệu rank_medal 51 × 30,6 (số trắng đè lên), hạng khác số đậm đen 22; tên ở giữa (17, tâm y +9,6), "Đạt lúc dd/MM/yyyy HH:mm"
        /// xám 808080 15 (tâm +28); số 18 tâm x 350,7; dòng của mình (33; 328,8) nền vàng row_card_selected, "Bạn chưa có tên trong bảng"
        /// 18 giữa. [Đo ảnh]. Đổi tab gửi c2s/1254 <c>01 &lt;tab&gt;</c> (11-panels.md).
        /// </summary>
        public void Ranking()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Ranking", "Bảng xếp hạng", 288, 44, 491, 403);
            Panel(f, "List", 18.4f, 77, 455, 308.5f);
            Label(f, "HeadRank", "Hạng", 14, Navy, true /* chelthm14 [Đo Frida] */, TextAnchor.MiddleCenter, 13.7f, 90, 100, 22);
            Label(f, "HeadName", "Tên nhân vật", 14, Navy, true, TextAnchor.MiddleCenter, 112, 90, 200, 22);
            Text headValue = Label(f, "HeadValue", "", 14, Navy, true, TextAnchor.MiddleCenter, 323.7f, 90, 120, 22);
            RectTransform rows = Scroll(f, "Rows", 33, 115, 425, 207, out ScrollRect scroll);
            VBar(scroll, 425, 207); // ScrollPane(list, skin) style "default" (sqfr.c 0x2b99574), setFadeScrollBars(true) [Đo code]
            Text empty = Label(f, "Empty", "Chưa có dữ liệu xếp hạng.", 18, Navy, false, TextAnchor.MiddleCenter, 33, 115, 405.6f, 207);
            Image mine = Card(f, "Mine", "ui/x1/row_card_selected", 33, 328.8f, 405.6f, 38);

            void Fill(int k)
            {
                s.rankTab = k;
                Clear(rows);
                Clear(mine.transform);
                HudState.RankTab tab = k < s.rankTabs.Count ? s.rankTabs[k] : null;
                headValue.text = tab != null ? tab.column : "";
                HudState.RankList data = k < s.rankLists.Count ? s.rankLists[k] : null;
                int n = data != null ? data.rows.Count : 0;
                for (int i = 0; i < n; i++)
                {
                    Image row = Card(rows, "Row " + i, "ui/x1/row_card", 0, 2 + 43.9f * i, 405.6f, 38);
                    RankCells(row.transform, data.rows[i].rank, data.rows[i].name, data.rows[i].reachedAt, data.rows[i].value);
                }
                empty.gameObject.SetActive(n == 0);
                ContentHeight(rows, Mathf.Max(207, 4 + 43.9f * n));
                scroll.verticalNormalizedPosition = 1;
                if (data == null || data.myRank < 0)
                    Label(mine.transform, "None", "Bạn chưa có tên trong bảng", 18, Navy, false, TextAnchor.MiddleCenter, 0, 0, 405.6f, 38);
                else
                    RankCells(mine.transform, data.myRank, hud.Character != null ? hud.Character.name : "", data.myReachedAt, data.myValue);
            }

            string[] names = new string[s.rankTabs.Count];
            for (int i = 0; i < names.Length; i++) names[i] = s.rankTabs[i].name;
            int start = Mathf.Clamp(s.rankTab, 0, Mathf.Max(0, names.Length - 1));
            TabRow(f, "Tabs", names, start, 19.4f, 45, 453.6f, 30.5f, 114, 3.8f, Fill);
            Fill(start);
        }

        static void RankCells(Transform row, int rank, string name, long reachedAt, int value)
        {
            bool medal = rank >= 1 && rank <= 3;
            if (medal)
            {
                Hu.Img(row, "Medal", "unclassified/rank_medal_" + rank, 5.6f, 3.5f, 51, 30.6f);
                // Số trên huy hiệu: azukibd16 trắng viền đen; hạng khác: azuki24 đen. [Đo Frida b4-bxh]
                Azuki(Hu.Txt(row, "Rank", rank.ToString(), 16, Color.white, true, TextAnchor.MiddleCenter, 15.7f, 0, 30, 38, Edge.TL, 1, Color.black));
            }
            else Azuki(Label(row, "Rank", rank.ToString(), 24, Color.black, false, TextAnchor.MiddleCenter, 0.7f, 0, 60, 38));
            bool time = reachedAt > 0;
            Label(row, "Name", NoTags(name), 18, Navy, false /* regular18 [Đo Frida] */, TextAnchor.MiddleCenter, 79, time ? -1 : 0, 200, time ? 22 : 38);
            if (time) Label(row, "At", "Đạt lúc " + AtText(reachedAt), 14, GdxGray /* com.g.a.sqj dùng Color.GRAY [Đo code] */, false, TextAnchor.MiddleCenter, 59, 19, 240, 18);
            Label(row, "Value", value.ToString(), 16, GdxDarkGray /* regular16 3f3f3f [Đo Frida] */, false, TextAnchor.MiddleCenter, 300.7f, 0, 100, 38);
        }

        /// <summary>"23/11/2026 18:53" (giờ VN) như RK1 và ảnh p17. [Đo]</summary>
        static string AtText(long ms) =>
            DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm");

        // ------------------------------------------------------------------------------------------------ Bảo Các (Chợ trời)

        /// <summary>
        /// Bảo Các (Menu id 17) mở cửa sổ "Chợ trời" com.g.e.sqdi [Đo ảnh p04-baocac]. Khung 89…978 × 22…472 (889 × 450). Tab Mua / Bán /
        /// Đang bán 114 × 31 bước 117,8 từ (19,4; 43,6) (có hình riêng trên ảnh, chưa tìm được tên ảnh); hàng mục kiểu chip (btn_yellow
        /// chọn / btn_gray) 116 × 25,6 bước 122 từ (20,5; 83,6); panel_list (19,4; 115,8) 853 × 228; món xếp 2 cột: thẻ row_card 396 ×
        /// 66,7 ở x 36 / 441,6, bước dọc 76 từ y 132,5; trong thẻ: ô hình 47 ở (9,4; 9,4), tên xanh đậm 17 ở x 63,9 tâm y 16, "Giá: N" đỏ
        /// ff0101 17 tâm y 36 + hình Xu, thời gian còn cam fe7f01 17 canh phải ở x 387; "Trang n/N" đỏ 17 tâm (444; 373) với mũi tên
        /// icon_next 22 ở x 502,7 (icon_prev đối xứng khi trang &gt; 1); "Làm mới" btn_blue (733; 353,6) 137 × 39; ba ô tiền box_money
        /// 159,5 × 31 ở x 18 / 187,7 / 358, y 407,5. [Đo ảnh] Chữ tab Bán / Đang bán [Đo-bin]. Gói: c2s/116, c2s/1192 (0, mục, trang)
        /// — không gửi; Mua / Rao bán / Rút về không làm gì (UI thôi).
        /// </summary>
        public void Market()
        {
            HudState s = hud.State;
            // Khung sqas (87, 19, 894, 456) trên stage; nút đóng 36 × 36 ở (945, 19). [Đo Frida walkall 30/11, wa-market-mua.log]
            RectTransform f = Dialog("Market", "Chợ trời", 87, 19, 894, 456);
            RectTransform page = Hu.Node(f, "Page", 0, 0, 894, 456);

            void Show(int tab)
            {
                Clear(page);
                if (tab == 0) MarketBuy(page, s);
                else if (tab == 1) MarketSell(page, s);
                else MarketSelling(page, s);
                Money(page, "unclassified/m-xu", Dots(s.xu), 18);
                Money(page, "unclassified/m-xu-lock", Dots(s.xuLock), 187.7f);
                Money(page, "unclassified/m-gold", Dots(s.luong), 358);
            }

            var tabs = new Image[3];
            string[] names = { "Mua", "Bán", "Đang bán" };
            string[] icons = { "unclassified/mk_tab_buy", "unclassified/mk_tab_sell", "unclassified/mk_tab_listing" };
            // sqfj tab: TextButton 116 × 32 (tab cuối 125), bước 118, góc (20, 46) trong khung; hình 26 × 26 trái chữ. [Đo Frida walkall]
            float[] tw = { 116, 116, 125 };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                tabs[i] = IconTab(f, names[i], icons[i], i == 0, 20 + 118 * i, 46, tw[i], 32, () => { for (int j = 0; j < 3; j++) SetTab(tabs[j], j == k); Show(k); }, 26);
            }
            Show(0);
        }

        static void Money(Transform parent, string icon, string value, float x)
        {
            Image pill = Hu.Nine(parent, "Money " + icon, "ui/x1/box_money", 12, 12, 12, 12, x, 407.5f, 159.5f, 31);
            Hu.Img(pill.transform, "Icon", icon, 6, 4.5f, 23, 22);
            Hu.Txt(pill.transform, "Value", value, 16, Color.black /* regular16 000000 [Đo Frida] */, false, TextAnchor.MiddleLeft, 31, 0, 125, 31);
        }

        /// <summary>Hàng mục kiểu chip: btn_yellow (chọn) / btn_gray, chữ trắng đậm viền. [Đo ảnh p04]</summary>
        static void ChipRow(Transform parent, string[] labels, int active, float x, float y, float w, float h, float chipW, float step, Action<int> pick)
        {
            RectTransform view = Hu.Node(parent, "Categories", x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            float total = step * (labels.Length - 1) + chipW;
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * Hu.S, h * Hu.S);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var chips = new Image[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                chips[i] = Hu.Nine(content, labels[i], i == active ? "ui/x1/btn_yellow" : "ui/x1/btn_gray", 14, 14, 12, 12, step * i, 0, chipW, h);
                Hu.Txt(chips[i].transform, "Label", labels[i], 14, Color.white, true, TextAnchor.MiddleCenter, 0, 0, chipW, h, Edge.TL, 1, Color.black); // btn-chip: chelthmbd14 [Đo Frida]
                Hu.Click(chips[i], () =>
                {
                    for (int j = 0; j < chips.Length; j++)
                        chips[j].sprite = Hu.Art != null ? Hu.Art.Sliced(j == k ? "ui/x1/btn_yellow" : "ui/x1/btn_gray", 14, 14, 12, 12) : null;
                    pick?.Invoke(k);
                });
            }
        }

        void MarketBuy(RectTransform page, HudState s)
        {
            var cats = new string[s.marketCategories.Count];
            for (int i = 0; i < cats.Length; i++) cats[i] = s.marketCategories[i].name;
            // Hàng mục: ScrollPane (20, 80, 854, 38) cuộn ngang; chip TextButton 120 × 28 bước 122 ở y +5 ("Vật Phẩm Khác" 126). [Đo Frida walkall]
            if (cats.Length > 0)
                ChipRow(page, cats, Mathf.Clamp(s.marketCategory, 0, cats.Length - 1), 20, 85, 854, 28, 120, 122,
                    k => { s.marketCategory = k; UiKit.Toast(page, Offline); });
            MarketList(page, s.marketItems, 118, 230, "Chưa có vật phẩm nào.");
            PageRow(page, s);
        }

        /// <summary>
        /// Hàng dưới của Mua và Đang bán: com.g.t.sqdt 260 × 30 ở (317, 361) trong khung ("Trang n/N" đỏ regular16 + mũi tên), nút "Làm mới"
        /// (com.g.e.sqff) 140 × 42 ở (734, 355). [Đo Frida walkall] Chỗ mũi tên trong sqdt: [Còn mở] giữ số đo ảnh p04.
        /// </summary>
        void PageRow(RectTransform page, HudState s)
        {
            Label(page, "PageNo", $"Trang {s.marketPage}/{Mathf.Max(1, s.marketPages)}", 16, GdxRed, false,
                TextAnchor.MiddleCenter, 317, 361, 260, 30);
            if (s.marketPage > 1)
            {
                Image prev = Hu.Img(page, "Prev", "unclassified/arrow", 363.3f, 363.5f, 22, 25);
                Hu.FlipX(prev.rectTransform);
                Hu.Click(prev, () => UiKit.Toast(page, Offline));
            }
            if (s.marketPage < s.marketPages)
                Hu.Click(Hu.Img(page, "Next", "unclassified/arrow", 502.7f, 363.5f, 22, 25), () => UiKit.Toast(page, Offline));
            Btn(page, "Làm mới", true, 734, 355, 140, 42, () => UiKit.Toast(page, Offline));
        }

        /// <summary>
        /// Tab Bán (wa-market-ban.log): nhãn "Chọn vật phẩm trong hành trang để rao bán" regular14, màu actor sqb.n 416cae, góc (20, 80) rộng
        /// 267 cao 26, canh trái; ScrollPane (20, 106, 854, 290) chứa lưới túi com.g.t.sqck (34, 120, 826 × 262): ô 48, cách 2, lề 14
        /// (hằng sqck f5604g/f5606i/f5605h), 16 cột vừa 826. Ô chưa mở vẽ ổ khoá. [Đo Frida walkall + Đo-bin] Lề trên của hàng ô: [Còn mở].
        /// </summary>
        void MarketSell(RectTransform page, HudState s)
        {
            Label(page, "Prompt", "Chọn vật phẩm trong hành trang để rao bán", 14, SqbBlue, false, TextAnchor.MiddleLeft, 20, 80, 267, 26);
            Panel(page, "Bag", 20, 106, 854, 290);
            const float cell = 48, step = 50;
            int cols = (int)((826 - 2 * 14 + 2) / step);
            int slots = Mathf.Max(s.bagOpen, 48);
            for (int i = 0; i < slots; i++)
            {
                float x = 34 + 14 + step * (i % cols), y = 120 + 2 + step * (i / cols);
                if (i < s.bagOpen) Card(page, "Slot " + i, "ui/x1/row_card", x, y, cell, cell);
                else Hu.Img(page, "Slot " + i, "ui/x1/slot_locked", x, y, cell, cell);
            }
        }

        /// <summary>Tab Đang bán (wa-market-dangban.log): ScrollPane (20, 80, 854, 268), danh sách sqar lề 14; rỗng "Bạn chưa ký gửi vật phẩm
        /// nào." regular16 đen (nativecolors). Hàng dưới như Mua. [Đo Frida]</summary>
        void MarketSelling(RectTransform page, HudState s)
        {
            MarketList(page, s.marketSelling, 80, 268, "Bạn chưa ký gửi vật phẩm nào.", true);
            PageRow(page, s);
        }

        /// <summary>
        /// Danh sách món: ScrollPane style "inventory" ở (20, top) 854 × h, thanh cuộn 15 luôn hiện (fadeScrollBars false lúc chạy), nội dung
        /// com.g.a.sqar lề 14. Mỗi món: tên regular16 sqb.p cho mọi phẩm chất (Frida: "Lôi Kiếm", "Ma Kiếm" đều 0b1b59), "Giá: N" ff0000,
        /// thời gian còn ff7f00. [Đo Frida] Thẻ món 396 × 66,7 và chỗ chữ trong thẻ: đo ảnh p04, [Còn mở]. Nút "Rút về" của món đang bán: [Còn mở].
        /// </summary>
        void MarketList(RectTransform page, List<HudState.MarketItem> items, float top, float h, string emptyText, bool mine = false)
        {
            const float x = 20, w = 854;
            Panel(page, "List", x, top, w, h);
            RectTransform rows = Scroll(page, "Rows", x, top, w, h, out ScrollRect listScroll);
            VBar(listScroll, w, h);
            listScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            if (items.Count == 0) Label(page, "Empty", emptyText, 16, Color.black, false, TextAnchor.MiddleCenter, x, top, w, h);
            for (int i = 0; i < items.Count; i++)
            {
                HudState.MarketItem it = items[i];
                Image row = Card(rows, "Item " + i, "ui/x1/row_card", i % 2 == 0 ? 18 : 423.6f, 17.5f + 76 * (i / 2), 396, 66.7f);
                ItemCell(row.transform, "Cell", it.icon, it.name, it.quantity, false, 9.4f, 9.4f, 47);
                Label(row.transform, "Name", it.name, 16, Navy, false, TextAnchor.MiddleLeft, 63.9f, 5, 220, 22);
                Text price = Label(row.transform, "Price", "Giá: " + Dots(it.price), 16, GdxRed, false, TextAnchor.MiddleLeft, 63.9f, 25, 200, 22);
                Hu.Img(row.transform, "Xu", "unclassified/m-xu", 63.9f + price.preferredWidth / Hu.S + 1, 25.5f, 22, 21);
                string time = mine && string.IsNullOrEmpty(it.timeLeft) ? "Hết hạn, sẽ về hộp thư" : it.timeLeft;
                Label(row.transform, "Time", time, 16, SqbOrange, false, TextAnchor.MiddleRight, 187, 5, 200, 22);
                if (mine) Btn(row.transform, "Rút về", false, 300, 30, 86, 30, () => UiKit.Toast(page, Offline));
            }
            ContentHeight(rows, Mathf.Max(h, 31.5f + 76 * ((items.Count + 1) / 2)));
        }

    }
}
