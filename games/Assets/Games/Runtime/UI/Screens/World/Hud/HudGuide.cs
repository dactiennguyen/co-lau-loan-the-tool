using System;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Nội dung Cẩm nang: file <c>offline/cam-nang.json</c> của game (com.g.i.sqa.f4317a; bản tải từ CDN, chép vào
    /// Resources/CamNang.json). Tab → mục (tên, icon) → khối: <c>text</c> (dấu ** in đậm, "- " gạch đầu dòng: com.mh.n.sqg),
    /// <c>icons</c> (hình + nhãn), <c>figure</c> + <c>caption</c> + <c>side</c>. Icon: "art:tên" (unclassified/), "chess:n"
    /// (chess_piece_n), "element:n" (elementsicon), "skill:n".
    /// </summary>
    [Serializable]
    public sealed class GuideData
    {
        public int version;
        public GuideTab[] tabs = new GuideTab[0];

        [Serializable] public sealed class GuideTab { public string name = ""; public GuideTopic[] topics = new GuideTopic[0]; }
        [Serializable] public sealed class GuideTopic { public string name = "", icon = ""; public GuideBlock[] blocks = new GuideBlock[0]; }
        [Serializable] public sealed class GuideIcon { public string icon = "", label = ""; }
        [Serializable] public sealed class GuideSide { public string heading = "", icon = "", text = ""; }

        [Serializable]
        public sealed class GuideBlock
        {
            public string text = "", figure = "", caption = "";
            public GuideIcon[] icons = new GuideIcon[0];
            public GuideSide[] side = new GuideSide[0];
        }

        static GuideData loaded;

        /// <summary>Đọc Resources/CamNang.json một lần; thiếu hay hỏng thì rỗng ("Không có nội dung Cẩm nang.").</summary>
        public static GuideData Load()
        {
            if (loaded != null) return loaded;
            try
            {
                TextAsset t = Resources.Load<TextAsset>("CamNang");
                loaded = t != null ? JsonUtility.FromJson<GuideData>(t.text) : null;
            }
            catch (Exception) { loaded = null; }
            return loaded ??= new GuideData();
        }

        public bool Empty => tabs == null || tabs.Length == 0;
    }

    sealed partial class HudWindows
    {
        /// <summary>
        /// Cẩm nang (Menu id 9): com.g.e.sqbw, toàn màn (rộng W = sqo.f(), cao H = sqo.g()) [Đo-bin Java]. Nền draw-bg-vn-1 phủ màn
        /// (sqat.a(drawable, W, H)) = ui/bg_fullscreen.png (skin 0x2655550, 0x2655bcc) [Đo code]. Tiêu đề sqiu(draw-title-bg, 240, 24) "Cẩm nang",
        /// hàng cao 44, padTop −4; hàng tab com.g.t.sqfj cao 32; bảng dưới pad 12: danh sách mục com.g.i.sqh rộng min(330, 0,42 ×
        /// (W − 24)) cao H − 100, nội dung com.g.i.sqd rộng W − 24 − 330 − 8, cách 8; nút đóng 36 × 36 [Đo-bin Java]. Dòng mục
        /// com.g.i.sqk: icon 30 × 30 padLeft 12, chữ padLeft 12 cỡ 0,8; cao dòng 46 (sqh.f4358a) [Đo-bin]. Nội dung: pad 4/15/10/15
        /// [Đo-bin], lưới icon ô 154 bước 162 [Đo Frida stagewalk b5]; cỡ hình icon và khối figure: [Còn mở]. Nền hai cột panel_list: [Còn mở]. Không gửi gói (11-panels.md).
        /// </summary>
        public void Guide()
        {
            GuideData data = GuideData.Load();
            RectTransform screen = Begin("Guide", false);
            Image bg = Hu.Img(screen, "Background", "ui/x1/bg_fullscreen", 0, 0, Hu.W0, Hu.H0);
            bg.raycastTarget = true;
            UiKit.Stretch(bg.rectTransform);
            var cover = bg.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = 1376f / 768;
            // Bố cục tính cho màn 1068 × 500 của máy chụp (game tính theo rộng màn thật); màn hẹp hơn thì thu nhỏ đều. [Còn mở]: game đặt theo rộng màn thật, chưa đọc cách co.
            RectTransform fitter = Hu.Fill(screen, "Fit");
            fitter.gameObject.AddComponent<HudFitWidth>().width = Hu.W0;
            RectTransform root = Hu.Node(fitter, "Page", 0, 0, Hu.W0, Hu.H0, Edge.C);
            const float W = Hu.W0, H = Hu.H0;
            // Tấm tiêu đề 234 × 34 ở y 3, nút đóng 32 ở (1017, 21) — không sát góc. [Đo ảnh p20-camnang]
            Image plate = Hu.Nine(root, "TitlePlate", "ui/x1/title_plate", 20, 20, 8, 8, (W - 234) / 2, 3, 234, 34);
            Hu.Txt(plate.transform, "Title", "Cẩm nang", 18, Color.white, true, TextAnchor.MiddleCenter, 0, 0, 234, 34, Edge.TL, 1, Color.black); // tiêu đề sqiu: chelthmbd18 [Đo Frida]
            Image close = Hu.Img(root, "Close", "ui/x1/btn_close", 1017, 21, 32, 32);
            Hu.Click(close, Close);

            if (data.Empty)
            {
                // "Không có nội dung Cẩm nang." trên draw-detail-bg, pad 12. [Đo-bin Java]
                Panel(root, "Detail", 12, 52, W - 24, H - 64);
                Label(root, "Empty", "Không có nội dung Cẩm nang.", 16, Hu.Hex(0x666666) /* sqbw: label.setColor(sqb.f12345a) = (0,4; 0,4; 0,4) [Đo code] */, false, TextAnchor.MiddleCenter, 12, 52, W - 24, H - 64);
                return;
            }

            float listW = Mathf.Min(330, (int)((W - 24) * 0.42f)), bodyW = W - 24 - listW - 8;
            const float top = 40 + 32 + 12, h = H - 76 - 24;
            Panel(root, "TopicsBg", 12, top, listW, h);
            Panel(root, "BodyBg", 12 + listW + 8, top, bodyW, h);
            RectTransform topics = Scroll(root, "Topics", 12, top, listW, h, out ScrollRect topicScroll);
            RectTransform body = Scroll(root, "Body", 12 + listW + 8, top, bodyW, h, out ScrollRect bodyScroll);

            int tab = 0;
            void ShowTopic(int k)
            {
                Clear(body);
                GuideData.GuideTopic topic = data.tabs[tab].topics[k];
                for (int i = 0; i < topics.childCount; i++)
                    if (topics.GetChild(i).GetComponent<Image>() is Image card)
                        card.sprite = Hu.Art != null ? Hu.Art.Sliced(i == k ? "ui/x1/row_card_selected" : "ui/x1/row_card", 8, 8, 8, 8) : null;
                float y = GuideBody(body, topic, bodyW - 54);
                ContentHeight(body, Mathf.Max(h, y + 10));
                bodyScroll.verticalNormalizedPosition = 1;
            }

            void ShowTab(int t)
            {
                tab = t;
                Clear(topics);
                GuideData.GuideTopic[] list = data.tabs[t].topics;
                for (int i = 0; i < list.Length; i++)
                {
                    int k = i;
                    // Dòng mục = thẻ row_card 268 × 44,4 ở x 31, bước 52 từ y 23; đang chọn row_card_selected; icon 30 ở x 10,7, chữ đậm
                    // 17 ở x 52,3. [Đo ảnh p20]
                    Image row = Card(topics, "Topic " + i, "ui/x1/row_card", 31, 23 + 52 * i, listW - 62, 44.4f);
                    GuideIconImage(row.transform, "Icon", list[i].icon, 10.7f, 7.2f, 30);
                    Label(row.transform, "Name", list[i].name, 16, GuideInk, true, TextAnchor.MiddleLeft, 52.3f, 0, listW - 62 - 56, 44.4f);
                    Hu.Click(row, () => ShowTopic(k)).transition = Selectable.Transition.None;
                }
                ContentHeight(topics, Mathf.Max(h, 30 + 52 * list.Length));
                topicScroll.verticalNormalizedPosition = 1;
                if (list.Length > 0) ShowTopic(0);
                else Clear(body);
            }

            string[] names = new string[data.tabs.Length];
            for (int i = 0; i < names.Length; i++) names[i] = data.tabs[i].name;
            // Tab 113 × 29 bước 118, cả hàng giữa màn, y 44,4. [Đo ảnh p20]
            float tabsW = 118 * names.Length - 5;
            TabRow(root, "Tabs", names, 0, Mathf.Max(12, (W - tabsW) / 2), 44.4f, Mathf.Min(tabsW, W - 24), 29, 113, 5, ShowTab);
            ShowTab(0);
        }

        /// <summary>Chữ Cẩm nang theo Frida b5-camnang: mục chelthm16 0b1b59, tiêu đề chelthm18 × 1,2222 (hằng sqd.f4345h) 0b1b59, nội
        /// dung regular16 3c3c3c, phần đậm chelthm16 c45c12, nhãn icon chelthm14 0b1b59. Đường kẻ cbab74 + hình thoi e8bb5f [Đo ảnh p20].</summary>
        // Chữ mục / tiêu đề: sqb.p 0b1b59 (com.g.i.sqk: new sqc(…, sqb.f12360p, …)); chữ nội dung: com.g.i.sqf.f4350a = new
        // Color(0x3c3c3cff) (clinit 1397) [Đo code + Đo Frida]. Phần đậm c45c12 [Đo Frida].
        static readonly Color GuideInk = Hu.Hex(0x0b1b59), GuideBodyInk = Hu.Hex(0x3c3c3c);

        /// <summary>
        /// Vẽ các khối của một mục từ trên xuống, trả chiều cao đã dùng. Ảnh p20: tiêu đề đậm 22 ở x 27 tâm y 32,7; đường kẻ ngang y 56 có
        /// hình thoi ở giữa; chữ 16 bước dòng 26; lưới icon 4 cột đều nhau, icon 40, nhãn đậm 15 tâm dưới đỉnh icon 51, bước hàng 72. [Đo ảnh]
        /// </summary>
        static float GuideBody(RectTransform body, GuideData.GuideTopic topic, float w)
        {
            const float x = 27;
            Hu.Txt(body, "Title", topic.name, 18 * 1.2222222f, GuideInk, true, TextAnchor.MiddleLeft, x, 18.2f, w, 29); // chelthm18 × f4345h
            Image line = UiKit.Image("Rule", body, Hu.Hex(0xcbab74));
            line.raycastTarget = false;
            Hu.Put(line.rectTransform, x, 55.4f, w, 1.2f);
            Image diamond = UiKit.Image("RuleDiamond", body, Hu.Hex(0xe8bb5f));
            diamond.raycastTarget = false;
            Hu.Put(diamond.rectTransform, x + w / 2 - 3, 53, 6, 6);
            diamond.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            float y = 72;
            for (int b = 0; b < topic.blocks.Length; b++)
            {
                GuideData.GuideBlock block = topic.blocks[b];
                // Chữ xuống dòng ở bề rộng w + 8 (ảnh p20: dòng dài nhất tới x 1015 stage). [Đo ảnh]
                if (!string.IsNullOrEmpty(block.text)) y = GuideText(body, "Text " + b, block.text, x, y, w + 8) + 4;
                if (block.icons != null && block.icons.Length > 0)
                {
                    const int perRow = 4;
                    const float size = 40;
                    // Ô nhãn icon rộng 154, bước 162, ô đầu cách mép bảng nội dung 33 (stagewalk b5-camnang: nhãn x 383/545/707/869,
                    // bảng nội dung bắt đầu ở x 350). [Đo Frida]
                    const float cw = 162;
                    y += 6;
                    for (int i = 0; i < block.icons.Length; i++)
                    {
                        float ix = 33 - 4 + cw * (i % perRow), iy = y + 72 * (i / perRow);
                        GuideIconImage(body, "Icon " + b + "." + i, block.icons[i].icon, ix + (cw - size) / 2, iy, size);
                        Hu.Txt(body, "IconLabel " + b + "." + i, block.icons[i].label, 14, GuideInk, true, TextAnchor.MiddleCenter, ix + 4, iy + 39, 154, 20);
                    }
                    y += 72 * ((block.icons.Length + perRow - 1) / perRow) + 4;
                }
                if (!string.IsNullOrEmpty(block.figure))
                {
                    const float fig = 160;
                    float fy = y;
                    GuideIconImage(body, "Figure " + b, block.figure, x, fy, fig);
                    float cy = fy + fig + 4;
                    if (!string.IsNullOrEmpty(block.caption))
                        cy = GuideText(body, "Caption " + b, block.caption, x, cy, fig) + 4;
                    float sy = fy, sx = x + fig + 16, sw = w - fig - 16;
                    if (block.side != null)
                        for (int i = 0; i < block.side.Length; i++)
                        {
                            GuideData.GuideSide side = block.side[i];
                            if (!string.IsNullOrEmpty(side.heading))
                            {
                                GuideIconImage(body, "SideIcon " + b + "." + i, side.icon, sx, sy, 28);
                                Hu.Txt(body, "SideHeading " + b + "." + i, side.heading, 18, GuideInk, true, TextAnchor.MiddleLeft, sx + 34, sy, sw - 34, 28);
                                sy += 34;
                            }
                            if (!string.IsNullOrEmpty(side.text)) sy = GuideText(body, "Side " + b + "." + i, side.text, sx, sy, sw) + 4;
                        }
                    y = Mathf.Max(cy, sy) + 6;
                }
            }
            return y;
        }

        /// <summary>Một dòng chữ Cẩm nang (16, 3e3e3e): **…** đậm cam; dòng "- **X:** …" giữ "- " và in cam đậm cả "- X:"; dòng xuống
        /// không thụt. Bước dòng 26 (chữ 20 + cách 6). [Đo ảnh p20] Trả đáy dòng.</summary>
        static float GuideText(RectTransform parent, string name, string text, float x, float y, float w)
        {
            bool bullet = text.StartsWith("- ");
            if (bullet && text.StartsWith("- **")) text = "**- " + text.Substring(4);
            text = Bold(text);
            Text t = Hu.Para(parent, name, text, 16, GuideBodyInk, false, TextAnchor.UpperLeft, x, y, w, 20);
            return y + WrapHeight(t, x, y, w);
        }

        /// <summary>
        /// Đo chiều cao chữ xuống dòng rồi đặt hộp. Đo ở bề rộng hẹp hơn 2 %: lúc dựng, canvas chưa ở tỉ lệ lúc vẽ nên số chữ trên
        /// một dòng có thể lệch chút ít (6 % thì dư dòng trống ở dòng sát mép). Chữ tràn dọc vẫn vẽ (verticalOverflow).
        /// </summary>
        internal static float WrapHeight(Text t, float x, float y, float w)
        {
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Hu.Put(t.rectTransform, x, y, w * 0.98f, 20);
            float h = Mathf.Max(20, t.preferredHeight / Hu.S + 2);
            Hu.Put(t.rectTransform, x, y, w, h);
            return h;
        }

        static string Bold(string s)
        {
            var sb = new System.Text.StringBuilder();
            bool open = false;
            for (int i = 0; i < s.Length; i++)
            {
                if (i + 1 < s.Length && s[i] == '*' && s[i + 1] == '*') { sb.Append(open ? "</b></color>" : "<color=#c45c12><b>"); open = !open; i++; }
                else sb.Append(s[i]);
            }
            if (open) sb.Append("</b></color>");
            return sb.ToString();
        }

        /// <summary>Hình theo mã Cẩm nang: art:tên → unclassified/tên; chess:n → khung đầu của chess_piece_n (dải 7 khung);
        /// element:n → ô n của elementsicon (4 ô); skill:n → battle_skill: [Còn mở], chưa đọc com.mh.n.sqf.b.</summary>
        static Image GuideIconImage(Transform parent, string name, string reference, float x, float y, float size)
        {
            string kind = reference ?? "", arg = "";
            int colon = kind.IndexOf(':');
            if (colon >= 0) { arg = kind.Substring(colon + 1); kind = kind.Substring(0, colon); }
            Sprite sprite = null;
            if (Hu.Art != null)
                switch (kind)
                {
                    case "art": sprite = Hu.Art.Get("unclassified/" + arg); break;
                    case "chess": sprite = Hu.Art.Cell("unclassified/chess_piece_" + arg, 7, 0); break;
                    case "element": sprite = int.TryParse(arg, out int e) ? Hu.Art.Cell("unclassified/elementsicon", 4, e) : null; break;
                    case "skill": sprite = Hu.Art.Get("unclassified/battle_skill"); break;
                }
            Image img = UiKit.Image(name, parent, sprite != null ? Color.white : new Color(1, 1, 1, 0), sprite);
            img.preserveAspect = true;
            img.raycastTarget = false;
            Hu.Put(img.rectTransform, x, y, size, size);
            return img;
        }
    }
}
