using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class NpcDialog
    {
        static readonly Color TextColor = UiColor.Of(NpcDialogViewSpec.TextColor);

        readonly RectTransform root;
        readonly MapEntityArt art;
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
            Image catcher = UiKit.Image("Catcher", root, new Color(0, 0, 0, 0));
            UiKit.Stretch(catcher.rectTransform);
            catcher.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            root.gameObject.SetActive(false);
        }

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
        public string[] Options { get; private set; } = new string[0];

        public void Close() => root.gameObject.SetActive(false);

        public void Show(MapEntityArt.Npc npc)
        {
            if (content != null) Object.Destroy(content.gameObject);
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            content = UiKit.Stretch(UiKit.Node("Content", root));

            string[] lines = (npc.text ?? "").Replace("\r", "").Split('\n');
            int j = NpcDialogLayout.BoxHeight(NpcDialogViewSpec.NameLine, NpcDialogViewSpec.TextLine, lines.Length);
            int bottom = NpcDialogLayout.BoxBottom;

            RectTransform box = UiKit.Node("Dialog", content);
            box.anchorMin = new Vector2(NpcDialogViewSpec.BoxAnchorLeft, 0);
            box.anchorMax = new Vector2(NpcDialogViewSpec.BoxAnchorLeft + NpcDialogViewSpec.BoxAnchorWidth, 0);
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
                Vector2 size = new Vector2(portrait.width, portrait.height) * FxViewSpec.PixelScale;
                Put(img.rectTransform, NpcDialogLayout.PortraitLeft, j - NpcDialogLayout.PortraitSink, size);
            }

            Image panel = Patch("Box", box, art != null ? art.talkBox : null, NpcDialogViewSpec.BoxInset);
            UiKit.Stretch(panel.rectTransform);

            Text name = Label("Name", box, npc.name, NpcDialogViewSpec.NameSize, TextAnchor.UpperLeft, false, TextColor);
            Put(name.rectTransform, NpcDialogLayout.TextInset, j - NpcDialogLayout.TextInset - NpcDialogViewSpec.NameLine, new Vector2(0, NpcDialogViewSpec.NameLine));
            for (int i = 0; i < lines.Length; i++)
            {
                Text t = Label("Line " + i, box, lines[i], NpcDialogViewSpec.TextSize, TextAnchor.UpperCenter, false, TextColor);
                RectTransform rt = t.rectTransform;
                rt.anchorMin = new Vector2(0, 0);
                rt.anchorMax = new Vector2(1, 0);
                rt.pivot = Vector2.zero;
                int lineTop = j - NpcDialogLayout.TextInset - NpcDialogViewSpec.NameLine - i * NpcDialogViewSpec.TextLine;
                rt.offsetMin = new Vector2(NpcDialogLayout.TextInset, lineTop - NpcDialogViewSpec.TextLine) * unit;
                rt.offsetMax = new Vector2(-NpcDialogLayout.TextInset, lineTop) * unit;
            }

            Options = npc.options ?? new string[0];
            int n = Options.Length;
            for (int i = 0; i < n; i++)
                OptionButton(i, Options[i], -NpcDialogLayout.RowWidth(n) / 2f + NpcDialogLayout.ButtonPad + NpcDialogLayout.ButtonPitch * i);
        }

        void OptionButton(int i, string label, float x)
        {
            Image outer = Patch("Option " + i, content, art != null ? art.button : null, NpcDialogViewSpec.ButtonInset);
            Put(outer.rectTransform, x, NpcDialogLayout.RowBottom, Vector2.one * NpcDialogLayout.ButtonSize);
            outer.rectTransform.anchorMin = outer.rectTransform.anchorMax = new Vector2(0.5f, 0);
            outer.raycastTarget = true;
            Text t = Label("Text", outer.rectTransform, label.Replace("\r", ""), NpcDialogViewSpec.ButtonText, TextAnchor.MiddleCenter, true, UiColor.Of(NpcDialogViewSpec.ButtonTextColor));
            t.rectTransform.SetParent(outer.rectTransform, false);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Stretch(t.rectTransform, NpcDialogViewSpec.ButtonTextInset * unit);
            var b = outer.gameObject.AddComponent<Button>();
            b.targetGraphic = outer;
            Sprite pressed = art != null ? art.NinePatch(art.buttonPressed, NpcDialogViewSpec.ButtonInset) : null;
            if (pressed != null)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { pressedSprite = pressed };
            }
            b.onClick.AddListener(Close);
        }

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

        void Put(RectTransform rt, float x, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y) * unit;
            rt.sizeDelta = size * unit;
        }
    }
}
