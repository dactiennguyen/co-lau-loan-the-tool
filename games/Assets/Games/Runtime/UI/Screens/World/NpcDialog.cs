using Games.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hộp thoại NPC (lời chào <c>s2c/57</c>: tên NPC, lời, các dòng; docs/app/events/14-npc.md#hộp-thoại), như
    /// <c>com.g.e.sqey</c> (cha <c>com.g.h.sqg</c>) mà <c>sqlf.a(String, String, Array)</c> (0x1163eb0) mở. Bố cục:
    /// <see cref="NpcDialogLayout"/> (đọc code 30/11). Client offline: chọn dòng nào cũng chỉ đóng hộp, không gửi <c>c2s/57</c>.
    /// </summary>
    sealed class NpcDialog
    {
        /// <summary>
        /// Cao dòng <c>sqey.J.b()</c> (regular18) và <c>sqey.I.b()</c> (regular16): <c>com.a.sqd.b()</c> (0x6c84fc) =
        /// <c>(int)(BitmapFont.getLineHeight() · 1,2)</c> với phông msdf. Frida 30/11 (mapentities.js): getLineHeight() của J = 18,75
        /// → 22, của I = 16,67 → 20. [Đo code + Frida]
        /// </summary>
        public const int NameLine = 22, TextLine = 20;
        /// <summary>Cỡ chữ theo bảng phông <c>com.mh.sqey</c> (jadx): J = "regular18", I = "regular16", nút <c>sqey.r</c> = "chelthm16".</summary>
        public const float NameSize = 18, TextSize = 16, ButtonText = 16;
        /// <summary>Chữ tên và lời: <c>Color.BLACK</c> (0x2b2e30c, 0x2b2f30c), rồi trả <c>Color.WHITE</c>. [Đo code]</summary>
        static readonly Color TextColor = Color.black;
        /// <summary>
        /// Hộp NinePatch <c>com.d.sqk.aC</c> = <c>ui/npc_talk_box.png</c> lề 8 (<c>sqk.b</c> 0x241991c: chuỗi pool 0x28f56, trường
        /// "aC" pool 0x1ce90, <c>sqr(…, 8)</c> 0x2436034; Frida: ảnh 24 × 24, lề 8, màu trắng). [Đo code + Frida]
        /// </summary>
        public const int BoxInset = 8;
        /// <summary>
        /// Nút: NinePatch <c>com.d.sqk.ab</c> = <c>ui/btn_blue.png</c> (thường), <c>ac</c> = <c>ui/btn_blue_pressed.png</c> (bấm), lề 14
        /// (chuỗi pool 0x28cbb…; Frida: 124 × 40 và 105 × 40, lề 14). [Đo code + Frida]
        /// </summary>
        public const int ButtonInset = 14;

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
            // Chạm ra ngoài: com.g.h.sqh.clicked (0x30451c0) → sqg.a() (0x3047830) → hide(), rồi báo người nghe (z()). [Đo code]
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
            // Phủ màn, y hướng lên từ đáy như libGDX. Hộp neo theo tỉ lệ bề rộng (g = 0,2·W, h = 0,6·W), hàng nút neo giữa đáy, nên
            // đúng cả khi canvas đổi cỡ sau khi mở (mock chụp ở cỡ khác). Phần lẻ của (int) trong sqey.layout (≤ 1 đơn vị) bỏ qua.
            content = UiKit.Stretch(UiKit.Node("Content", root));

            string[] lines = (npc.text ?? "").Replace("\r", "").Split('\n');
            int j = NpcDialogLayout.BoxHeight(NameLine, TextLine, lines.Length);
            int bottom = NpcDialogLayout.BoxBottom;

            RectTransform box = UiKit.Node("Dialog", content);
            box.anchorMin = new Vector2(0.4f * 0.5f, 0);
            box.anchorMax = new Vector2(0.4f * 0.5f + 0.6f, 0);
            box.pivot = Vector2.zero;
            box.anchoredPosition = new Vector2(0, bottom) * unit;
            box.sizeDelta = new Vector2(0, j) * unit;

            Texture2D portrait = art != null ? art.Picture(npc.portrait) : null;
            if (portrait != null)
            {
                var img = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                img.rectTransform.SetParent(box, false);
                img.texture = portrait;
                img.raycastTarget = false;
                Vector2 size = new Vector2(portrait.width, portrait.height) * FxView.PixelScale;
                Put(img.rectTransform, NpcDialogLayout.PortraitLeft, j - NpcDialogLayout.PortraitSink, size);
            }

            // sqey.draw (0x2b2c9cc): sqg.draw (nút), chân dung sqey.a(Batch, float) (0x2b2d470), rồi NinePatch aC đè lên đáy chân
            // dung, rồi tên và lời. [Đo code]
            Image panel = Patch("Box", box, art != null ? art.talkBox : null, BoxInset);
            UiKit.Stretch(panel.rectTransform);

            // Tên: J.a(…, g + 20, đỉnh − 20, 8) — căn trái, đỉnh dòng 20 dưới đỉnh hộp.
            Text name = Label("Name", box, npc.name, NameSize, TextAnchor.UpperLeft, false, TextColor);
            Put(name.rectTransform, NpcDialogLayout.TextInset, j - NpcDialogLayout.TextInset - NameLine, new Vector2(0, NameLine));
            // Lời: I.a(…, g + 20, đỉnh − 20 − J.b(), i = h − 40, 1) — căn giữa trong bề rộng i, mỗi dòng I.b().
            for (int i = 0; i < lines.Length; i++)
            {
                Text t = Label("Line " + i, box, lines[i], TextSize, TextAnchor.UpperCenter, false, TextColor);
                RectTransform rt = t.rectTransform;
                rt.anchorMin = new Vector2(0, 0);
                rt.anchorMax = new Vector2(1, 0);
                rt.pivot = Vector2.zero;
                int lineTop = j - NpcDialogLayout.TextInset - NameLine - i * TextLine;
                rt.offsetMin = new Vector2(NpcDialogLayout.TextInset, lineTop - TextLine) * unit;
                rt.offsetMax = new Vector2(-NpcDialogLayout.TextInset, lineTop) * unit;
            }

            Options = npc.options ?? new string[0];
            int n = Options.Length;
            // Nút i: x = (W − f)/2 + 16 + 120·i với f = 32 + 120·n, tức tính từ giữa màn −f/2 + 16 + 120·i.
            for (int i = 0; i < n; i++)
                OptionButton(i, Options[i], -NpcDialogLayout.RowWidth(n) / 2f + NpcDialogLayout.ButtonPad + NpcDialogLayout.ButtonPitch * i);
        }

        void OptionButton(int i, string label, float x)
        {
            // Rectangle(x, 0, 114, 114) trong ScrollPane (0, sqg.b() = 2, W, 114).
            Image outer = Patch("Option " + i, content, art != null ? art.button : null, ButtonInset);
            Put(outer.rectTransform, x, NpcDialogLayout.RowBottom, Vector2.one * NpcDialogLayout.ButtonSize);
            outer.rectTransform.anchorMin = outer.rectTransform.anchorMax = new Vector2(0.5f, 0);
            outer.raycastTarget = true;
            Text t = Label("Text", outer.rectTransform, label.Replace("\r", ""), ButtonText, TextAnchor.MiddleCenter, true, Color.white);
            t.rectTransform.SetParent(outer.rectTransform, false);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Stretch(t.rectTransform, 3 * unit);
            var b = outer.gameObject.AddComponent<Button>();
            b.targetGraphic = outer;
            Sprite pressed = art != null ? art.NinePatch(art.buttonPressed, ButtonInset) : null;
            if (pressed != null)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { pressedSprite = pressed };
            }
            b.onClick.AddListener(Close);
        }

        /// <summary>Ảnh NinePatch cắt 9 mảnh, lề <paramref name="inset"/> đơn vị stage; thiếu ảnh thì ô trắng.</summary>
        Image Patch(string name, Transform parent, Texture2D texture, int inset)
        {
            Image img = UiKit.Image(name, parent, Color.white);
            Sprite sprite = art != null ? art.NinePatch(texture, inset) : null;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f / unit;
            }
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Chữ chelthm (<paramref name="heavy"/>) hay chelthm_regular; thiếu HudArt thì phông chung, đậm bằng FontStyle.</summary>
        Text Label(string name, Transform parent, string text, float size, TextAnchor align, bool heavy, Color color)
        {
            Font font = heavy ? bold : regular;
            Text t = UiKit.Label(name, parent, text, Mathf.RoundToInt(size * unit), color, align,
                font == null && heavy ? FontStyle.Bold : FontStyle.Normal);
            if (font != null) t.font = font;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>Đặt góc dưới-trái ở (x, y) đơn vị stage tính từ góc dưới-trái màn (y lên, như libGDX), cỡ <paramref name="size"/>.</summary>
        void Put(RectTransform rt, float x, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y) * unit;
            rt.sizeDelta = size * unit;
        }
    }
}
