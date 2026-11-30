using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class NpcDialog
    {
        static readonly Color TextColor = UiColor.Of(Palette.Black);

        readonly RectTransform _root;
        readonly MapEntityArt _art;
        readonly Font _bold, _regular;
        readonly float _unit;
        RectTransform _content;

        public NpcDialog(RectTransform parent, MapEntityArt art, float unit)
        {
            _art = art;
            _unit = unit;
            var fonts = HudArt.Load();
            _bold = fonts != null ? fonts.heading : null;
            _regular = fonts != null ? fonts.body : null;
            Clear(parent);
            _root = UiKit.Stretch(UiKit.Node("NpcDialog", parent));
            _root.SetAsLastSibling();
            Image catcher = UiKit.Image("Catcher", _root, new Color(0, 0, 0, 0));
            UiKit.Stretch(catcher.rectTransform);
            catcher.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            _root.gameObject.SetActive(false);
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

        public bool Open => _root.gameObject.activeSelf;
        public RectTransform Root => _root;
        public string[] Options { get; private set; } = new string[0];

        public void Close() => _root.gameObject.SetActive(false);

        public void Show(MapEntityArt.Npc npc)
        {
            if (_content != null) Object.Destroy(_content.gameObject);
            _root.SetAsLastSibling();
            _root.gameObject.SetActive(true);
            _content = UiKit.Stretch(UiKit.Node("Content", _root));

            string[] lines = (npc.text ?? "").Replace("\r", "").Split('\n');
            int j = NpcDialogLayout.BoxHeight(NpcDialogViewSpec.NameLine, NpcDialogViewSpec.TextLine, lines.Length);
            int bottom = NpcDialogLayout.BoxBottom;

            RectTransform box = UiKit.Node("Dialog", _content);
            box.anchorMin = new Vector2(NpcDialogViewSpec.BoxAnchorLeft, 0);
            box.anchorMax = new Vector2(NpcDialogViewSpec.BoxAnchorLeft + NpcDialogViewSpec.BoxAnchorWidth, 0);
            box.pivot = Vector2.zero;
            box.anchoredPosition = new Vector2(0, bottom) * _unit;
            box.sizeDelta = new Vector2(0, j) * _unit;

            Texture2D portrait = _art != null ? _art.Picture(npc.portrait) : null;
            if (portrait != null)
            {
                RawImage img = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                img.rectTransform.SetParent(box, false);
                img.texture = portrait;
                img.raycastTarget = false;
                Vector2 size = new Vector2(portrait.width, portrait.height) * FxViewSpec.PixelScale;
                Put(img.rectTransform, NpcDialogSpec.PortraitLeft, j - NpcDialogSpec.PortraitSink, size);
            }

            Image panel = Patch("Box", box, _art != null ? _art.talkBox : null, NpcDialogViewSpec.BoxInset);
            UiKit.Stretch(panel.rectTransform);

            Text name = Label("Name", box, npc.name, NpcDialogViewSpec.NameSize, TextAnchor.UpperLeft, false, TextColor);
            Put(name.rectTransform, NpcDialogSpec.TextInset, j - NpcDialogSpec.TextInset - NpcDialogViewSpec.NameLine, new Vector2(0, NpcDialogViewSpec.NameLine));
            for (int i = 0; i < lines.Length; i++)
            {
                Text t = Label("Line " + i, box, lines[i], NpcDialogViewSpec.TextSize, TextAnchor.UpperCenter, false, TextColor);
                RectTransform rt = t.rectTransform;
                rt.anchorMin = new Vector2(0, 0);
                rt.anchorMax = new Vector2(1, 0);
                rt.pivot = Vector2.zero;
                int lineTop = j - NpcDialogSpec.TextInset - NpcDialogViewSpec.NameLine - i * NpcDialogViewSpec.TextLine;
                rt.offsetMin = new Vector2(NpcDialogSpec.TextInset, lineTop - NpcDialogViewSpec.TextLine) * _unit;
                rt.offsetMax = new Vector2(-NpcDialogSpec.TextInset, lineTop) * _unit;
            }

            Options = npc.options ?? new string[0];
            int n = Options.Length;
            for (int i = 0; i < n; i++)
                OptionButton(i, Options[i], -NpcDialogLayout.RowWidth(n) / 2f + NpcDialogSpec.ButtonPad + NpcDialogSpec.ButtonPitch * i);
        }

        void OptionButton(int i, string label, float x)
        {
            Image outer = Patch("Option " + i, _content, _art != null ? _art.button : null, NpcDialogViewSpec.ButtonInset);
            Put(outer.rectTransform, x, NpcDialogSpec.RowBottom, Vector2.one * NpcDialogSpec.ButtonSize);
            outer.rectTransform.anchorMin = outer.rectTransform.anchorMax = new Vector2(0.5f, 0);
            outer.raycastTarget = true;
            Text t = Label("Text", outer.rectTransform, label.Replace("\r", ""), NpcDialogViewSpec.ButtonText, TextAnchor.MiddleCenter, true, UiColor.Of(Palette.White));
            t.rectTransform.SetParent(outer.rectTransform, false);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Stretch(t.rectTransform, NpcDialogViewSpec.ButtonTextInset * _unit);
            Button b = outer.gameObject.AddComponent<Button>();
            b.targetGraphic = outer;
            Sprite pressed = _art != null ? _art.NinePatch(_art.buttonPressed, NpcDialogViewSpec.ButtonInset) : null;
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
            Sprite sprite = _art != null ? _art.NinePatch(texture, inset) : null;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f / _unit;
            }
            img.raycastTarget = false;
            return img;
        }

        Text Label(string name, Transform parent, string text, float size, TextAnchor align, bool heavy, Color color)
        {
            Font font = heavy ? _bold : _regular;
            Text t = UiKit.Label(name, parent, text, Mathf.RoundToInt(size * _unit), color, align,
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
            rt.anchoredPosition = new Vector2(x, y) * _unit;
            rt.sizeDelta = size * _unit;
        }
    }
}
