using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hộp thoại NPC (lời chào <c>s2c/57</c>: tên NPC, lời, các dòng; docs/app/events/14-npc.md#hộp-thoại). Trong game gói đi
    /// <c>sqlf.a(String, String, Array)</c> → <c>com.f.sqa.a(String, String, String[], int[], int)</c> (0x24e8aa8), dựng hộp
    /// <c>com.mh.sqcs</c> với chữ <c>sqbw</c> và nút <c>sqmf</c>; bố cục trong hàm đó chưa đọc hết, nên số đo dưới đây lấy trên
    /// ảnh chụp <c>captures/g1-2026-11-01/c2.png</c> (Hương Lão, lời 2 dòng, 4 nút) và <c>captures/ct1-2026-11-01/d3.png</c>
    /// (Ngọc Nga, 1 dòng, 3 nút), đổi về đơn vị stage (2,16 điểm ảnh một đơn vị, bỏ 93 điểm ảnh tai thỏ). [Đo ảnh]
    /// Client offline: chọn dòng nào cũng chỉ đóng hộp, không gửi <c>c2s/57</c>.
    /// </summary>
    sealed class NpcDialog
    {
        /// <summary>Hộp trắng viền đen rộng 640, giữa ngang, đáy ở 384; cao 62 + 20 × số dòng (82 với 1 dòng, 102 với 2). [Đo ảnh]</summary>
        public const float BoxWidth = 640, BoxBottom = 384, BoxBase = 62, BoxPerLine = 20, Border = 2;
        /// <summary>
        /// Tên NPC: mép trái cách hộp 19, giữa dòng cách đỉnh hộp 30 [Đo ảnh]. Phông chelthm_regular cỡ 18 = <c>sqey.J</c> "regular18":
        /// "Hương Lão Trần Bá" rộng 147 trên c2 ứng với em 17,9 của chelthm_regular.ttf (chelthm đậm cho 16,6, không khớp cỡ nào của
        /// <c>com.mh.sqey</c>). [Đo ảnh bề rộng + khớp bảng phông jadx com.mh.sqey]
        /// </summary>
        public const float NameLeft = 19, NameMid = 30, NameSize = 18;
        /// <summary>
        /// Lời: căn giữa hộp, giữa dòng đầu cách đỉnh hộp 52, mỗi dòng 16,7 [Đo ảnh]. Phông chelthm_regular cỡ 16 = <c>sqey.I</c>
        /// "regular16": "Chào mừng con đến với Thanh Khê" rộng 239 ứng với em 15,9. [Đo ảnh bề rộng + khớp bảng phông]
        /// </summary>
        public const float TextMid = 52, TextLine = 16.7f, TextSize = 16;
        /// <summary>Chân dung (tấm <c>q</c> của s2c/11, nửa cỡ): mép trái cách hộp 8, đáy thấp hơn đỉnh hộp 6 (khuất sau hộp). [Đo ảnh]</summary>
        public const float PortraitLeft = 8, PortraitSink = 6;
        /// <summary>
        /// Nút xanh 113 × 107, cách nhau 7 (bước 120), đỉnh ở 387, cả hàng giữa màn [Đo ảnh]. Chữ chelthm (đậm) cỡ 16 = <c>sqey.r</c>
        /// "chelthm16", trắng, không viền: "Mã quà tặng" rộng 92 ứng với em 15,8 của chelthm.ttf; điểm ảnh chữ (254, 255, 255).
        /// [Đo ảnh + khớp bảng phông]
        /// </summary>
        public const float ButtonWidth = 113, ButtonHeight = 107, ButtonGap = 7, ButtonTop = 387, ButtonText = 16;
        /// <summary>Hàng nút lệch trái giữa màn 3 đơn vị ở cả c2 (4 nút, giữa 530,8) và d3 (3 nút, 530,6). [Đo ảnh]</summary>
        public const float ButtonShift = -3;
        /// <summary>Màu nút đo trên c2.png: viền ngoài (26, 72, 107), viền sáng (88, 151, 215), nền (62, 138, 212) → (61, 128, 203). [Đo ảnh]</summary>
        static readonly Color32 ButtonEdge = new Color32(26, 72, 107, 255), ButtonLight = new Color32(88, 151, 215, 255),
            ButtonFill = new Color32(62, 136, 210, 255);
        /// <summary>
        /// Chữ tên và lời: 010101. Hộp vẽ chữ bằng phông chữ đen của game (<c>com.mh.sqbi</c>: <c>font_black.png</c>, mã màu thay
        /// 65793 = 0x010101); điểm ảnh chữ trên c2.png đúng (1, 1, 1). [Đo code jadx sqbi + ảnh]
        /// </summary>
        static readonly Color32 TextColor = new Color32(1, 1, 1, 255);
        /// <summary>
        /// Viền hộp đen 2 đơn vị: c2.png có 3 điểm ảnh (0, 0, 0) rồi 1 điểm khử răng cưa ở cả bốn cạnh. Khung J2ME của game
        /// (<c>com.mh.sqcw.a</c>, 0x9efe54) vẽ viền bằng <c>sqfr.G</c> = 0 (clinit <c>com.mh.sqfr</c> 0xc951d4). [Đo ảnh; Đo code màu viền]
        /// </summary>
        static readonly Color32 BorderColor = new Color32(0, 0, 0, 255);

        readonly RectTransform root;
        readonly MapEntityArt art;
        /// <summary>chelthm (đậm) và chelthm_regular của HudArt; null thì dùng phông chung.</summary>
        readonly Font bold, regular;
        readonly float unit;
        RectTransform content;

        public NpcDialog(RectTransform parent, MapEntityArt art, float unit)
        {
            this.art = art;
            this.unit = unit;
            HudArt fonts = HudArt.Load();
            bold = fonts != null ? fonts.heading : null;
            regular = fonts != null ? fonts.body : null;
            Clear(parent);
            root = UiKit.Stretch(UiKit.Node("NpcDialog", parent));
            root.SetAsLastSibling();
            // Chạm ra ngoài hộp và nút thì đóng. [Suy luận]
            Image catcher = UiKit.Image("Catcher", root, new Color(0, 0, 0, 0));
            UiKit.Stretch(catcher.rectTransform);
            catcher.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            root.gameObject.SetActive(false);
        }

        /// <summary>
        /// Bỏ hộp thoại của bản đồ trước: nó nằm ở gốc màn, không trong nút bản đồ, nên không bị xoá cùng bản đồ.
        /// </summary>
        public static void Clear(Transform parent)
        {
            if (parent == null) return;
            foreach (Transform old in parent)
            {
                if (old.name != "NpcDialog") continue;
                old.name = "NpcDialog (cũ)";
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }
        }

        public bool Open => root.gameObject.activeSelf;
        public RectTransform Root => root;
        /// <summary>Nhãn các nút đang hiện (để test và mock).</summary>
        public string[] Options { get; private set; } = new string[0];

        public void Close() => root.gameObject.SetActive(false);

        public void Show(MapEntityArt.Npc npc)
        {
            if (content != null) Object.Destroy(content.gameObject);
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            // Gốc ở giữa mép trên màn: hộp và hàng nút căn giữa ngang theo màn, kể cả khi canvas đổi cỡ sau đó (mock chụp ở cỡ khác).
            content = UiKit.Node("Content", root);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;

            string[] lines = (npc.text ?? "").Replace("\r", "").Split('\n');
            float boxHeight = BoxBase + BoxPerLine * lines.Length;
            float left = -BoxWidth / 2, top = BoxBottom - boxHeight;

            Texture2D portrait = art != null ? art.Picture(npc.portrait) : null;
            if (portrait != null)
            {
                var img = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                img.rectTransform.SetParent(content, false);
                img.texture = portrait;
                img.raycastTarget = false;
                Vector2 size = new Vector2(portrait.width, portrait.height) * FxView.PixelScale;
                Put(img.rectTransform, left + PortraitLeft, top + PortraitSink - size.y, size);
            }

            Image edge = UiKit.Image("Box", content, BorderColor);
            Put(edge.rectTransform, left, top, new Vector2(BoxWidth, boxHeight));
            Image fill = UiKit.Image("Fill", edge.rectTransform, Color.white);
            UiKit.Stretch(fill.rectTransform, Border * unit);

            Text name = Label("Name", npc.name, NameSize, TextAnchor.MiddleLeft, false, TextColor);
            Put(name.rectTransform, left + NameLeft, top + NameMid - 12, new Vector2(BoxWidth - 2 * NameLeft, 24));
            for (int i = 0; i < lines.Length; i++)
            {
                Text t = Label("Line " + i, lines[i], TextSize, TextAnchor.MiddleCenter, false, TextColor);
                Put(t.rectTransform, left, top + TextMid + i * TextLine - 10, new Vector2(BoxWidth, 20));
            }

            Options = npc.options ?? new string[0];
            int n = Options.Length;
            float row = n * ButtonWidth + (n - 1) * ButtonGap, x = -row / 2 + ButtonShift;
            for (int i = 0; i < n; i++) OptionButton(i, Options[i], x + i * (ButtonWidth + ButtonGap));
        }

        void OptionButton(int i, string label, float x)
        {
            Image outer = UiKit.Image("Option " + i, content, ButtonEdge, UiKit.Rounded);
            Put(outer.rectTransform, x, ButtonTop, new Vector2(ButtonWidth, ButtonHeight));
            Image light = UiKit.Image("Light", outer.rectTransform, ButtonLight, UiKit.Rounded);
            UiKit.Stretch(light.rectTransform, 2.5f * unit);
            light.raycastTarget = false;
            Image fill = UiKit.Image("Fill", light.rectTransform, ButtonFill, UiKit.Rounded);
            UiKit.Stretch(fill.rectTransform, 1f * unit);
            fill.raycastTarget = false;
            Text t = Label("Text", label.Replace("\r", ""), ButtonText, TextAnchor.MiddleCenter, true, Color.white);
            t.rectTransform.SetParent(outer.rectTransform, false);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Stretch(t.rectTransform, 3 * unit);
            var b = outer.gameObject.AddComponent<Button>();
            b.targetGraphic = outer;
            b.onClick.AddListener(Close);
        }

        /// <summary>Chữ chelthm (<paramref name="heavy"/>) hay chelthm_regular; thiếu HudArt thì phông chung, đậm bằng FontStyle.</summary>
        Text Label(string name, string text, float size, TextAnchor align, bool heavy, Color color)
        {
            Font font = heavy ? bold : regular;
            Text t = UiKit.Label(name, content, text, Mathf.RoundToInt(size * unit), color, align,
                font == null && heavy ? FontStyle.Bold : FontStyle.Normal);
            if (font != null) t.font = font;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>Đặt góc trên-trái ở (x, y) đơn vị stage so với giữa mép trên màn, y xuống dưới, cỡ <paramref name="size"/> đơn vị stage.</summary>
        void Put(RectTransform rt, float x, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y) * unit;
            rt.sizeDelta = size * unit;
        }
    }
}
